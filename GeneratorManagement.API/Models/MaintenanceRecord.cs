namespace GeneratorManagement.API.Models
{
     /// <summary>One maintenance job: planned, in progress, or completed.</summary>
     public class MaintenanceRecord
     {
          public int Id { get; set; }

          public int GeneratorId { get; set; }

          public Generator? Generator { get; set; }

          /// <summary>Set when the job came from a recurring schedule; completing it rolls the schedule forward.</summary>
          public int? ScheduleId { get; set; }

          public MaintenanceSchedule? Schedule { get; set; }

          /// <summary>Set when the job was raised from a controller fault.</summary>
          public int? FaultId { get; set; }

          public GeneratorFault? Fault { get; set; }

          public string Type { get; set; } = Helpers.MaintenanceTypes.GeneralService;

          public string Status { get; set; } = Helpers.MaintenanceStatuses.Scheduled;

          public DateTime ScheduledDate { get; set; }

          public DateTime? CompletedDate { get; set; }

          /// <summary>A User with the Technician role, belonging to the same owner as the generator.</summary>
          public int? TechnicianUserId { get; set; }

          public User? TechnicianUser { get; set; }

          public string? Description { get; set; }

          public string? Notes { get; set; }

          /// <summary>Generator run hours at the moment of service, used to roll hour-based schedules forward.</summary>
          public decimal? RunHoursAtService { get; set; }

          public decimal LaborCost { get; set; }

          public decimal OtherCost { get; set; }

          public int CreatedByUserId { get; set; }

          public User? CreatedByUser { get; set; }

          public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

          public DateTime? UpdatedAt { get; set; }

          public ICollection<MaintenancePart> Parts { get; set; }
              = new List<MaintenancePart>();

          public ICollection<MaintenanceDocument> Documents { get; set; }
              = new List<MaintenanceDocument>();
     }
}
