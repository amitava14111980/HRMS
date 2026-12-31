using System.ComponentModel.DataAnnotations;

namespace HRMS.Web.Models;

public class ApiResult<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public int StatusCode { get; set; }
    public string? ErrorMessage { get; set; }
}

public class ApiErrorPayload
{
    public string? Message { get; set; }
    public string? Title { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }
}

public class LoginResponseModel
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public UserSummaryModel User { get; set; } = new();
}

public class UserSummaryModel
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? EmployeeId { get; set; }
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Please enter your email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address (for example, name@company.com).")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your password.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;
}

public class DashboardSummaryViewModel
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

public class EmployeeViewModel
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

public class EmployeeFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Please enter an employee code (for example, EMP-1007).")]
    [MaxLength(20, ErrorMessage = "Employee code cannot be longer than 20 characters.")]
    [Display(Name = "Employee Code")]
    public string EmployeeCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the employee's first name.")]
    [MaxLength(60, ErrorMessage = "First name cannot be longer than 60 characters.")]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the employee's last name.")]
    [MaxLength(60, ErrorMessage = "Last name cannot be longer than 60 characters.")]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the employee's email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address (for example, name@company.com).")]
    [MaxLength(120, ErrorMessage = "Email address cannot be longer than 120 characters.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a department.")]
    [MaxLength(80, ErrorMessage = "Department name cannot be longer than 80 characters.")]
    [Display(Name = "Department")]
    public string Department { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a job title.")]
    [MaxLength(80, ErrorMessage = "Job title cannot be longer than 80 characters.")]
    [Display(Name = "Job Title")]
    public string JobTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a hire date.")]
    [DataType(DataType.Date)]
    [Display(Name = "Hire Date")]
    public DateTime HireDate { get; set; } = DateTime.Today;

    [Range(0, 365, ErrorMessage = "Leave balance must be between 0 and 365 days.")]
    [Display(Name = "Leave Balance (Days)")]
    public int LeaveBalanceDays { get; set; } = 15;

    [Display(Name = "Active Employee")]
    public bool IsActive { get; set; } = true;
}

public class AttendanceItemViewModel
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class AttendancePageViewModel
{
    public List<AttendanceItemViewModel> Records { get; set; } = new();
    public List<EmployeeViewModel> Employees { get; set; } = new();
    public string? FilterDate { get; set; }

    [Required(ErrorMessage = "Please select an employee.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid employee.")]
    [Display(Name = "Employee")]
    public int NewEmployeeId { get; set; }

    [Required(ErrorMessage = "Please select an attendance date.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date")]
    public DateTime NewDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Please select an attendance status.")]
    [Display(Name = "Status")]
    public string NewStatus { get; set; } = "Present";

    [MaxLength(250, ErrorMessage = "Notes cannot be longer than 250 characters.")]
    [Display(Name = "Notes")]
    public string? NewNotes { get; set; }
}

public class EditAttendanceViewModel
{
    public int Id { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select an attendance status.")]
    [Display(Name = "Status")]
    public string Status { get; set; } = "Present";

    [MaxLength(250, ErrorMessage = "Notes cannot be longer than 250 characters.")]
    [Display(Name = "Notes")]
    public string? Notes { get; set; }
}

public class LeaveRequestItemViewModel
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
}

public class LeavesPageViewModel : IValidatableObject
{
    public List<LeaveRequestItemViewModel> Requests { get; set; } = new();
    public List<EmployeeViewModel> Employees { get; set; } = new();
    public string? FilterStatus { get; set; }

    [Display(Name = "Employee")]
    public int? EmployeeId { get; set; }

    [Required(ErrorMessage = "Please select a leave type.")]
    [Display(Name = "Leave Type")]
    public string LeaveType { get; set; } = "Annual";

    [Required(ErrorMessage = "Please select a start date.")]
    [DataType(DataType.Date)]
    [Display(Name = "Start Date")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Please select an end date.")]
    [DataType(DataType.Date)]
    [Display(Name = "End Date")]
    public DateTime EndDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Please enter a brief reason for your leave request.")]
    [MaxLength(500, ErrorMessage = "Reason cannot be longer than 500 characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate.Date < StartDate.Date)
        {
            yield return new ValidationResult(
                "End date must be on or after the start date.",
                new[] { nameof(EndDate) });
        }

        if (string.IsNullOrWhiteSpace(Reason))
        {
            yield return new ValidationResult(
                "Please enter a brief reason for your leave request.",
                new[] { nameof(Reason) });
        }
    }
}