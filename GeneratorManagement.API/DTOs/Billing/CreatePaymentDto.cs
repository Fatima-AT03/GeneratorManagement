using System.ComponentModel.DataAnnotations;
using GeneratorManagement.API.Helpers;

namespace GeneratorManagement.API.DTOs.Billing
{
     public class CreatePaymentDto
     {
          public DateTime? PaidAt { get; set; }

          [Range(0.01, 1000000000.0)]
          public decimal Amount { get; set; }

          [Required]
          [AllowedValues(PaymentMethods.Cash, PaymentMethods.Bank, PaymentMethods.Other)]
          public string Method { get; set; } = string.Empty;

          [MaxLength(500)]
          public string? Notes { get; set; }
     }
}
