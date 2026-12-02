using HospitalManagmentApi.Data;
using HospitalManagmentApi.DTOs;
using HospitalManagmentApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagmentApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PatientsController : ControllerBase
{
    private readonly HospitalDbContext _context;

    public PatientsController(HospitalDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<ActionResult<IEnumerable<object>>> GetPatients(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var query = _context.Patients.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p => p.FullName.Contains(term) ||
                                     (p.PhoneNumber != null && p.PhoneNumber.Contains(term)));
        }

        var patients = await query
            .OrderBy(p => p.Id)
            .Select(p => new
            {
                p.Id,
                p.FullName,
                p.PhoneNumber,
                p.MedicalNotes,
                AppointmentsCount = p.Appointments.Count
            })
            .ToListAsync(cancellationToken);

        return Ok(patients);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Doctor,Patient")]
    public async Task<ActionResult<object>> GetPatientById(int id, CancellationToken cancellationToken)
    {
        var patient = await _context.Patients
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new
            {
                p.Id,
                p.FullName,
                p.PhoneNumber,
                p.MedicalNotes,
                Appointments = p.Appointments
                    .OrderBy(a => a.AppointmentDate)
                    .Select(a => new
                    {
                        a.Id,
                        a.AppointmentDate,
                        a.Status,
                        a.Reason,
                        DoctorName = a.Doctor.FullName,
                        DoctorSpecialty = a.Doctor.Specialty
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (patient is null)
            return NotFound();

        return Ok(patient);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<ActionResult<object>> CreatePatient(
        CreatePatientDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName))
            return BadRequest("FullName is required.");

        var patient = new Patient
        {
            FullName = dto.FullName.Trim(),
            PhoneNumber = dto.PhoneNumber?.Trim(),
            MedicalNotes = dto.MedicalNotes?.Trim()
        };

        _context.Patients.Add(patient);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetPatientById), new { id = patient.Id }, new
        {
            patient.Id,
            patient.FullName,
            patient.PhoneNumber,
            patient.MedicalNotes
        });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<ActionResult<object>> UpdatePatient(
        int id,
        UpdatePatientDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName))
            return BadRequest("FullName is required.");

        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (patient is null)
            return NotFound();

        patient.FullName = dto.FullName.Trim();
        patient.PhoneNumber = dto.PhoneNumber?.Trim();
        patient.MedicalNotes = dto.MedicalNotes?.Trim();

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            patient.Id,
            patient.FullName,
            patient.PhoneNumber,
            patient.MedicalNotes
        });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeletePatient(int id, CancellationToken cancellationToken)
    {
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (patient is null)
            return NotFound();

        _context.Patients.Remove(patient);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }
}