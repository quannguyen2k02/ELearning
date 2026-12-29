using System.ComponentModel.DataAnnotations;
using ELearning.Domain.Entities;
using ELearning.Domain.Enums;

namespace ELearning.Application.TrainingPlans;

public record DeadlineChangeDto(DateTime OldDeadline, DateTime NewDeadline, DateTime ChangedAt, string? Reason);

public record TrainingTaskDto(
    int Id,
    string Title,
    string? Description,
    DateTime Deadline,
    bool IsCompleted,
    DateTime? CompletedAt,
    bool IsOverdue,
    List<DeadlineChangeDto> DeadlineChanges,
    string? CompletionNote,
    List<TaskAttachmentDto> Attachments,
    bool? IsPassed,
    string? EvaluationComment,
    DateTime? EvaluatedAt);

public record TaskAttachmentDto(int Id, string FileName, long FileSize, string ContentType, DateTime UploadedAt);

public record NewAttachment(string FileName, long Length, Stream Content);

/// <summary>Hoàn thành (hoặc bỏ hoàn thành) một kế hoạch nhỏ; ghi chú và tệp đều không bắt buộc.</summary>
public record SetCompletionCommand(bool Completed, string? Note, IReadOnlyList<NewAttachment> Files);

public record TrainingPlanSummaryDto(
    int Id,
    string Title,
    int EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    string DepartmentName,
    int MentorId,
    string MentorName,
    DateTime Deadline,
    bool IsOverdue,
    PlanStatus Status,
    int TotalTasks,
    int CompletedTasks,
    int OverdueTasks,
    DateTime CreatedAt,
    DateTime? EvaluatedAt);

public record TrainingPlanDetailDto(
    int Id,
    string Title,
    string? Description,
    int EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    string DepartmentName,
    int MentorId,
    string MentorName,
    DateTime Deadline,
    bool IsOverdue,
    PlanStatus Status,
    string? EvaluationComment,
    DateTime CreatedAt,
    DateTime? EvaluatedAt,
    List<DeadlineChangeDto> DeadlineChanges,
    List<TrainingTaskDto> Tasks);

/// <summary>Dữ liệu cho chấm đỏ thông báo của nhân viên được giao kế hoạch.</summary>
public record PlanNotificationDto(int PendingPlans, int OverduePlans, int OverdueTasks);

/// <summary>Một nhóm số liệu trên dashboard kế hoạch đào tạo.</summary>
public record PlanStatsGroupDto(
    int TotalPlans,
    int CompletedPlans,
    int RemainingPlans,
    int InProgressPlans,
    int AwaitingEvaluationPlans,
    int PassedPlans,
    int FailedPlans,
    int OverduePlans,
    int TotalTasks,
    int CompletedTasks,
    int OverdueTasks);

/// <summary>
/// Dashboard kế hoạch đào tạo:
/// Received = phần nhân viên nhận/phụ trách (Admin, Manager: theo phạm vi quyền xem),
/// Given = phần do chính nhân viên giao cho người khác.
/// </summary>
public record TrainingPlanStatsDto(PlanStatsGroupDto Received, PlanStatsGroupDto Given);

/// <summary>Số liệu của một bộ phận trên trang Tổng quan (chỉ Admin).</summary>
public record DepartmentStatsDto(int DepartmentId, string DepartmentName, PlanStatsGroupDto Stats);

/// <summary>Số liệu của một nhân viên trên trang Tổng quan.</summary>
public record EmployeeStatsDto(
    int EmployeeId, string EmployeeCode, string FullName, Role Role,
    int DepartmentId, string DepartmentName, PlanStatsGroupDto Stats);

/// <summary>
/// Dữ liệu trang Tổng quan (đã lọc theo khoảng ngày giao):
/// Overview theo vai trò — Admin: tất cả; Manager: bộ phận mình;
/// Mentor: kế hoạch do mình giao; IDL: kế hoạch được giao cho mình.
/// ByDepartment chỉ có ở Admin, MyPlans chỉ có ở IDL.
/// </summary>
public record TrainingPlanDashboardDto(
    PlanStatsGroupDto Overview,
    List<DepartmentStatsDto> ByDepartment,
    List<EmployeeStatsDto> ByEmployee,
    List<TrainingPlanSummaryDto> MyPlans);

/// <summary>Nhân viên có thể được giao kế hoạch (dùng cho dropdown khi tạo kế hoạch).</summary>
public record AssigneeDto(int Id, string EmployeeCode, string FullName, Role Role, string DepartmentName);

public class CreateTaskRequest
{
    [Required, MaxLength(300)] public string Title { get; set; } = "";
    [MaxLength(1000)] public string? Description { get; set; }
    public DateTime Deadline { get; set; }
}

public class CreateTrainingPlanRequest
{
    [Required, MaxLength(300)] public string Title { get; set; } = "";
    [MaxLength(2000)] public string? Description { get; set; }
    public int EmployeeId { get; set; }

    /// <summary>Deadline (D.D) của cả kế hoạch; deadline các kế hoạch nhỏ không được vượt quá.</summary>
    public DateTime Deadline { get; set; }
    [Required, MinLength(1)] public List<CreateTaskRequest> Tasks { get; set; } = new();
}

public class ExtendDeadlineRequest
{
    public DateTime NewDeadline { get; set; }
    [MaxLength(500)] public string? Reason { get; set; }
}

/// <summary>Mentor đánh giá một kế hoạch nhỏ (Không đạt bắt buộc có lý do).</summary>
public class EvaluateTaskRequest
{
    public bool Passed { get; set; }
    [MaxLength(2000)] public string? Comment { get; set; }
}

/// <summary>Mentor đánh Fail cả kế hoạch lớn, bắt buộc có lý do.</summary>
public class FailPlanRequest
{
    [Required, MaxLength(2000)] public string Reason { get; set; } = "";
}

public class TrainingPlanQuery
{
    public PlanStatus? Status { get; set; }
    public int? EmployeeId { get; set; }

    /// <summary>Chỉ Admin được lọc theo bộ phận (vai trò khác tự bị giới hạn theo quyền xem).</summary>
    public int? DepartmentId { get; set; }

    /// <summary>Lọc theo ngày giao kế hoạch: từ ... đến ... (bao gồm cả hai đầu).</summary>
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public static class TrainingPlanMapper
{
    public static TrainingPlanSummaryDto ToSummary(TrainingPlan p, DateTime now) => new(
        p.Id, p.Title, p.EmployeeId, p.Employee.EmployeeCode, p.Employee.FullName,
        p.Employee.Department?.Name ?? "",
        p.MentorId, p.Mentor.FullName, p.Deadline, p.IsOverdue(now), p.Status,
        p.Tasks.Count, p.Tasks.Count(t => t.IsCompleted), p.Tasks.Count(t => t.IsOverdue(now)),
        p.CreatedAt, p.EvaluatedAt);

    public static TrainingPlanDetailDto ToDetail(TrainingPlan p, DateTime now) => new(
        p.Id, p.Title, p.Description, p.EmployeeId, p.Employee.EmployeeCode, p.Employee.FullName,
        p.Employee.Department?.Name ?? "",
        p.MentorId, p.Mentor.FullName, p.Deadline, p.IsOverdue(now), p.Status, p.EvaluationComment,
        p.CreatedAt, p.EvaluatedAt,
        p.DeadlineChanges.OrderBy(c => c.ChangedAt)
            .Select(c => new DeadlineChangeDto(c.OldDeadline, c.NewDeadline, c.ChangedAt, c.Reason)).ToList(),
        p.Tasks.OrderBy(t => t.Id).Select(t => new TrainingTaskDto(
            t.Id, t.Title, t.Description, t.Deadline, t.IsCompleted, t.CompletedAt, t.IsOverdue(now),
            t.DeadlineChanges.OrderBy(c => c.ChangedAt)
                .Select(c => new DeadlineChangeDto(c.OldDeadline, c.NewDeadline, c.ChangedAt, c.Reason)).ToList(),
            t.CompletionNote,
            t.Attachments.OrderBy(a => a.Id)
                .Select(a => new TaskAttachmentDto(a.Id, a.FileName, a.FileSize, a.ContentType, a.UploadedAt)).ToList(),
            t.IsPassed, t.EvaluationComment, t.EvaluatedAt
        )).ToList());
}
