using System.ComponentModel.DataAnnotations;

namespace GeneratorManagement.API.DTOs.Users
{
     public class UpdateUserDto
     {
          [Required]
          [MaxLength(100)]
          public string FullName { get; set; } = string.Empty;

          [Required]
          [EmailAddress]
          [MaxLength(256)]
          public string Email { get; set; } = string.Empty;

          [Required]
          public int RoleId { get; set; }
     }
}
