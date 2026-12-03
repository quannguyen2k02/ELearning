using ELearning.Domain.Common;
using ELearning.Domain.Enums;

namespace ELearning.Domain.Entities;

/// <summary>Kế hoạch đào tạo do mentor giao cho nhân viên, gồm nhiều kế hoạch nhỏ (TrainingTask) mỗi cái có deadline.</summary>
public class TrainingPlan
{
    private TrainingPlan() { } // EF Core

    public TrainingPlan(string title, string? description, int employeeId, int mentorId, DateTime nowUtc)
    {
        Title = title;
        Description = description;
        EmployeeId = employeeId;
        MentorId = mentorId;
        CreatedAt = nowUtc;
        Status = PlanStatus.InProgress;
    }

    public int Id { get; private set; }
    public string Title { get; private set; } = "";
    public string? Description { get; private set; }

    public int EmployeeId { get; private set; }
    public Employee Employee { get; private set; } = null!;

    public int MentorId { get; private set; }
    public Employee Mentor { get; private set; } = null!;

    public PlanStatus Status { get; private set; }
    public string? EvaluationComment { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? EvaluatedAt { get; private set; }

    public ICollection<TrainingTask> Tasks { get; private set; } = new List<TrainingTask>();

    public bool IsEvaluated => Status is PlanStatus.Passed or PlanStatus.Failed;

    public TrainingTask AddTask(string title, string? description, DateTime deadlineUtc, DateTime nowUtc)
    {
        EnsureNotEvaluated();
        if (deadlineUtc <= nowUtc)
            throw new DomainException("Deadline phải ở tương lai.");

        var task = new TrainingTask(title, description, deadlineUtc);
        Tasks.Add(task);
        RecalculateStatus();
        return task;
    }

    /// <summary>Nhân viên đánh dấu hoàn thành / chưa hoàn thành một kế hoạch nhỏ.</summary>
    public void SetTaskCompletion(int taskId, bool completed, DateTime nowUtc)
    {
        EnsureNotEvaluated();
        var task = FindTask(taskId);
        if (completed) task.MarkCompleted(nowUtc);
        else task.MarkIncomplete();
        RecalculateStatus();
    }

    /// <summary>Mentor đặt lại deadline cho kế hoạch nhỏ đã quá hạn.</summary>
    public void ExtendTaskDeadline(int taskId, DateTime newDeadlineUtc, int changedById, string? reason, DateTime nowUtc)
    {
        EnsureNotEvaluated();
        FindTask(taskId).ExtendDeadline(newDeadlineUtc, changedById, reason, nowUtc);
    }

    /// <summary>Mentor đánh giá Pass / Fail sau khi mọi kế hoạch nhỏ hoàn thành.</summary>
    public void Evaluate(bool passed, string? comment, DateTime nowUtc)
    {
        EnsureNotEvaluated();
        if (Status != PlanStatus.AwaitingEvaluation)
            throw new DomainException("Chỉ có thể đánh giá khi tất cả kế hoạch nhỏ đã hoàn thành.");

        Status = passed ? PlanStatus.Passed : PlanStatus.Failed;
        EvaluationComment = comment;
        EvaluatedAt = nowUtc;
    }

    private void RecalculateStatus()
    {
        if (IsEvaluated) return;
        Status = Tasks.Count > 0 && Tasks.All(t => t.IsCompleted)
            ? PlanStatus.AwaitingEvaluation
            : PlanStatus.InProgress;
    }

    private TrainingTask FindTask(int taskId) =>
        Tasks.FirstOrDefault(t => t.Id == taskId)
        ?? throw new DomainException("Không tìm thấy kế hoạch nhỏ trong kế hoạch này.");

    private void EnsureNotEvaluated()
    {
        if (IsEvaluated)
            throw new DomainException("Kế hoạch đã được đánh giá, không thể thay đổi.");
    }
}
