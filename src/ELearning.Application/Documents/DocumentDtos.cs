using System.ComponentModel.DataAnnotations;
using ELearning.Domain.Entities;
using ELearning.Domain.Enums;

namespace ELearning.Application.Documents;

public record DocumentDto(
    int Id,
    string Code,
    string Name,
    string Title,
    string? Description,
    string FileName,
    long FileSize,
    DocumentKind Kind,
    DocumentCategory Category,
    int? FolderId,
    string ContentType,
    int DepartmentId,
    string DepartmentName,
    int UploadedById,
    string UploadedByName,
    DateTime UploadedAt);

public class DocumentQuery
{
    /// <summary>Tìm theo tên hoặc mã tài liệu.</summary>
    public string? Keyword { get; set; }
    public int? DepartmentId { get; set; }
    public DocumentKind? Kind { get; set; }

    /// <summary>Tổng quan / chuyên môn.</summary>
    public DocumentCategory? Category { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public record UploadDocumentCommand(
    string Title,
    string? Description,
    int DepartmentId,
    DocumentCategory Category,
    int? FolderId,
    string FileName,
    long Length,
    Stream Content);

public record DocumentFile(Stream Content, string ContentType, string FileName);

public static class DocumentMapper
{
    public static DocumentDto ToDto(Document d) => new(
        d.Id, d.Code, d.Name, d.Title, d.Description, d.FileName, d.FileSize, d.Kind, d.Category, d.FolderId,
        d.ContentType, d.DepartmentId, d.Department?.Name ?? "", d.UploadedById, d.UploadedBy?.FullName ?? "",
        d.UploadedAt);
}
