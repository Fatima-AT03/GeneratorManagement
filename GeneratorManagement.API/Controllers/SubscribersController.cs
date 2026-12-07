using System.Security.Claims;
using GeneratorManagement.API.DTOs.Subscribers;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeneratorManagement.API.Controllers
{
     [Authorize(Roles = "Admin,GeneratorOwner")]
     [ApiController]
     [Route("api/[controller]")]
     public class SubscribersController : ControllerBase
     {
          private readonly ISubscriberService _subscriberService;
          private readonly IAuditLogger _audit;
          private readonly IStaffNotifier _notifier;

          public SubscribersController(ISubscriberService subscriberService, IAuditLogger audit, IStaffNotifier notifier)
          {
               _subscriberService = subscriberService;
               _audit = audit;
               _notifier = notifier;
          }

          private int CurrentUserId =>
              int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

          private bool IsAdmin => User.IsInRole("Admin");

          private static string AllocationDetails(SubscriberDto subscriber) =>
              subscriber.GeneratorId.HasValue
                  ? $", {subscriber.AmpereAllocation:0.##} A on generator #{subscriber.GeneratorId}"
                  : string.Empty;

          [HttpGet]
          public async Task<IActionResult> GetAll([FromQuery] int? ownerId)
          {
               var subscribers = await _subscriberService.GetAll(CurrentUserId, IsAdmin, ownerId);
               return Ok(subscribers);
          }

          [HttpGet("{id}")]
          public async Task<IActionResult> GetById(int id)
          {
               var subscriber = await _subscriberService.GetById(id, CurrentUserId, IsAdmin);

               if (subscriber == null)
               {
                    return NotFound();
               }

               return Ok(subscriber);
          }

          [HttpPost]
          public async Task<IActionResult> Create(CreateSubscriberDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (subscriber, error) = await _subscriberService.Create(dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.SubscriberCreated, targetType: "Subscriber", targetId: subscriber!.Id,
                    details: $"{subscriber.FullName}, {subscriber.Phone}, owner #{subscriber.OwnerId}{AllocationDetails(subscriber)}");

               // Owners already see what they add themselves; tell them when someone else does it.
               if (subscriber.OwnerId != CurrentUserId)
               {
                    await _notifier.NotifyUserAsync(
                         subscriber.OwnerId,
                         NotificationTypes.SubscriberAdded,
                         NotificationSeverities.Info,
                         new
                         {
                              subscriberId = subscriber.Id,
                              subscriberName = subscriber.FullName,
                              buildingName = subscriber.BuildingName,
                              generatorName = subscriber.GeneratorName,
                              amps = subscriber.AmpereAllocation
                         },
                         targetType: "Subscriber",
                         targetId: subscriber.Id);
               }

               return CreatedAtAction(nameof(GetById), new { id = subscriber.Id }, subscriber);
          }

          [HttpPut("{id}")]
          public async Task<IActionResult> Update(int id, UpdateSubscriberDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var before = await _subscriberService.GetById(id, CurrentUserId, IsAdmin);

               var (subscriber, error) = await _subscriberService.Update(id, dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Subscriber not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.SubscriberUpdated, targetType: "Subscriber", targetId: id,
                    details: $"{subscriber!.FullName}, {subscriber.Phone}{AllocationDetails(subscriber)}");

               var allocationChanged = before != null &&
                    (before.GeneratorId != subscriber.GeneratorId || before.AmpereAllocation != subscriber.AmpereAllocation);

               if (allocationChanged && subscriber.OwnerId != CurrentUserId)
               {
                    await _notifier.NotifyUserAsync(
                         subscriber.OwnerId,
                         NotificationTypes.SubscriberAllocationChanged,
                         NotificationSeverities.Info,
                         new
                         {
                              subscriberId = subscriber.Id,
                              subscriberName = subscriber.FullName,
                              fromGenerator = before!.GeneratorName,
                              fromAmps = before.AmpereAllocation,
                              toGenerator = subscriber.GeneratorName,
                              toAmps = subscriber.AmpereAllocation
                         },
                         targetType: "Subscriber",
                         targetId: subscriber.Id);
               }

               return Ok(subscriber);
          }

          [HttpPatch("{id}/status")]
          public async Task<IActionResult> UpdateStatus(int id, UpdateSubscriberStatusDto dto)
          {
               var (subscriber, error) = await _subscriberService.UpdateStatus(id, dto.IsActive, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Subscriber not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.SubscriberStatusChanged, targetType: "Subscriber", targetId: id,
                    details: $"{subscriber!.FullName} {(subscriber.IsActive ? "activated" : "deactivated")}");

               return Ok(subscriber);
          }

          [HttpDelete("{id}")]
          public async Task<IActionResult> Delete(int id)
          {
               var error = await _subscriberService.Delete(id, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Subscriber not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.SubscriberDeleted, targetType: "Subscriber", targetId: id);

               return NoContent();
          }

          [HttpPost("{id}/activation-code")]
          public async Task<IActionResult> RegenerateActivationCode(int id)
          {
               var (result, error) = await _subscriberService.RegenerateActivationCode(id, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "Subscriber not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.SubscriberActivationCodeIssued, targetType: "Subscriber", targetId: id);

               return Ok(result);
          }

          [Authorize(Roles = "Admin")]
          [HttpPost("{id}/reset-account")]
          public async Task<IActionResult> ResetAccount(int id)
          {
               var (result, error) = await _subscriberService.ResetAccount(id, CurrentUserId);

               if (error != null)
               {
                    return NotFound();
               }

               await _audit.LogAsync(AuditActions.SubscriberAccountReset, targetType: "Subscriber", targetId: id);

               return Ok(result);
          }
     }
}
