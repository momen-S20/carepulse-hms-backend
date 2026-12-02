using HospitalManagmentApi.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagmentApi.Data;

public class HospitalDbContext : IdentityDbContext<ApplicationUser>
{
    public HospitalDbContext(DbContextOptions<HospitalDbContext> options)
        : base(options)
    {
    }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Invoice> Invoices => Set<Invoice>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Patient>(entity =>
        {
            entity.Property(p => p.FullName).HasMaxLength(150).IsRequired();
            entity.Property(p => p.PhoneNumber).HasMaxLength(30).IsRequired();
        });

        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.Property(d => d.FullName).HasMaxLength(150).IsRequired();
            entity.Property(d => d.Specialty).HasMaxLength(100).IsRequired();
            entity.Property(d => d.PhoneNumber).HasMaxLength(30).IsRequired();
        });

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.Property(a => a.Status).HasMaxLength(40).IsRequired();
            entity.Property(a => a.Reason).HasMaxLength(500);

            entity.HasOne(a => a.Patient)
                  .WithMany(p => p.Appointments)
                  .HasForeignKey(a => a.PatientId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Doctor)
                  .WithMany(d => d.Appointments)
                  .HasForeignKey(a => a.DoctorId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.Property(i => i.TotalAmount).HasColumnType("decimal(18,2)");
            entity.Property(i => i.PaidAmount).HasColumnType("decimal(18,2)");
            entity.Property(i => i.PaymentMethod).HasMaxLength(60);
            entity.Property(i => i.Notes).HasMaxLength(500);
            entity.Ignore(i => i.RemainingAmount);

            entity.HasOne(i => i.Patient)
                  .WithMany()
                  .HasForeignKey(i => i.PatientId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.Appointment)
                  .WithMany()
                  .HasForeignKey(i => i.AppointmentId)
                  .OnDelete(DeleteBehavior.SetNull);
        });
    }
}