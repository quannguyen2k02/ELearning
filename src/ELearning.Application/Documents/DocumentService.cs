using ELearning.Application.Common.Exceptions;
using ELearning.Application.Common.Interfaces;
using ELearning.Application.Common.Models;
using ELearning.Domain.Common;
using ELearning.Domain.Entities;
using ELearning.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Documents;

public interface IDocumentService
{
    Task<PagedResult<DocumentDto>> SearchAsync(DocumentQuery query, CancellationToken ct);
    Task<DocumentDto> GetAsync(int id, CancellationToken ct);
    Task<DocumentDto> UploadAsync(UploadDocumentCommand command, CancellationToken ct);
    Task<DocumentFile> OpenFileAsync(int id, CancellationToken ct);
    Task DeleteAsync(int id, CancellationToken ct);
}

public class DocumentService : IDocumentService
{
    private readonly IAppDbContext _db;
    private readonly IFileStorage _storage;
    private readonly ICurrentUser _user;

    public DocumentService(IAppDbContext db, IFileStorage storage, ICurrentUser user)
    {
        _db = db;
        _storage = storage;
        _user = user;
    }

    // Admin thấy mọi bộ phận; còn lại chỉ thấy tài liệu của bộ phận mình.
    private IQueryable<Document> Visible(IQueryable<Document> q)
    {
        if (_user.Role == Role.Admin) return q;
        var dept = _user.DepartmentId;
        return q.Where(d => d.DepartmentId == dept);
    }

    public async Task<PagedResult<DocumentDto>> SearchAsync(DocumentQuery q, CancellationToken ct)
    {
        var page = Math.Max(1, q.Page);
        var pageSize = Math.Clamp(q.PageSize, 1, 100);

        var query = Visible(_db.Documents.AsNoTracking()
            .Include(d => d.Department).Include(d => d.UploadedBy));

        if (!string.IsNullOrWhiteSpace(q.Keyword))
        {
            var pattern = $"%{q.Keyword.Trim()}%";
            query = query.Where(d => EF.Functions.Like(d.Name, pattern) || EF.Functions.Like(d.Code, pattern));
        }
        if (_user.Role == Role.Admin && q.DepartmentId.HasValue) query = query.Where(d => d.DepartmentId == q.DepartmentId);
        if (q.Kind.HasValue) query = query.Where(d => d.Kind == q.Kind);
        if (q.Category.HasValue) query = query.Where(d => d.Category == q.Category);

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(d => d.UploadedAt).ThenByDescending(d => d.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<DocumentDto>(items.Select(DocumentMapper.ToDto).ToList(), total, page, pageSize);
    }

    public async Task<DocumentDto> GetAsync(int id, CancellationToken ct)
    {
        var d = await Visible(_db.Documents.AsNoTracking()
                .Include(x => x.Department).Include(x => x.UploadedBy))
            .FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy tài liệu.");
        return DocumentMapper.ToDto(d);
    }

    public async Task<DocumentDto> UploadAsync(UploadDocumentCommand cmd, CancellationToken ct)
    {
        if (!Enum.IsDefined(cmd.Category))
            throw new DomainException("Vui lòng chọn loại tài liệu (Tổng quan / Chuyên môn).");

        var extension = Path.GetExtension(cmd.FileName);
        if (!FileTypes.TryGet(extension, out var kind, out var contentType))
            throw new DomainException(
                $"Định dạng '{extension}' không được hỗ trợ. Cho phép: {string.Join(", ", FileTypes.AllowedExtensions)}");

        if (_user.Role != Role.Admin && cmd.DepartmentId != _user.DepartmentId)
            throw new ForbiddenException("Bạn chỉ được đẩy tài liệu cho bộ phận của mình.");

        if (!await _db.Departments.AnyAsync(d => d.Id == cmd.DepartmentId, ct))
            throw new DomainException("Bộ phận không tồn tại.");

        if (cmd.FolderId.HasValue)
        {
            var folder = await _db.DocumentFolders.FirstOrDefaultAsync(f => f.Id == cmd.FolderId.Value, ct)
                ?? throw new DomainException("Thư mục không tồn tại.");
            if (_user.Role != Role.Admin && folder.DepartmentId != _user.DepartmentId)
                throw new ForbiddenException("Bạn chỉ được đẩy tài liệu vào thư mục của bộ phận mình.");
            if (folder.DepartmentId != cmd.DepartmentId)
                throw new DomainException("Bộ phận của tài liệu không khớp với thư mục.");
            if (folder.Category != cmd.Category)
                throw new DomainException("Loại tài liệu không khớp với thư mục.");
        }

        var title = cmd.Title.Trim();
        // Giờ Việt Nam (UTC+7, không có giờ mùa hè) để ngày trên tên khớp với ngày người dùng thấy.
        var uploadedAt = DateTime.UtcNow;
        var localDate = uploadedAt.AddHours(7);

        // Đọc thẳng luồng upload vào kho lưu (không qua file tạm); đếm số byte thực tế đã ghi.
        var counting = new CountingStream(cmd.Content);
        var stored = await _storage.SaveAsync(counting, extension, ct);
        if (counting.BytesRead <= 0)
        {
            _storage.Delete(stored);
            throw new DomainException("File rỗng.");
        }

        var doc = new Document
        {
            Code = "TMP-" + Guid.NewGuid().ToString("N"), // thay bằng mã thật sau khi có Id
            Title = title,
            Name = $"{title} - {localDate:yyyy-MM-dd}",
            Description = cmd.Description,
            FileName = Path.GetFileName(cmd.FileName),
            StoredFileName = stored,
            ContentType = contentType,
            FileSize = counting.BytesRead,
            Kind = kind,
            Category = cmd.Category,
            FolderId = cmd.FolderId,
            DepartmentId = cmd.DepartmentId,
            UploadedById = _user.Id,
            UploadedAt = uploadedAt
        };

        try
        {
            _db.Documents.Add(doc);
            await _db.SaveChangesAsync(ct);

            doc.Code = $"DOC-{doc.Id:D6}";
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            _storage.Delete(stored); // không để lại file mồ côi
            throw;
        }

        return await GetAsync(doc.Id, ct);
    }

    public async Task<DocumentFile> OpenFileAsync(int id, CancellationToken ct)
    {
        var doc = await Visible(_db.Documents.AsNoTracking()).FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy tài liệu.");
        return new DocumentFile(_storage.Open(doc.StoredFileName), doc.ContentType, doc.FileName);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var doc = await Visible(_db.Documents).FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy tài liệu.");

        _db.Documents.Remove(doc);
        await _db.SaveChangesAsync(ct);
        _storage.Delete(doc.StoredFileName);
    }
}
