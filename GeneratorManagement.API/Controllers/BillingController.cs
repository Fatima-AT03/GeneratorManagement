using System.Security.Claims;
using GeneratorManagement.API.DTOs.Billing;
using GeneratorManagement.API.Helpers;
using GeneratorManagement.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeneratorManagement.API.Controllers
{
     [Authorize(Roles = StaffRoles.Billing)]
     [ApiController]
     [Route("api/[controller]")]
     public class BillingController : ControllerBase
     {
          private readonly IBillingService _billingService;
          private readonly IAuditLogger _audit;
          private readonly IStaffNotifier _notifier;

          public BillingController(IBillingService billingService, IAuditLogger audit, IStaffNotifier notifier)
          {
               _billingService = billingService;
               _audit = audit;
               _notifier = notifier;
          }

          private int CurrentUserId =>
              int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

          private bool IsAdmin => User.IsInRole("Admin");

          [HttpGet("summary")]
          public async Task<IActionResult> GetSummary([FromQuery] int? ownerId)
          {
               var summary = await _billingService.GetSummary(CurrentUserId, IsAdmin, ownerId);

               return Ok(summary);
          }

          [HttpGet("invoices")]
          public async Task<IActionResult> GetInvoices(
              [FromQuery] int? subscriberId,
              [FromQuery] string? status,
              [FromQuery] DateTime? periodStart,
              [FromQuery] int? ownerId)
          {
               var invoices = await _billingService.GetInvoices(
                    CurrentUserId, IsAdmin, subscriberId, status, periodStart, ownerId);

               return Ok(invoices);
          }

          [HttpGet("invoices/{id:int}")]
          public async Task<IActionResult> GetInvoice(int id)
          {
               var invoice = await _billingService.GetById(id, CurrentUserId, IsAdmin);

               if (invoice == null)
               {
                    return NotFound();
               }

               return Ok(invoice);
          }

          [HttpPost("invoices")]
          public async Task<IActionResult> CreateInvoice(CreateInvoiceDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (invoice, error) = await _billingService.Create(dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.InvoiceCreated, targetType: "Invoice", targetId: invoice!.Id,
                    details: $"{invoice.SubscriberName}, {invoice.PeriodStart:yyyy-MM}, {invoice.Amount:0.##}");

               return CreatedAtAction(nameof(GetInvoice), new { id = invoice.Id }, invoice);
          }

          [HttpPost("invoices/generate")]
          public async Task<IActionResult> Generate(GenerateInvoicesDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (result, error) = await _billingService.Generate(dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return BadRequest(new { message = error });
               }

               await _audit.LogAsync(AuditActions.InvoicesGenerated, targetType: "Invoice",
                    details: $"{dto.PeriodStart:yyyy-MM}: {result!.Created} created, {result.Skipped} skipped, " +
                         $"{result.Unbillable.Count} unbillable" +
                         $"{(IsAdmin ? $", owner #{dto.OwnerId}" : string.Empty)}");

               return Ok(result);
          }

          [HttpPut("invoices/{id:int}")]
          public async Task<IActionResult> UpdateInvoice(int id, UpdateInvoiceDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (invoice, error) = await _billingService.Update(id, dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return ErrorResult(error);
               }

               await _audit.LogAsync(AuditActions.InvoiceUpdated, targetType: "Invoice", targetId: id,
                    details: $"{invoice!.SubscriberName}, {invoice.PeriodStart:yyyy-MM}, {invoice.Amount:0.##}");

               return Ok(invoice);
          }

          [HttpPost("invoices/{id:int}/void")]
          public async Task<IActionResult> VoidInvoice(int id)
          {
               var (invoice, error) = await _billingService.Void(id, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return ErrorResult(error);
               }

               await _audit.LogAsync(AuditActions.InvoiceVoided, targetType: "Invoice", targetId: id,
                    details: $"{invoice!.SubscriberName}, {invoice.PeriodStart:yyyy-MM}, {invoice.Amount:0.##}");

               return Ok(invoice);
          }

          [HttpDelete("invoices/{id:int}")]
          public async Task<IActionResult> DeleteInvoice(int id)
          {
               var error = await _billingService.Delete(id, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return ErrorResult(error);
               }

               await _audit.LogAsync(AuditActions.InvoiceDeleted, targetType: "Invoice", targetId: id);

               return NoContent();
          }

          [HttpPost("invoices/{id:int}/payments")]
          public async Task<IActionResult> AddPayment(int id, CreatePaymentDto dto)
          {
               if (!ModelState.IsValid)
               {
                    return BadRequest(ModelState);
               }

               var (invoice, error) = await _billingService.AddPayment(id, dto, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return ErrorResult(error);
               }

               await _audit.LogAsync(AuditActions.InvoicePaymentRecorded, targetType: "Invoice", targetId: id,
                    details: $"{dto.Amount:0.##} {dto.Method}; invoice now {invoice!.Status}");

               var payment = invoice.Payments.MaxBy(p => p.Id)!;
               var fullyPaid = invoice.Status == InvoiceStatuses.Paid;

               await _notifier.NotifyUserAsync(
                    invoice.OwnerId,
                    NotificationTypes.PaymentReceived,
                    fullyPaid ? NotificationSeverities.Success : NotificationSeverities.Info,
                    new
                    {
                         invoiceId = invoice.Id,
                         subscriberId = invoice.SubscriberId,
                         subscriberName = invoice.SubscriberName,
                         period = invoice.PeriodStart.ToString("yyyy-MM"),
                         amount = payment.Amount,
                         method = payment.Method,
                         invoiceAmount = invoice.Amount,
                         amountPaid = invoice.AmountPaid,
                         remaining = invoice.AmountDue,
                         fullyPaid,
                         recordedBy = payment.RecordedByName
                    },
                    targetType: "Invoice",
                    targetId: invoice.Id);

               return Ok(invoice);
          }

          [HttpDelete("invoices/{id:int}/payments/{paymentId:int}")]
          public async Task<IActionResult> RemovePayment(int id, int paymentId)
          {
               var (invoice, error) = await _billingService.RemovePayment(id, paymentId, CurrentUserId, IsAdmin);

               if (error != null)
               {
                    return ErrorResult(error);
               }

               await _audit.LogAsync(AuditActions.InvoicePaymentRemoved, targetType: "Invoice", targetId: id,
                    details: $"payment #{paymentId}; invoice now {invoice!.Status}");

               return Ok(invoice);
          }

          private IActionResult ErrorResult(string error)
          {
               return error is "Invoice not found." or "Payment not found."
                    ? NotFound()
                    : BadRequest(new { message = error });
          }
     }
}
