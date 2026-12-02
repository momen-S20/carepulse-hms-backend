using Microsoft.AspNetCore.Identity;

namespace HospitalManagmentApi.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public int? DoctorId { get; set; }
    public int? PatientId { get; set; }
}