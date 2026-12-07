using System.Security.Claims;
using GeneratorManagement.API.DTOs.Buildings;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeneratorManagement.API.Controllers
{
     [Authorize(Roles = "Admin,GeneratorOwner")]
     [ApiController]
     [Route("api/[controller]")]
     public class BuildingsController : ControllerBase
     {
          private readonly IBuildingService _buildingService;
          private readonly IAuditLogger _audit;
          private readonly IStaffNotifier _notifier;

          public BuildingsController(
              IBuildingService buildingService,
              IAuditLogger audit,
              IStaffNotifier notifier)
          {
               _buildingService = buildingService;
               _audit = audit;
               _notifier = notifier;
          }

          private int CurrentUserId =>
              int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

          private Task NotifyAdminsAsync(string type, string severity, int buildingId, object data)
          {
               return _notifier.NotifyAdminsAsync(type, severity, data,
                    targetType: "Building", targetId: buildingId, exceptUserId: CurrentUserId);
          }

          private string? CurrentUserEmail => User.FindFirstValue(ClaimTypes.Email);

          private bool IsAdmin => User.IsInRole("Admin");

          [HttpGet]
          public async Task<IActionResult> GetAll()
          {
               var buildings = await _buildingService.GetAll(CurrentUserId, IsAdmin);

               return Ok(buildings);
          }

          [HttpGet("options")]
          public async Task<IActionResult> GetOptions()
          {
               var options = await _buildingService.GetOptions();

               return Ok(options);
          }

          [HttpGet("{id}")]
          public async Task<IActionResult> GetById(int id)
          {
               var building = await _buildingService.GetById(id, CurrentUserId, IsAdmin);

               if (building == null)
               {
                    return NotFound();
               }

               return Ok(building);
          }

          [HttpPost]
          public async Task<IActionResult> Create(
              CreateBuildingDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var building = await _buildingService.Create(dto, CurrentUserId);

               await _audit.LogAsync(AuditActions.BuildingCreated, targetType: "Building", targetId: building.Id,
                    details: building.Name);

               await NotifyAdminsAsync(NotificationTypes.BuildingCreated, NotificationSeverities.Info, building.Id,
                    new { buildingName = building.Name, area = building.Area, actor = CurrentUserEmail });

               return CreatedAtAction(
                   nameof(GetById),
                   new { id = building.Id },
                   building);
          }

          [Authorize(Roles = "Admin")]
          [HttpPut("{id}")]
          public async Task<IActionResult> Update(
              int id,
              UpdateBuildingDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var building =
                   await _buildingService.Update(id, dto);

               if (building == null)
               {
                    return NotFound();
               }

               await _audit.LogAsync(AuditActions.BuildingUpdated, targetType: "Building", targetId: id,
                    details: building.Name);

               await NotifyAdminsAsync(NotificationTypes.BuildingUpdated, NotificationSeverities.Info, id,
                    new { buildingName = building.Name, area = building.Area, actor = CurrentUserEmail });

               return Ok(building);
          }

          [Authorize(Roles = "Admin")]
          [HttpPatch("{id}/status")]
          public async Task<IActionResult> UpdateStatus(
              int id,
              UpdateBuildingStatusDto dto)
          {
               var building =
                   await _buildingService.UpdateStatus(
                       id,
                       dto.IsActive);

               if (building == null)
               {
                    return NotFound();
               }

               await _audit.LogAsync(AuditActions.BuildingStatusChanged, targetType: "Building", targetId: id,
                    details: $"{building.Name} {(building.IsActive ? "activated" : "deactivated")}");

               await NotifyAdminsAsync(NotificationTypes.BuildingStatusChanged,
                    building.IsActive ? NotificationSeverities.Info : NotificationSeverities.Warning, id,
                    new
                    {
                         buildingName = building.Name,
                         isActive = building.IsActive,
                         activeSubscribers = building.ActiveSubscriberCount,
                         actor = CurrentUserEmail
                    });

               return Ok(building);
          }

          [Authorize(Roles = "Admin")]
          [HttpDelete("{id}")]
          public async Task<IActionResult> Delete(int id)
          {
               var before = await _buildingService.GetById(id, CurrentUserId, IsAdmin);

               var deleted =
                   await _buildingService.Delete(id);

               if (!deleted)
               {
                    return NotFound();
               }

               await _audit.LogAsync(AuditActions.BuildingDeleted, targetType: "Building", targetId: id);

               await NotifyAdminsAsync(NotificationTypes.BuildingDeleted, NotificationSeverities.Warning, id,
                    new
                    {
                         buildingName = before?.Name,
                         subscribers = before?.SubscriberCount,
                         actor = CurrentUserEmail
                    });

               return NoContent();
          }
     }
}
