using HRMS.Application.Common.Interfaces;
using HRMS.Domain.Constants;
using HRMS.Domain.Entities;
using HRMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task SeedAsync(HrmsDbContext db, IPasswordHasher passwordHasher)
    {
        await db.Database.EnsureCreatedAsync();

        if (await db.Users.AnyAsync())
            return;

        var today = DateTime.Today;

        // Seed 6 employees (including 1 low-balance employee for negative-balance testing and 1 inactive employee)
        var empHr = new Employee
        {
            EmployeeCode = "EMP-1001",
            FirstName = "Ananya",
            LastName = "Sen",
            Email = "hr@hrms.gmail",
            Department = "Human Resources",
            JobTitle = "HR Administrator",
            HireDate = today.AddYears(-3),
            LeaveBalanceDays = 18,
            IsActive = true
        };

        var empManager = new Employee
        {
            EmployeeCode = "EMP-1002",
            FirstName = "Rohan",
            LastName = "Mehta",
            Email = "manager@hrms.gmail",
            Department = "Engineering",
            JobTitle = "Engineering Manager",
            HireDate = today.AddYears(-2),
            LeaveBalanceDays = 16,
            IsActive = true
        };

        var empArjun = new Employee
        {
            EmployeeCode = "EMP-1003",
            FirstName = "Arjun",
            LastName = "Das",
            Email = "arjun.das@hrms.gmail",
            Department = "Engineering",
            JobTitle = "Software Developer",
            HireDate = today.AddMonths(-14),
            LeaveBalanceDays = 12,
            IsActive = true
        };

        var empPriya = new Employee
        {
            EmployeeCode = "EMP-1004",
            FirstName = "Priya",
            LastName = "Nair",
            Email = "priya@hrms.gmail",
            Department = "Product",
            JobTitle = "QA Analyst",
            HireDate = today.AddMonths(-10),
            LeaveBalanceDays = 15,
            IsActive = true
        };

        var empKabir = new Employee
        {
            EmployeeCode = "EMP-1005",
            FirstName = "Kabir",
            LastName = "Verma",
            Email = "kabir@hrms.gmail",
            Department = "Operations",
            JobTitle = "Operations Specialist",
            HireDate = today.AddMonths(-6),
            LeaveBalanceDays = 2, // Intentionally low to test negative-balance guard on approval
            IsActive = true
        };

        var empMeera = new Employee
        {
            EmployeeCode = "EMP-1006",
            FirstName = "Meera",
            LastName = "Iyer",
            Email = "meera@hrms.gmail",
            Department = "Design",
            JobTitle = "UX Designer",
            HireDate = today.AddYears(-1),
            LeaveBalanceDays = 10,
            IsActive = false // Inactive employee to verify active vs total dashboard counts
        };

        db.Employees.AddRange(empHr, empManager, empArjun, empPriya, empKabir, empMeera);
        await db.SaveChangesAsync();

        // Seed login accounts covering all 3 roles
        var hrUser = new User
        {
            Email = "hr@hrms.gmail",
            FullName = empHr.FullName,
            Role = UserRoles.HR,
            PasswordHash = passwordHasher.HashPassword("Admin@123"),
            EmployeeId = empHr.Id
        };

        var managerUser = new User
        {
            Email = "manager@hrms.gmail",
            FullName = empManager.FullName,
            Role = UserRoles.Manager,
            PasswordHash = passwordHasher.HashPassword("Manager@123"),
            EmployeeId = empManager.Id
        };

        var arjunUser = new User
        {
            Email = "arjun.das@hrms.gmail",
            FullName = empArjun.FullName,
            Role = UserRoles.Employee,
            PasswordHash = passwordHasher.HashPassword("Employee@123"),
            EmployeeId = empArjun.Id
        };

        var priyaUser = new User
        {
            Email = "priya@hrms.gmail",
            FullName = empPriya.FullName,
            Role = UserRoles.Employee,
            PasswordHash = passwordHasher.HashPassword("Employee@123"),
            EmployeeId = empPriya.Id
        };

        db.Users.AddRange(hrUser, managerUser, arjunUser, priyaUser);
        await db.SaveChangesAsync();

        // Seed 9 attendance records across Today, Yesterday, and 2 days ago
        db.AttendanceRecords.AddRange(
            new AttendanceRecord { EmployeeId = empHr.Id, Date = today, Status = AttendanceStatus.Present, Notes = "In office" },
            new AttendanceRecord { EmployeeId = empManager.Id, Date = today, Status = AttendanceStatus.Present, Notes = "Sprint planning" },
            new AttendanceRecord { EmployeeId = empArjun.Id, Date = today, Status = AttendanceStatus.Present, Notes = "Remote check-in" },
            new AttendanceRecord { EmployeeId = empPriya.Id, Date = today, Status = AttendanceStatus.Absent, Notes = "Reported unwell" },
            new AttendanceRecord { EmployeeId = empKabir.Id, Date = today, Status = AttendanceStatus.OnLeave, Notes = "Half-week travel" },
            new AttendanceRecord { EmployeeId = empArjun.Id, Date = today.AddDays(-1), Status = AttendanceStatus.Present, Notes = "API development" },
            new AttendanceRecord { EmployeeId = empPriya.Id, Date = today.AddDays(-1), Status = AttendanceStatus.Present, Notes = "Regression testing" },
            new AttendanceRecord { EmployeeId = empManager.Id, Date = today.AddDays(-1), Status = AttendanceStatus.Present },
            new AttendanceRecord { EmployeeId = empArjun.Id, Date = today.AddDays(-2), Status = AttendanceStatus.Present }
        );

        // Seed 5 leave requests covering every test scenario
        db.LeaveRequests.AddRange(
            // 1. Pending (Arjun, 3 days, bal 12) -> test Approve (12 -> 9)
            new LeaveRequest
            {
                EmployeeId = empArjun.Id,
                LeaveType = LeaveType.Annual,
                StartDate = today.AddDays(5),
                EndDate = today.AddDays(7),
                TotalDays = 3,
                Reason = "Family trip (ready to test approval)",
                Status = LeaveStatus.Pending
            },
            // 2. Pending (Priya, 2 days, bal 15) -> test Reject (balance must remain 15)
            new LeaveRequest
            {
                EmployeeId = empPriya.Id,
                LeaveType = LeaveType.Annual,
                StartDate = today.AddDays(10),
                EndDate = today.AddDays(11),
                TotalDays = 2,
                Reason = "Personal errand (ready to test rejection)",
                Status = LeaveStatus.Pending
            },
            // 3. Pending (Kabir, 4 days, bal 2) -> test negative balance guard (400 Bad Request)
            new LeaveRequest
            {
                EmployeeId = empKabir.Id,
                LeaveType = LeaveType.Annual,
                StartDate = today.AddDays(14),
                EndDate = today.AddDays(17),
                TotalDays = 4,
                Reason = "Extended leave exceeding current balance (test guard)",
                Status = LeaveStatus.Pending
            },
            // 4. Approved (Arjun, past 3 days) -> test double-approval guard (409 Conflict)
            new LeaveRequest
            {
                EmployeeId = empArjun.Id,
                LeaveType = LeaveType.Annual,
                StartDate = today.AddDays(-14),
                EndDate = today.AddDays(-12),
                TotalDays = 3,
                Reason = "Short vacation",
                Status = LeaveStatus.Approved,
                DecisionComment = "Approved — coverage confirmed.",
                ReviewedByUserId = managerUser.Id,
                ReviewedAtUtc = DateTime.UtcNow.AddDays(-16)
            },
            // 5. Rejected (Kabir, past 2 days) -> historical rejection example
            new LeaveRequest
            {
                EmployeeId = empKabir.Id,
                LeaveType = LeaveType.Annual,
                StartDate = today.AddDays(-6),
                EndDate = today.AddDays(-5),
                TotalDays = 2,
                Reason = "Requested during peak audit",
                Status = LeaveStatus.Rejected,
                DecisionComment = "Cannot approve during monthly closing.",
                ReviewedByUserId = hrUser.Id,
                ReviewedAtUtc = DateTime.UtcNow.AddDays(-7)
            }
        );

        await db.SaveChangesAsync();
    }
}
