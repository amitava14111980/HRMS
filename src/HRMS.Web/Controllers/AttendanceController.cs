using HRMS.Web.Models;
using HRMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Web.Controllers;

[Authorize]
public class AttendanceController : Controller
{
    private readonly HrmsApiClient _api;

    public AttendanceController(HrmsApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index(string? date)
    {
        var attResult = await _api.GetAttendanceAsync(date);
        if (!attResult.Success)
        {
            if (attResult.StatusCode == 401)
                return RedirectToAction("Login", "Account");

            TempData["Error"] = attResult.ErrorMessage;
        }

        var empResult = await _api.GetEmployeesAsync();

        var vm = new AttendancePageViewModel
        {
            Records = attResult.Data ?? new List<AttendanceItemViewModel>(),
            Employees = empResult.Data ?? new List<EmployeeViewModel>(),
            FilterDate = date,
            NewDate = DateTime.Today
        };

        return View(vm);
    }

    [Authorize(Roles = "HR,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int newEmployeeId, DateTime newDate, string newStatus, string? newNotes)
    {
        var result = await _api.CreateAttendanceAsync(newEmployeeId, newDate, newStatus, newNotes);
        if (!result.Success)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Attendance recorded successfully.";

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "HR,Manager")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id, string employeeName, string date, string status, string? notes)
    {
        // Keep model grounded from API list when needed
        if (string.IsNullOrWhiteSpace(employeeName))
        {
            var list = await _api.GetAttendanceAsync();
            var match = list.Data?.FirstOrDefault(a => a.Id == id);
            if (match is null)
            {
                TempData["Error"] = "Attendance record not found.";
                return RedirectToAction(nameof(Index));
            }
            employeeName = match.EmployeeName;
            date = match.Date;
            status = match.Status;
            notes = match.Notes;
        }

        return View(new EditAttendanceViewModel
        {
            Id = id,
            EmployeeName = employeeName,
            Date = date,
            Status = status,
            Notes = notes
        });
    }

    [Authorize(Roles = "HR,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditAttendanceViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _api.UpdateAttendanceAsync(model.Id, model.Status, model.Notes);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Failed to update attendance.");
            return View(model);
        }

        TempData["Success"] = "Attendance updated successfully.";
        return RedirectToAction(nameof(Index));
    }
}
