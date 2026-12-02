using Enrollora.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Enrollora.Api.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<Student> Students => Set<Student>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<CancellationRequest> CancellationRequests => Set<CancellationRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Student email must be unique
        modelBuilder.Entity<Student>()
            .HasIndex(x => x.Email)
            .IsUnique();

        // Admin email must be unique
        modelBuilder.Entity<AdminUser>()
            .HasIndex(x => x.Email)
            .IsUnique();

        // Course fees precision
        modelBuilder.Entity<Course>()
            .Property(x => x.Fees)
            .HasPrecision(12, 2);

        // Student CGPA precision
        modelBuilder.Entity<Student>()
            .Property(x => x.CGPA)
            .HasPrecision(4, 2);

        // Student age validation
        modelBuilder.Entity<Student>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Students_Age",
                "[Age] >= 17 AND [Age] <= 60"));

        // Student CGPA validation (0 to 10)
        modelBuilder.Entity<Student>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Students_CGPA",
                "CAST([CGPA] AS REAL) >= 0 AND CAST([CGPA] AS REAL) <= 10"));

        // Course capacity validation
        modelBuilder.Entity<Course>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Courses_Capacity",
                "[Capacity] > 0"));

        // Course fees validation
        modelBuilder.Entity<Course>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Courses_Fees",
                "[Fees] >= 0"));

        // Enrollment relationship with Student
        modelBuilder.Entity<Enrollment>()
            .HasOne(x => x.Student)
            .WithMany(x => x.Enrollments)
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Enrollment relationship with Course
        modelBuilder.Entity<Enrollment>()
            .HasOne(x => x.Course)
            .WithMany(x => x.Enrollments)
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        // CancellationRequest relationship with Student
        modelBuilder.Entity<CancellationRequest>()
            .HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        // CancellationRequest relationship with Enrollment
        modelBuilder.Entity<CancellationRequest>()
            .HasOne(x => x.Enrollment)
            .WithMany(x => x.CancellationRequests)
            .HasForeignKey(x => x.EnrollmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Enrollment index
        modelBuilder.Entity<Enrollment>()
            .HasIndex(x => new { x.StudentId, x.CourseId, x.Status });

        // CancellationRequest index
        modelBuilder.Entity<CancellationRequest>()
            .HasIndex(x => new { x.EnrollmentId, x.Status });
    }
}