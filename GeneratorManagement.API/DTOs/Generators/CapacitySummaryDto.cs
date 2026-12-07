namespace GeneratorManagement.API.DTOs.Generators
{
     public class CapacitySummaryDto
     {
          public int GeneratorId { get; set; }

          public decimal TotalAmpsAvailable { get; set; }

          public decimal AmpsAllocated { get; set; }

          public decimal AmpsRemaining => TotalAmpsAvailable - AmpsAllocated;

          public int ActiveSubscriberCount { get; set; }
     }
}
