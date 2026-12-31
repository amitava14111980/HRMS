using HRMS.Application.Common.Interfaces;
using HRMS.Application.DTOs;
using HRMS.Domain.Constants;
using HRMS.Domain.Entities;
using HRMS.Domain.Enums;
using HRMS.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Application.Services;

public interface IAttendanceService
{
    Task<IReadOnlyList<AttendanceDto>> GetAllAsync(int? employeeId, DateTime? date, CancellationToken cancellationToken = default);
    Task<AttendanceDto> CreateAsync(CreateAttendanceRequest request, CancellationToken cancellationToken = default);
    Task<AttendanceDto> UpdateAsync(int id, UpdateAttendanceRequest request, CancellationToken cancellationToken = default);
}

public class AttendanceService : IAttendanceService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public AttendanceService(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<AttendanceDto>> GetAllAsync(int? employeeId, DateTime? date, CancellationToken cancellationToken = default)
    {
        var query = _db.AttendanceRecords
            .AsNoTracking()
            .Include(a => a.Employee)
            .AsQueryable();

        if (_currentUser.IsInRole(UserRoles.Employee))
        {
            if (!_currentUser.EmployeeId.HasValue)
                return Array.Empty<AttendanceDto>();

            var ownId = _currentUser.EmployeeId.Value;
            query = query.Where(a => a.EmployeeId == ownId);
        }
        else if (employeeId.HasValue)
        {
            query = query.Where(a => a.EmployeeId == employeeId.Value);
        }

        if (date.HasValue)
        {
            var targetDate = date.Value.Date;
            query = query.Where(a => a.Date == targetDate);
        }

        var rows = await query
            .OrderByDescending(a => a.Date)
            .ThenBy(a => a.Employee.EmployeeCode)
            .ToListAsync(cancellationToken);

        return rows.Select(ToDto).ToList();
    }

    public async Task<AttendanceDto> CreateAsync(CreateAttendanceRequest request, CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<AttendanceStatus>(request.Status, true, out var status))
            throw new BusinessRuleException("Invalid attendance status. Allowed values: Present, Absent, OnLeave.");

        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken)
            ?? throw new NotFoundException($"Employee #{request.EmployeeId} was not found.");

        var normalizedDate = request.Date.Date;

        var duplicateExists = await _db.AttendanceRecords
            .AnyAsync(a => a.EmployeeId == request.EmployeeId && a.Date == normalizedDate, cancellationToken);

        if (duplicateExists)
            throw new ConflictException(
                $"Attendance for {employee.FullName} on {normalizedDate:yyyy-MM-dd} already exists. Please update the existing entry instead.");

        var record = new AttendanceRecord
        {
            EmployeeId = request.EmployeeId,
            Date = normalizedDate,
            Status = status,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            UpdatedAtUtc = DateTime.UtcNow
        };

        _db.AttendanceRecords.Add(record);
        await _db.SaveChangesAsync(cancellationToken);

        record.Employee = employee;
        return ToDto(record);
    }

    public async Task<AttendanceDto> UpdateAsync(int id, UpdateAttendanceRequest request, CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<AttendanceStatus>(request.Status, true, out var status))
            throw new BusinessRuleException("Invalid attendance status. Allowed values: Present, Absent, OnLeave.");

        var record = await _db.AttendanceRecords
            .Include(a => a.Employee)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Attendance record #{id} was not found.");

        record.Status = status;
        record.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        record.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return ToDto(record);
    }

    private static AttendanceDto ToDto(AttendanceRecord a) => new()
    {
        Id = a.Id,
        EmployeeId = a.EmployeeId,
        EmployeeCode = a.Employee.EmployeeCode,
        EmployeeName = a.Employee.FullName,
        Department = a.Employee.Department,
        Date = a.Date.ToString("yyyy-MM-dd"),
        Status = a.Status.ToString(),
        Notes = a.Notes,
        UpdatedAtUtc = a.UpdatedAtUtc
    };
}
