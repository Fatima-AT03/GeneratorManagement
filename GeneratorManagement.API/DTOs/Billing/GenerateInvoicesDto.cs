using System.ComponentModel.DataAnnotations;

namespace GeneratorManagement.API.DTOs.Billing
{
     public class GenerateInvoicesDto
     {
          [Required]
          public DateTime? PeriodStart { get; set; }

          public DateTime? DueDate { get; set; }

          public int? OwnerId { get; set; }
     }
}
