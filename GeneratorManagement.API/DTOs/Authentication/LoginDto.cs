using System.ComponentModel.DataAnnotations;

namespace GeneratorManagement.API.DTOs.Authentication
{
     public class LoginDto
     {
          [Required]
          [EmailAddress]
          [MaxLength(256)]
          public string Email { get; set; } = string.Empty;

          [Required]
          [MaxLength(256)]
          public string Password { get; set; } = string.Empty;

          /// <summary>Keeps the sign-in alive for the long window instead of the short default one.</summary>
          public bool RememberMe { get; set; }
     }
}
