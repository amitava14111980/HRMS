using HRMS.Web.Models;
using HRMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Web.Controllers;

[Authorize]
public class EmployeesController : Controller
{
    private readonly HrmsApiClient _api;

    public EmployeesController(HrmsApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var result = await _api.GetEmployeesAsync(search);
        if (!result.Success)
        {
            if (result.StatusCode == 401)
                return RedirectToAction("Login", "Account");

            TempData["Error"] = result.ErrorMessage;
            return View(new List<EmployeeViewModel>());
        }

        ViewBag.Search = search;
        return View(result.Data ?? new List<EmployeeViewModel>());
    }

    [Authorize(Roles = "HR")]
    [HttpGet]
    public IActionResult Create()
    {
        return View("Form", new EmployeeFormViewModel());
    }

    [Authorize(Roles = "HR")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EmployeeFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await _api.CreateEmployeeAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Failed to create employee.");
            return View("Form", model);
        }

        TempData["Success"] = $"Employee {result.Data?.FullName} created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "HR")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _api.GetEmployeeByIdAsync(id);
        if (!result.Success || result.Data is null)
        {
            TempData["Error"] = result.ErrorMessage ?? "Employee not found.";
            return RedirectToAction(nameof(Index));
        }

        var e = result.Data;
        var model = new EmployeeFormViewModel
        {
            Id = e.Id,
            EmployeeCode = e.EmployeeCode,
            FirstName = e.FirstName,
            LastName = e.LastName,
            Email = e.Email,
            Department = e.Department,
            JobTitle = e.JobTitle,
            HireDate = DateTime.TryParse(e.HireDate, out var dt) ? dt : DateTime.Today,
            LeaveBalanceDays = e.LeaveBalanceDays,
            IsActive = e.IsActive
        };

        return View("Form", model);
    }

    [Authorize(Roles = "HR")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EmployeeFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await _api.UpdateEmployeeAsync(id, model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Failed to update employee.");
            return View("Form", model);
        }

        TempData["Success"] = $"Employee {result.Data?.FullName} updated successfully.";
        return RedirectToAction(nameof(Index));
    }
}
