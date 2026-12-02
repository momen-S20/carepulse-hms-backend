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
public class DoctorsController : ControllerBase
{
    private readonly HospitalDbContext _context;

    public DoctorsController(HospitalDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Doctor,Patient")]
    public async Task<ActionResult<IEnumerable<object>>> GetDoctors(
        [FromQuery] string? specialty,
        CancellationToken cancellationToken)
    {
        var query = _context.Doctors.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(specialty))
        {
            var term = specialty.Trim();
            query = query.Where(d => d.Specialty.Contains(term));
        }

        var doctors = await query
            .OrderBy(d => d.Id)
            .Select(d => new
            {
                d.Id,
                d.FullName,
                d.Specialty,
                AppointmentsCount = d.Appointments.Count
            })
            .ToListAsync(cancellationToken);

        return Ok(doctors);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Doctor,Patient")]
    public async Task<ActionResult<object>> GetDoctorById(int id, CancellationToken cancellationToken)
    {
        var doctor = await _context.Doctors
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new
            {
                d.Id,
                d.FullName,
                d.Specialty,
                Appointments = d.Appointments
                    .OrderBy(a => a.AppointmentDate)
                    .Select(a => new
                    {
                        a.Id,
                        a.AppointmentDate,
                        a.Status,
                        a.Reason,
                        PatientName = a.Patient.FullName
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (doctor is null)
            return NotFound();

        return Ok(doctor);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<object>> CreateDoctor(
        CreateDoctorDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName))
            return BadRequest("FullName is required.");

        if (string.IsNullOrWhiteSpace(dto.Specialty))
            return BadRequest("Specialty is required.");

        var doctor = new Doctor
        {
            FullName = dto.FullName.Trim(),
            Specialty = dto.Specialty.Trim()
        };

        _context.Doctors.Add(doctor);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetDoctorById), new { id = doctor.Id }, new
        {
            doctor.Id,
            doctor.FullName,
            doctor.Specialty
        });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<object>> UpdateDoctor(
        int id,
        UpdateDoctorDto dto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName))
            return BadRequest("FullName is required.");

        if (string.IsNullOrWhiteSpace(dto.Specialty))
            return BadRequest("Specialty is required.");

        var doctor = await _context.Doctors
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (doctor is null)
            return NotFound();

        doctor.FullName = dto.FullName.Trim();
        doctor.Specialty = dto.Specialty.Trim();

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            doctor.Id,
            doctor.FullName,
            doctor.Specialty
        });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteDoctor(int id, CancellationToken cancellationToken)
    {
        var doctor = await _context.Doctors
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (doctor is null)
            return NotFound();

        _context.Doctors.Remove(doctor);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }
}