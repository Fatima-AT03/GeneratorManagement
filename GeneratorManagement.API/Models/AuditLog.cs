namespace GeneratorManagement.API.Models
{
     public class AuditLog
     {
          public long Id { get; set; }

          public DateTime OccurredAt { get; set; }

          public string Action { get; set; } = string.Empty;

          public bool Succeeded { get; set; }

          public string ActorType { get; set; } = string.Empty;

          public int? ActorId { get; set; }

          public string? ActorName { get; set; }

          public string? TargetType { get; set; }

          public int? TargetId { get; set; }

          public string? Details { get; set; }

          public string? ClientIp { get; set; }
     }
}
