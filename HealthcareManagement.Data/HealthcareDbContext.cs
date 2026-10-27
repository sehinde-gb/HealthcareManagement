using Microsoft.EntityFrameworkCore;

namespace HealthcareManagement.Data;

public class HealthcareDbContext : DbContext
{
    // This is a form of dependency injection that supplies DbContext options
    public HealthcareDbContext(DbContextOptions<HealthcareDbContext> options)
    :base(options)
    {
        
    }

    public DbSet<Patient> Patients { get; set; } = null!;

    // declares primary key on patients table
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
       
        modelBuilder.Entity<Patient>()
            .HasKey(p => p.NHSNumber);
    }
}