using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GeneratorManagement.API.Data;
using GeneratorManagement.API.DTOs.SubscriberAuth;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Models;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace GeneratorManagement.API.Services.Implementations
{
     /// <summary>
     /// Subscriber sign-in, shared by the subscriber portal endpoint and the mobile app's
     /// single phone-number login.
     /// </summary>
     public class SubscriberAuthService : ISubscriberAuthService
     {
          private static readonly TimeSpan TokenLifetime = TimeSpan.FromDays(30);

          private readonly AppDbContext _context;
          private readonly IConfiguration _configuration;
          private readonly ILoginThrottle _throttle;
          private readonly IAuditLogger _audit;

          public SubscriberAuthService(
               AppDbContext context,
               IConfiguration configuration,
               ILoginThrottle throttle,
               IAuditLogger audit)
          {
               _context = context;
               _configuration = configuration;
               _throttle = throttle;
               _audit = audit;
          }

          public async Task<(SubscriberLoginResultDto? result, string? error)> Login(SubscriberLoginDto dto)
          {
               PhoneNumber.TryNormalize(dto.Phone, out var phone);

               var account = await _context.SubscriberAccounts
                    .FirstOrDefaultAsync(a => a.Phone == phone);

               var blocked = await _throttle.IsBlockedAsync(LoginThrottle.SubscriberLogin, account?.Id ?? 0);

               if (account == null || !account.IsActivated)
               {
                    PasswordVerifier.Verify(dto.Password, null);
                    await _audit.LogAsync(AuditActions.SubscriberLoginFailed, succeeded: false,
                         actorName: phone.Length > 0 ? phone : dto.Phone,
                         targetType: account == null ? null : "SubscriberAccount", targetId: account?.Id,
                         details: account == null ? "Unknown phone number" : "Account not activated");
                    return (null, AuthMessages.InvalidPhoneOrPassword);
               }

               if (blocked)
               {
                    PasswordVerifier.Verify(dto.Password, null);
                    return (null, AuthMessages.InvalidPhoneOrPassword);
               }

               if (!PasswordVerifier.Verify(dto.Password, account.PasswordHash))
               {
                    await _audit.LogAsync(AuditActions.SubscriberLoginFailed, succeeded: false,
                         actorName: account.Phone, targetType: "SubscriberAccount", targetId: account.Id,
                         details: "Wrong password");
                    await _throttle.RegisterFailureAsync(LoginThrottle.SubscriberLogin, account.Id);
                    return (null, AuthMessages.InvalidPhoneOrPassword);
               }

               await _throttle.ResetAsync(LoginThrottle.SubscriberLogin, account.Id);

               var subscriptions = await _context.ActiveSubscriptionsFor(account.Id).ToListAsync();

               if (subscriptions.Count == 0)
               {
                    await _audit.LogAsync(AuditActions.SubscriberLoginFailed, succeeded: false,
                         actorName: account.Phone, targetType: "SubscriberAccount", targetId: account.Id,
                         details: "No active subscriptions");
                    return (null, AuthMessages.NoActiveSubscriptions);
               }

               await _audit.LogAsync(AuditActions.SubscriberLoginSucceeded,
                    actorType: AuditLogger.SubscriberActor, actorId: account.Id, actorName: account.Phone,
                    targetType: "SubscriberAccount", targetId: account.Id);

               var expiresAt = DateTime.UtcNow.Add(TokenLifetime);

               return (new SubscriberLoginResultDto
               {
                    Token = GenerateToken(account, expiresAt),
                    ExpiresAt = expiresAt,
                    AccountId = account.Id,
                    Phone = account.Phone,
                    Subscriptions = subscriptions
               }, null);
          }

          private string GenerateToken(SubscriberAccount account, DateTime expiresAt)
          {
               var jwtKey = _configuration["Jwt:Key"]!;
               var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
               var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

               var claims = new[]
               {
                    new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                    new Claim("tokenType", "Subscriber"),
                    new Claim("tokenVersion", account.TokenVersion.ToString())
               };

               var token = new JwtSecurityToken(
                    issuer: _configuration["Jwt:Issuer"],
                    audience: _configuration["Jwt:SubscriberAudience"],
                    claims: claims,
                    expires: expiresAt,
                    signingCredentials: credentials
               );

               return new JwtSecurityTokenHandler().WriteToken(token);
          }
     }
}
