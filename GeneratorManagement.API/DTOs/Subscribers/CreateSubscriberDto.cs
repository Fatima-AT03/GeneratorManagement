using System.ComponentModel.DataAnnotations;

namespace GeneratorManagement.API.DTOs.Subscribers
{
     public class CreateSubscriberDto
     {
          [Required]
          [MaxLength(100)]
          public string FullName { get; set; } = string.Empty;

          [Required]
          [EmailAddress]
          [MaxLength(256)]
          public string Email { get; set; } = string.Empty;

          [Required]
          [MaxLength(30)]
          public string Phone { get; set; } = string.Empty;

          [MaxLength(250)]
          public string? Address { get; set; }

          public int? BuildingId { get; set; }

          public int? GeneratorId { get; set; }

          [Range(0.0, 10000.0)]
          public decimal AmpereAllocation { get; set; }

          public int? OwnerId { get; set; }
     }
}
