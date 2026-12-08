using System.ComponentModel.DataAnnotations;
using ELearning.Application.Common.Models;
using ELearning.Application.TrainingPlans;
using ELearning.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ELearning.API.Controllers;

public class SetCompletionForm
{
    public bool Completed { get; set; }

    /// <summary>Ghi chú của nhân viên (không bắt buộc).</summary>
    [MaxLength(2000)] public string? Note { get; set; }

    /// <summary>Tệp đính kèm (không bắt buộc).</summary>
    public List<IFormFile>? Files { get; set; }
}

[ApiController]
[Route("api/training-plans")]
[Authorize]
public class TrainingPlansController : ControllerBase
{
    // Cấp trên giao cho cấp dưới: Admin > Manager > Mentor > IDL (IDL không có cấp dưới).
    private const string Assigners = $"{AppRoles.Admin},{AppRoles.Manager},{AppRoles.Mentor}";

    private readonly ITrainingPlanService _service;
    public TrainingPlansController(ITrainingPlanService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<PagedResult<TrainingPlanSummaryDto>>> List([FromQuery] TrainingPlanQuery query, CancellationToken ct) =>
        Ok(await _service.ListAsync(query, ct));

    /// <summary>Dashboard: kế hoạch được giao cho tôi và kế hoạch tôi đã giao (theo quyền xem).</summary>
    [HttpGet("stats")]
    public async Task<ActionResult<TrainingPlanStatsDto>> Stats(CancellationToken ct) =>
        Ok(await _service.GetStatsAsync(ct));

    /// <summary>Nhân viên cấp dưới có thể được giao kế hoạch (Admin: mọi bộ phận; còn lại: cùng bộ phận).</summary>
    [HttpGet("assignees"), Authorize(Roles = Assigners)]
    public async Task<ActionResult<List<AssigneeDto>>> Assignees(CancellationToken ct) =>
        Ok(await _service.ListAssigneesAsync(ct));

    /// <summary>Số kế hoạch chưa hoàn thành / quá hạn của người đang đăng nhập (cho chấm đỏ trên menu).</summary>
    [HttpGet("notifications")]
    public async Task<ActionResult<PlanNotificationDto>> Notifications(CancellationToken ct) =>
        Ok(await _service.GetNotificationsAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TrainingPlanDetailDto>> Get(int id, CancellationToken ct) =>
        Ok(await _service.GetAsync(id, ct));

    /// <summary>Giao kế hoạch đào tạo (D.D + nhiều kế hoạch nhỏ) cho nhân viên cấp dưới.</summary>
    [HttpPost, Authorize(Roles = Assigners)]
    public async Task<ActionResult<TrainingPlanDetailDto>> Create(CreateTrainingPlanRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    /// <summary>
    /// Nhân viên được giao đánh dấu kế hoạch nhỏ đã / chưa hoàn thành (multipart/form-data).
    /// Ghi chú và tệp đính kèm không bắt buộc; gọi lại với Completed=true để sửa ghi chú / thêm tệp.
    /// </summary>
    [HttpPut("{id:int}/tasks/{taskId:int}/completion")]
    [DisableRequestSizeLimit]
    public async Task<ActionResult<TrainingPlanDetailDto>> SetCompletion(
        int id, int taskId, [FromForm] SetCompletionForm form, CancellationToken ct)
    {
        var streams = new List<Stream>();
        try
        {
            var files = new List<NewAttachment>();
            foreach (var f in form.Files ?? new List<IFormFile>())
            {
                var stream = f.OpenReadStream();
                streams.Add(stream);
                files.Add(new NewAttachment(f.FileName, f.Length, stream));
            }
            var command = new SetCompletionCommand(form.Completed, form.Note, files);
            return Ok(await _service.SetTaskCompletionAsync(id, taskId, command, ct));
        }
        finally
        {
            foreach (var s in streams) await s.DisposeAsync();
        }
    }

    /// <summary>Xem (mặc định) hoặc tải (?download=true) tệp đính kèm.</summary>
    [HttpGet("{id:int}/tasks/{taskId:int}/attachments/{attachmentId:int}")]
    public async Task<IActionResult> GetAttachment(
        int id, int taskId, int attachmentId, [FromQuery] bool download = false, CancellationToken ct = default)
    {
        var file = await _service.OpenAttachmentAsync(id, taskId, attachmentId, ct);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return download
            ? File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: true)
            : File(file.Content, file.ContentType, enableRangeProcessing: true);
    }

    [HttpDelete("{id:int}/tasks/{taskId:int}/attachments/{attachmentId:int}")]
    public async Task<ActionResult<TrainingPlanDetailDto>> DeleteAttachment(
        int id, int taskId, int attachmentId, CancellationToken ct) =>
        Ok(await _service.RemoveAttachmentAsync(id, taskId, attachmentId, ct));

    /// <summary>Người giao gia hạn deadline của cả kế hoạch (kế hoạch lớn).</summary>
    [HttpPut("{id:int}/deadline"), Authorize(Roles = Assigners)]
    public async Task<ActionResult<TrainingPlanDetailDto>> ExtendPlanDeadline(
        int id, ExtendDeadlineRequest request, CancellationToken ct) =>
        Ok(await _service.ExtendPlanDeadlineAsync(id, request, ct));

    /// <summary>Người giao đặt lại deadline mới cho kế hoạch nhỏ quá hạn.</summary>
    [HttpPut("{id:int}/tasks/{taskId:int}/deadline"), Authorize(Roles = Assigners)]
    public async Task<ActionResult<TrainingPlanDetailDto>> ExtendDeadline(
        int id, int taskId, ExtendDeadlineRequest request, CancellationToken ct) =>
        Ok(await _service.ExtendTaskDeadlineAsync(id, taskId, request, ct));

    /// <summary>Người giao đánh giá Pass / Fail khi nhân viên đã hoàn thành mọi kế hoạch nhỏ.</summary>
    [HttpPost("{id:int}/evaluation"), Authorize(Roles = Assigners)]
    public async Task<ActionResult<TrainingPlanDetailDto>> Evaluate(int id, EvaluateRequest request, CancellationToken ct) =>
        Ok(await _service.EvaluateAsync(id, request, ct));

    [HttpDelete("{id:int}"), Authorize(Roles = Assigners)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
