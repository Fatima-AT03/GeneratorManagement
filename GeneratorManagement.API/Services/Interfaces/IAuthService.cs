using GeneratorManagement.API.DTOs.Authentication;
using Microsoft.AspNetCore.Http;

namespace GeneratorManagement.API.Services.Interfaces
{
     public interface IAuthService
     {
          Task<LoginResponseDto?> Login(LoginDto dto);

          /// <summary>
          /// Signs a technician in by the phone number on their profile, for the mobile app where
          /// both audiences share one login form. <c>isTechnician</c> is true when a technician owns
          /// that number, so the caller knows not to look for a subscriber with it.
          /// </summary>
          Task<(LoginResponseDto? result, bool isTechnician)> LoginByPhone(string rawPhone, string password);

          Task<(LoginResponseDto? result, string? error)> ChangePassword(int userId, ChangePasswordDto dto);

          /// <summary>
          /// Flags a locked-out user to the people who can reset them. Reveals nothing about
          /// whether the email exists, so it always completes quietly.
          /// </summary>
          Task RequestPasswordReset(ForgotPasswordDto dto);

          Task<(LoginResponseDto? result, string? error)> UpdateProfile(int userId, UpdateProfileDto dto);

          Task<(LoginResponseDto? result, string? error)> UpdateAvatar(int userId, IFormFile file);

          Task Logout(int userId);
     }
}
