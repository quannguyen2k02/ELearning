using ELearning.Application.Common.Models;
using ELearning.Application.TrainingPlans;
using ELearning.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/training-plans")]
[Authorize]
public class TrainingPlansController : ControllerBase
{
    private readonly ITrainingPlanService _service;
    public TrainingPlansController(ITrainingPlanService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<PagedResult<TrainingPlanSummaryDto>>> List([FromQuery] TrainingPlanQuery query, CancellationToken ct) =>
        Ok(await _service.ListAsync(query, ct));

    /// <summary>Danh sách nhân viên có thể giao kế hoạch (Mentor: cùng bộ phận; Admin: tất cả).</summary>
    [HttpGet("assignees"), Authorize(Roles = $"{AppRoles.Mentor},{AppRoles.Admin}")]
    public async Task<ActionResult<List<AssigneeDto>>> Assignees(CancellationToken ct) =>
        Ok(await _service.ListAssigneesAsync(ct));

    /// <summary>Số kế hoạch chưa hoàn thành / quá hạn của người đang đăng nhập (cho chấm đỏ trên menu).</summary>
    [HttpGet("notifications")]
    public async Task<ActionResult<PlanNotificationDto>> Notifications(CancellationToken ct) =>
        Ok(await _service.GetNotificationsAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TrainingPlanDetailDto>> Get(int id, CancellationToken ct) =>
        Ok(await _service.GetAsync(id, ct));

    /// <summary>Mentor giao kế hoạch đào tạo (gồm nhiều kế hoạch nhỏ + deadline) cho nhân viên.</summary>
    [HttpPost, Authorize(Roles = $"{AppRoles.Mentor},{AppRoles.Admin}")]
    public async Task<ActionResult<TrainingPlanDetailDto>> Create(CreateTrainingPlanRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    /// <summary>Nhân viên đánh dấu kế hoạch nhỏ đã / chưa hoàn thành.</summary>
    [HttpPut("{id:int}/tasks/{taskId:int}/completion")]
    public async Task<ActionResult<TrainingPlanDetailDto>> SetCompletion(
        int id, int taskId, SetCompletionRequest request, CancellationToken ct) =>
        Ok(await _service.SetTaskCompletionAsync(id, taskId, request.Completed, ct));

    /// <summary>Mentor gia hạn deadline của cả kế hoạch (kế hoạch lớn).</summary>
    [HttpPut("{id:int}/deadline"), Authorize(Roles = $"{AppRoles.Mentor},{AppRoles.Admin}")]
    public async Task<ActionResult<TrainingPlanDetailDto>> ExtendPlanDeadline(
        int id, ExtendDeadlineRequest request, CancellationToken ct) =>
        Ok(await _service.ExtendPlanDeadlineAsync(id, request, ct));

    /// <summary>Mentor đặt lại deadline mới cho kế hoạch nhỏ quá hạn.</summary>
    [HttpPut("{id:int}/tasks/{taskId:int}/deadline"), Authorize(Roles = $"{AppRoles.Mentor},{AppRoles.Admin}")]
    public async Task<ActionResult<TrainingPlanDetailDto>> ExtendDeadline(
        int id, int taskId, ExtendDeadlineRequest request, CancellationToken ct) =>
        Ok(await _service.ExtendTaskDeadlineAsync(id, taskId, request, ct));

    /// <summary>Mentor đánh giá Pass / Fail khi nhân viên đã hoàn thành mọi kế hoạch nhỏ.</summary>
    [HttpPost("{id:int}/evaluation"), Authorize(Roles = $"{AppRoles.Mentor},{AppRoles.Admin}")]
    public async Task<ActionResult<TrainingPlanDetailDto>> Evaluate(int id, EvaluateRequest request, CancellationToken ct) =>
        Ok(await _service.EvaluateAsync(id, request, ct));

    [HttpDelete("{id:int}"), Authorize(Roles = $"{AppRoles.Mentor},{AppRoles.Admin}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
