using GeneratorManagement.API.Data;
using GeneratorManagement.API.DTOs.SubscriberAuth;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Services.Implementations;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace GeneratorManagement.API.Controllers
{
     [ApiController]
     [Route("api/subscriber-auth")]
     [EnableRateLimiting("auth")]
     public class SubscriberAuthController : ControllerBase
     {
          private readonly AppDbContext _context;
          private readonly ActivationCodeProtector _codeProtector;
          private readonly ILoginThrottle _throttle;
          private readonly IAuditLogger _audit;
          private readonly ISubscriberAuthService _subscriberAuth;

          public SubscriberAuthController(
               AppDbContext context,
               ActivationCodeProtector codeProtector,
               ILoginThrottle throttle,
               IAuditLogger audit,
               ISubscriberAuthService subscriberAuth)
          {
               _context = context;
               _codeProtector = codeProtector;
               _throttle = throttle;
               _audit = audit;
               _subscriberAuth = subscriberAuth;
          }

          [HttpPost("activate")]
          public async Task<IActionResult> Activate(ActivateSubscriberDto dto)
          {
               var invalid = BadRequest(new { message = "Invalid or expired activation code." });

               PhoneNumber.TryNormalize(dto.Phone, out var phone);

               var account = await _context.SubscriberAccounts
                    .FirstOrDefaultAsync(a => a.Phone == phone);

               if (account == null || account.IsActivated)
               {
                    await _audit.LogAsync(AuditActions.SubscriberActivationFailed, succeeded: false,
                         actorName: phone.Length > 0 ? phone : dto.Phone,
                         targetType: account == null ? null : "SubscriberAccount", targetId: account?.Id,
                         details: account == null ? "Unknown phone number" : "Already activated");
                    return invalid;
               }

               if (await _throttle.IsBlockedAsync(LoginThrottle.Activation, account.Id))
                    return invalid;

               var codeIsValid =
                    account.ActivationCodeExpiresAt >= DateTime.UtcNow &&
                    _codeProtector.Matches(account.ActivationCodeHash, dto.ActivationCode);

               if (!codeIsValid)
               {
                    await _audit.LogAsync(AuditActions.SubscriberActivationFailed, succeeded: false,
                         actorName: account.Phone, targetType: "SubscriberAccount", targetId: account.Id,
                         details: "Wrong or expired code");
                    await _throttle.RegisterFailureAsync(LoginThrottle.Activation, account.Id);
                    return invalid;
               }

               account.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
               account.IsActivated = true;
               account.ActivationCodeHash = null;
               account.ActivationCodeExpiresAt = null;
               account.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               await _throttle.ClearAsync(LoginThrottle.Activation, account.Id);

               await _audit.LogAsync(AuditActions.SubscriberActivationSucceeded,
                    actorType: AuditLogger.SubscriberActor, actorId: account.Id, actorName: account.Phone,
                    targetType: "SubscriberAccount", targetId: account.Id);

               return Ok(new { message = "Account activated. You can now log in." });
          }

          // The mobile app signs subscribers in through /api/auth/mobile-login instead, which
          // reaches the same service after ruling out a technician with that number.
          [HttpPost("login")]
          public async Task<IActionResult> Login(SubscriberLoginDto dto)
          {
               var (result, error) = await _subscriberAuth.Login(dto);

               if (result == null)
               {
                    return Unauthorized(new { message = error });
               }

               return Ok(result);
          }

          [Authorize(AuthenticationSchemes = AuthSchemes.Subscriber)]
          [HttpPost("logout")]
          public async Task<IActionResult> Logout()
          {
               var accountId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

               var account = await _context.SubscriberAccounts.FindAsync(accountId);

               if (account != null)
               {
                    account.TokenVersion++;

                    await _context.SaveChangesAsync();

                    await _audit.LogAsync(AuditActions.SubscriberLogout,
                         actorName: account.Phone, targetType: "SubscriberAccount", targetId: account.Id);
               }

               return NoContent();
          }
     }
}
