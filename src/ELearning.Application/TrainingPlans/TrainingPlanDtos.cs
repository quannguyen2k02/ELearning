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
    List<DeadlineChangeDto> DeadlineChanges);

public record TrainingPlanSummaryDto(
    int Id,
    string Title,
    int EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    int MentorId,
    string MentorName,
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
    int MentorId,
    string MentorName,
    PlanStatus Status,
    string? EvaluationComment,
    DateTime CreatedAt,
    DateTime? EvaluatedAt,
    List<TrainingTaskDto> Tasks);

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
    [Required, MinLength(1)] public List<CreateTaskRequest> Tasks { get; set; } = new();
}

public class SetCompletionRequest
{
    public bool Completed { get; set; }
}

public class ExtendDeadlineRequest
{
    public DateTime NewDeadline { get; set; }
    [MaxLength(500)] public string? Reason { get; set; }
}

public class EvaluateRequest
{
    public bool Passed { get; set; }
    [MaxLength(2000)] public string? Comment { get; set; }
}

public class TrainingPlanQuery
{
    public PlanStatus? Status { get; set; }
    public int? EmployeeId { get; set; }
}

public static class TrainingPlanMapper
{
    public static TrainingPlanSummaryDto ToSummary(TrainingPlan p, DateTime now) => new(
        p.Id, p.Title, p.EmployeeId, p.Employee.EmployeeCode, p.Employee.FullName,
        p.MentorId, p.Mentor.FullName, p.Status,
        p.Tasks.Count, p.Tasks.Count(t => t.IsCompleted), p.Tasks.Count(t => t.IsOverdue(now)),
        p.CreatedAt, p.EvaluatedAt);

    public static TrainingPlanDetailDto ToDetail(TrainingPlan p, DateTime now) => new(
        p.Id, p.Title, p.Description, p.EmployeeId, p.Employee.EmployeeCode, p.Employee.FullName,
        p.MentorId, p.Mentor.FullName, p.Status, p.EvaluationComment, p.CreatedAt, p.EvaluatedAt,
        p.Tasks.OrderBy(t => t.Id).Select(t => new TrainingTaskDto(
            t.Id, t.Title, t.Description, t.Deadline, t.IsCompleted, t.CompletedAt, t.IsOverdue(now),
            t.DeadlineChanges.OrderBy(c => c.ChangedAt)
                .Select(c => new DeadlineChangeDto(c.OldDeadline, c.NewDeadline, c.ChangedAt, c.Reason)).ToList()
        )).ToList());
}
