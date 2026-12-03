using ELearning.Domain.Enums;

namespace ELearning.Domain.Entities;

public class Employee
{
    public int Id { get; set; }
    public string EmployeeCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public DateOnly? DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public DateOnly? JoinDate { get; set; }

    /// <summary>Chức vụ: Manager, IDL, Mentor, Admin.</summary>
    public Role Role { get; set; }

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public string PasswordHash { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
