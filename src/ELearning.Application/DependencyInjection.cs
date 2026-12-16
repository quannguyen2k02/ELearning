using ELearning.Application.Auth;
using ELearning.Application.Departments;
using ELearning.Application.Documents;
using ELearning.Application.Employees;
using ELearning.Application.TrainingPlans;
using Microsoft.Extensions.DependencyInjection;

namespace ELearning.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IDocumentFolderService, DocumentFolderService>();
        services.AddScoped<ITrainingPlanService, TrainingPlanService>();
        return services;
    }
}
