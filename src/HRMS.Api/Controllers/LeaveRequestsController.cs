using HRMS.Application.DTOs;
using HRMS.Application.Services;
using HRMS.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LeaveRequestsController : ControllerBase
{
    private readonly ILeaveRequestService _leaveService;

    public LeaveRequestsController(ILeaveRequestService leaveService)
    {
        _leaveService = leaveService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LeaveRequestDto>>> GetAll([FromQuery] string? status, CancellationToken ct)
    {
        var items = await _leaveService.GetAllAsync(status, ct);
        return Ok(items);
    }

    [HttpPost]
    public async Task<ActionResult<LeaveRequestDto>> Create([FromBody] CreateLeaveRequest request, CancellationToken ct)
    {
        var created = await _leaveService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetAll), new { id = created.Id }, created);
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = $"{UserRoles.HR},{UserRoles.Manager}")]
    public async Task<ActionResult<LeaveRequestDto>> Approve(int id, [FromBody] ReviewLeaveRequest? body, CancellationToken ct)
    {
        var result = await _leaveService.ApproveAsync(id, body, ct);
        return Ok(result);
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = $"{UserRoles.HR},{UserRoles.Manager}")]
    public async Task<ActionResult<LeaveRequestDto>> Reject(int id, [FromBody] ReviewLeaveRequest? body, CancellationToken ct)
    {
        var result = await _leaveService.RejectAsync(id, body, ct);
        return Ok(result);
    }
}
