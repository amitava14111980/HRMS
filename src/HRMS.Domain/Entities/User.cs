using HRMS.Domain.Common;
using HRMS.Domain.Constants;

namespace HRMS.Domain.Entities;

public class User : BaseEntity
{
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = UserRoles.Employee;
    public string PasswordHash { get; set; } = string.Empty;
    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public int TokenVersion { get; set; } = 0;
}
