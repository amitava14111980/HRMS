using HRMS.Application.Common.Interfaces;
using HRMS.Application.DTOs;
using HRMS.Domain.Constants;
using HRMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Application.Services;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
}

public class DashboardService : IDashboardService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public DashboardService(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var isEmployeeOnly = _currentUser.IsInRole(UserRoles.Employee);
        var employeeId = _currentUser.EmployeeId;

        int? myLeaveBalance = null;
        var myPendingLeaves = 0;
        var myTodayStatus = "Not Marked";
        var myMonthPresent = 0;
        var myMonthTotal = 0;

        if (employeeId.HasValue)
        {
            myLeaveBalance = await _db.Employees
                .Where(e => e.Id == employeeId.Value)
                .Select(e => (int?)e.LeaveBalanceDays)
                .FirstOrDefaultAsync(cancellationToken);

            myPendingLeaves = await _db.LeaveRequests
                .CountAsync(l => l.EmployeeId == employeeId.Value && l.Status == LeaveStatus.Pending, cancellationToken);

            var todayRecord = await _db.AttendanceRecords
                .AsNoTracking()
                .Where(a => a.EmployeeId == employeeId.Value && a.Date == today)
                .Select(a => (AttendanceStatus?)a.Status)
                .FirstOrDefaultAsync(cancellationToken);

            if (todayRecord.HasValue)
            {
                myTodayStatus = todayRecord.Value == AttendanceStatus.OnLeave
                    ? "On Leave"
                    : todayRecord.Value.ToString();
            }

            myMonthTotal = await _db.AttendanceRecords
                .CountAsync(a => a.EmployeeId == employeeId.Value && a.Date >= monthStart && a.Date < monthEnd, cancellationToken);

            myMonthPresent = await _db.AttendanceRecords
                .CountAsync(a => a.EmployeeId == employeeId.Value && a.Date >= monthStart && a.Date < monthEnd && a.Status == AttendanceStatus.Present, cancellationToken);
        }

        // Security rule: Employees only ever receive their own data — never company-wide counts
        if (isEmployeeOnly)
        {
            var myTotalEmployees = employeeId.HasValue
                ? await _db.Employees.CountAsync(e => e.Id == employeeId.Value, cancellationToken)
                : 0;
            var myActiveEmployees = employeeId.HasValue
                ? await _db.Employees.CountAsync(e => e.Id == employeeId.Value && e.IsActive, cancellationToken)
                : 0;
            var myAttendanceTodayTotal = myTodayStatus == "Not Marked" ? 0 : 1;
            var myPresentToday = myTodayStatus == "Present" ? 1 : 0;

            return new DashboardSummaryDto
            {
                TotalEmployees = myTotalEmployees,
                ActiveEmployees = myActiveEmployees,
                AttendanceTodayTotal = myAttendanceTodayTotal,
                PresentToday = myPresentToday,
                PendingLeaveRequests = myPendingLeaves,
                MyLeaveBalanceDays = myLeaveBalance,
                MyPendingLeaveRequests = myPendingLeaves,
                MyTodayAttendanceStatus = myTodayStatus,
                MyMonthPresentDays = myMonthPresent,
                MyMonthTotalAttendanceDays = myMonthTotal,
                TodayDate = today.ToString("yyyy-MM-dd")
            };
        }

        // HR and Manager see full organization-wide summary
        var totalEmployees = await _db.Employees.CountAsync(cancellationToken);
        var activeEmployees = await _db.Employees.CountAsync(e => e.IsActive, cancellationToken);
        var attendanceTodayTotal = await _db.AttendanceRecords.CountAsync(a => a.Date == today, cancellationToken);
        var presentToday = await _db.AttendanceRecords.CountAsync(
            a => a.Date == today && a.Status == AttendanceStatus.Present, cancellationToken);
        var pendingLeaves = await _db.LeaveRequests.CountAsync(
            l => l.Status == LeaveStatus.Pending, cancellationToken);

        return new DashboardSummaryDto
        {
            TotalEmployees = totalEmployees,
            ActiveEmployees = activeEmployees,
            AttendanceTodayTotal = attendanceTodayTotal,
            PresentToday = presentToday,
            PendingLeaveRequests = pendingLeaves,
            MyLeaveBalanceDays = myLeaveBalance,
            MyPendingLeaveRequests = myPendingLeaves,
            MyTodayAttendanceStatus = myTodayStatus,
            MyMonthPresentDays = myMonthPresent,
            MyMonthTotalAttendanceDays = myMonthTotal,
            TodayDate = today.ToString("yyyy-MM-dd")
        };
    }
}
