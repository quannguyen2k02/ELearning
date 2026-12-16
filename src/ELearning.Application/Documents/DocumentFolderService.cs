using System.ComponentModel.DataAnnotations;
using ELearning.Application.Common.Exceptions;
using ELearning.Application.Common.Interfaces;
using ELearning.Application.Common.Models;
using ELearning.Domain.Common;
using ELearning.Domain.Entities;
using ELearning.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Documents;

public record DocumentFolderDto(
    int Id,
    string Name,
    string? Description,
    int? ParentId,
    int DepartmentId,
    string DepartmentName,
    DocumentCategory Category,
    int DocumentCount,
    int FolderCount,
    DateTime CreatedAt);

public class FolderContentsQuery
{
    /// <summary>Tổng quan / Chuyên môn (mặc định Tổng quan).</summary>
    public DocumentCategory? Category { get; set; }

    /// <summary>Thư mục cần mở; null = thư mục gốc.</summary>
    public int? FolderId { get; set; }

    /// <summary>Chỉ Admin được lọc theo bộ phận (chỉ áp dụng ở thư mục gốc).</summary>
    public int? DepartmentId { get; set; }

    /// <summary>Tìm theo tên hoặc mã tài liệu (tìm trong cả tab, không giới hạn thư mục).</summary>
    public string? Keyword { get; set; }

    /// <summary>Lọc theo loại file.</summary>
    public DocumentKind? Kind { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public record FolderContentsDto(
    DocumentFolderDto? CurrentFolder,
    List<DocumentFolderDto> Breadcrumb,
    List<DocumentFolderDto> Folders,
    PagedResult<DocumentDto> Documents);

public class CreateFolderRequest
{
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(500)] public string? Description { get; set; }

    /// <summary>Thư mục cha; null = tạo ở thư mục gốc.</summary>
    public int? ParentId { get; set; }

    /// <summary>Bỏ qua khi tạo trong thư mục con (lấy theo thư mục cha).</summary>
    public DocumentCategory Category { get; set; } = DocumentCategory.Overview;
    public int DepartmentId { get; set; }
}

public class UpdateFolderRequest
{
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(500)] public string? Description { get; set; }
}

public interface IDocumentFolderService
{
    Task<FolderContentsDto> GetContentsAsync(FolderContentsQuery query, CancellationToken ct);
    Task<DocumentFolderDto> CreateAsync(CreateFolderRequest request, CancellationToken ct);
    Task<DocumentFolderDto> UpdateAsync(int id, UpdateFolderRequest request, CancellationToken ct);
    Task DeleteAsync(int id, CancellationToken ct);
}

/// <summary>Thư mục tài liệu phân cấp, cùng quy tắc xem theo bộ phận như tài liệu.</summary>
public class DocumentFolderService : IDocumentFolderService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public DocumentFolderService(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    // Admin thấy mọi bộ phận; còn lại chỉ thư mục của bộ phận mình.
    private IQueryable<DocumentFolder> VisibleFolders(bool tracked = false)
    {
        var q = tracked ? _db.DocumentFolders : _db.DocumentFolders.AsNoTracking();
        return _user.Role == Role.Admin ? q : q.Where(f => f.DepartmentId == _user.DepartmentId);
    }

    private IQueryable<Document> VisibleDocuments()
    {
        var q = _db.Documents.AsNoTracking();
        return _user.Role == Role.Admin ? q : q.Where(d => d.DepartmentId == _user.DepartmentId);
    }

    private static IQueryable<DocumentFolderDto> ToDto(IQueryable<DocumentFolder> q) =>
        q.Select(f => new DocumentFolderDto(
            f.Id, f.Name, f.Description, f.ParentId,
            f.DepartmentId, f.Department.Name, f.Category,
            f.Documents.Count, f.Children.Count, f.CreatedAt));

    private async Task<DocumentFolderDto> LoadVisibleAsync(int id, CancellationToken ct) =>
        await ToDto(VisibleFolders().Where(f => f.Id == id)).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("Không tìm thấy thư mục.");

    public async Task<FolderContentsDto> GetContentsAsync(FolderContentsQuery q, CancellationToken ct)
    {
        var category = q.Category ?? DocumentCategory.Overview;
        DocumentFolderDto? current = null;
        var breadcrumb = new List<DocumentFolderDto>();

        if (q.FolderId.HasValue)
        {
            current = await LoadVisibleAsync(q.FolderId.Value, ct);
            if (current.Category != category)
                throw new DomainException("Thư mục không thuộc loại tài liệu đang chọn.");

            // Đi ngược lên gốc để dựng breadcrumb (giới hạn độ sâu phòng dữ liệu lỗi vòng lặp).
            breadcrumb.Insert(0, current);
            var parentId = current.ParentId;
            for (var depth = 0; parentId.HasValue && depth < 50; depth++)
            {
                var parent = await LoadVisibleAsync(parentId.Value, ct);
                breadcrumb.Insert(0, parent);
                parentId = parent.ParentId;
            }
        }

        var searching = !string.IsNullOrWhiteSpace(q.Keyword);

        var foldersQuery = VisibleFolders().Where(f => f.Category == category);
        foldersQuery = q.FolderId.HasValue
            ? foldersQuery.Where(f => f.ParentId == q.FolderId.Value)
            : foldersQuery.Where(f => f.ParentId == null);

        if (_user.Role == Role.Admin && q.DepartmentId.HasValue && !q.FolderId.HasValue)
        {
            var dep = q.DepartmentId.Value;
            foldersQuery = foldersQuery.Where(f => f.DepartmentId == dep);
        }

        // Đang tìm kiếm thì chỉ hiện tài liệu khớp (trong cả tab), không hiện danh sách thư mục.
        var folders = searching
            ? new List<DocumentFolderDto>()
            : await ToDto(foldersQuery.OrderBy(f => f.Name)).ToListAsync(ct);

        var documentsQuery = VisibleDocuments().Where(d => d.Category == category);
        if (q.Kind.HasValue)
            documentsQuery = documentsQuery.Where(d => d.Kind == q.Kind);
        if (searching)
        {
            var pattern = $"%{q.Keyword!.Trim()}%";
            documentsQuery = documentsQuery.Where(d =>
                EF.Functions.Like(d.Name, pattern) || EF.Functions.Like(d.Code, pattern));
        }
        else
        {
            documentsQuery = q.FolderId.HasValue
                ? documentsQuery.Where(d => d.FolderId == q.FolderId.Value)
                : documentsQuery.Where(d => d.FolderId == null);
        }

        if (_user.Role == Role.Admin && q.DepartmentId.HasValue && !q.FolderId.HasValue)
        {
            var dep = q.DepartmentId.Value;
            documentsQuery = documentsQuery.Where(d => d.DepartmentId == dep);
        }

        var page = Math.Max(1, q.Page);
        var pageSize = Math.Clamp(q.PageSize, 1, 100);
        var total = await documentsQuery.CountAsync(ct);
        var docs = await documentsQuery
            .Include(d => d.Department).Include(d => d.UploadedBy)
            .OrderByDescending(d => d.UploadedAt).ThenByDescending(d => d.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        return new FolderContentsDto(
            current, breadcrumb, folders,
            new PagedResult<DocumentDto>(docs.Select(DocumentMapper.ToDto).ToList(), total, page, pageSize));
    }

    public async Task<DocumentFolderDto> CreateAsync(CreateFolderRequest r, CancellationToken ct)
    {
        var name = r.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Vui lòng nhập tên thư mục.");

        var departmentId = r.DepartmentId;
        var category = r.Category;

        // Trong thư mục con thì luôn cùng bộ phận + loại với thư mục cha.
        if (r.ParentId.HasValue)
        {
            var parent = await LoadVisibleAsync(r.ParentId.Value, ct);
            departmentId = parent.DepartmentId;
            category = parent.Category;
        }

        if (_user.Role != Role.Admin && departmentId != _user.DepartmentId)
            throw new ForbiddenException("Bạn chỉ được tạo thư mục cho bộ phận của mình.");
        if (!await _db.Departments.AnyAsync(d => d.Id == departmentId, ct))
            throw new DomainException("Bộ phận không tồn tại.");

        var parentId = r.ParentId;
        var duplicated = parentId.HasValue
            ? await _db.DocumentFolders.AnyAsync(f => f.DepartmentId == departmentId && f.Category == category &&
                f.ParentId == parentId.Value && f.Name == name, ct)
            : await _db.DocumentFolders.AnyAsync(f => f.DepartmentId == departmentId && f.Category == category &&
                f.ParentId == null && f.Name == name, ct);
        if (duplicated)
            throw new ConflictException($"Thư mục '{name}' đã tồn tại.");

        var entity = new DocumentFolder
        {
            Name = name,
            Description = r.Description,
            ParentId = r.ParentId,
            DepartmentId = departmentId,
            Category = category,
            CreatedById = _user.Id
        };
        _db.DocumentFolders.Add(entity);
        await _db.SaveChangesAsync(ct);
        return await LoadVisibleAsync(entity.Id, ct);
    }

    public async Task<DocumentFolderDto> UpdateAsync(int id, UpdateFolderRequest r, CancellationToken ct)
    {
        var folder = await VisibleFolders(tracked: true).FirstOrDefaultAsync(f => f.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy thư mục.");

        var name = r.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Vui lòng nhập tên thư mục.");

        var parentId = folder.ParentId;
        var duplicated = parentId.HasValue
            ? await _db.DocumentFolders.AnyAsync(f => f.Id != id && f.DepartmentId == folder.DepartmentId &&
                f.Category == folder.Category && f.ParentId == parentId.Value && f.Name == name, ct)
            : await _db.DocumentFolders.AnyAsync(f => f.Id != id && f.DepartmentId == folder.DepartmentId &&
                f.Category == folder.Category && f.ParentId == null && f.Name == name, ct);
        if (duplicated)
            throw new ConflictException($"Thư mục '{name}' đã tồn tại.");

        folder.Name = name;
        folder.Description = r.Description;
        await _db.SaveChangesAsync(ct);
        return await LoadVisibleAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var folder = await VisibleFolders(tracked: true).FirstOrDefaultAsync(f => f.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy thư mục.");

        if (await _db.DocumentFolders.AnyAsync(f => f.ParentId == id, ct))
            throw new DomainException("Thư mục còn thư mục con, hãy xóa hoặc chuyển chúng trước.");
        if (await _db.Documents.AnyAsync(d => d.FolderId == id, ct))
            throw new DomainException("Thư mục còn tài liệu, hãy xóa hoặc chuyển chúng trước.");

        _db.DocumentFolders.Remove(folder);
        await _db.SaveChangesAsync(ct);
    }
}
