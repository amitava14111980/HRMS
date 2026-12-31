using System.ComponentModel.DataAnnotations;

namespace HRMS.Application.DTOs;

public class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public UserSummaryDto User { get; set; } = null!;
}

public class UserSummaryDto
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? EmployeeId { get; set; }
}

public class EmployeeDto
{
    public int Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string HireDate { get; set; } = string.Empty;
    public int LeaveBalanceDays { get; set; }
    public bool IsActive { get; set; }
}

public class CreateEmployeeRequest
{
    [Required, MaxLength(20)]
    public string EmployeeCode { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string Department { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string JobTitle { get; set; } = string.Empty;

    [Required]
    public DateTime HireDate { get; set; }

    [Range(0, 365)]
    public int LeaveBalanceDays { get; set; } = 15;

    public bool IsActive { get; set; } = true;
}

public class UpdateEmployeeRequest
{
    [Required, MaxLength(60)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string Department { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string JobTitle { get; set; } = string.Empty;

    [Required]
    public DateTime HireDate { get; set; }

    [Range(0, 365)]
    public int LeaveBalanceDays { get; set; }

    public bool IsActive { get; set; } = true;
}

public class AttendanceDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public class CreateAttendanceRequest
{
    [Required, Range(1, int.MaxValue)]
    public int EmployeeId { get; set; }

    [Required]
    public DateTime Date { get; set; }

    [Required]
    public string Status { get; set; } = "Present";

    [MaxLength(250)]
    public string? Notes { get; set; }
}

public class UpdateAttendanceRequest
{
    [Required]
    public string Status { get; set; } = "Present";

    [MaxLength(250)]
    public string? Notes { get; set; }
}

public class LeaveRequestDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public int EmployeeLeaveBalanceDays { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;
    public int TotalDays { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? DecisionComment { get; set; }
    public string? ReviewedByName { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class CreateLeaveRequest
{
    public int? EmployeeId { get; set; }

    [Required]
    public string LeaveType { get; set; } = "Annual";

    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }

    [Required, MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

public class ReviewLeaveRequest
{
    [MaxLength(300)]
    public string? DecisionComment { get; set; }
}

public class DashboardSummaryDto
{
    public int TotalEmployees { get; set; }
    public int ActiveEmployees { get; set; }
    public int AttendanceTodayTotal { get; set; }
    public int PresentToday { get; set; }
    public int PendingLeaveRequests { get; set; }
    public int? MyLeaveBalanceDays { get; set; }
    public int MyPendingLeaveRequests { get; set; }
    public string MyTodayAttendanceStatus { get; set; } = "Not Marked";
    public int MyMonthPresentDays { get; set; }
    public int MyMonthTotalAttendanceDays { get; set; }
    public string TodayDate { get; set; } = string.Empty;
}
