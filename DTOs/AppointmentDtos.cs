namespace HospitalManagmentApi.DTOs;

public record CreateAppointmentDto(
    DateTime AppointmentDate,
    string? Status,
    string? Reason,
    int PatientId,
    int DoctorId
);

public record UpdateAppointmentStatusDto(string Status);