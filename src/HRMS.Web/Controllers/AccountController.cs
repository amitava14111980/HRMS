using System.Security.Claims;
using HRMS.Web.Models;
using HRMS.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Web.Controllers;

public class AccountController : Controller
{
    private readonly HrmsApiClient _api;

    public AccountController(HrmsApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true && !string.IsNullOrEmpty(HttpContext.Session.GetString(HrmsApiClient.SessionTokenKey)))
            return RedirectToAction("Index", "Home");

        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _api.LoginAsync(model.Email, model.Password);
        if (!result.Success || result.Data is null)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Login failed.");
            return View(model);
        }

        // Store JWT securely in server-side Session
        HttpContext.Session.SetString(HrmsApiClient.SessionTokenKey, result.Data.Token);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, result.Data.User.Id.ToString()),
            new(ClaimTypes.Name, result.Data.User.FullName),
            new(ClaimTypes.Email, result.Data.User.Email),
            new(ClaimTypes.Role, result.Data.User.Role)
        };

        if (result.Data.User.EmployeeId.HasValue)
            claims.Add(new("employeeId", result.Data.User.EmployeeId.Value.ToString()));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = false });

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Logout()
    {
        await _api.LogoutAllAsync();
        HttpContext.Session.Clear();
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
        Response.Headers["Pragma"] = "no-cache";
        Response.Headers["Expires"] = "0";

        TempData["Success"] = "You have been safely signed out from all sessions.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();
}
