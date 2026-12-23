using System.ComponentModel.DataAnnotations;
using ELearning.API.Filters;
using ELearning.Application.Common.Models;
using ELearning.Application.Documents;
using ELearning.Domain.Common;
using ELearning.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/documents")]
[Authorize]
public class DocumentsController : ControllerBase
{
    private readonly IDocumentService _service;
    private readonly IDocumentFolderService _folders;

    public DocumentsController(IDocumentService service, IDocumentFolderService folders)
    {
        _service = service;
        _folders = folders;
    }

    /// <summary>Tìm theo tên hoặc mã tài liệu, lọc theo bộ phận / loại file.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<DocumentDto>>> Search([FromQuery] DocumentQuery query, CancellationToken ct) =>
        Ok(await _service.SearchAsync(query, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DocumentDto>> Get(int id, CancellationToken ct) =>
        Ok(await _service.GetAsync(id, ct));

    /// <summary>
    /// Mọi người dùng đã đăng nhập đều đẩy được tài liệu (không-Admin chỉ cho bộ phận mình). Mỗi lần đẩy tạo một mã mới, tên gắn thêm ngày đẩy lên.
    /// Đọc thẳng luồng multipart vào kho lưu (không buffer ra file tạm) và chỉ cho một số upload chạy đồng thời
    /// (policy "uploads") để API vẫn phản hồi nhanh với người dùng khác.
    /// Các trường thông tin (Title, Description, DepartmentId, Category, FolderId) phải đứng TRƯỚC trường File trong form.
    /// </summary>
    [HttpPost]
    [DisableRequestSizeLimit]
    [DisableFormValueModelBinding]
    [EnableRateLimiting("uploads")]
    public async Task<ActionResult<DocumentDto>> Upload(CancellationToken ct)
    {
        if (!MediaTypeHeaderValue.TryParse(Request.ContentType, out var mediaType) ||
            !mediaType.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase))
            throw new DomainException("Yêu cầu phải ở dạng multipart/form-data.");

        var boundary = HeaderUtilities.RemoveQuotes(mediaType.Boundary).Value;
        if (string.IsNullOrWhiteSpace(boundary))
            throw new DomainException("Thiếu boundary của multipart/form-data.");

        var log = HttpContext.RequestServices.GetRequiredService<ILogger<DocumentsController>>();
        log.LogInformation("Upload bắt đầu: Content-Type={Type}, Content-Length={Len}, Protocol={Proto}",
            Request.ContentType, Request.ContentLength, Request.Protocol);
        var reader = new MultipartReader(boundary, Request.Body);
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        MultipartSection? section;
        while ((section = await reader.ReadNextSectionAsync(ct)) != null)
        {
            if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var disposition) ||
                !disposition.DispositionType.Equals("form-data"))
                continue;

            var name = HeaderUtilities.RemoveQuotes(disposition.Name).Value ?? "";
            log.LogInformation("Upload: đọc section '{Name}'", name);
            var hasFile = !StringSegment.IsNullOrEmpty(disposition.FileName) ||
                          !StringSegment.IsNullOrEmpty(disposition.FileNameStar);

            if (!hasFile)
            {
                // Trường văn bản: đọc giá trị (giới hạn kích thước để tránh bị lạm dụng).
                using var textReader = new StreamReader(section.Body, System.Text.Encoding.UTF8, leaveOpen: true);
                var buffer = new char[4097];
                var read = await textReader.ReadBlockAsync(buffer, 0, buffer.Length);
                if (read > 4096) throw new DomainException($"Trường '{name}' quá dài.");
                fields[name] = new string(buffer, 0, read);
                continue;
            }

            if (!name.Equals("File", StringComparison.OrdinalIgnoreCase)) continue;

            var title = (fields.GetValueOrDefault("Title") ?? "").Trim();
            if (title.Length == 0) throw new DomainException("Vui lòng nhập tên tài liệu.");
            if (title.Length > 300) throw new DomainException("Tên tài liệu tối đa 300 ký tự.");

            var description = fields.GetValueOrDefault("Description");
            if (description is { Length: > 2000 }) throw new DomainException("Mô tả tối đa 2000 ký tự.");

            if (!int.TryParse(fields.GetValueOrDefault("DepartmentId"), out var departmentId) || departmentId < 1)
                throw new DomainException("Vui lòng chọn bộ phận.");

            var categoryText = fields.GetValueOrDefault("Category");
            var category = DocumentCategory.Overview;
            if (!string.IsNullOrWhiteSpace(categoryText) &&
                (!Enum.TryParse(categoryText, true, out category) || !Enum.IsDefined(category)))
                throw new DomainException("Vui lòng chọn loại tài liệu (Tổng quan / Chuyên môn).");

            int? folderId = null;
            var folderText = fields.GetValueOrDefault("FolderId");
            if (!string.IsNullOrWhiteSpace(folderText))
            {
                if (!int.TryParse(folderText, out var fid)) throw new DomainException("Thư mục không hợp lệ.");
                folderId = fid;
            }

            var fileName = HeaderUtilities.RemoveQuotes(
                !StringSegment.IsNullOrEmpty(disposition.FileNameStar) ? disposition.FileNameStar : disposition.FileName).Value ?? "";

            var result = await _service.UploadAsync(
                new UploadDocumentCommand(title, description, departmentId, category, folderId, fileName, section.Body), ct);
            return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
        }

        throw new DomainException("Vui lòng chọn file để tải lên.");
    }

    /// <summary>Duyệt thư mục: thư mục con + tài liệu của thư mục hiện tại (hoặc tìm kiếm trong tab).</summary>
    [HttpGet("browse")]
    public async Task<ActionResult<FolderContentsDto>> Browse([FromQuery] FolderContentsQuery query, CancellationToken ct) =>
        Ok(await _folders.GetContentsAsync(query, ct));

    /// <summary>Tạo thư mục (Manager / Admin), có thể lồng trong thư mục khác.</summary>
    [HttpPost("folders")]
    [Authorize(Roles = $"{AppRoles.Manager},{AppRoles.Admin}")]
    public async Task<ActionResult<DocumentFolderDto>> CreateFolder(CreateFolderRequest request, CancellationToken ct) =>
        Ok(await _folders.CreateAsync(request, ct));

    /// <summary>Đổi tên / mô tả thư mục.</summary>
    [HttpPut("folders/{id:int}")]
    [Authorize(Roles = $"{AppRoles.Manager},{AppRoles.Admin}")]
    public async Task<ActionResult<DocumentFolderDto>> UpdateFolder(int id, UpdateFolderRequest request, CancellationToken ct) =>
        Ok(await _folders.UpdateAsync(id, request, ct));

    /// <summary>Xóa thư mục rỗng (không còn thư mục con hoặc tài liệu).</summary>
    [HttpDelete("folders/{id:int}")]
    [Authorize(Roles = $"{AppRoles.Manager},{AppRoles.Admin}")]
    public async Task<IActionResult> DeleteFolder(int id, CancellationToken ct)
    {
        await _folders.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>Xem trực tiếp (inline) hoặc tải về (?download=true). Hỗ trợ Range để tua video.</summary>
    [HttpGet("{id:int}/file")]
    public async Task<IActionResult> GetFile(int id, [FromQuery] bool download = false, CancellationToken ct = default)
    {
        var file = await _service.OpenFileAsync(id, ct);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return download
            ? base.File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: true)
            : base.File(file.Content, file.ContentType, enableRangeProcessing: true);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{AppRoles.Manager},{AppRoles.Admin}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
