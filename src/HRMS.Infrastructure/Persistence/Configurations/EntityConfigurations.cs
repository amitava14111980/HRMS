using HRMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HRMS.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasIndex(u => u.Email).IsUnique();
        builder.Property(u => u.Email).HasMaxLength(120).IsRequired();
        builder.Property(u => u.FullName).HasMaxLength(120).IsRequired();
        builder.Property(u => u.Role).HasMaxLength(30).IsRequired();
        builder.HasOne(u => u.Employee)
               .WithMany()
               .HasForeignKey(u => u.EmployeeId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable(t =>
        {
            // Database-level guard: leave balance can never go below zero
            t.HasCheckConstraint("CK_Employees_LeaveBalanceDays_NonNegative", "[LeaveBalanceDays] >= 0");
        });

        builder.HasIndex(e => e.EmployeeCode).IsUnique();
        builder.HasIndex(e => e.Email).IsUnique();
        builder.Property(e => e.EmployeeCode).HasMaxLength(20).IsRequired();
        builder.Property(e => e.FirstName).HasMaxLength(60).IsRequired();
        builder.Property(e => e.LastName).HasMaxLength(60).IsRequired();
        builder.Property(e => e.Email).HasMaxLength(120).IsRequired();
        builder.Property(e => e.Department).HasMaxLength(80).IsRequired();
        builder.Property(e => e.JobTitle).HasMaxLength(80).IsRequired();
    }
}

public class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        // Business rule: prevent duplicate attendance for the same employee on the same date
        builder.HasIndex(a => new { a.EmployeeId, a.Date }).IsUnique();
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.Notes).HasMaxLength(250);
        builder.HasOne(a => a.Employee)
               .WithMany(e => e.AttendanceRecords)
               .HasForeignKey(a => a.EmployeeId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}

public class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        builder.ToTable(t =>
        {
            // Database-level guards: valid date range and positive day count
            t.HasCheckConstraint("CK_LeaveRequests_DateRange", "[EndDate] >= [StartDate]");
            t.HasCheckConstraint("CK_LeaveRequests_TotalDays_Positive", "[TotalDays] > 0");
        });

        builder.Property(l => l.LeaveType).HasConversion<string>().HasMaxLength(30);
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Reason).HasMaxLength(500).IsRequired();
        builder.Property(l => l.DecisionComment).HasMaxLength(300);
        builder.HasOne(l => l.Employee)
               .WithMany(e => e.LeaveRequests)
               .HasForeignKey(l => l.EmployeeId)
               .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(l => l.ReviewedByUser)
               .WithMany()
               .HasForeignKey(l => l.ReviewedByUserId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}
