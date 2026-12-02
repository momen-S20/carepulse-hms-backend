using HospitalManagmentApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagmentApi.Data;

public static class DbSeeder
{
    public static readonly string[] Roles = ["Admin", "Doctor", "Patient"];

    public const string DemoEmail = "demo@carepulse.local";
    public const string DemoPassword = "DemoUser123";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<HospitalDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.MigrateAsync();

        // 1. تهيئة الأدوار الأساسية (Roles)
        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 1.1 تهيئة حساب العرض التجريبي (Demo User)
        var existingDemoUser = await userManager.FindByEmailAsync(DemoEmail);
        if (existingDemoUser == null)
        {
            var demoUser = new ApplicationUser
            {
                UserName = DemoEmail,
                Email = DemoEmail,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(demoUser, DemoPassword);
            if (createResult.Succeeded && await roleManager.RoleExistsAsync("Doctor"))
            {
                await userManager.AddToRoleAsync(demoUser, "Doctor");
            }
        }

        // 2. تهيئة الأطباء كما هي
        var desiredDoctors = new List<Doctor>
        {
            new() { FullName = "د. سامي حسن", Specialty = "Cardiology", PhoneNumber = "0598111222" },
            new() { FullName = "د. ليلى منصور", Specialty = "Neurology", PhoneNumber = "0598222333" },
            new() { FullName = "د. طارق عودة", Specialty = "Orthopedics", PhoneNumber = "0598333444" },
            new() { FullName = "د. رنا خليل", Specialty = "Pediatrics", PhoneNumber = "0598444555" }
        };

        foreach (var doc in desiredDoctors)
        {
            bool exists = await context.Doctors.AnyAsync(d => d.FullName == doc.FullName && d.Specialty == doc.Specialty);
            if (!exists)
            {
                await context.Doctors.AddAsync(doc);
            }
        }
        await context.SaveChangesAsync();

        // 3. تهيئة المرضى كما هي
        var desiredPatients = new List<Patient>
        {
            new()
            {
                FullName = "أحمد محمود",
                DateOfBirth = new DateTime(1995, 4, 12),
                PhoneNumber = "0599000000",
                MedicalNotes = "ألم متكرر في الصدر وضيق خفيف في التنفس عند المجهود"
            },
            new()
            {
                FullName = "سارة إبراهيم",
                DateOfBirth = new DateTime(1991, 8, 22),
                PhoneNumber = "0599111111",
                MedicalNotes = "صداع نصفي متكرر مع دوخة خفيفة صباحاً"
            },
            new()
            {
                FullName = "يوسف عمر",
                DateOfBirth = new DateTime(1988, 1, 15),
                PhoneNumber = "0599222222",
                MedicalNotes = "ألم في أسفل الظهر وتيبس بعد الجلوس الطويل"
            },
            new()
            {
                FullName = "مريم حسن",
                DateOfBirth = new DateTime(2018, 6, 5),
                PhoneNumber = "0599333333",
                MedicalNotes = "ارتفاع حرارة خفيف وسعال متقطع منذ يومين"
            }
        };

        foreach (var patient in desiredPatients)
        {
            bool exists = await context.Patients.AnyAsync(p => p.FullName == patient.FullName && p.PhoneNumber == patient.PhoneNumber);
            if (!exists)
            {
                await context.Patients.AddAsync(patient);
            }
        }
        await context.SaveChangesAsync();

        // 4. تهيئة المواعيد كما هي
        var cardiologyDoc = await context.Doctors.FirstOrDefaultAsync(d => d.Specialty == "Cardiology");
        var neurologyDoc = await context.Doctors.FirstOrDefaultAsync(d => d.Specialty == "Neurology");
        var orthopedicsDoc = await context.Doctors.FirstOrDefaultAsync(d => d.Specialty == "Orthopedics");

        var ahmed = await context.Patients.FirstOrDefaultAsync(p => p.FullName == "أحمد محمود");
        var sara = await context.Patients.FirstOrDefaultAsync(p => p.FullName == "سارة إبراهيم");
        var yousef = await context.Patients.FirstOrDefaultAsync(p => p.FullName == "يوسف عمر");

        if (cardiologyDoc != null && ahmed != null &&
            !await context.Appointments.AnyAsync(a => a.PatientId == ahmed.Id && a.DoctorId == cardiologyDoc.Id && a.Reason == "متابعة ألم الصدر وتخطيط القلب"))
        {
            await context.Appointments.AddAsync(new Appointment
            {
                AppointmentDate = DateTime.UtcNow.AddDays(1),
                Status = "Scheduled",
                Reason = "متابعة ألم الصدر وتخطيط القلب",
                PatientId = ahmed.Id,
                DoctorId = cardiologyDoc.Id
            });
        }

        if (neurologyDoc != null && sara != null &&
            !await context.Appointments.AnyAsync(a => a.PatientId == sara.Id && a.DoctorId == neurologyDoc.Id && a.Reason == "تقييم الصداع النصفي والدوخة"))
        {
            await context.Appointments.AddAsync(new Appointment
            {
                AppointmentDate = DateTime.UtcNow.AddDays(-3),
                Status = "Completed",
                Reason = "تقييم الصداع النصفي والدوخة",
                PatientId = sara.Id,
                DoctorId = neurologyDoc.Id
            });
        }

        if (orthopedicsDoc != null && yousef != null &&
            !await context.Appointments.AnyAsync(a => a.PatientId == yousef.Id && a.DoctorId == orthopedicsDoc.Id && a.Reason == "فحص آلام أسفل الظهر"))
        {
            await context.Appointments.AddAsync(new Appointment
            {
                AppointmentDate = DateTime.UtcNow.AddDays(2),
                Status = "Scheduled",
                Reason = "فحص آلام أسفل الظهر",
                PatientId = yousef.Id,
                DoctorId = orthopedicsDoc.Id
            });
        }

        await context.SaveChangesAsync();
    }
}