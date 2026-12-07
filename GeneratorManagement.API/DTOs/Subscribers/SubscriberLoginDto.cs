using System.ComponentModel.DataAnnotations;

namespace GeneratorManagement.API.DTOs.SubscriberAuth
{
     public class SubscriberLoginDto
     {
          [Required]
          [MaxLength(30)]
          public string Phone { get; set; } = string.Empty;

          [Required]
          [MaxLength(256)]
          public string Password { get; set; } = string.Empty;
     }
}
