using GeneratorManagement.API.DTOs.User;
using GeneratorManagement.API.DTOs.Users;

namespace GeneratorManagement.API.Services.Interfaces
{
     public interface IUserService
     {
          Task<List<UserDto>> GetAll(int currentUserId, bool isAdmin);
          Task<UserDto?> GetById(int id, int currentUserId, bool isAdmin);
          Task<(UserDto? user, string? error)> Create(CreateUserDto dto, int currentUserId, bool isAdmin);
          Task<(UserDto? user, string? error)> Update(int id, UpdateUserDto dto, int currentUserId, bool isAdmin);
          Task<(UserDto? user, string? error)> UpdateStatus(int id, bool isActive, int currentUserId, bool isAdmin);
          Task<string?> Delete(int id, int currentUserId, bool isAdmin);

          /// <summary>
          /// Replaces the user's password with a one-time one, ends their sessions, and forces a
          /// change at next sign-in. The plain password is returned once, to be relayed by hand.
          /// </summary>
          Task<(ResetPasswordResultDto? result, string? error)> ResetPassword(int id, int currentUserId, bool isAdmin);
     }
}
