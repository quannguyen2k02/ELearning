using ELearning.Domain.Entities;
using ELearning.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Common.Interfaces;

public interface IAppDbContext
{
    DbSet<Department> Departments { get; }
    DbSet<Employee> Employees { get; }
    DbSet<Document> Documents { get; }
    DbSet<DocumentFolder> DocumentFolders { get; }
    DbSet<TrainingPlan> TrainingPlans { get; }
    DbSet<TrainingTask> TrainingTasks { get; }
    DbSet<DeadlineChange> DeadlineChanges { get; }
    DbSet<TaskAttachment> TaskAttachments { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICurrentUser
{
    int Id { get; }
    int DepartmentId { get; }
    Role Role { get; }
    bool IsAuthenticated { get; }
}

public interface IFileStorage
{
    /// <summary>Lưu file, trả về tên file đã lưu (ngẫu nhiên, không phụ thuộc tên gốc).</summary>
    Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default);
    Stream Open(string storedFileName);
    void Delete(string storedFileName);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(Employee employee);
}
