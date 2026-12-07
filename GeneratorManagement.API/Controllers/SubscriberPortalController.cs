using System.Security.Claims;
using GeneratorManagement.API.Data;
using GeneratorManagement.API.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Controllers
{
     [ApiController]
     [Route("api/subscriber")]
     [Authorize(AuthenticationSchemes = AuthSchemes.Subscriber)]
     public class SubscriberPortalController : ControllerBase
     {
          private readonly AppDbContext _context;

          public SubscriberPortalController(AppDbContext context)
          {
               _context = context;
          }

          private int CurrentAccountId =>
              int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

          [HttpGet("subscriptions")]
          public async Task<IActionResult> GetSubscriptions()
          {
               var subscriptions = await _context.ActiveSubscriptionsFor(CurrentAccountId).ToListAsync();

               return Ok(subscriptions);
          }
     }
}
