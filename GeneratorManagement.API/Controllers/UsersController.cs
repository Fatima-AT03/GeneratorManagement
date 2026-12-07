using System.Security.Claims;
using GeneratorManagement.API.DTOs.Users;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeneratorManagement.API.Controllers
{
     // Admin manages Admin/GeneratorOwner accounts; a GeneratorOwner manages their own
     // Technician/Cashier staff. IUserService scopes every call between the two.
     [Authorize(Roles = "Admin,GeneratorOwner")]
     [ApiController]
     [Route("api/[controller]")]
     public class UsersController : ControllerBase
     {
          private readonly IUserService _userService;
          private readonly IAuditLogger _audit;
          private readonly IStaffNotifier _notifier;

          public UsersController(IUserService userService, IAuditLogger audit, IStaffNotifier notifier)
          {
               _userService = userService;
               _audit = audit;
               _notifier = notifier;
          }

          private int CurrentUserId =>
              int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

          private bool IsAdmin => User.IsInRole("Admin");

          private string? CurrentUserEmail => User.FindFirstValue(ClaimTypes.Email);

          [HttpGet]
          public async Task<IActionResult> GetAll()
          {
               var users = await _userService.GetAll(CurrentUserId, IsAdmin);
               return Ok(users);
          }

          [HttpGet("{id}")]
          public async Task<IActionResult> GetById(int id)
          {
               var user = await _userService.GetById(id, CurrentUserId, IsAdmin);
               return user == null ? NotFound() : Ok(user);
          }

          [HttpPost]
          public async Task<IActionResult> Create(CreateUserDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (user, error) = await _userService.Create(dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.UserCreated, targetType: "User", targetId: user!.Id,
                    details: $"{user.Email} as {user.RoleName}");

               await NotifyAdminsAsync(NotificationTypes.UserCreated, NotificationSeverities.Info, user.Id,
                    new { userName = user.FullName, email = user.Email, role = user.RoleName, actor = CurrentUserEmail });

               return CreatedAtAction(nameof(GetById), new { id = user.Id }, user);
          }

          [HttpPut("{id}")]
          public async Task<IActionResult> Update(int id, UpdateUserDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var before = await _userService.GetById(id, CurrentUserId, IsAdmin);

               var (user, error) = await _userService.Update(id, dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "User not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.UserUpdated, targetType: "User", targetId: id,
                    details: $"{user!.Email} as {user.RoleName}");

               if (before != null && before.RoleId != user.RoleId)
               {
                    await NotifyAdminsAsync(NotificationTypes.UserRoleChanged, NotificationSeverities.Warning, id,
                         new
                         {
                              userName = user.FullName,
                              email = user.Email,
                              fromRole = before.RoleName,
                              toRole = user.RoleName,
                              actor = CurrentUserEmail
                         });
               }

               return Ok(user);
          }

          [HttpPatch("{id}/status")]
          public async Task<IActionResult> UpdateStatus(int id, UpdateUserStatusDto dto)
          {
               var (user, error) = await _userService.UpdateStatus(id, dto.IsActive, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "User not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.UserStatusChanged, targetType: "User", targetId: id,
                    details: $"{user!.Email} {(user.IsActive ? "activated" : "deactivated")}");

               await NotifyAdminsAsync(NotificationTypes.UserStatusChanged,
                    user.IsActive ? NotificationSeverities.Info : NotificationSeverities.Warning, id,
                    new
                    {
                         userName = user.FullName,
                         email = user.Email,
                         role = user.RoleName,
                         isActive = user.IsActive,
                         actor = CurrentUserEmail
                    });

               return Ok(user);
          }

          [HttpDelete("{id}")]
          public async Task<IActionResult> Delete(int id)
          {
               var before = await _userService.GetById(id, CurrentUserId, IsAdmin);

               var error = await _userService.Delete(id, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "User not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.UserDeleted, targetType: "User", targetId: id);

               await NotifyAdminsAsync(NotificationTypes.UserDeleted, NotificationSeverities.Warning, id,
                    new
                    {
                         userName = before?.FullName,
                         email = before?.Email,
                         role = before?.RoleName,
                         actor = CurrentUserEmail
                    });

               return NoContent();
          }

          [HttpPost("{id}/reset-password")]
          public async Task<IActionResult> ResetPassword(int id)
          {
               var (result, error) = await _userService.ResetPassword(id, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return error == "User not found."
                         ? NotFound()
                         : BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.UserPasswordReset, targetType: "User", targetId: id,
                    details: result!.Email);

               await NotifyAdminsAsync(NotificationTypes.UserPasswordReset, NotificationSeverities.Warning, id,
                    new { userName = result.FullName, email = result.Email, actor = CurrentUserEmail });

               return Ok(result);
          }

          private Task NotifyAdminsAsync(string type, string severity, int userId, object data)
          {
               return _notifier.NotifyAdminsAsync(type, severity, data,
                    targetType: "User", targetId: userId, exceptUserId: CurrentUserId);
          }
     }
}
