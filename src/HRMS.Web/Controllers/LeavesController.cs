using HRMS.Web.Models;
using HRMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Web.Controllers;

[Authorize]
public class LeavesController : Controller
{
    private readonly HrmsApiClient _api;

    public LeavesController(HrmsApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index(string? status)
    {
        var leaveResult = await _api.GetLeaveRequestsAsync(status);
        if (!leaveResult.Success)
        {
            if (leaveResult.StatusCode == 401)
                return RedirectToAction("Login", "Account");

            TempData["Error"] = leaveResult.ErrorMessage;
        }

        var empResult = await _api.GetEmployeesAsync();
        int? currentEmpId = int.TryParse(User.FindFirst("employeeId")?.Value, out var parsed) ? parsed : null;

        var vm = new LeavesPageViewModel
        {
            Requests = leaveResult.Data ?? new List<LeaveRequestItemViewModel>(),
            Employees = empResult.Data ?? new List<EmployeeViewModel>(),
            FilterStatus = status,
            EmployeeId = currentEmpId,
            StartDate = DateTime.Today,
            EndDate = DateTime.Today
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply(int? employeeId, string leaveType, DateTime startDate, DateTime endDate, string reason)
    {
        var result = await _api.CreateLeaveRequestAsync(employeeId, leaveType, startDate, endDate, reason);
        if (!result.Success)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Leave request submitted successfully.";

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "HR,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? decisionComment)
    {
        var result = await _api.ApproveLeaveAsync(id, decisionComment);
        if (!result.Success)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Leave request approved and leave balance updated.";

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "HR,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? decisionComment)
    {
        var result = await _api.RejectLeaveAsync(id, decisionComment);
        if (!result.Success)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Leave request rejected. Leave balance was not reduced.";

        return RedirectToAction(nameof(Index));
    }
}
