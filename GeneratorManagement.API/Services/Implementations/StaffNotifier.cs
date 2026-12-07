using System.Text.Json;
using GeneratorManagement.API.Data;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Models;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Services.Implementations
{
     public class StaffNotifier : IStaffNotifier
     {
          private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

          // Same approach as AuditLogger: a private context, so a caller that just rolled back or
          // cleared its change tracker can still notify, and a failure here never leaks into it.
          private readonly DbContextOptions<AppDbContext> _dbOptions;
          private readonly ILogger<StaffNotifier> _logger;

          public StaffNotifier(DbContextOptions<AppDbContext> dbOptions, ILogger<StaffNotifier> logger)
          {
               _dbOptions = dbOptions;
               _logger = logger;
          }

          public Task NotifyUserAsync(
               int recipientUserId,
               string type,
               string severity,
               object? data = null,
               string? targetType = null,
               int? targetId = null,
               string? dedupeKey = null)
          {
               return WriteAsync(
                    _ => Task.FromResult(new List<int> { recipientUserId }),
                    type, severity, data, targetType, targetId, dedupeKey);
          }

          public Task NotifyAdminsAsync(
               string type,
               string severity,
               object? data = null,
               string? targetType = null,
               int? targetId = null,
               int? exceptUserId = null,
               string? dedupeKey = null)
          {
               return WriteAsync(
                    db => db.Users
                         .Where(u => u.IsActive && u.Role!.Name == StaffRoles.Admin && u.Id != exceptUserId)
                         .Select(u => u.Id)
                         .ToListAsync(),
                    type, severity, data, targetType, targetId, dedupeKey);
          }

          private async Task WriteAsync(
               Func<AppDbContext, Task<List<int>>> recipients,
               string type,
               string severity,
               object? data,
               string? targetType,
               int? targetId,
               string? dedupeKey)
          {
               try
               {
                    await using var db = new AppDbContext(_dbOptions);

                    var recipientIds = await recipients(db);

                    if (dedupeKey != null && recipientIds.Count > 0)
                    {
                         var alreadyNotified = await db.Notifications
                              .Where(n => n.DedupeKey == dedupeKey && recipientIds.Contains(n.RecipientUserId))
                              .Select(n => n.RecipientUserId)
                              .ToListAsync();

                         recipientIds = recipientIds.Except(alreadyNotified).ToList();
                    }

                    if (recipientIds.Count == 0)
                    {
                         return;
                    }

                    var json = data == null ? null : JsonSerializer.Serialize(data, JsonOptions);
                    var now = DateTime.UtcNow;

                    db.Notifications.AddRange(recipientIds.Select(id => new Notification
                    {
                         RecipientUserId = id,
                         Type = type,
                         Severity = severity,
                         Data = json,
                         TargetType = targetType,
                         TargetId = targetId,
                         DedupeKey = dedupeKey,
                         CreatedAt = now
                    }));

                    await db.SaveChangesAsync();
               }
               catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
               {
                    // A concurrent sweep got there first; the unique DedupeKey index did its job.
               }
               catch (Exception ex)
               {
                    _logger.LogError(ex, "Failed to write notification {Type}", type);
               }
          }
     }
}
