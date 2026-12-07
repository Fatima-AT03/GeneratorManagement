using System.ComponentModel.DataAnnotations;
using GeneratorManagement.API.Helpers;

namespace GeneratorManagement.API.DTOs.Users
{
     public class CreateUserDto
     {
          [Required]
          [MaxLength(100)]
          public string FullName { get; set; } = string.Empty;

          [Required]
          [EmailAddress]
          [MaxLength(256)]
          public string Email { get; set; } = string.Empty;

          [Required]
          [MinLength(8)]
          [MaxUtf8Bytes(72)]
          public string Password { get; set; } = string.Empty;

          [Required]
          public int RoleId { get; set; }
     }
}
