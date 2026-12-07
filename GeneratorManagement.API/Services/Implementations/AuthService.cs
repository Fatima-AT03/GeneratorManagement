using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GeneratorManagement.API.Data;
using GeneratorManagement.API.DTOs.Authentication;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Models;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace GeneratorManagement.API.Services.Implementations
{
     public class AuthService : IAuthService
     {
          private const long MaxAvatarBytes = 2 * 1024 * 1024;

          private static readonly Dictionary<string, byte[]> AvatarSignatures = new()
          {
               [".png"] = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A },
               [".jpg"] = new byte[] { 0xFF, 0xD8, 0xFF }
          };

          private readonly AppDbContext _context;
          private readonly IConfiguration _configuration;
          private readonly ILoginThrottle _throttle;
          private readonly IAuditLogger _audit;
          private readonly IWebHostEnvironment _environment;
          private readonly IHttpContextAccessor _httpContextAccessor;
          private readonly IStaffNotifier _notifier;

          public AuthService(
              AppDbContext context,
              IConfiguration configuration,
              ILoginThrottle throttle,
              IAuditLogger audit,
              IWebHostEnvironment environment,
              IHttpContextAccessor httpContextAccessor,
              IStaffNotifier notifier)
          {
               _notifier = notifier;
               _context = context;
               _configuration = configuration;
               _throttle = throttle;
               _audit = audit;
               _environment = environment;
               _httpContextAccessor = httpContextAccessor;
          }

          public async Task<LoginResponseDto?> Login(LoginDto dto)
          {
               var user = await _context.Users
                   .Include(u => u.Role)
                   .FirstOrDefaultAsync(u =>
                       u.Email.ToLower() == dto.Email.ToLower());

               return await VerifyAndIssue(user, dto.Password, dto.Email, "Unknown email", dto.RememberMe);
          }

          /// <summary>
          /// The mobile app's sign-in, where both audiences type a phone number. Only technicians
          /// are matched here: an owner's or admin's number falls through so it can't shadow a
          /// subscriber with the same one.
          /// </summary>
          public async Task<(LoginResponseDto? result, bool isTechnician)> LoginByPhone(string rawPhone, string password)
          {
               if (!PhoneNumber.TryNormalize(rawPhone, out var phone))
               {
                    return (null, false);
               }

               var user = await _context.Users
                   .Include(u => u.Role)
                   .FirstOrDefaultAsync(u => u.Phone == phone && u.Role!.Name == StaffRoles.Technician);

               // Not a technician's number: say so rather than burning a staff throttle slot on
               // what is almost certainly a subscriber.
               if (user == null)
               {
                    return (null, false);
               }

               // Phone sign-in is native-client only, and those sessions are always remembered.
               var result = await VerifyAndIssue(user, password, phone, "Unknown phone number", rememberMe: true);

               return (result, true);
          }

          private async Task<LoginResponseDto?> VerifyAndIssue(
               User? user,
               string password,
               string actorName,
               string unknownDetails,
               bool rememberMe)
          {
               var blocked = await _throttle.IsBlockedAsync(LoginThrottle.StaffLogin, user?.Id ?? 0);

               if (user == null)
               {
                    PasswordVerifier.Verify(password, null);
                    await _audit.LogAsync(AuditActions.StaffLoginFailed, succeeded: false,
                         actorName: actorName, details: unknownDetails);
                    return null;
               }

               if (blocked)
               {
                    PasswordVerifier.Verify(password, null);
                    return null;
               }

               if (!PasswordVerifier.Verify(password, user.PasswordHash))
               {
                    await _audit.LogAsync(AuditActions.StaffLoginFailed, succeeded: false,
                         targetType: "User", targetId: user.Id, actorName: user.Email, details: "Wrong password");
                    await _throttle.RegisterFailureAsync(LoginThrottle.StaffLogin, user.Id);
                    return null;
               }

               if (!user.IsActive)
               {
                    await _audit.LogAsync(AuditActions.StaffLoginFailed, succeeded: false,
                         targetType: "User", targetId: user.Id, actorName: user.Email, details: "Account deactivated");
                    return null;
               }

               await _throttle.ResetAsync(LoginThrottle.StaffLogin, user.Id);

               await _audit.LogAsync(AuditActions.StaffLoginSucceeded,
                    targetType: "User", targetId: user.Id,
                    actorType: AuditLogger.StaffActor, actorId: user.Id, actorName: user.Email);

               return ToLoginResponse(user, rememberMe);
          }

          public async Task RequestPasswordReset(ForgotPasswordDto dto)
          {
               var user = await _context.Users
                    .Where(u => u.Email.ToLower() == dto.Email.ToLower())
                    .Select(u => new { u.Id, u.FullName, u.Email, u.IsActive, u.OwnerId, RoleName = u.Role!.Name })
                    .FirstOrDefaultAsync();

               if (user == null || !user.IsActive)
               {
                    await _audit.LogAsync(AuditActions.StaffPasswordResetRequested, succeeded: false,
                         actorName: dto.Email,
                         details: user == null ? "Unknown email" : "Account deactivated");

                    return;
               }

               // Stops one address from filling the admins' notifications.
               if (await _throttle.IsBlockedAsync(LoginThrottle.PasswordReset, user.Id))
               {
                    return;
               }

               await _throttle.RegisterFailureAsync(LoginThrottle.PasswordReset, user.Id);

               await _audit.LogAsync(AuditActions.StaffPasswordResetRequested,
                    targetType: "User", targetId: user.Id, actorName: user.Email);

               var data = new
               {
                    userName = user.FullName,
                    email = user.Email,
                    role = user.RoleName
               };

               // Admins can reset anyone; an owner's staff are also their owner's to reset.
               await _notifier.NotifyAdminsAsync(
                    NotificationTypes.PasswordResetRequested,
                    NotificationSeverities.Warning,
                    data,
                    targetType: "User",
                    targetId: user.Id,
                    dedupeKey: $"password-reset-request:{user.Id}:{DateTime.UtcNow:yyyyMMddHH}");

               if (user.OwnerId.HasValue)
               {
                    await _notifier.NotifyUserAsync(
                         user.OwnerId.Value,
                         NotificationTypes.PasswordResetRequested,
                         NotificationSeverities.Warning,
                         data,
                         targetType: "User",
                         targetId: user.Id,
                         dedupeKey: $"password-reset-request:{user.Id}:{DateTime.UtcNow:yyyyMMddHH}");
               }
          }

          public async Task<(LoginResponseDto? result, string? error)> ChangePassword(
              int userId,
              ChangePasswordDto dto)
          {
               const string wrongPassword =
                    "Current password is incorrect, or there were too many attempts. Try again later.";

               var user = await _context.Users
                   .Include(u => u.Role)
                   .FirstOrDefaultAsync(u => u.Id == userId);

               if (user == null)
               {
                    return (null, "User not found.");
               }

               if (await _throttle.IsBlockedAsync(LoginThrottle.StaffLogin, user.Id))
               {
                    return (null, wrongPassword);
               }

               if (!PasswordVerifier.Verify(dto.CurrentPassword, user.PasswordHash))
               {
                    await _audit.LogAsync(AuditActions.StaffPasswordChangeFailed, succeeded: false,
                         targetType: "User", targetId: user.Id, details: "Wrong current password");
                    await _throttle.RegisterFailureAsync(LoginThrottle.StaffLogin, user.Id);
                    return (null, wrongPassword);
               }

               if (dto.CurrentPassword == dto.NewPassword)
               {
                    return (null, "The new password must be different from the current one.");
               }

               user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
               user.MustChangePassword = false;
               user.UpdatedAt = DateTime.UtcNow;

               user.TokenVersion++;

               await _context.SaveChangesAsync();

               await _throttle.ResetAsync(LoginThrottle.StaffLogin, user.Id);

               await _audit.LogAsync(AuditActions.StaffPasswordChanged, targetType: "User", targetId: user.Id);

               return (ToLoginResponse(user), null);
          }

          public async Task<(LoginResponseDto? result, string? error)> UpdateProfile(int userId, UpdateProfileDto dto)
          {
               var user = await _context.Users
                   .Include(u => u.Role)
                   .FirstOrDefaultAsync(u => u.Id == userId);

               if (user == null)
               {
                    return (null, "User not found.");
               }

               var fullName = dto.FullName.Trim();

               if (fullName.Length == 0)
               {
                    return (null, "Full name is required.");
               }

               string? normalizedPhone = null;

               if (!string.IsNullOrWhiteSpace(dto.Phone))
               {
                    if (!PhoneNumber.TryNormalize(dto.Phone, out normalizedPhone))
                    {
                         return (null, "Enter a valid phone number.");
                    }

                    // The number signs technicians in to the mobile app, so it has to name one person.
                    if (await _context.Users.AnyAsync(u => u.Id != userId && u.Phone == normalizedPhone))
                    {
                         return (null, "That phone number is already used by another account.");
                    }
               }

               user.FullName = fullName;
               user.Phone = normalizedPhone;
               user.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               await _audit.LogAsync(AuditActions.StaffProfileUpdated, targetType: "User", targetId: user.Id,
                    details: fullName);

               return (ToLoginResponse(user), null);
          }

          public async Task<(LoginResponseDto? result, string? error)> UpdateAvatar(int userId, IFormFile file)
          {
               if (file == null || file.Length == 0)
               {
                    return (null, "No image was uploaded.");
               }

               if (file.Length > MaxAvatarBytes)
               {
                    return (null, "Image must be 2MB or smaller.");
               }

               var extension = await DetectImageExtension(file);

               if (extension == null)
               {
                    return (null, "Only JPG or PNG images are allowed.");
               }

               var user = await _context.Users
                   .Include(u => u.Role)
                   .FirstOrDefaultAsync(u => u.Id == userId);

               if (user == null)
               {
                    return (null, "User not found.");
               }

               var avatarsDir = Path.Combine(_environment.WebRootPath, "avatars");
               Directory.CreateDirectory(avatarsDir);

               foreach (var existing in Directory.EnumerateFiles(avatarsDir, $"{userId}.*"))
               {
                    File.Delete(existing);
               }

               var fileName = $"{userId}{extension}";

               await using (var stream = new FileStream(Path.Combine(avatarsDir, fileName), FileMode.Create))
               {
                    await file.CopyToAsync(stream);
               }

               user.AvatarUrl = $"/avatars/{fileName}?v={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
               user.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               await _audit.LogAsync(AuditActions.StaffAvatarUpdated, targetType: "User", targetId: user.Id);

               return (ToLoginResponse(user), null);
          }

          private static async Task<string?> DetectImageExtension(IFormFile file)
          {
               var buffer = new byte[8];

               await using var stream = file.OpenReadStream();
               var bytesRead = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length));

               foreach (var (extension, signature) in AvatarSignatures)
               {
                    if (bytesRead >= signature.Length && buffer.AsSpan(0, signature.Length).SequenceEqual(signature))
                    {
                         return extension;
                    }
               }

               return null;
          }

          public async Task Logout(int userId)
          {
               var user = await _context.Users.FindAsync(userId);

               if (user == null)
               {
                    return;
               }

               user.TokenVersion++;

               await _context.SaveChangesAsync();

               await _audit.LogAsync(AuditActions.StaffLogout, targetType: "User", targetId: user.Id);
          }

          /// <summary>
          /// Re-issued tokens (password change, profile edit) keep the session the user signed in
          /// with, so saving a profile doesn't quietly cut a remembered session short.
          /// </summary>
          private LoginResponseDto ToLoginResponse(User user, bool? rememberMe = null)
          {
               var remembered = rememberMe ?? CurrentSessionIsRemembered();
               var lifetime = SessionLifetime.For(_configuration, remembered);
               var expiresAt = DateTime.UtcNow.Add(lifetime);

               return new LoginResponseDto
               {
                    Token = GenerateToken(user, remembered, expiresAt),
                    TokenExpiresAt = expiresAt,
                    UserId = user.Id,
                    FullName = user.FullName,
                    Email = user.Email,
                    AvatarUrl = user.AvatarUrl,
                    Phone = user.Phone,
                    RoleId = user.RoleId,
                    Role = user.Role?.Name ?? string.Empty,
                    MustChangePassword = user.MustChangePassword,
                    RememberMe = remembered,
                    Lifetime = lifetime
               };
          }

          private bool CurrentSessionIsRemembered() =>
               _httpContextAccessor.HttpContext?.User.FindFirstValue(SessionLifetime.RememberClaim) == "true";

          private string GenerateToken(User user, bool rememberMe, DateTime expiresAt)
          {
               var claims = new[]
               {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.Id.ToString()
                ),

                new Claim(
                    ClaimTypes.Name,
                    user.FullName
                ),

                new Claim(
                    ClaimTypes.Email,
                    user.Email
                ),

                new Claim(
                    ClaimTypes.Role,
                    user.Role?.Name ?? string.Empty
                ),

                new Claim(
                    "tokenVersion",
                    user.TokenVersion.ToString()
                ),

                new Claim(
                    SessionLifetime.RememberClaim,
                    rememberMe ? "true" : "false"
                )
            };

               var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));

               var token = new JwtSecurityToken(
                   issuer: _configuration["Jwt:Issuer"],
                   audience: _configuration["Jwt:Audience"],
                   claims: claims,
                   expires: expiresAt,
                   signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
               );

               return new JwtSecurityTokenHandler()
                   .WriteToken(token);
          }
     }
}
