namespace HospitalManagmentApi.Models; 

public enum InvoiceStatus
{
    Unpaid = 0,
    Partial = 1,
    Paid = 2
}

public class Invoice
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public int? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount => Math.Max(0, TotalAmount - PaidAmount);

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Unpaid;
    public string? PaymentMethod { get; set; }
    public string? Notes { get; set; }

    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }
}