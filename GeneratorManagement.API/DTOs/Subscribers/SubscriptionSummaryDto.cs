namespace GeneratorManagement.API.DTOs.Subscribers
{
     public class SubscriptionSummaryDto
     {
          public int Id { get; set; }

          public string FullName { get; set; } = string.Empty;

          public string? Address { get; set; }

          public string? BuildingName { get; set; }

          public string? OwnerName { get; set; }
     }
}
