using System.Security.Claims;
using GeneratorManagement.API.DTOs.Generators;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeneratorManagement.API.Controllers
{
     // Technicians get read access plus fuel and reading logs, scoped to their Owner's
     // generators; everything that changes a generator itself stays with Managers.
     [Authorize(Roles = StaffRoles.FieldStaff)]
     [ApiController]
     [Route("api/[controller]")]
     public class GeneratorsController : ControllerBase
     {
          private readonly IGeneratorService _generatorService;
          private readonly IAuditLogger _audit;

          public GeneratorsController(
              IGeneratorService generatorService,
              IAuditLogger audit)
          {
               _generatorService = generatorService;
               _audit = audit;
          }

          private int CurrentUserId =>
              int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

          private bool IsAdmin => User.IsInRole("Admin");

          [HttpGet]
          public async Task<IActionResult> GetAll()
          {
               var generators = await _generatorService.GetAll(CurrentUserId, IsAdmin);

               return Ok(generators);
          }

          [HttpGet("options")]
          public async Task<IActionResult> GetOptions()
          {
               var options = await _generatorService.GetOptions(CurrentUserId, IsAdmin);

               return Ok(options);
          }

          [HttpGet("{id}")]
          public async Task<IActionResult> GetById(int id)
          {
               var generator = await _generatorService.GetById(id, CurrentUserId, IsAdmin);

               if (generator == null)
               {
                    return NotFound();
               }

               return Ok(generator);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpPost]
          public async Task<IActionResult> Create(
              CreateGeneratorDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (generator, error) = await _generatorService.Create(dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.GeneratorCreated, targetType: "Generator", targetId: generator!.Id,
                    details: $"{generator.Name}, {generator.TotalAmpsAvailable:0.##} A, owner #{generator.OwnerId}");

               return CreatedAtAction(
                   nameof(GetById),
                   new { id = generator.Id },
                   generator);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpPut("{id}")]
          public async Task<IActionResult> Update(
              int id,
              UpdateGeneratorDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (generator, error) = await _generatorService.Update(id, dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Generator not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.GeneratorUpdated, targetType: "Generator", targetId: id,
                    details: $"{generator!.Name}, {generator.TotalAmpsAvailable:0.##} A, {generator.Status}");

               return Ok(generator);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpPatch("{id}/status")]
          public async Task<IActionResult> UpdateStatus(
              int id,
              UpdateGeneratorStatusDto dto)
          {
               var generator =
                   await _generatorService.UpdateStatus(
                       id,
                       dto.IsActive,
                       CurrentUserId,
                       IsAdmin);

               if (generator == null)
               {
                    return NotFound();
               }

               await _audit.LogAsync(AuditActions.GeneratorStatusChanged, targetType: "Generator", targetId: id,
                    details: $"{generator.Name} {(generator.IsActive ? "activated" : "deactivated")}");

               return Ok(generator);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpDelete("{id}")]
          public async Task<IActionResult> Delete(int id)
          {
               var error = await _generatorService.Delete(id, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Generator not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.GeneratorDeleted, targetType: "Generator", targetId: id);

               return NoContent();
          }

          [HttpGet("{id}/capacity")]
          public async Task<IActionResult> GetCapacity(int id)
          {
               var capacity = await _generatorService.GetCapacitySummary(id, CurrentUserId, IsAdmin);

               if (capacity == null)
               {
                    return NotFound();
               }

               return Ok(capacity);
          }

          [HttpPost("{id}/fuel-logs")]
          public async Task<IActionResult> AddFuelLog(int id, CreateFuelLogDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (log, error) = await _generatorService.AddFuelLog(id, dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Generator not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.GeneratorFuelLogged, targetType: "Generator", targetId: id,
                    details: $"{log!.LitersAdded:0.##} L on {log.Date:yyyy-MM-dd}");

               return Ok(log);
          }

          [HttpGet("{id}/fuel-logs")]
          public async Task<IActionResult> GetFuelLogs(int id)
          {
               var logs = await _generatorService.GetFuelLogs(id, CurrentUserId, IsAdmin);

               if (logs == null)
               {
                    return NotFound();
               }

               return Ok(logs);
          }

          [HttpPost("{id}/readings")]
          public async Task<IActionResult> AddReading(int id, CreateReadingLogDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (log, error) = await _generatorService.AddReadingLog(id, dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Generator not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.GeneratorReadingLogged, targetType: "Generator", targetId: id,
                    details: $"{log!.RunHours:0.#} h, oil {log.OilStatus} on {log.Date:yyyy-MM-dd}");

               return Ok(log);
          }

          [HttpGet("{id}/readings")]
          public async Task<IActionResult> GetReadings(int id)
          {
               var logs = await _generatorService.GetReadingLogs(id, CurrentUserId, IsAdmin);

               if (logs == null)
               {
                    return NotFound();
               }

               return Ok(logs);
          }
     }
}
