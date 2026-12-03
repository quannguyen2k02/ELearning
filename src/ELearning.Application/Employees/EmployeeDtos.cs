using System.ComponentModel.DataAnnotations;
using ELearning.Domain.Entities;
using ELearning.Domain.Enums;

namespace ELearning.Application.Employees;

public record EmployeeDto(
    int Id,
    string EmployeeCode,
    string FullName,
    DateOnly? DateOfBirth,
    Gender Gender,
    string? Phone,
    string? Email,
    string? Address,
    DateOnly? JoinDate,
    Role Role,
    int DepartmentId,
    string DepartmentName,
    bool IsActive);

public class SaveEmployeeRequest
{
    [Required, MaxLength(30)] public string EmployeeCode { get; set; } = "";
    [Required, MaxLength(200)] public string FullName { get; set; } = "";
    public DateOnly? DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    [MaxLength(30)] public string? Phone { get; set; }
    [MaxLength(200), EmailAddress] public string? Email { get; set; }
    [MaxLength(500)] public string? Address { get; set; }
    public DateOnly? JoinDate { get; set; }
    public Role Role { get; set; }
    public int DepartmentId { get; set; }

    /// <summary>Bắt buộc khi tạo mới, bỏ qua khi cập nhật.</summary>
    [MinLength(6)] public string? Password { get; set; }
}

public class SetActiveRequest
{
    public bool IsActive { get; set; }
}

public class ResetPasswordRequest
{
    [Required, MinLength(6)] public string NewPassword { get; set; } = "";
}

public class EmployeeQuery
{
    public string? Keyword { get; set; }
    public int? DepartmentId { get; set; }
    public Role? Role { get; set; }
    public bool? IsActive { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public static class EmployeeMapper
{
    public static EmployeeDto ToDto(Employee e) => new(
        e.Id, e.EmployeeCode, e.FullName, e.DateOfBirth, e.Gender, e.Phone, e.Email, e.Address,
        e.JoinDate, e.Role, e.DepartmentId, e.Department?.Name ?? "", e.IsActive);
}
