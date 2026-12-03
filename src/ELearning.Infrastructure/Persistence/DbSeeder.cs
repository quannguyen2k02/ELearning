using ELearning.Application.Common.Interfaces;
using ELearning.Domain.Entities;
using ELearning.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Infrastructure.Persistence;

/// <summary>Tạo bảng (EnsureCreated) và dữ liệu mẫu lần chạy đầu tiên. Mật khẩu mặc định: Password@123</summary>
public static class DbSeeder
{
    public const string DefaultPassword = "Password@123";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher)
    {
        // Có migration thì dùng Migrate, chưa có thì tạo bảng trực tiếp bằng EnsureCreated.
        if (db.Database.GetMigrations().Any())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();
        if (await db.Employees.AnyAsync()) return;

        var hr = new Department { Code = "HR", Name = "Nhân sự", Description = "Phòng Nhân sự" };
        var prod = new Department { Code = "PROD", Name = "Sản xuất", Description = "Bộ phận Sản xuất" };
        var qc = new Department { Code = "QC", Name = "Kiểm soát chất lượng" };
        db.Departments.AddRange(hr, prod, qc);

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
            Make("ADMIN01", "Quản trị hệ thống", Role.Admin, hr, Gender.Unspecified),
            Make("MGR01", "Nguyễn Văn Quản", Role.Manager, prod, Gender.Male),
            Make("MEN01", "Trần Thị Mentor", Role.Mentor, prod, Gender.Female),
            Make("IDL01", "Lê Văn Nhân", Role.IDL, prod, Gender.Male),
            Make("IDL02", "Phạm Thị Hoa", Role.IDL, qc, Gender.Female));

        await db.SaveChangesAsync();
    }
}
