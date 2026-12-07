using System.ComponentModel.DataAnnotations;

namespace GeneratorManagement.API.DTOs.Billing
{
     public class CreateInvoiceDto
     {
          [Required]
          public int? SubscriberId { get; set; }

          [Required]
          public DateTime? PeriodStart { get; set; }

          public DateTime? DueDate { get; set; }

          [Range(0.01, 1000000000.0)]
          public decimal Amount { get; set; }

          [MaxLength(500)]
          public string? Notes { get; set; }
     }
}
