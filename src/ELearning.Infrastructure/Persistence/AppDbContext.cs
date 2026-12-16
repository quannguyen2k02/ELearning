using ELearning.Application.Common.Interfaces;
using ELearning.Domain.Entities;
using ELearning.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ELearning.Infrastructure.Persistence;

public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentFolder> DocumentFolders => Set<DocumentFolder>();
    public DbSet<TrainingPlan> TrainingPlans => Set<TrainingPlan>();
    public DbSet<TrainingTask> TrainingTasks => Set<TrainingTask>();
    public DbSet<DeadlineChange> DeadlineChanges => Set<DeadlineChange>();
    public DbSet<TaskAttachment> TaskAttachments => Set<TaskAttachment>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // MySQL trả DateTime với Kind=Unspecified -> ép về UTC để JSON có hậu tố "Z".
        builder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        builder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Department>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20).IsRequired();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
        });

        b.Entity<Employee>(e =>
        {
            e.Property(x => x.EmployeeCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Gender).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.EmployeeCode).IsUnique();
            e.HasOne(x => x.Department).WithMany(d => d.Employees)
                .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Document>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(50).IsRequired();
            e.Property(x => x.Title).HasMaxLength(300).IsRequired();
            e.Property(x => x.Name).HasMaxLength(350).IsRequired();
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            // DefaultValue giúp migration điền "Overview" cho tài liệu đã có sẵn
            e.Property(x => x.Category).HasConversion<string>().HasMaxLength(20)
                .HasDefaultValue(DocumentCategory.Overview);
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => x.Name);
            e.HasOne(x => x.Department).WithMany(d => d.Documents)
                .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.UploadedBy).WithMany()
                .HasForeignKey(x => x.UploadedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Folder).WithMany(f => f.Documents)
                .HasForeignKey(x => x.FolderId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<DocumentFolder>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.Category).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => new { x.DepartmentId, x.Category, x.ParentId });
            // Tự tham chiếu: chặn xóa khi còn thư mục con (service kiểm tra thêm tài liệu bên trong).
            e.HasOne(x => x.Parent).WithMany(x => x.Children)
                .HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Department).WithMany()
                .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CreatedBy).WithMany()
                .HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<TrainingPlan>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(300).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.HasOne(x => x.Employee).WithMany()
                .HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Mentor).WithMany()
                .HasForeignKey(x => x.MentorId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Tasks).WithOne()
                .HasForeignKey(t => t.PlanId).OnDelete(DeleteBehavior.Cascade);
            e.Navigation(x => x.Tasks).UsePropertyAccessMode(PropertyAccessMode.Property);
            e.HasMany(x => x.DeadlineChanges).WithOne()
                .HasForeignKey(c => c.PlanId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<TrainingTask>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(300).IsRequired();
            e.Property(x => x.CompletionNote).HasMaxLength(2000);
            e.HasMany(x => x.DeadlineChanges).WithOne()
                .HasForeignKey(c => c.TaskId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Attachments).WithOne()
                .HasForeignKey(a => a.TaskId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<TaskAttachment>(e =>
        {
            e.Property(x => x.FileName).HasMaxLength(260).IsRequired();
            e.Property(x => x.StoredFileName).HasMaxLength(100).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(150).IsRequired();
        });
    }
}

public class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter() : base(
        v => v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc)) { }
}

public class NullableUtcDateTimeConverter : ValueConverter<DateTime?, DateTime?>
{
    public NullableUtcDateTimeConverter() : base(
        v => v.HasValue ? v.Value.ToUniversalTime() : v,
        v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v) { }
}
