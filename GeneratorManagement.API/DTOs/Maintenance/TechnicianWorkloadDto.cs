namespace GeneratorManagement.API.DTOs.Maintenance
{
     public class TechnicianWorkloadDto
     {
          public int TechnicianUserId { get; set; }

          public string FullName { get; set; } = string.Empty;

          public string Email { get; set; } = string.Empty;

          public bool IsActive { get; set; }

          /// <summary>Jobs currently Scheduled or InProgress.</summary>
          public int CurrentAssignments { get; set; }

          public int OverdueAssignments { get; set; }

          public int CompletedJobs { get; set; }

          public int CompletedThisMonth { get; set; }

          public DateTime? LastCompletedDate { get; set; }
     }
}
