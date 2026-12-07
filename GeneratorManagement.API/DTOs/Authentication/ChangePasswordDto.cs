using System.ComponentModel.DataAnnotations;
using GeneratorManagement.API.Helpers;

namespace GeneratorManagement.API.DTOs.Authentication
{
     public class ChangePasswordDto
     {
          [Required]
          [MaxLength(256)]
          public string CurrentPassword { get; set; } = string.Empty;

          [Required]
          [MinLength(8)]
          [MaxUtf8Bytes(72)]
          public string NewPassword { get; set; } = string.Empty;
     }
}
