namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class MaintenanceDocumentDto
     {
          public int Id { get; set; }

          public int MaintenanceRecordId { get; set; }

          public string DocumentType { get; set; } = string.Empty;

          public string FileName { get; set; } = string.Empty;

          public string FileUrl { get; set; } = string.Empty;

          public string ContentType { get; set; } = string.Empty;

          public long SizeBytes { get; set; }

          public int UploadedByUserId { get; set; }

          public string? UploadedByName { get; set; }

          public DateTime UploadedAt { get; set; }
     }
}
