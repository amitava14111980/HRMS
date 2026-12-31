using HRMS.Web.Models;
using HRMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly HrmsApiClient _api;

    public HomeController(HrmsApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index()
    {
        var result = await _api.GetDashboardSummaryAsync();
        if (!result.Success)
        {
            if (result.StatusCode == 401)
                return RedirectToAction("Login", "Account");

            TempData["Error"] = result.ErrorMessage;
            return View(new DashboardSummaryViewModel());
        }

        return View(result.Data ?? new DashboardSummaryViewModel());
    }

    [AllowAnonymous]
    public IActionResult Error()
    {
        TempData["Error"] = "An unexpected error occurred while processing your request.";
        return RedirectToAction(nameof(Index));
    }
}
