namespace GeneratorManagement.API.DTOs.Subscribers
{
     public class SubscriberDto
     {
          public int Id { get; set; }

          public string FullName { get; set; } = string.Empty;

          public string Email { get; set; } = string.Empty;

          public string? Phone { get; set; }

          public string? Address { get; set; }

          public int? BuildingId { get; set; }

          public string? BuildingName { get; set; }

          public int OwnerId { get; set; }

          public string? OwnerName { get; set; }

          public int? GeneratorId { get; set; }

          public string? GeneratorName { get; set; }

          public decimal AmpereAllocation { get; set; }

          public string? ActivationCode { get; set; }

          public bool IsActive { get; set; }

          public bool? IsActivated { get; set; }

          public DateTime CreatedAt { get; set; }
     }
}