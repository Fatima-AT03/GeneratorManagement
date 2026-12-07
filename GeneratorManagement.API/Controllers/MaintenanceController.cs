using System.Security.Claims;
using GeneratorManagement.API.DTOs.Maintenance;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeneratorManagement.API.Controllers
{
     // Scoped the same way as GeneratorsController: an Admin sees every generator,
     // a GeneratorOwner only their own. A Technician sees their Owner's generators,
     // schedules and faults, but only the jobs assigned to them, and can only work those
     // jobs (start, complete, upload documents) and report or update faults. Every action
     // not marked Managers is open to Technicians.
     [Authorize(Roles = StaffRoles.FieldStaff)]
     [ApiController]
     [Route("api/[controller]")]
     public class MaintenanceController : ControllerBase
     {
          private readonly IMaintenanceService _maintenanceService;
          private readonly IAuditLogger _audit;

          public MaintenanceController(
              IMaintenanceService maintenanceService,
              IAuditLogger audit)
          {
               _maintenanceService = maintenanceService;
               _audit = audit;
          }

          private int CurrentUserId =>
              int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

          private bool IsAdmin => User.IsInRole("Admin");

          // ----------------------------------------------------------------- overview

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpGet("overview")]
          public async Task<IActionResult> GetOverview()
          {
               var overview = await _maintenanceService.GetOverview(CurrentUserId, IsAdmin);

               return Ok(overview);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpGet("generators/{generatorId}/summary")]
          public async Task<IActionResult> GetGeneratorSummary(int generatorId)
          {
               var summary = await _maintenanceService.GetGeneratorSummary(generatorId, CurrentUserId, IsAdmin);

               if (summary == null)
               {
                    return NotFound();
               }

               return Ok(summary);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpGet("generators/{generatorId}/history")]
          public async Task<IActionResult> GetGeneratorHistory(int generatorId)
          {
               var history = await _maintenanceService.GetGeneratorHistory(generatorId, CurrentUserId, IsAdmin);

               if (history == null)
               {
                    return NotFound();
               }

               return Ok(history);
          }

          // ---------------------------------------------------------------- schedules

          [HttpGet("schedules")]
          public async Task<IActionResult> GetSchedules([FromQuery] int? generatorId)
          {
               var schedules = await _maintenanceService.GetSchedules(generatorId, CurrentUserId, IsAdmin);

               return Ok(schedules);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpPost("schedules")]
          public async Task<IActionResult> CreateSchedule(CreateMaintenanceScheduleDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (schedule, error) = await _maintenanceService.CreateSchedule(dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Generator not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.MaintenanceScheduleCreated,
                    targetType: "MaintenanceSchedule", targetId: schedule!.Id,
                    details: $"{schedule.Type} on generator #{schedule.GeneratorId}");

               return Ok(schedule);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpPut("schedules/{id}")]
          public async Task<IActionResult> UpdateSchedule(int id, UpdateMaintenanceScheduleDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (schedule, error) = await _maintenanceService.UpdateSchedule(id, dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Schedule not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.MaintenanceScheduleUpdated,
                    targetType: "MaintenanceSchedule", targetId: id,
                    details: $"{schedule!.Type} on generator #{schedule.GeneratorId}");

               return Ok(schedule);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpDelete("schedules/{id}")]
          public async Task<IActionResult> DeleteSchedule(int id)
          {
               var error = await _maintenanceService.DeleteSchedule(id, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Schedule not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.MaintenanceScheduleDeleted,
                    targetType: "MaintenanceSchedule", targetId: id);

               return NoContent();
          }

          // ------------------------------------------------------------------ records

          [HttpGet("records")]
          public async Task<IActionResult> GetRecords(
              [FromQuery] int? generatorId,
              [FromQuery] string? status,
              [FromQuery] int? technicianUserId)
          {
               var records = await _maintenanceService.GetRecords(
                    generatorId, status, technicianUserId, CurrentUserId, IsAdmin);

               return Ok(records);
          }

          [HttpGet("records/{id}")]
          public async Task<IActionResult> GetRecordById(int id)
          {
               var record = await _maintenanceService.GetRecordById(id, CurrentUserId, IsAdmin);

               if (record == null)
               {
                    return NotFound();
               }

               return Ok(record);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpPost("records")]
          public async Task<IActionResult> CreateRecord(CreateMaintenanceRecordDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (record, error) = await _maintenanceService.CreateRecord(dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Generator not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.MaintenanceJobCreated,
                    targetType: "MaintenanceRecord", targetId: record!.Id,
                    details: $"{record.Type} on generator #{record.GeneratorId} for {record.ScheduledDate:yyyy-MM-dd}");

               return CreatedAtAction(nameof(GetRecordById), new { id = record.Id }, record);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpPut("records/{id}")]
          public async Task<IActionResult> UpdateRecord(int id, UpdateMaintenanceRecordDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (record, error) = await _maintenanceService.UpdateRecord(id, dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Maintenance job not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.MaintenanceJobUpdated,
                    targetType: "MaintenanceRecord", targetId: id,
                    details: $"{record!.Type} on generator #{record.GeneratorId}, {record.Status}");

               return Ok(record);
          }

          [HttpPost("records/{id}/start")]
          public async Task<IActionResult> StartRecord(int id)
          {
               var (record, error) = await _maintenanceService.StartRecord(id, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Maintenance job not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.MaintenanceJobStarted,
                    targetType: "MaintenanceRecord", targetId: id,
                    details: $"{record!.Type} on generator #{record.GeneratorId}");

               return Ok(record);
          }

          [HttpPost("records/{id}/complete")]
          public async Task<IActionResult> CompleteRecord(int id, CompleteMaintenanceRecordDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (record, error) = await _maintenanceService.CompleteRecord(id, dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Maintenance job not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.MaintenanceJobCompleted,
                    targetType: "MaintenanceRecord", targetId: id,
                    details: $"{record!.Type} on generator #{record.GeneratorId} " +
                             $"at {record.RunHoursAtService:0.#} h, total {record.TotalCost:0.##}");

               return Ok(record);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpPatch("records/{id}/technician")]
          public async Task<IActionResult> AssignTechnician(int id, AssignTechnicianDto dto)
          {
               var (record, error) = await _maintenanceService.AssignTechnician(
                    id, dto.TechnicianUserId, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Maintenance job not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.MaintenanceJobAssigned,
                    targetType: "MaintenanceRecord", targetId: id,
                    details: record!.TechnicianUserId.HasValue
                         ? $"assigned to {record.TechnicianName}"
                         : "assignment cleared");

               return Ok(record);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpDelete("records/{id}")]
          public async Task<IActionResult> DeleteRecord(int id)
          {
               var error = await _maintenanceService.DeleteRecord(id, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Maintenance job not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.MaintenanceJobDeleted,
                    targetType: "MaintenanceRecord", targetId: id);

               return NoContent();
          }

          // ---------------------------------------------------------------- documents

          [HttpPost("records/{id}/documents")]
          public async Task<IActionResult> AddDocument(
              int id,
              [FromForm] string documentType,
              IFormFile file)
          {
               var (document, error) = await _maintenanceService.AddDocument(
                    id, documentType, file, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Maintenance job not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.MaintenanceDocumentUploaded,
                    targetType: "MaintenanceRecord", targetId: id,
                    details: $"{document!.DocumentType}: {document.FileName}");

               return Ok(document);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpDelete("records/{id}/documents/{documentId}")]
          public async Task<IActionResult> DeleteDocument(int id, int documentId)
          {
               var error = await _maintenanceService.DeleteDocument(id, documentId, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Maintenance job not found." || error == "Document not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.MaintenanceDocumentDeleted,
                    targetType: "MaintenanceRecord", targetId: id,
                    details: $"document #{documentId}");

               return NoContent();
          }

          // ------------------------------------------------------------------- faults

          [HttpGet("faults")]
          public async Task<IActionResult> GetFaults(
              [FromQuery] int? generatorId,
              [FromQuery] string? status)
          {
               var faults = await _maintenanceService.GetFaults(generatorId, status, CurrentUserId, IsAdmin);

               return Ok(faults);
          }

          [HttpPost("faults")]
          public async Task<IActionResult> CreateFault(CreateGeneratorFaultDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (fault, error) = await _maintenanceService.CreateFault(dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Generator not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.MaintenanceFaultReported,
                    targetType: "GeneratorFault", targetId: fault!.Id,
                    details: $"{fault.Severity} {fault.Code} on generator #{fault.GeneratorId}");

               return Ok(fault);
          }

          [HttpPatch("faults/{id}/status")]
          public async Task<IActionResult> UpdateFaultStatus(int id, UpdateFaultStatusDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (fault, error) = await _maintenanceService.UpdateFaultStatus(id, dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Fault not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.MaintenanceFaultStatusChanged,
                    targetType: "GeneratorFault", targetId: id,
                    details: $"{fault!.Status}");

               return Ok(fault);
          }

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpDelete("faults/{id}")]
          public async Task<IActionResult> DeleteFault(int id)
          {
               var error = await _maintenanceService.DeleteFault(id, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Fault not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.MaintenanceFaultDeleted,
                    targetType: "GeneratorFault", targetId: id);

               return NoContent();
          }

          // -------------------------------------------------------------- technicians

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpGet("technicians")]
          public async Task<IActionResult> GetTechnicians()
          {
               var technicians = await _maintenanceService.GetTechnicians(CurrentUserId, IsAdmin);

               return Ok(technicians);
          }

          // -------------------------------------------------------------------- costs

          [Authorize(Roles = StaffRoles.Managers)]
          [HttpGet("costs")]
          public async Task<IActionResult> GetCostSummary(
              [FromQuery] int? generatorId,
              [FromQuery] DateTime? from,
              [FromQuery] DateTime? to)
          {
               var costs = await _maintenanceService.GetCostSummary(
                    generatorId, from, to, CurrentUserId, IsAdmin);

               return Ok(costs);
          }
     }
}
