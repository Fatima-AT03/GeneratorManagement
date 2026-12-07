namespace GeneratorManagement.API.DTOs.Generators
{
     public class GeneratorOptionDto
     {
          public int Id { get; set; }

          public string Name { get; set; } = string.Empty;

          public int OwnerId { get; set; }

          public decimal TotalAmpsAvailable { get; set; }

          public decimal PricePerAmpMonthly { get; set; }

          public decimal AmpsAllocated { get; set; }

          public decimal AmpsRemaining => TotalAmpsAvailable - AmpsAllocated;
     }
}
