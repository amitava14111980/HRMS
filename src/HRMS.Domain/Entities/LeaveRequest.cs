using HRMS.Domain.Common;
using HRMS.Domain.Enums;
using HRMS.Domain.Exceptions;

namespace HRMS.Domain.Entities;

public class LeaveRequest : BaseEntity
{
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public LeaveType LeaveType { get; set; } = LeaveType.Annual;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int TotalDays { get; set; }
    public string Reason { get; set; } = string.Empty;
    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
    public string? DecisionComment { get; set; }
    public int? ReviewedByUserId { get; set; }
    public User? ReviewedByUser { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }

    public static LeaveRequest Create(int employeeId, LeaveType leaveType, DateTime startDate, DateTime endDate, string reason)
    {
        var normalizedStart = startDate.Date;
        var normalizedEnd = endDate.Date;

        if (normalizedEnd < normalizedStart)
            throw new BusinessRuleException("End date must be on or after the start date.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessRuleException("Reason is required.");

        var totalDays = (normalizedEnd - normalizedStart).Days + 1;

        return new LeaveRequest
        {
            EmployeeId = employeeId,
            LeaveType = leaveType,
            StartDate = normalizedStart,
            EndDate = normalizedEnd,
            TotalDays = totalDays,
            Reason = reason.Trim(),
            Status = LeaveStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Approve(int? reviewerUserId, string? comment)
    {
        if (Status != LeaveStatus.Pending)
            throw new ConflictException($"Leave request #{Id} is already {Status} and cannot be approved again.");

        // Enforce non-negative balance invariant through the Employee aggregate
        Employee.DeductLeaveBalance(TotalDays);

        Status = LeaveStatus.Approved;
        DecisionComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        ReviewedByUserId = reviewerUserId;
        ReviewedAtUtc = DateTime.UtcNow;
    }

    public void Reject(int? reviewerUserId, string? comment)
    {
        if (Status != LeaveStatus.Pending)
            throw new ConflictException($"Leave request #{Id} is already {Status} and cannot be rejected.");

        // Rejected requests never reduce leave balance
        Status = LeaveStatus.Rejected;
        DecisionComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        ReviewedByUserId = reviewerUserId;
        ReviewedAtUtc = DateTime.UtcNow;
    }
}
