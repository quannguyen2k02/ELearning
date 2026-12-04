using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ELearning.Application.Common.Interfaces;
using ELearning.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ELearning.Infrastructure.Services;

/// <summary>Tên claim ngắn, dùng thống nhất khi tạo và đọc token.</summary>
public static class JwtClaims
{
    public const string Id = "sub";
    public const string Name = "name";
    public const string Role = "role";
    public const string EmployeeCode = "employee_code";
    public const string DepartmentId = "department_id";
}

public class JwtSettings
{
    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "ELearning";
    public string Audience { get; set; } = "ELearningClient";
    public int ExpireMinutes { get; set; } = 480;
}

public class JwtTokenService : ITokenService
{
    private readonly JwtSettings _settings;
    public JwtTokenService(IOptions<JwtSettings> options) => _settings = options.Value;

    public (string Token, DateTime ExpiresAt) CreateToken(Employee employee)
    {
        var claims = new[]
        {
            new Claim(JwtClaims.Id, employee.Id.ToString()),
            new Claim(JwtClaims.Name, employee.FullName),
            new Claim(JwtClaims.Role, employee.Role.ToString()),
            new Claim(JwtClaims.EmployeeCode, employee.EmployeeCode),
            new Claim(JwtClaims.DepartmentId, employee.DepartmentId.ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
        var expires = DateTime.UtcNow.AddMinutes(_settings.ExpireMinutes);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
