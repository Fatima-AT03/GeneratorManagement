using GeneratorManagement.API.DTOs.Billing;

namespace GeneratorManagement.API.Services.Interfaces
{
     public interface IBillingService
     {
          Task<List<InvoiceDto>> GetInvoices(
               int currentUserId,
               bool isAdmin,
               int? subscriberId,
               string? status,
               DateTime? periodStart,
               int? ownerId);

          Task<InvoiceDto?> GetById(int id, int currentUserId, bool isAdmin);

          Task<(InvoiceDto? invoice, string? error)> Create(CreateInvoiceDto dto, int currentUserId, bool isAdmin);

          Task<(GenerateInvoicesResultDto? result, string? error)> Generate(GenerateInvoicesDto dto, int currentUserId, bool isAdmin);

          Task<(InvoiceDto? invoice, string? error)> Update(int id, UpdateInvoiceDto dto, int currentUserId, bool isAdmin);

          Task<(InvoiceDto? invoice, string? error)> Void(int id, int currentUserId, bool isAdmin);

          Task<string?> Delete(int id, int currentUserId, bool isAdmin);

          Task<(InvoiceDto? invoice, string? error)> AddPayment(int invoiceId, CreatePaymentDto dto, int currentUserId, bool isAdmin);

          Task<(InvoiceDto? invoice, string? error)> RemovePayment(int invoiceId, int paymentId, int currentUserId, bool isAdmin);

          Task<BillingSummaryDto> GetSummary(int currentUserId, bool isAdmin, int? ownerId);
     }
}
