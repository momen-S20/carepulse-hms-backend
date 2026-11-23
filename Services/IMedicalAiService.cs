namespace HospitalManagmentApi.Services;

public record MedicalTriageResult(
    string PriorityLevel,
    string SuggestedSpecialty,
    string Summary
);

public interface IMedicalAiService
{
    Task<MedicalTriageResult> AnalyzePatientCaseAsync(
        string patientName,
        string? medicalNotes,
        string? appointmentReason,
        CancellationToken cancellationToken = default);
}