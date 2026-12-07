namespace GeneratorManagement.API.Models
{
     /// <summary>A fault or alarm reported by the generator controller (e.g. a DSE 7320).</summary>
     public class GeneratorFault
     {
          public int Id { get; set; }

          public int GeneratorId { get; set; }

          public Generator? Generator { get; set; }

          /// <summary>Controller fault code, e.g. "ALM-014".</summary>
          public string? Code { get; set; }

          public string Description { get; set; } = string.Empty;

          public string Severity { get; set; } = Helpers.FaultSeverities.Warning;

          public string Status { get; set; } = Helpers.FaultStatuses.Open;

          public DateTime DetectedAt { get; set; }

          public DateTime? AcknowledgedAt { get; set; }

          public DateTime? ResolvedAt { get; set; }

          public string? Notes { get; set; }

          public int ReportedByUserId { get; set; }

          public User? ReportedByUser { get; set; }

          /// <summary>Maintenance jobs raised to clear this fault.</summary>
          public ICollection<MaintenanceRecord> Records { get; set; }
              = new List<MaintenanceRecord>();
     }
}
