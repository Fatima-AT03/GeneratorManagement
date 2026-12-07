using System.ComponentModel.DataAnnotations;

namespace GeneratorManagement.API.DTOs.Generators
{
     public class CreateFuelLogDto
     {
          public DateTime? Date { get; set; }

          [Range(0.01, 100000.0)]
          public decimal LitersAdded { get; set; }

          [Range(0.0, 1000000000000.0)]
          public decimal? Cost { get; set; }

          [MaxLength(500)]
          public string? Notes { get; set; }
     }
}
