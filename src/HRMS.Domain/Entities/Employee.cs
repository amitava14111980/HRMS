using HRMS.Domain.Common;
using HRMS.Domain.Exceptions;

namespace HRMS.Domain.Entities;

public class Employee : BaseEntity
{
    public string EmployeeCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public DateTime HireDate { get; set; }
    public int LeaveBalanceDays { get; set; } = 15;
    public bool IsActive { get; set; } = true;

    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
    public ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();

    public string FullName => $"{FirstName} {LastName}".Trim();

    public void DeductLeaveBalance(int days)
    {
        if (days <= 0)
            throw new BusinessRuleException("Leave deduction must be greater than zero days.");

        if (LeaveBalanceDays < days)
            throw new BusinessRuleException(
                $"Insufficient leave balance. {FullName} has {LeaveBalanceDays} day(s) available, but requested {days} day(s).");

        LeaveBalanceDays -= days;
    }
}
