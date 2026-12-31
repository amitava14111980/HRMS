using System.Net;
using System.Text.Json;
using HRMS.Application.Common.Models;
using HRMS.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, message) = exception switch
        {
            NotFoundException => (HttpStatusCode.NotFound, exception.Message),
            ConflictException => (HttpStatusCode.Conflict, exception.Message),
            BusinessRuleException => (HttpStatusCode.BadRequest, exception.Message),
            UnauthorizedDomainException => (HttpStatusCode.Unauthorized, exception.Message),
            ForbiddenException => (HttpStatusCode.Forbidden, exception.Message),
            DbUpdateConcurrencyException => (
                HttpStatusCode.Conflict,
                "This record was updated by someone else at the same time. Please refresh the page and try again."
            ),
            DbUpdateException dbEx => MapDatabaseException(dbEx),
            _ => (
                HttpStatusCode.InternalServerError,
                "Something went wrong on the server. Please try again in a moment."
            )
        };

        if (statusCode == HttpStatusCode.InternalServerError)
            _logger.LogError(exception, "Unhandled exception while processing {Path}", context.Request.Path);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var payload = new ApiErrorResponse { Message = message };
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));
    }

    private static (HttpStatusCode StatusCode, string Message) MapDatabaseException(DbUpdateException ex)
    {
        var inner = ex.InnerException?.Message ?? ex.Message;

        // Friendly messages for SQL Server Check Constraints
        if (inner.Contains("CK_Employees_LeaveBalanceDays_NonNegative", StringComparison.OrdinalIgnoreCase))
            return (HttpStatusCode.BadRequest, "Leave balance cannot be less than 0 days.");

        if (inner.Contains("CK_LeaveRequests_DateRange", StringComparison.OrdinalIgnoreCase))
            return (HttpStatusCode.BadRequest, "End date must be on or after the start date.");

        if (inner.Contains("CK_LeaveRequests_TotalDays_Positive", StringComparison.OrdinalIgnoreCase))
            return (HttpStatusCode.BadRequest, "Leave duration must be at least 1 day.");

        // Friendly messages for Unique Index violations (duplicate records)
        if (inner.Contains("IX_AttendanceRecords_EmployeeId_Date", StringComparison.OrdinalIgnoreCase))
            return (HttpStatusCode.Conflict, "Attendance for this employee on that date already exists. Please edit the existing entry instead.");

        if (inner.Contains("IX_Employees_EmployeeCode", StringComparison.OrdinalIgnoreCase))
            return (HttpStatusCode.Conflict, "An employee with this code already exists. Please use a different employee code.");

        if (inner.Contains("IX_Employees_Email", StringComparison.OrdinalIgnoreCase) ||
            inner.Contains("IX_Users_Email", StringComparison.OrdinalIgnoreCase))
            return (HttpStatusCode.Conflict, "This email address is already in use. Please enter a different email.");

        // General fallback for any other database constraint issue
        return (HttpStatusCode.BadRequest, "Your request could not be saved because some information is invalid or already exists. Please check and try again.");
    }
}