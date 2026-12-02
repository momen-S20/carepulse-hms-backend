using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HospitalManagmentApi.Data;
using HospitalManagmentApi.Models;

namespace HospitalManagmentApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class InvoicesController : ControllerBase
{
    private readonly HospitalDbContext _context;

    public InvoicesController(HospitalDbContext context)
    {
        _context = context;
    }

    public record CreateInvoiceRequest(
        int PatientId,
        int? AppointmentId,
        decimal TotalAmount,
        decimal? PaidAmount,
        string? PaymentMethod,
        string? Notes
    );

    public record RecordPaymentRequest(
        decimal AmountToAdd,
        string? PaymentMethod,
        string? Status
    );

    [HttpGet]
    public async Task<IActionResult> GetInvoices([FromQuery] string? status, [FromQuery] int? patientId)
    {
        var query = _context.Invoices
            .AsNoTracking()
            .Include(i => i.Patient)
            .Include(i => i.Appointment)
                .ThenInclude(a => a!.Doctor)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<InvoiceStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(i => i.Status == parsedStatus);
        }

        if (patientId.HasValue && patientId.Value > 0)
        {
            query = query.Where(i => i.PatientId == patientId.Value);
        }

        var items = await query
            .OrderBy(i => i.Id)
            .Select(i => new
            {
                id = i.Id,
                patientId = i.PatientId,
                patientName = i.Patient.FullName,
                appointmentId = i.AppointmentId,
                doctorName = i.Appointment != null ? i.Appointment.Doctor.FullName : null,
                totalAmount = i.TotalAmount,
                paidAmount = i.PaidAmount,
                remainingAmount = Math.Max(0, i.TotalAmount - i.PaidAmount),
                status = i.Status.ToString(),
                paymentMethod = i.PaymentMethod,
                notes = i.Notes,
                issuedAt = i.IssuedAt,
                paidAt = i.PaidAt
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> CreateInvoice([FromBody] CreateInvoiceRequest request)
    {
        if (request.TotalAmount <= 0)
        {
            return BadRequest(new { message = "يجب أن يكون المبلغ الإجمالي أكبر من صفر." });
        }

        var patient = await _context.Patients.FindAsync(request.PatientId);
        if (patient is null)
        {
            return BadRequest(new { message = "المريض المحدد غير موجود." });
        }

        Appointment? appointment = null;
        if (request.AppointmentId.HasValue && request.AppointmentId.Value > 0)
        {
            appointment = await _context.Appointments
                .Include(a => a.Doctor)
                .FirstOrDefaultAsync(a => a.Id == request.AppointmentId.Value);

            if (appointment is null)
            {
                return BadRequest(new { message = "الموعد المحدد غير موجود." });
            }
        }

        var paid = Math.Clamp(request.PaidAmount ?? 0m, 0m, request.TotalAmount);
        var computedStatus = paid >= request.TotalAmount
            ? InvoiceStatus.Paid
            : paid > 0
                ? InvoiceStatus.Partial
                : InvoiceStatus.Unpaid;

        var invoice = new Invoice
        {
            PatientId = patient.Id,
            AppointmentId = appointment?.Id,
            TotalAmount = request.TotalAmount,
            PaidAmount = paid,
            Status = computedStatus,
            PaymentMethod = string.IsNullOrWhiteSpace(request.PaymentMethod) ? null : request.PaymentMethod.Trim(),
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            IssuedAt = DateTime.UtcNow,
            PaidAt = computedStatus == InvoiceStatus.Paid ? DateTime.UtcNow : null
        };

        _context.Invoices.Add(invoice);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            id = invoice.Id,
            patientId = invoice.PatientId,
            patientName = patient.FullName,
            appointmentId = invoice.AppointmentId,
            doctorName = appointment?.Doctor?.FullName,
            totalAmount = invoice.TotalAmount,
            paidAmount = invoice.PaidAmount,
            remainingAmount = invoice.RemainingAmount,
            status = invoice.Status.ToString(),
            paymentMethod = invoice.PaymentMethod,
            notes = invoice.Notes,
            issuedAt = invoice.IssuedAt,
            paidAt = invoice.PaidAt
        });
    }

    [HttpPatch("{id:int}/pay")]
    public async Task<IActionResult> RecordPayment(int id, [FromBody] RecordPaymentRequest request)
    {
        var invoice = await _context.Invoices
            .Include(i => i.Patient)
            .Include(i => i.Appointment)
                .ThenInclude(a => a!.Doctor)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (invoice is null)
        {
            return NotFound(new { message = "الفاتورة غير موجودة." });
        }

        if (request.AmountToAdd > 0)
        {
            invoice.PaidAmount = Math.Min(invoice.TotalAmount, invoice.PaidAmount + request.AmountToAdd);
        }

        if (!string.IsNullOrWhiteSpace(request.PaymentMethod))
        {
            invoice.PaymentMethod = request.PaymentMethod.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Status) && Enum.TryParse<InvoiceStatus>(request.Status, true, out var manualStatus))
        {
            if (manualStatus == InvoiceStatus.Paid)
            {
                invoice.PaidAmount = invoice.TotalAmount;
            }
            invoice.Status = manualStatus;
        }
        else
        {
            invoice.Status = invoice.PaidAmount >= invoice.TotalAmount
                ? InvoiceStatus.Paid
                : invoice.PaidAmount > 0
                    ? InvoiceStatus.Partial
                    : InvoiceStatus.Unpaid;
        }

        if (invoice.Status == InvoiceStatus.Paid && invoice.PaidAt is null)
        {
            invoice.PaidAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            id = invoice.Id,
            patientId = invoice.PatientId,
            patientName = invoice.Patient.FullName,
            appointmentId = invoice.AppointmentId,
            doctorName = invoice.Appointment?.Doctor?.FullName,
            totalAmount = invoice.TotalAmount,
            paidAmount = invoice.PaidAmount,
            remainingAmount = invoice.RemainingAmount,
            status = invoice.Status.ToString(),
            paymentMethod = invoice.PaymentMethod,
            notes = invoice.Notes,
            issuedAt = invoice.IssuedAt,
            paidAt = invoice.PaidAt
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteInvoice(int id)
    {
        var invoice = await _context.Invoices.FindAsync(id);
        if (invoice is null)
        {
            return NotFound(new { message = "الفاتورة غير موجودة." });
        }

        _context.Invoices.Remove(invoice);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}