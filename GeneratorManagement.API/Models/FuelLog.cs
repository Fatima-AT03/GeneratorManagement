namespace GeneratorManagement.API.Models
{
     public class FuelLog
     {
          public int Id { get; set; }

          public int GeneratorId { get; set; }

          public Generator? Generator { get; set; }

          public DateTime Date { get; set; }

          public decimal LitersAdded { get; set; }

          public decimal? Cost { get; set; }

          public int RecordedByUserId { get; set; }

          public User? RecordedByUser { get; set; }

          public string? Notes { get; set; }
     }
}
