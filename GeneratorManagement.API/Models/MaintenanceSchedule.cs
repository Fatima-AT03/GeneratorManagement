namespace GeneratorManagement.API.Models
{
     /// <summary>A recurring service plan for one generator, due by calendar days, run hours, or both.</summary>
     public class MaintenanceSchedule
     {
          public int Id { get; set; }

          public int GeneratorId { get; set; }

          public Generator? Generator { get; set; }

          public string Type { get; set; } = Helpers.MaintenanceTypes.GeneralService;

          public string? Description { get; set; }

          /// <summary>Run hours between services. Null when the schedule is date-driven only.</summary>
          public decimal? IntervalHours { get; set; }

          /// <summary>Days between services. Null when the schedule is hour-driven only.</summary>
          public int? IntervalDays { get; set; }

          public DateTime? LastServiceDate { get; set; }

          public decimal? LastServiceHours { get; set; }

          public DateTime? NextDueDate { get; set; }

          public decimal? NextDueHours { get; set; }

          public bool IsActive { get; set; } = true;

          public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

          public DateTime? UpdatedAt { get; set; }

          public ICollection<MaintenanceRecord> Records { get; set; }
              = new List<MaintenanceRecord>();
     }
}
