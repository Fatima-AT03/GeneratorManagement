using GeneratorManagement.API.Data;
using GeneratorManagement.API.DTOs.User;
using GeneratorManagement.API.DTOs.Users;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Models;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GeneratorManagement.API.Services.Implementations
{
     public class UserService : IUserService
     {
          private readonly AppDbContext _context;

          public UserService(AppDbContext context)
          {
               _context = context;
          }

          public async Task<List<UserDto>> GetAll(int currentUserId, bool isAdmin)
          {
               return await VisibleUsers(currentUserId, isAdmin)
                    .Include(u => u.Role)
                    .OrderByDescending(u => u.CreatedAt)
                    .Select(u => ToDto(u))
                    .ToListAsync();
          }

          public async Task<UserDto?> GetById(int id, int currentUserId, bool isAdmin)
          {
               var user = await VisibleUsers(currentUserId, isAdmin)
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.Id == id);

               return user == null ? null : ToDto(user);
          }

          public async Task<(UserDto? user, string? error)> Create(CreateUserDto dto, int currentUserId, bool isAdmin)
          {
               var emailExists = await _context.Users
                    .AnyAsync(u => u.Email.ToLower() == dto.Email.ToLower());

               if (emailExists)
               {
                    return (null, "A user with this email already exists.");
               }

               var role = await _context.Roles.FirstOrDefaultAsync(r => r.Id == dto.RoleId);

               if (role == null)
               {
                    return (null, "Selected role does not exist.");
               }

               var assignable = isAdmin ? StaffRoles.AdminAssignable : StaffRoles.OwnerAssignable;

               if (!assignable.Contains(role.Name))
               {
                    return (null, "You can't assign that role.");
               }

               var user = new User
               {
                    FullName = dto.FullName,
                    Email = dto.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                    RoleId = dto.RoleId,
                    // Admin-created accounts (Admin/GeneratorOwner) belong to no one; a
                    // GeneratorOwner's staff always belong to the owner creating them.
                    OwnerId = isAdmin ? null : currentUserId,
                    IsActive = true,
                    MustChangePassword = true,
                    CreatedAt = DateTime.UtcNow
               };

               _context.Users.Add(user);
               await _context.SaveChangesAsync();

               await _context.Entry(user).Reference(u => u.Role).LoadAsync();

               return (ToDto(user), null);
          }

          public async Task<(UserDto? user, string? error)> Update(int id, UpdateUserDto dto, int currentUserId, bool isAdmin)
          {
               var user = await VisibleUsers(currentUserId, isAdmin)
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.Id == id);

               if (user == null)
               {
                    return (null, "User not found.");
               }

               var emailTaken = await _context.Users
                    .AnyAsync(u => u.Id != id && u.Email.ToLower() == dto.Email.ToLower());

               if (emailTaken)
               {
                    return (null, "A user with this email already exists.");
               }

               if (id == currentUserId && dto.RoleId != user.RoleId)
               {
                    return (null, "You can't change your own role.");
               }

               var role = await _context.Roles.FirstOrDefaultAsync(r => r.Id == dto.RoleId);

               if (role == null)
               {
                    return (null, "Selected role does not exist.");
               }

               var assignable = isAdmin ? StaffRoles.AdminAssignable : StaffRoles.OwnerAssignable;

               if (!assignable.Contains(role.Name))
               {
                    return (null, "You can't assign that role.");
               }

               user.FullName = dto.FullName;
               user.Email = dto.Email;
               user.RoleId = dto.RoleId;
               user.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();
               await _context.Entry(user).Reference(u => u.Role).LoadAsync();

               return (ToDto(user), null);
          }

          public async Task<(UserDto? user, string? error)> UpdateStatus(int id, bool isActive, int currentUserId, bool isAdmin)
          {
               if (id == currentUserId && !isActive)
               {
                    return (null, "You can't deactivate your own account.");
               }

               var user = await VisibleUsers(currentUserId, isAdmin)
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.Id == id);

               if (user == null)
               {
                    return (null, "User not found.");
               }

               user.IsActive = isActive;
               user.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               return (ToDto(user), null);
          }

          public async Task<string?> Delete(int id, int currentUserId, bool isAdmin)
          {
               if (id == currentUserId)
               {
                    return "You can't delete your own account.";
               }

               var user = await VisibleUsers(currentUserId, isAdmin)
                    .FirstOrDefaultAsync(u => u.Id == id);

               if (user == null)
               {
                    return "User not found.";
               }

               // A GeneratorOwner with active staff can't just disappear (the FK is Restrict);
               // catch it here with a message that says what to actually do about it.
               if (await _context.Users.AnyAsync(u => u.OwnerId == id))
               {
                    return "This owner still has staff accounts. Remove or reassign them first.";
               }

               _context.Users.Remove(user);
               await _context.SaveChangesAsync();

               return null;
          }

          public async Task<(ResetPasswordResultDto? result, string? error)> ResetPassword(
               int id,
               int currentUserId,
               bool isAdmin)
          {
               if (id == currentUserId)
               {
                    return (null, "Change your own password from Settings instead.");
               }

               var user = await VisibleUsers(currentUserId, isAdmin)
                    .FirstOrDefaultAsync(u => u.Id == id);

               if (user == null)
               {
                    return (null, "User not found.");
               }

               var temporaryPassword = TemporaryPassword.Generate();

               user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(temporaryPassword);
               user.MustChangePassword = true;
               // Anyone signed in as this user - including whoever locked them out - is dropped.
               user.TokenVersion++;
               user.UpdatedAt = DateTime.UtcNow;

               await _context.SaveChangesAsync();

               return (new ResetPasswordResultDto
               {
                    UserId = user.Id,
                    FullName = user.FullName,
                    Email = user.Email,
                    TemporaryPassword = temporaryPassword
               }, null);
          }

          // Admin sees every account; a GeneratorOwner sees only the Technicians and Cashiers
          // they created — never Admins, other owners, or their own account.
          private IQueryable<User> VisibleUsers(int currentUserId, bool isAdmin)
          {
               return _context.Users.Where(u => isAdmin || u.OwnerId == currentUserId);
          }

          private static UserDto ToDto(User u)
          {
               return new UserDto
               {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    RoleId = u.RoleId,
                    RoleName = u.Role?.Name ?? string.Empty,
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt
               };
          }
     }
}
