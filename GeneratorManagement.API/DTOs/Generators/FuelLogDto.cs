namespace GeneratorManagement.API.DTOs.Generators
{
     public class FuelLogDto
     {
          public int Id { get; set; }

          public int GeneratorId { get; set; }

          public DateTime Date { get; set; }

          public decimal LitersAdded { get; set; }

          public decimal? Cost { get; set; }

          public int RecordedByUserId { get; set; }

          public string? RecordedByName { get; set; }

          public string? Notes { get; set; }
     }
}
