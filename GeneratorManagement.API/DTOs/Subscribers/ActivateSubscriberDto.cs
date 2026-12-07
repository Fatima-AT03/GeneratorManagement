using System.ComponentModel.DataAnnotations;
using GeneratorManagement.API.Helpers;

namespace GeneratorManagement.API.DTOs.SubscriberAuth
{
     public class ActivateSubscriberDto
     {
          [Required]
          [MaxLength(30)]
          public string Phone { get; set; } = string.Empty;

          [Required]
          [MaxLength(10)]
          public string ActivationCode { get; set; } = string.Empty;

          [Required]
          [MinLength(8)]
          [MaxUtf8Bytes(72)]
          public string NewPassword { get; set; } = string.Empty;
     }
}
