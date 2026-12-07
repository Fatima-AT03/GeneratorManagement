namespace GeneratorManagement.API.DTOs.Generators
{
     public class GeneratorDto
     {
          public int Id { get; set; }

          public string Name { get; set; } = string.Empty;

          public int OwnerId { get; set; }

          public string? OwnerName { get; set; }

          public int? BuildingId { get; set; }

          public string? BuildingName { get; set; }

          public string? BrandModel { get; set; }

          public string? ControllerModel { get; set; }

          public decimal CapacityKva { get; set; }

          public string PhaseType { get; set; } = string.Empty;

          public decimal TotalAmpsAvailable { get; set; }

          public decimal PricePerAmpMonthly { get; set; }

          public string Status { get; set; } = string.Empty;

          public bool IsActive { get; set; }

          public DateTime CreatedAt { get; set; }

          public int SubscriberCount { get; set; }

          public int ActiveSubscriberCount { get; set; }

          public decimal AmpsAllocated { get; set; }

          public decimal AmpsRemaining => TotalAmpsAvailable - AmpsAllocated;

          public FuelLogDto? LatestFuelLog { get; set; }

          public ReadingLogDto? LatestReading { get; set; }
     }
}
