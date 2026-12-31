using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HRMS.Web.Models;

namespace HRMS.Web.Services;

/// <summary>
/// Typed HTTP client for HRMS.Web that consumes the decoupled HRMS.Api Web API.
/// Attaches the JWT token stored server-side in ASP.NET Core Session.
/// </summary>
public class HrmsApiClient
{
    public const string SessionTokenKey = "HRMS_JWT_TOKEN";

    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public HrmsApiClient(HttpClient http, IHttpContextAccessor httpContextAccessor)
    {
        _http = http;
        _httpContextAccessor = httpContextAccessor;
    }

    private void AttachBearerToken()
    {
        var token = _httpContextAccessor.HttpContext?.Session.GetString(SessionTokenKey);
        _http.DefaultRequestHeaders.Authorization = !string.IsNullOrWhiteSpace(token)
            ? new AuthenticationHeaderValue("Bearer", token)
            : null;
    }

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, object? body = null, bool requireAuth = true)
    {
        if (requireAuth)
            AttachBearerToken();
        else
            _http.DefaultRequestHeaders.Authorization = null;

        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            return new ApiResult<T>
            {
                Success = false,
                StatusCode = 503,
                ErrorMessage = "Cannot connect to HRMS.Api. Ensure the backend API is running on http://localhost:5080."
            };
        }

        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
            return new ApiResult<T>
            {
                Success = true,
                StatusCode = (int)response.StatusCode,
                Data = data
            };
        }

        var errorMessage = await ExtractErrorMessageAsync(response);
        return new ApiResult<T>
        {
            Success = false,
            StatusCode = (int)response.StatusCode,
            ErrorMessage = errorMessage
        };
    }

    private static async Task<string> ExtractErrorMessageAsync(HttpResponseMessage response)
    {
        try
        {
            var payload = await response.Content.ReadFromJsonAsync<ApiErrorPayload>(JsonOptions);
            if (!string.IsNullOrWhiteSpace(payload?.Message))
                return payload.Message;

            if (payload?.Errors is not null && payload.Errors.Count > 0)
                return string.Join(" ", payload.Errors.SelectMany(kv => kv.Value));

            if (!string.IsNullOrWhiteSpace(payload?.Title))
                return payload.Title;
        }
        catch
        {
            // Fallback below
        }

        return (int)response.StatusCode switch
        {
            401 => "Invalid credentials or session expired. Please sign in again.",
            403 => "You do not have permission to perform this action.",
            404 => "The requested record was not found.",
            _ => $"Request failed with HTTP {(int)response.StatusCode}."
        };
    }

    // Auth
    public Task<ApiResult<LoginResponseModel>> LoginAsync(string email, string password)
        => SendAsync<LoginResponseModel>(HttpMethod.Post, "api/auth/login", new { email, password }, requireAuth: false);

    // Logout All from all devices (invalidate all JWT tokens for the user)
    public Task<ApiResult<object>> LogoutAllAsync()
    => SendAsync<object>(HttpMethod.Post, "api/auth/logout-all");

    // Dashboard
    public Task<ApiResult<DashboardSummaryViewModel>> GetDashboardSummaryAsync()
        => SendAsync<DashboardSummaryViewModel>(HttpMethod.Get, "api/dashboard/summary");

    // Employees
    public Task<ApiResult<List<EmployeeViewModel>>> GetEmployeesAsync(string? search = null)
    {
        var url = string.IsNullOrWhiteSpace(search)
            ? "api/employees"
            : $"api/employees?search={Uri.EscapeDataString(search.Trim())}";
        return SendAsync<List<EmployeeViewModel>>(HttpMethod.Get, url);
    }

    public Task<ApiResult<EmployeeViewModel>> GetEmployeeByIdAsync(int id)
        => SendAsync<EmployeeViewModel>(HttpMethod.Get, $"api/employees/{id}");

    public Task<ApiResult<EmployeeViewModel>> CreateEmployeeAsync(EmployeeFormViewModel model)
        => SendAsync<EmployeeViewModel>(HttpMethod.Post, "api/employees", new
        {
            employeeCode = model.EmployeeCode,
            firstName = model.FirstName,
            lastName = model.LastName,
            email = model.Email,
            department = model.Department,
            jobTitle = model.JobTitle,
            hireDate = model.HireDate.ToString("yyyy-MM-dd"),
            leaveBalanceDays = model.LeaveBalanceDays,
            isActive = model.IsActive
        });

    public Task<ApiResult<EmployeeViewModel>> UpdateEmployeeAsync(int id, EmployeeFormViewModel model)
        => SendAsync<EmployeeViewModel>(HttpMethod.Put, $"api/employees/{id}", new
        {
            firstName = model.FirstName,
            lastName = model.LastName,
            email = model.Email,
            department = model.Department,
            jobTitle = model.JobTitle,
            hireDate = model.HireDate.ToString("yyyy-MM-dd"),
            leaveBalanceDays = model.LeaveBalanceDays,
            isActive = model.IsActive
        });

    // Attendance
    public Task<ApiResult<List<AttendanceItemViewModel>>> GetAttendanceAsync(string? date = null)
    {
        var url = string.IsNullOrWhiteSpace(date)
            ? "api/attendance"
            : $"api/attendance?date={Uri.EscapeDataString(date)}";
        return SendAsync<List<AttendanceItemViewModel>>(HttpMethod.Get, url);
    }

    public Task<ApiResult<AttendanceItemViewModel>> CreateAttendanceAsync(int employeeId, DateTime date, string status, string? notes)
        => SendAsync<AttendanceItemViewModel>(HttpMethod.Post, "api/attendance", new
        {
            employeeId,
            date = date.ToString("yyyy-MM-dd"),
            status,
            notes
        });

    public Task<ApiResult<AttendanceItemViewModel>> UpdateAttendanceAsync(int id, string status, string? notes)
        => SendAsync<AttendanceItemViewModel>(HttpMethod.Put, $"api/attendance/{id}", new { status, notes });

    // Leaves
    public Task<ApiResult<List<LeaveRequestItemViewModel>>> GetLeaveRequestsAsync(string? status = null)
    {
        var url = string.IsNullOrWhiteSpace(status)
            ? "api/leaverequests"
            : $"api/leaverequests?status={Uri.EscapeDataString(status)}";
        return SendAsync<List<LeaveRequestItemViewModel>>(HttpMethod.Get, url);
    }

    public Task<ApiResult<LeaveRequestItemViewModel>> CreateLeaveRequestAsync(int? employeeId, string leaveType, DateTime startDate, DateTime endDate, string reason)
        => SendAsync<LeaveRequestItemViewModel>(HttpMethod.Post, "api/leaverequests", new
        {
            employeeId,
            leaveType,
            startDate = startDate.ToString("yyyy-MM-dd"),
            endDate = endDate.ToString("yyyy-MM-dd"),
            reason
        });

    public Task<ApiResult<LeaveRequestItemViewModel>> ApproveLeaveAsync(int id, string? decisionComment)
        => SendAsync<LeaveRequestItemViewModel>(HttpMethod.Post, $"api/leaverequests/{id}/approve", new { decisionComment });

    public Task<ApiResult<LeaveRequestItemViewModel>> RejectLeaveAsync(int id, string? decisionComment)
        => SendAsync<LeaveRequestItemViewModel>(HttpMethod.Post, $"api/leaverequests/{id}/reject", new { decisionComment });
}
