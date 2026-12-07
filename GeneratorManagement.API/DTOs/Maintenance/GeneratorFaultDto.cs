namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class GeneratorFaultDto
     {
          public int Id { get; set; }

          public int GeneratorId { get; set; }

          public string? GeneratorName { get; set; }

          public string? Code { get; set; }

          public string Description { get; set; } = string.Empty;

          public string Severity { get; set; } = string.Empty;

          public string Status { get; set; } = string.Empty;

          public DateTime DetectedAt { get; set; }

          public DateTime? AcknowledgedAt { get; set; }

          public DateTime? ResolvedAt { get; set; }

          public string? Notes { get; set; }

          public int ReportedByUserId { get; set; }

          public string? ReportedByName { get; set; }

          /// <summary>Maintenance jobs already raised against this fault.</summary>
          public int RecordCount { get; set; }
     }
}
