using System.Security.Claims;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeneratorManagement.API.Controllers
{
     // An owner always gets their own report (ownerId is ignored); an admin gets every
     // owner, or one owner when ownerId is given.
     [Authorize(Roles = "Admin,GeneratorOwner")]
     [ApiController]
     [Route("api/[controller]")]
     public class ReportsController : ControllerBase
     {
          private readonly IReportService _reportService;

          public ReportsController(IReportService reportService)
          {
               _reportService = reportService;
          }

          private int CurrentUserId =>
              int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

          private bool IsAdmin => User.IsInRole("Admin");

          [HttpGet]
          public async Task<IActionResult> Get(
               [FromQuery] DateTime? from,
               [FromQuery] DateTime? to,
               [FromQuery] int? ownerId)
          {
               var (report, error) = await _reportService.Build(from, to, ownerId, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return BadRequest(new { message = error });
               }

               return Ok(report);
          }
     }
}
