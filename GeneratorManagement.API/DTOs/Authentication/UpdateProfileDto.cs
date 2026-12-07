using System.ComponentModel.DataAnnotations;

namespace GeneratorManagement.API.DTOs.Authentication
{
     public class UpdateProfileDto
     {
          [Required]
          [MaxLength(256)]
          public string FullName { get; set; } = string.Empty;

          [MaxLength(20)]
          public string? Phone { get; set; }
     }
}
