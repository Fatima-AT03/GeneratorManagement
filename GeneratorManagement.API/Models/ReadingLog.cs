namespace GeneratorManagement.API.Models
{
     public class ReadingLog
     {
          public int Id { get; set; }

          public int GeneratorId { get; set; }

          public Generator? Generator { get; set; }

          public DateTime Date { get; set; }

          public decimal RunHours { get; set; }

          public string OilStatus { get; set; } = Helpers.OilStatuses.Good;

          public decimal? TempC { get; set; }

          public int RecordedByUserId { get; set; }

          public User? RecordedByUser { get; set; }
     }
}
