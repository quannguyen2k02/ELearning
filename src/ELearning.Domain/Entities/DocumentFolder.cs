using ELearning.Domain.Enums;

namespace ELearning.Domain.Entities;

/// <summary>
/// Thư mục tài liệu (phân cấp như folder của Windows): có thể chứa tài liệu và thư mục con.
/// Phạm vi theo bộ phận + loại tài liệu (Tổng quan / Chuyên môn).
/// </summary>
public class DocumentFolder
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }

    /// <summary>Thư mục cha; null = thư mục gốc.</summary>
    public int? ParentId { get; set; }
    public DocumentFolder? Parent { get; set; }
    public ICollection<DocumentFolder> Children { get; set; } = new List<DocumentFolder>();

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public DocumentCategory Category { get; set; } = DocumentCategory.Overview;

    public int CreatedById { get; set; }
    public Employee CreatedBy { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Document> Documents { get; set; } = new List<Document>();
}
