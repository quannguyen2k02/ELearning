using System.ComponentModel.DataAnnotations;
using ELearning.Application.Common.Models;
using ELearning.Application.Documents;
using ELearning.Domain.Common;
using ELearning.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ELearning.API.Controllers;

public class UploadDocumentForm
{
    [Required, MaxLength(300)] public string Title { get; set; } = "";
    [MaxLength(2000)] public string? Description { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn bộ phận.")] public int DepartmentId { get; set; }

    /// <summary>Overview (tổng quan) hoặc Professional (chuyên môn).</summary>
    public DocumentCategory Category { get; set; } = DocumentCategory.Overview;

    /// <summary>Thư mục nhận tài liệu; bỏ trống = thư mục gốc.</summary>
    public int? FolderId { get; set; }
    [Required] public IFormFile File { get; set; } = null!;
}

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

    /// <summary>Mọi người dùng đã đăng nhập đều đẩy được tài liệu (không-Admin chỉ cho bộ phận mình). Mỗi lần đẩy tạo một mã mới, tên gắn thêm ngày đẩy lên.</summary>
    [HttpPost]
    [DisableRequestSizeLimit]
    public async Task<ActionResult<DocumentDto>> Upload([FromForm] UploadDocumentForm form, CancellationToken ct)
    {
        await using var stream = form.File.OpenReadStream();
        var result = await _service.UploadAsync(
            new UploadDocumentCommand(form.Title, form.Description, form.DepartmentId, form.Category,
                form.FolderId, form.File.FileName, form.File.Length, stream), ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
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
