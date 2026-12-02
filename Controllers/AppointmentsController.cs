using HospitalManagmentApi.Data;
using HospitalManagmentApi.DTOs;
using HospitalManagmentApi.Models;
using HospitalManagmentApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagmentApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AppointmentsController : ControllerBase
{
    private static readonly HashSet<string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Scheduled",
        "Completed",
        "Cancelled"
    };

    private readonly HospitalDbContext _context;
    private readonly IMedicalAiService _medicalAiService;

    public AppointmentsController(HospitalDbContext context, IMedicalAiService medicalAiService)
    {
        _context = context;
        _medicalAiService = medicalAiService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Doctor,Patient")]
    public async Task<ActionResult<IEnumerable<object>>> GetAppointments(
        [FromQuery] string? status,
        [FromQuery] int? doctorId,
        [FromQuery] int? patientId,
        CancellationToken cancellationToken)
    {
        var query = _context.Appointments.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim();
            if (!AllowedStatuses.TryGetValue(normalizedStatus, out var canonicalStatus))
                return BadRequest($"Invalid status '{normalizedStatus}'. Allowed values: Scheduled, Completed, Cancelled.");

            query = query.Where(a => a.Status == canonicalStatus);
        }

        if (doctorId.HasValue)
        {
            if (doctorId.Value <= 0)
                return BadRequest("DoctorId must be a positive integer.");

            query = query.Where(a => a.DoctorId == doctorId.Value);
        }

        if (patientId.HasValue)
        {
            if (patientId.Value <= 0)
                return BadRequest("PatientId must be a positive integer.");

            query = query.Where(a => a.PatientId == patientId.Value);
        }

        var appointments = await query
            .OrderBy(a => a.AppointmentDate)
            .Select(a => new
            {
                a.Id,
                a.AppointmentDate,
                a.Status,
                a.Reason,
                a.PatientId,
                PatientName = a.Patient.FullName,
                a.DoctorId,
                DoctorName = a.Doctor.FullName,
                DoctorSpecialty = a.Doctor.Specialty
            })
            .ToListAsync(cancellationToken);

        return Ok(appointments);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Doctor,Patient")]
    public async Task<ActionResult<object>> GetAppointmentById(int id, CancellationToken cancellationToken)
    {
        var appointment = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new
            {
                a.Id,
                a.AppointmentDate,
                a.Status,
                a.Reason,
                a.PatientId,
                PatientName = a.Patient.FullName,
                PatientMedicalNotes = a.Patient.MedicalNotes,
                a.DoctorId,
                DoctorName = a.Doctor.FullName,
                DoctorSpecialty = a.Doctor.Specialty
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (appointment is null)
            return NotFound();

        return Ok(appointment);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Doctor,Patient")]
    public async Task<ActionResult<object>> CreateAppointment(
        CreateAppointmentDto dto,
        CancellationToken cancellationToken)
    {
        if (dto.PatientId <= 0)
            return BadRequest("PatientId must be a positive integer.");

        if (dto.DoctorId <= 0)
            return BadRequest("DoctorId must be a positive integer.");

        if (dto.AppointmentDate == default)
            return BadRequest("AppointmentDate is required.");

        if (dto.AppointmentDate < DateTime.UtcNow.AddMinutes(-5))
            return BadRequest("AppointmentDate cannot be in the past.");

        string normalizedStatus = "Scheduled";
        if (!string.IsNullOrWhiteSpace(dto.Status))
        {
            var trimmedStatus = dto.Status.Trim();
            if (!AllowedStatuses.TryGetValue(trimmedStatus, out var canonicalStatus))
                return BadRequest($"Invalid status '{trimmedStatus}'. Allowed values: Scheduled, Completed, Cancelled.");

            normalizedStatus = canonicalStatus;
        }

        var patientExists = await _context.Patients
            .AnyAsync(p => p.Id == dto.PatientId, cancellationToken);
        if (!patientExists)
            return BadRequest($"Patient with ID {dto.PatientId} does not exist.");

        var doctorExists = await _context.Doctors
            .AnyAsync(d => d.Id == dto.DoctorId, cancellationToken);
        if (!doctorExists)
            return BadRequest($"Doctor with ID {dto.DoctorId} does not exist.");

        var appointment = new Appointment
        {
            AppointmentDate = dto.AppointmentDate,
            Status = normalizedStatus,
            Reason = string.IsNullOrWhiteSpace(dto.Reason) ? null : dto.Reason.Trim(),
            PatientId = dto.PatientId,
            DoctorId = dto.DoctorId
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetAppointmentById), new { id = appointment.Id }, new
        {
            appointment.Id,
            appointment.AppointmentDate,
            appointment.Status,
            appointment.Reason,
            appointment.PatientId,
            appointment.DoctorId
        });
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<ActionResult<object>> UpdateAppointmentStatus(
        int id,
        UpdateAppointmentStatusDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.Status))
            return BadRequest("Status is required.");

        var trimmedStatus = dto.Status.Trim();
        if (!AllowedStatuses.TryGetValue(trimmedStatus, out var canonicalStatus))
            return BadRequest($"Invalid status '{trimmedStatus}'. Allowed values: Scheduled, Completed, Cancelled.");

        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        if (appointment is null)
            return NotFound();

        appointment.Status = canonicalStatus;
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            appointment.Id,
            appointment.Status,
            appointment.AppointmentDate,
            appointment.PatientId,
            appointment.DoctorId
        });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteAppointment(int id, CancellationToken cancellationToken)
    {
        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        if (appointment is null)
            return NotFound();

        _context.Appointments.Remove(appointment);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [HttpPost("{id:int}/triage")]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<ActionResult<MedicalTriageResult>> TriageAppointment(
        int id,
        CancellationToken cancellationToken)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        if (appointment is null)
            return NotFound();

        var result = await _medicalAiService.AnalyzePatientCaseAsync(
            appointment.Patient.FullName,
            appointment.Patient.MedicalNotes,
            appointment.Reason,
            cancellationToken);

        return Ok(result);
    }
}