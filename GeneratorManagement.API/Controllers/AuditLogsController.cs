using GeneratorManagement.API.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Controllers
{
     [Authorize(Roles = "Admin")]
     [ApiController]
     [Route("api/audit-logs")]
     public class AuditLogsController : ControllerBase
     {
          private const int MaxPageSize = 200;

          private readonly AppDbContext _context;

          public AuditLogsController(AppDbContext context)
          {
               _context = context;
          }

          [HttpGet]
          public async Task<IActionResult> Get(
               [FromQuery(Name = "action")] string? actionPrefix,
               [FromQuery] int? actorId,
               [FromQuery] long? before,
               [FromQuery] int limit = 100)
          {
               var query = _context.AuditLogs.AsNoTracking();

               if (!string.IsNullOrWhiteSpace(actionPrefix))
               {
                    query = query.Where(a => a.Action.StartsWith(actionPrefix));
               }

               if (actorId.HasValue)
               {
                    query = query.Where(a => a.ActorId == actorId.Value);
               }

               if (before.HasValue)
               {
                    query = query.Where(a => a.Id < before.Value);
               }

               var entries = await query
                    .OrderByDescending(a => a.Id)
                    .Take(Math.Clamp(limit, 1, MaxPageSize))
                    .ToListAsync();

               return Ok(entries.Select(a => new
               {
                    a.Id,
                    OccurredAt = DateTime.SpecifyKind(a.OccurredAt, DateTimeKind.Utc),
                    a.Action,
                    a.Succeeded,
                    a.ActorType,
                    a.ActorId,
                    a.ActorName,
                    a.TargetType,
                    a.TargetId,
                    a.Details,
                    a.ClientIp
               }));
          }
     }
}
