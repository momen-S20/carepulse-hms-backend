namespace HospitalManagmentApi.DTOs;

public record CreateDoctorDto(
    string FullName,
    string Specialty
);

public record UpdateDoctorDto(
    string FullName,
    string Specialty
);