using ELearning.Domain.Enums;

namespace ELearning.Domain.Entities;

public class Document
{
    public int Id { get; set; }

    /// <summary>Mã tài liệu tự sinh, ví dụ DOC-000012.</summary>
    public string Code { get; set; } = "";

    /// <summary>Tên người dùng nhập.</summary>
    public string Title { get; set; } = "";

    /// <summary>Tên hiển thị = Title + ngày đẩy lên, để phân biệt với bản cũ.</summary>
    public string Name { get; set; } = "";

    public string? Description { get; set; }

    public string FileName { get; set; } = "";
    public string StoredFileName { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public long FileSize { get; set; }
    public DocumentKind Kind { get; set; }

    /// <summary>Tổng quan hoặc chuyên môn.</summary>
    public DocumentCategory Category { get; set; } = DocumentCategory.Overview;

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    /// <summary>Thư mục chứa tài liệu; null = nằm ở thư mục gốc.</summary>
    public int? FolderId { get; set; }
    public DocumentFolder? Folder { get; set; }

    public int UploadedById { get; set; }
    public Employee UploadedBy { get; set; } = null!;

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
