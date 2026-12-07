using GeneratorManagement.API.Data;
using GeneratorManagement.API.DTOs.Roles;
using GeneratorManagement.API.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Controllers
{
     [Authorize(Roles = "Admin,GeneratorOwner")]
     [ApiController]
     [Route("api/[controller]")]
     public class RolesController : ControllerBase
     {
          private readonly AppDbContext _context;

          public RolesController(AppDbContext context)
          {
               _context = context;
          }

          private bool IsAdmin => User.IsInRole("Admin");

          [HttpGet]
          public async Task<IActionResult> GetAll()
          {
               // Only the roles the caller may assign on the Users page: Admin picks
               // Admin/GeneratorOwner, a GeneratorOwner picks Technician/Cashier for their staff.
               var assignable = IsAdmin ? StaffRoles.AdminAssignable : StaffRoles.OwnerAssignable;

               var roles = await _context.Roles
                    .Where(r => assignable.Contains(r.Name))
                    .Select(r => new RoleDto { Id = r.Id, Name = r.Name })
                    .ToListAsync();

               return Ok(roles);
          }
     }
}
