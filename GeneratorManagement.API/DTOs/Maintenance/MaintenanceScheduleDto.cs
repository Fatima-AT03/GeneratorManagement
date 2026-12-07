namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class MaintenanceScheduleDto
     {
          public int Id { get; set; }

          public int GeneratorId { get; set; }

          public string? GeneratorName { get; set; }

          public string Type { get; set; } = string.Empty;

          public string? Description { get; set; }

          public decimal? IntervalHours { get; set; }

          public int? IntervalDays { get; set; }

          public DateTime? LastServiceDate { get; set; }

          public decimal? LastServiceHours { get; set; }

          public DateTime? NextDueDate { get; set; }

          public decimal? NextDueHours { get; set; }

          public bool IsActive { get; set; }

          /// <summary>Total operating hours from the generator's latest reading.</summary>
          public decimal? CurrentRunHours { get; set; }

          /// <summary>Run hours accumulated since this schedule was last serviced.</summary>
          public decimal? HoursSinceLastService { get; set; }

          /// <summary>Run hours left before the next service. Negative once overdue.</summary>
          public decimal? HoursUntilDue { get; set; }

          /// <summary>Days left before the next service. Negative once overdue.</summary>
          public int? DaysUntilDue { get; set; }

          /// <summary>Ok, DueSoon, or Overdue - whichever of the date and hour triggers is worst.</summary>
          public string DueState { get; set; } = Helpers.MaintenanceDueStates.Ok;
     }
}
