using ELearning.Application.Common.Interfaces;
using ELearning.Domain.Entities;
using ELearning.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Infrastructure.Persistence;

/// <summary>Tạo bảng (EnsureCreated) và dữ liệu mẫu lần chạy đầu tiên. Mật khẩu mặc định: Password@123</summary>
public static class DbSeeder
{
    public const string DefaultPassword = "WVNATD";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher)
    {
        // Có migration thì dùng Migrate, chưa có thì tạo bảng trực tiếp bằng EnsureCreated.
        if (db.Database.GetMigrations().Any())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();
        if (await db.Employees.AnyAsync()) return;

        var atd = new Department { Code = "ATD", Name = "ATD", Description = "Bộ phận kiểm thử" };
        var te = new Department { Code = "TE", Name = "TE", Description = "Bộ phận kiểm thử" };
        db.Departments.AddRange(atd, te);

        Employee Make(string code, string name, Role role, Department dept, Gender gender) => new()
        {
            EmployeeCode = code,
            FullName = name,
            Role = role,
            Department = dept,
            Gender = gender,
            Email = $"{code.ToLowerInvariant()}@example.com",
            JoinDate = DateOnly.FromDateTime(DateTime.UtcNow),
            PasswordHash = hasher.Hash(DefaultPassword)
        };

        db.Employees.AddRange(
            Make("V25020040", "Marc Nguyen", Role.Admin, atd, Gender.Male),
            Make("V23050104", "NgocTran Nguyen", Role.Mentor, atd, Gender.Male),
            Make("V23050597", "Rays Tran", Role.Mentor, atd, Gender.Male),
            Make("V23060822", "Ethan Le", Role.IDL, atd, Gender.Male),
            Make("V22070015", "Devil Nguyen", Role.Mentor, atd, Gender.Male),
            Make("V25060024", "Ace Bui", Role.IDL, atd, Gender.Male),
            Make("V25020005", "Dinh Nguyen", Role.IDL, atd, Gender.Male),
            Make("V21050063", "Levi Chu", Role.Manager, atd, Gender.Male));

        await db.SaveChangesAsync();
    }
}
