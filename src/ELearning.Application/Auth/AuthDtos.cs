using System.ComponentModel.DataAnnotations;
using ELearning.Application.Employees;

namespace ELearning.Application.Auth;

public class LoginRequest
{
    [Required] public string EmployeeCode { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public class ChangePasswordRequest
{
    [Required] public string CurrentPassword { get; set; } = "";
    [Required, MinLength(6)] public string NewPassword { get; set; } = "";
}

public record LoginResponse(string Token, DateTime ExpiresAt, EmployeeDto User);
