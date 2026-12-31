using HRMS.Application.DTOs;
using HRMS.Application.Services;
using HRMS.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;

    public AttendanceController(IAttendanceService attendanceService)
    {
        _attendanceService = attendanceService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AttendanceDto>>> GetAll(
        [FromQuery] int? employeeId,
        [FromQuery] DateTime? date,
        CancellationToken ct)
    {
        var rows = await _attendanceService.GetAllAsync(employeeId, date, ct);
        return Ok(rows);
    }

    [HttpPost]
    [Authorize(Roles = $"{UserRoles.HR},{UserRoles.Manager}")]
    public async Task<ActionResult<AttendanceDto>> Create([FromBody] CreateAttendanceRequest request, CancellationToken ct)
    {
        var created = await _attendanceService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetAll), new { employeeId = created.EmployeeId, date = created.Date }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{UserRoles.HR},{UserRoles.Manager}")]
    public async Task<ActionResult<AttendanceDto>> Update(int id, [FromBody] UpdateAttendanceRequest request, CancellationToken ct)
    {
        var updated = await _attendanceService.UpdateAsync(id, request, ct);
        return Ok(updated);
    }
}
