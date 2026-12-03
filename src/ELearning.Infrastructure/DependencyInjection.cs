using ELearning.Application.Common.Interfaces;
using ELearning.Infrastructure.Persistence;
using ELearning.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ELearning.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var connectionString = config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Thiếu ConnectionStrings:Default (MySQL).");
        // Khai báo ServerVersion trong cấu hình để Add-Migration không cần kết nối DB.
        var versionText = config["Database:ServerVersion"];
        var serverVersion = string.IsNullOrWhiteSpace(versionText)
            ? ServerVersion.AutoDetect(connectionString)
            : ServerVersion.Parse(versionText);
        services.AddDbContext<AppDbContext>(o => o.UseMySql(connectionString, serverVersion));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.Configure<JwtSettings>(config.GetSection("Jwt"));
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        return services;
    }
}
