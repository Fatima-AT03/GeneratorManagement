using System.Security.Claims;
using System.Text.Json;
using GeneratorManagement.API.Data;
using GeneratorManagement.API.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Controllers
{
     // Every call is scoped to the signed-in user's own notifications.
     [Authorize(Roles = StaffRoles.FieldStaff)]
     [ApiController]
     [Route("api/notifications")]
     public class NotificationsController : ControllerBase
     {
          private const int MaxPageSize = 100;

          private readonly AppDbContext _context;

          public NotificationsController(AppDbContext context)
          {
               _context = context;
          }

          private int CurrentUserId =>
              int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

          [HttpGet]
          public async Task<IActionResult> Get(
               [FromQuery] string? category,
               [FromQuery] bool unreadOnly = false,
               [FromQuery] long? before = null,
               [FromQuery] int limit = 50)
          {
               var query = Mine();

               if (!string.IsNullOrWhiteSpace(category))
               {
                    var prefix = category + ".";

                    query = query.Where(n => n.Type.StartsWith(prefix));
               }

               if (unreadOnly)
               {
                    query = query.Where(n => n.ReadAt == null);
               }

               if (before.HasValue)
               {
                    query = query.Where(n => n.Id < before.Value);
               }

               var items = await query
                    .OrderByDescending(n => n.Id)
                    .Take(Math.Clamp(limit, 1, MaxPageSize))
                    .ToListAsync();

               return Ok(items.Select(n => new
               {
                    n.Id,
                    n.Type,
                    n.Severity,
                    Data = n.Data == null ? (JsonElement?)null : JsonSerializer.Deserialize<JsonElement>(n.Data),
                    n.TargetType,
                    n.TargetId,
                    CreatedAt = DateTime.SpecifyKind(n.CreatedAt, DateTimeKind.Utc),
                    ReadAt = n.ReadAt.HasValue ? DateTime.SpecifyKind(n.ReadAt.Value, DateTimeKind.Utc) : (DateTime?)null
               }));
          }

          [HttpGet("unread-count")]
          public async Task<IActionResult> GetUnreadCount()
          {
               var byCategory = await Mine()
                    .Where(n => n.ReadAt == null)
                    .GroupBy(n => n.Type)
                    .Select(g => new { Type = g.Key, Count = g.Count() })
                    .ToListAsync();

               return Ok(new
               {
                    Total = byCategory.Sum(c => c.Count),
                    Categories = byCategory
                         .GroupBy(c => c.Type.Split('.')[0])
                         .ToDictionary(g => g.Key, g => g.Sum(c => c.Count))
               });
          }

          [HttpPost("{id:long}/read")]
          public async Task<IActionResult> MarkRead(long id)
          {
               var updated = await Mine()
                    .Where(n => n.Id == id)
                    .ExecuteUpdateAsync(s => s.SetProperty(
                         n => n.ReadAt,
                         n => n.ReadAt ?? DateTime.UtcNow));

               return updated == 0 ? NotFound() : NoContent();
          }

          [HttpPost("{id:long}/unread")]
          public async Task<IActionResult> MarkUnread(long id)
          {
               var updated = await Mine()
                    .Where(n => n.Id == id)
                    .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, (DateTime?)null));

               return updated == 0 ? NotFound() : NoContent();
          }

          [HttpPost("read-all")]
          public async Task<IActionResult> MarkAllRead([FromQuery] string? category)
          {
               var query = Mine().Where(n => n.ReadAt == null);

               if (!string.IsNullOrWhiteSpace(category))
               {
                    var prefix = category + ".";

                    query = query.Where(n => n.Type.StartsWith(prefix));
               }

               var now = DateTime.UtcNow;

               await query.ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, now));

               return NoContent();
          }

          [HttpDelete("{id:long}")]
          public async Task<IActionResult> Delete(long id)
          {
               var dismissed = await Dismiss(Mine().Where(n => n.Id == id));

               return dismissed == 0 ? NotFound() : NoContent();
          }

          [HttpDelete("read")]
          public async Task<IActionResult> DeleteRead()
          {
               await Dismiss(Mine().Where(n => n.ReadAt != null));

               return NoContent();
          }

          // Dismissed rows are hidden, not deleted, so their dedupe keys keep holding.
          private static Task<int> Dismiss(IQueryable<Models.Notification> query)
          {
               var now = DateTime.UtcNow;

               return query.ExecuteUpdateAsync(s => s
                    .SetProperty(n => n.DismissedAt, now)
                    .SetProperty(n => n.ReadAt, n => n.ReadAt ?? now));
          }

          private IQueryable<Models.Notification> Mine()
          {
               var userId = CurrentUserId;

               return _context.Notifications.Where(n => n.RecipientUserId == userId && n.DismissedAt == null);
          }
     }
}
