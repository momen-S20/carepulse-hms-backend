using System.ComponentModel.DataAnnotations;

namespace HospitalManagmentApi.DTOs;

public class RegisterDto
{
    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(6)]
    public string Password { get; set; } = string.Empty;

    // افتراضياً Patient، ويمكن تحديد Doctor أو Admin عند الحاجة
    public string Role { get; set; } = "Patient";

    public int? DoctorId { get; set; }
    public int? PatientId { get; set; }
}

public class LoginDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];
    public int? DoctorId { get; set; }
    public int? PatientId { get; set; }
}