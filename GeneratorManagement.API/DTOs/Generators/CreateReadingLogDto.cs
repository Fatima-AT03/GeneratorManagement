using System.ComponentModel.DataAnnotations;
using GeneratorManagement.API.Helpers;

namespace GeneratorManagement.API.DTOs.Generators
{
     public class CreateReadingLogDto
     {
          public DateTime? Date { get; set; }

          [Range(0.0, 1000000.0)]
          public decimal RunHours { get; set; }

          [Required]
          [AllowedValues(OilStatuses.Good, OilStatuses.Low, OilStatuses.ChangeDue)]
          public string OilStatus { get; set; } = string.Empty;

          [Range(-50.0, 200.0)]
          public decimal? TempC { get; set; }
     }
}
