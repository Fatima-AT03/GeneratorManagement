using System.ComponentModel.DataAnnotations;

namespace GeneratorManagement.API.DTOs.Authentication
{
     /// <summary>
     /// The mobile app's sign-in: one form for technicians and subscribers alike, both of whom
     /// type the phone number their account is registered under.
     /// </summary>
     public class MobileLoginDto
     {
          [Required]
          [MaxLength(30)]
          public string Phone { get; set; } = string.Empty;

          [Required]
          [MaxLength(256)]
          public string Password { get; set; } = string.Empty;
     }
}
