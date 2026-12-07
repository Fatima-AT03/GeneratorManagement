namespace GeneratorManagement.API.Models
{
     /// <summary>An invoice, service report, or photo attached to a maintenance job.</summary>
     public class MaintenanceDocument
     {
          public int Id { get; set; }

          public int MaintenanceRecordId { get; set; }

          public MaintenanceRecord? MaintenanceRecord { get; set; }

          public string DocumentType { get; set; } = Helpers.MaintenanceDocumentTypes.Photo;

          /// <summary>The name the file was uploaded under, kept for display only.</summary>
          public string FileName { get; set; } = string.Empty;

          /// <summary>Path served from wwwroot, e.g. /maintenance/12/3f9a.jpg.</summary>
          public string FileUrl { get; set; } = string.Empty;

          public string ContentType { get; set; } = string.Empty;

          public long SizeBytes { get; set; }

          public int UploadedByUserId { get; set; }

          public User? UploadedByUser { get; set; }

          public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
     }
}
