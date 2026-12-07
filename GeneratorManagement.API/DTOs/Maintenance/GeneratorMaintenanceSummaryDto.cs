namespace GeneratorManagement.API.DTOs.Maintenance
{
     /// <summary>Per-generator maintenance standing: hours, next service, open work and lifetime cost.</summary>
     public class GeneratorMaintenanceSummaryDto
     {
          public int GeneratorId { get; set; }

          public string GeneratorName { get; set; } = string.Empty;

          public string GeneratorStatus { get; set; } = string.Empty;

          /// <summary>Total operating hours, taken from the generator's latest reading.</summary>
          public decimal? TotalRunHours { get; set; }

          public DateTime? LastReadingDate { get; set; }

          public DateTime? LastServiceDate { get; set; }

          public decimal? LastServiceHours { get; set; }

          public decimal? HoursSinceLastService { get; set; }

          /// <summary>Soonest next service across this generator's active schedules.</summary>
          public DateTime? NextServiceDate { get; set; }

          public decimal? NextServiceHours { get; set; }

          public decimal? HoursUntilNextService { get; set; }

          public int? DaysUntilNextService { get; set; }

          public string DueState { get; set; } = Helpers.MaintenanceDueStates.Ok;

          public int OverdueScheduleCount { get; set; }

          public int DueSoonScheduleCount { get; set; }

          public int OpenFaultCount { get; set; }

          /// <summary>Jobs that are Scheduled or InProgress.</summary>
          public int OpenJobCount { get; set; }

          public int CompletedJobCount { get; set; }

          public decimal TotalMaintenanceCost { get; set; }
     }
}
