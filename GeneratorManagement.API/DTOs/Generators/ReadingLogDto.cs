namespace GeneratorManagement.API.DTOs.Generators
{
     public class ReadingLogDto
     {
          public int Id { get; set; }

          public int GeneratorId { get; set; }

          public DateTime Date { get; set; }

          public decimal RunHours { get; set; }

          public string OilStatus { get; set; } = string.Empty;

          public decimal? TempC { get; set; }

          public int RecordedByUserId { get; set; }

          public string? RecordedByName { get; set; }
     }
}
