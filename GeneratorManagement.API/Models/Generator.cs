namespace GeneratorManagement.API.Models
{
     public class Generator
     {
          public int Id { get; set; }

          public string Name { get; set; } = string.Empty;

          public int OwnerId { get; set; }

          public User? Owner { get; set; }

          public int? BuildingId { get; set; }

          public Building? Building { get; set; }

          public string? BrandModel { get; set; }

          public string? ControllerModel { get; set; }

          public decimal CapacityKva { get; set; }

          public string PhaseType { get; set; } = Helpers.PhaseTypes.SinglePhase;

          public decimal TotalAmpsAvailable { get; set; }

          public decimal PricePerAmpMonthly { get; set; }

          public string Status { get; set; } = Helpers.GeneratorStatuses.Running;

          public bool IsActive { get; set; } = true;

          public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

          public DateTime? UpdatedAt { get; set; }

          public ICollection<Subscriber> Subscribers { get; set; }
              = new List<Subscriber>();

          public ICollection<FuelLog> FuelLogs { get; set; }
              = new List<FuelLog>();

          public ICollection<ReadingLog> ReadingLogs { get; set; }
              = new List<ReadingLog>();

          public ICollection<MaintenanceSchedule> MaintenanceSchedules { get; set; }
              = new List<MaintenanceSchedule>();

          public ICollection<MaintenanceRecord> MaintenanceRecords { get; set; }
              = new List<MaintenanceRecord>();

          public ICollection<GeneratorFault> Faults { get; set; }
              = new List<GeneratorFault>();
     }
}
