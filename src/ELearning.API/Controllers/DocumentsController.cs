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
    [Required] public IFormFile File { get; set; } = null!;
}

[ApiController]
[Route("api/documents")]
[Authorize]
public class DocumentsController : ControllerBase
{
    private readonly IDocumentService _service;
    public DocumentsController(IDocumentService service) => _service = service;

    /// <summary>Tìm theo tên hoặc mã tài liệu, lọc theo bộ phận / loại file.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<DocumentDto>>> Search([FromQuery] DocumentQuery query, CancellationToken ct) =>
        Ok(await _service.SearchAsync(query, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DocumentDto>> Get(int id, CancellationToken ct) =>
        Ok(await _service.GetAsync(id, ct));

    /// <summary>Manager / Admin đẩy tài liệu mới. Mỗi lần đẩy tạo một mã mới, tên gắn thêm ngày đẩy lên.</summary>
    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Manager},{AppRoles.Admin}")]
    [DisableRequestSizeLimit]
    public async Task<ActionResult<DocumentDto>> Upload([FromForm] UploadDocumentForm form, CancellationToken ct)
    {
        await using var stream = form.File.OpenReadStream();
        var result = await _service.UploadAsync(
            new UploadDocumentCommand(form.Title, form.Description, form.DepartmentId, form.Category,
                form.File.FileName, form.File.Length, stream), ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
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
