namespace HospitalManagmentApi.DTOs;

public record CreatePatientDto(
    string FullName,
    string? PhoneNumber,
    string? MedicalNotes
);

public record UpdatePatientDto(
    string FullName,
    string? PhoneNumber,
    string? MedicalNotes
);