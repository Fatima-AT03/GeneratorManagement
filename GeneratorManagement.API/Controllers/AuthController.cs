using System.Security.Claims;
using GeneratorManagement.API.DTOs.Authentication;
using GeneratorManagement.API.DTOs.SubscriberAuth;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GeneratorManagement.API.Controllers
{
     [ApiController]
     [Route("api/[controller]")]
     [EnableRateLimiting("auth")]
     public class AuthController : ControllerBase
     {
          private readonly IAuthService _authService;
          private readonly ISubscriberAuthService _subscriberAuth;
          private readonly IWebHostEnvironment _environment;

          public AuthController(
               IAuthService authService,
               ISubscriberAuthService subscriberAuth,
               IWebHostEnvironment environment)
          {
               _authService = authService;
               _subscriberAuth = subscriberAuth;
               _environment = environment;
          }

          private int CurrentUserId =>
              int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

          [HttpPost("login")]
          public async Task<IActionResult> Login(LoginDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var result = await _authService.Login(dto);

               if (result == null)
               {
                    return Unauthorized(new { message = AuthMessages.InvalidEmailOrPassword });
               }

               IssueSession(result);

               return Ok(result);
          }

          /// <summary>
          /// The mobile app's sign-in. Technicians and subscribers share one form and both type a
          /// phone number, so the server decides which they are: a technician registered under that
          /// number wins, otherwise it is looked up as a subscriber account. Native clients only, so
          /// the token always comes back in the body rather than as a cookie.
          /// </summary>
          [HttpPost("mobile-login")]
          public async Task<IActionResult> MobileLogin(MobileLoginDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (technician, isTechnician) = await _authService.LoginByPhone(dto.Phone, dto.Password);

               if (technician != null)
               {
                    return Ok(MobileLoginResponseDto.ForTechnician(technician));
               }

               // A technician owns the number but the sign-in failed: don't go on to try it as a
               // subscriber, which would only add a second failed attempt for the same person.
               if (isTechnician)
               {
                    return Unauthorized(new { message = AuthMessages.InvalidPhoneOrPassword });
               }

               var (subscriber, error) = await _subscriberAuth.Login(new SubscriberLoginDto
               {
                    Phone = dto.Phone,
                    Password = dto.Password
               });

               if (subscriber == null)
               {
                    return Unauthorized(new { message = error });
               }

               return Ok(MobileLoginResponseDto.ForSubscriber(subscriber));
          }

          // Deliberately always the same answer, so it can't be used to find valid emails.
          [HttpPost("forgot-password")]
          public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               await _authService.RequestPasswordReset(dto);

               return Ok(new
               {
                    message = "If that email belongs to an account, the people who manage it have been notified."
               });
          }

          [Authorize(Policy = AuthPolicies.SessionSetup)]
          [HttpPost("change-password")]
          public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (result, error) = await _authService.ChangePassword(CurrentUserId, dto);

               if (error != null)
               {
                    return BadRequest(new { message = error });
               }

               IssueSession(result!);

               return Ok(result);
          }

          [Authorize]
          [HttpPut("me")]
          public async Task<IActionResult> UpdateProfile(UpdateProfileDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (result, error) = await _authService.UpdateProfile(CurrentUserId, dto);

               if (error != null)
               {
                    return BadRequest(new { message = error });
               }

               IssueSession(result!);

               return Ok(result);
          }

          [Authorize]
          [HttpPost("me/avatar")]
          public async Task<IActionResult> UpdateAvatar(IFormFile file)
          {
               var (result, error) = await _authService.UpdateAvatar(CurrentUserId, file);

               if (error != null)
               {
                    return BadRequest(new { message = error });
               }

               return Ok(result);
          }

          [HttpPost("logout")]
          public async Task<IActionResult> Logout()
          {
               if (User.Identity?.IsAuthenticated == true)
               {
                    await _authService.Logout(CurrentUserId);
               }

               Response.Cookies.Delete(SessionCookie.Name, SessionCookie.Options(_environment, TimeSpan.Zero));

               return NoContent();
          }

          // A native client asks for Bearer mode on login; after that it proves it by sending the
          // token in the Authorization header, so re-issued tokens reach it the same way.
          private bool WantsBearerToken =>
               string.Equals(Request.Headers[SessionCookie.AuthModeHeader], SessionCookie.BearerAuthMode,
                    StringComparison.OrdinalIgnoreCase) ||
               Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase);

          // Browsers get the HttpOnly cookie and never see the token; native clients get the
          // token in the body to keep in secure storage, and no cookie.
          private void IssueSession(LoginResponseDto session)
          {
               if (WantsBearerToken)
               {
                    session.AccessToken = session.Token;
                    session.ExpiresAt = session.TokenExpiresAt;
                    return;
               }

               SetSessionCookie(session);
          }

          // Without "Remember me" the cookie is a session cookie, so closing the browser ends the
          // sign-in even though the token itself would still be valid for the rest of its hour.
          private void SetSessionCookie(LoginResponseDto session)
          {
               Response.Cookies.Append(
                    SessionCookie.Name,
                    session.Token,
                    SessionCookie.Options(_environment, session.Lifetime, persistent: session.RememberMe));
          }
     }
}
