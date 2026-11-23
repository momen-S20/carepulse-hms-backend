namespace HospitalManagmentApi.Models;

public class Patient
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string? MedicalNotes { get; set; }

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}