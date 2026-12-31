using HRMS.Application.Common.Interfaces;
using HRMS.Application.DTOs;
using HRMS.Domain.Constants;
using HRMS.Domain.Entities;
using HRMS.Domain.Enums;
using HRMS.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Application.Services;

public interface ILeaveRequestService
{
    Task<IReadOnlyList<LeaveRequestDto>> GetAllAsync(string? status, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> CreateAsync(CreateLeaveRequest request, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> ApproveAsync(int id, ReviewLeaveRequest? body, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> RejectAsync(int id, ReviewLeaveRequest? body, CancellationToken cancellationToken = default);
}

public class LeaveRequestService : ILeaveRequestService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public LeaveRequestService(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<LeaveRequestDto>> GetAllAsync(string? status, CancellationToken cancellationToken = default)
    {
        var query = _db.LeaveRequests
            .AsNoTracking()
            .Include(l => l.Employee)
            .Include(l => l.ReviewedByUser)
            .AsQueryable();

        if (_currentUser.IsInRole(UserRoles.Employee))
        {
            if (!_currentUser.EmployeeId.HasValue)
                return Array.Empty<LeaveRequestDto>();

            var ownId = _currentUser.EmployeeId.Value;
            query = query.Where(l => l.EmployeeId == ownId);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<LeaveStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(l => l.Status == parsedStatus);
        }

        var rows = await query
            .OrderByDescending(l => l.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return rows.Select(ToDto).ToList();
    }

    public async Task<LeaveRequestDto> CreateAsync(CreateLeaveRequest request, CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<LeaveType>(request.LeaveType, true, out var leaveType))
            throw new BusinessRuleException("Invalid leave type. Supported type in this simplified scope: Annual.");

        int targetEmployeeId;
        if (_currentUser.IsInRole(UserRoles.Employee))
        {
            targetEmployeeId = _currentUser.EmployeeId
                ?? throw new BusinessRuleException("Your account is not linked to an employee record.");
        }
        else if (request.EmployeeId.HasValue && request.EmployeeId.Value > 0)
        {
            targetEmployeeId = request.EmployeeId.Value;
        }
        else
        {
            targetEmployeeId = _currentUser.EmployeeId
                ?? throw new BusinessRuleException("Please select an employee for this leave request.");
        }

        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == targetEmployeeId, cancellationToken)
            ?? throw new NotFoundException($"Employee #{targetEmployeeId} was not found.");

        var leaveRequest = LeaveRequest.Create(
            employee.Id,
            leaveType,
            request.StartDate,
            request.EndDate,
            request.Reason);

        _db.LeaveRequests.Add(leaveRequest);
        await _db.SaveChangesAsync(cancellationToken);

        leaveRequest.Employee = employee;
        return ToDto(leaveRequest);
    }

    public Task<LeaveRequestDto> ApproveAsync(int id, ReviewLeaveRequest? body, CancellationToken cancellationToken = default)
    {
        return _db.ExecuteInTransactionAsync(async ct =>
        {
            var leaveRequest = await _db.LeaveRequests
                .Include(l => l.Employee)
                .Include(l => l.ReviewedByUser)
                .FirstOrDefaultAsync(l => l.Id == id, ct)
                ?? throw new NotFoundException($"Leave request #{id} was not found.");

            leaveRequest.Approve(_currentUser.UserId, body?.DecisionComment);
            await _db.SaveChangesAsync(ct);

            if (_currentUser.UserId.HasValue)
            {
                leaveRequest.ReviewedByUser = await _db.Users
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == _currentUser.UserId.Value, ct);
            }

            return ToDto(leaveRequest);
        }, cancellationToken);
    }

    public async Task<LeaveRequestDto> RejectAsync(int id, ReviewLeaveRequest? body, CancellationToken cancellationToken = default)
    {
        var leaveRequest = await _db.LeaveRequests
            .Include(l => l.Employee)
            .Include(l => l.ReviewedByUser)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Leave request #{id} was not found.");

        leaveRequest.Reject(_currentUser.UserId, body?.DecisionComment);
        await _db.SaveChangesAsync(cancellationToken);

        if (_currentUser.UserId.HasValue)
        {
            leaveRequest.ReviewedByUser = await _db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == _currentUser.UserId.Value, cancellationToken);
        }

        return ToDto(leaveRequest);
    }

    private static LeaveRequestDto ToDto(LeaveRequest l) => new()
    {
        Id = l.Id,
        EmployeeId = l.EmployeeId,
        EmployeeCode = l.Employee.EmployeeCode,
        EmployeeName = l.Employee.FullName,
        EmployeeLeaveBalanceDays = l.Employee.LeaveBalanceDays,
        LeaveType = l.LeaveType.ToString(),
        StartDate = l.StartDate.ToString("yyyy-MM-dd"),
        EndDate = l.EndDate.ToString("yyyy-MM-dd"),
        TotalDays = l.TotalDays,
        Reason = l.Reason,
        Status = l.Status.ToString(),
        DecisionComment = l.DecisionComment,
        ReviewedByName = l.ReviewedByUser?.FullName,
        ReviewedAtUtc = l.ReviewedAtUtc,
        CreatedAtUtc = l.CreatedAtUtc
    };
}
