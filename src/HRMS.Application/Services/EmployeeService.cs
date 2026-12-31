using HRMS.Application.Common.Interfaces;
using HRMS.Application.DTOs;
using HRMS.Domain.Constants;
using HRMS.Domain.Entities;
using HRMS.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace HRMS.Application.Services;

public interface IEmployeeService
{
    Task<IReadOnlyList<EmployeeDto>> GetAllAsync(string? search, CancellationToken cancellationToken = default);
    Task<EmployeeDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<EmployeeDto> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default);
    Task<EmployeeDto> UpdateAsync(int id, UpdateEmployeeRequest request, CancellationToken cancellationToken = default);
}

public class EmployeeService : IEmployeeService
{
    private const string DefaultEmployeePassword = "Employee@123";

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IPasswordHasher _passwordHasher;

    public EmployeeService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IPasswordHasher passwordHasher)
    {
        _db = db;
        _currentUser = currentUser;
        _passwordHasher = passwordHasher;
    }

    public async Task<IReadOnlyList<EmployeeDto>> GetAllAsync(string? search, CancellationToken cancellationToken = default)
    {
        var query = _db.Employees.AsNoTracking().AsQueryable();

        if (_currentUser.IsInRole(UserRoles.Employee))
        {
            if (!_currentUser.EmployeeId.HasValue)
                return Array.Empty<EmployeeDto>();

            var ownId = _currentUser.EmployeeId.Value;
            query = query.Where(e => e.Id == ownId);
        }
        else if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(e =>
                e.FirstName.ToLower().Contains(term) ||
                e.LastName.ToLower().Contains(term) ||
                e.EmployeeCode.ToLower().Contains(term) ||
                e.Email.ToLower().Contains(term) ||
                e.Department.ToLower().Contains(term));
        }

        var rows = await query.OrderBy(e => e.EmployeeCode).ToListAsync(cancellationToken);
        return rows.Select(ToDto).ToList();
    }

    public async Task<EmployeeDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (_currentUser.IsInRole(UserRoles.Employee) && _currentUser.EmployeeId != id)
            throw new ForbiddenException("Employees can only view their own profile.");

        var employee = await _db.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Employee #{id} was not found.");

        return ToDto(employee);
    }

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.EmployeeCode.Trim().ToUpperInvariant();
        var email = request.Email.Trim().ToLowerInvariant();

        if (request.LeaveBalanceDays < 0)
            throw new BusinessRuleException("Leave balance cannot be negative.");

        if (await _db.Employees.AnyAsync(e => e.EmployeeCode.ToUpper() == code, cancellationToken))
            throw new ConflictException($"Employee code '{code}' already exists.");

        if (await _db.Employees.AnyAsync(e => e.Email.ToLower() == email, cancellationToken))
            throw new ConflictException($"An employee with email '{email}' already exists.");

        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == email, cancellationToken))
            throw new ConflictException($"A user login with email '{email}' already exists.");

        return await _db.ExecuteInTransactionAsync(async ct =>
        {
            var employee = new Employee
            {
                EmployeeCode = code,
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                Email = email,
                Department = request.Department.Trim(),
                JobTitle = request.JobTitle.Trim(),
                HireDate = request.HireDate.Date,
                LeaveBalanceDays = request.LeaveBalanceDays,
                IsActive = request.IsActive
            };

            _db.Employees.Add(employee);
            await _db.SaveChangesAsync(ct);

            // Automatically create a matching login account in Users so the employee can sign in
            var user = new User
            {
                Email = employee.Email,
                FullName = employee.FullName,
                Role = UserRoles.Employee,
                PasswordHash = _passwordHasher.HashPassword(DefaultEmployeePassword),
                EmployeeId = employee.Id,
                CreatedAtUtc = DateTime.UtcNow
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);

            return ToDto(employee);
        }, cancellationToken);
    }

    public async Task<EmployeeDto> UpdateAsync(int id, UpdateEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Employee #{id} was not found.");

        if (request.LeaveBalanceDays < 0)
            throw new BusinessRuleException("Leave balance cannot be negative.");

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Employees.AnyAsync(e => e.Id != id && e.Email.ToLower() == email, cancellationToken))
            throw new ConflictException($"Another employee already uses email '{email}'.");

        if (await _db.Users.AnyAsync(u => u.EmployeeId != id && u.Email.ToLower() == email, cancellationToken))
            throw new ConflictException($"Another user login already uses email '{email}'.");

        employee.FirstName = request.FirstName.Trim();
        employee.LastName = request.LastName.Trim();
        employee.Email = email;
        employee.Department = request.Department.Trim();
        employee.JobTitle = request.JobTitle.Trim();
        employee.HireDate = request.HireDate.Date;
        employee.LeaveBalanceDays = request.LeaveBalanceDays;
        employee.IsActive = request.IsActive;

        // Keep linked User login email and full name in sync when employee is edited
        var linkedUser = await _db.Users.FirstOrDefaultAsync(u => u.EmployeeId == id, cancellationToken);
        if (linkedUser is not null)
        {
            linkedUser.Email = employee.Email;
            linkedUser.FullName = employee.FullName;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return ToDto(employee);
    }

    private static EmployeeDto ToDto(Employee e) => new()
    {
        Id = e.Id,
        EmployeeCode = e.EmployeeCode,
        FirstName = e.FirstName,
        LastName = e.LastName,
        FullName = e.FullName,
        Email = e.Email,
        Department = e.Department,
        JobTitle = e.JobTitle,
        HireDate = e.HireDate.ToString("yyyy-MM-dd"),
        LeaveBalanceDays = e.LeaveBalanceDays,
        IsActive = e.IsActive
    };
}