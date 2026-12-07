using System.Security.Claims;
using GeneratorManagement.API.Data;
using GeneratorManagement.API.Models;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Services.Implementations
{
     public class AuditLogger : IAuditLogger
     {
          public const string StaffActor = "Staff";
          public const string SubscriberActor = "Subscriber";
          public const string AnonymousActor = "Anonymous";

          private readonly DbContextOptions<AppDbContext> _dbOptions;
          private readonly IHttpContextAccessor _httpContextAccessor;
          private readonly ILogger<AuditLogger> _logger;

          public AuditLogger(
               DbContextOptions<AppDbContext> dbOptions,
               IHttpContextAccessor httpContextAccessor,
               ILogger<AuditLogger> logger)
          {
               _dbOptions = dbOptions;
               _httpContextAccessor = httpContextAccessor;
               _logger = logger;
          }

          public async Task LogAsync(
               string action,
               bool succeeded = true,
               string? targetType = null,
               int? targetId = null,
               string? details = null,
               string? actorType = null,
               int? actorId = null,
               string? actorName = null)
          {
               var httpContext = _httpContextAccessor.HttpContext;
               var user = httpContext?.User;

               if (actorType == null)
               {
                    if (user?.Identity?.IsAuthenticated == true)
                    {
                         actorType = user.FindFirstValue("tokenType") == "Subscriber" ? SubscriberActor : StaffActor;
                         actorId ??= int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
                         actorName ??= user.FindFirstValue(ClaimTypes.Email);
                    }
                    else
                    {
                         actorType = AnonymousActor;
                    }
               }

               var entry = new AuditLog
               {
                    OccurredAt = DateTime.UtcNow,
                    Action = action,
                    Succeeded = succeeded,
                    ActorType = actorType,
                    ActorId = actorId,
                    ActorName = Truncate(actorName, 256),
                    TargetType = targetType,
                    TargetId = targetId,
                    Details = Truncate(details, 1000),
                    ClientIp = httpContext?.Connection.RemoteIpAddress?.ToString()
               };

               try
               {
                    await using var db = new AppDbContext(_dbOptions);

                    db.AuditLogs.Add(entry);

                    await db.SaveChangesAsync();
               }
               catch (Exception ex)
               {
                    _logger.LogError(ex, "Failed to write audit log entry {Action}", action);
               }
          }

          private static string? Truncate(string? value, int maxLength) =>
               value != null && value.Length > maxLength ? value[..maxLength] : value;
     }
}
