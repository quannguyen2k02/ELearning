using ELearning.Domain.Common;
using ELearning.Domain.Enums;

namespace ELearning.Domain.Entities;

/// <summary>
/// Kế hoạch đào tạo do mentor giao cho nhân viên. Có deadline riêng (kế hoạch lớn) và gồm nhiều
/// kế hoạch nhỏ (TrainingTask), mỗi kế hoạch nhỏ có deadline không vượt quá deadline kế hoạch lớn.
/// </summary>
public class TrainingPlan
{
    private TrainingPlan() { } // EF Core

    public TrainingPlan(string title, string? description, int employeeId, int mentorId,
        DateTime deadlineUtc, DateTime nowUtc)
    {
        if (deadlineUtc <= nowUtc)
            throw new DomainException("Deadline của kế hoạch phải ở tương lai.");

        Title = title;
        Description = description;
        EmployeeId = employeeId;
        MentorId = mentorId;
        Deadline = deadlineUtc;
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

    /// <summary>Deadline (D.D) của kế hoạch lớn.</summary>
    public DateTime Deadline { get; private set; }

    public PlanStatus Status { get; private set; }
    public string? EvaluationComment { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? EvaluatedAt { get; private set; }

    public ICollection<TrainingTask> Tasks { get; private set; } = new List<TrainingTask>();
    public ICollection<PlanDeadlineChange> DeadlineChanges { get; private set; } = new List<PlanDeadlineChange>();

    public bool IsEvaluated => Status is PlanStatus.Passed or PlanStatus.Failed;

    /// <summary>Kế hoạch quá hạn: vẫn còn việc chưa xong mà đã qua deadline.</summary>
    public bool IsOverdue(DateTime nowUtc) => Status == PlanStatus.InProgress && Deadline < nowUtc;

    public TrainingTask AddTask(string title, string? description, DateTime deadlineUtc, DateTime nowUtc)
    {
        EnsureNotEvaluated();
        if (deadlineUtc <= nowUtc)
            throw new DomainException("Deadline phải ở tương lai.");
        if (deadlineUtc > Deadline)
            throw new DomainException("Deadline của kế hoạch nhỏ không được vượt quá deadline của kế hoạch lớn.");

        var task = new TrainingTask(title, description, deadlineUtc);
        Tasks.Add(task);
        RecalculateStatus();
        return task;
    }

    /// <summary>Mentor sửa một kế hoạch nhỏ khi kế hoạch đã được giao.</summary>
    public void UpdateTask(int taskId, string title, string? description, DateTime deadlineUtc, int changedById, DateTime nowUtc)
    {
        EnsureNotEvaluated();
        var task = FindTask(taskId);
        if (deadlineUtc != task.Deadline)
        {
            if (deadlineUtc <= nowUtc)
                throw new DomainException("Deadline mới phải ở tương lai.");
            if (deadlineUtc > Deadline)
                throw new DomainException("Deadline của kế hoạch nhỏ không được vượt quá deadline của kế hoạch lớn.");
        }
        task.Update(title, description, deadlineUtc, changedById, nowUtc);
        RecalculateStatus();
    }

    /// <summary>Mentor xóa một kế hoạch nhỏ. Trả về kế hoạch nhỏ đã gỡ để service xóa tệp đính kèm.</summary>
    public TrainingTask RemoveTask(int taskId)
    {
        EnsureNotEvaluated();
        var task = FindTask(taskId);
        if (Tasks.Count <= 1)
            throw new DomainException("Kế hoạch phải có ít nhất một kế hoạch nhỏ.");
        Tasks.Remove(task);
        RecalculateStatus();
        return task;
    }

    /// <summary>Mentor đánh giá từng kế hoạch nhỏ. Khi mọi kế hoạch nhỏ đều xong và đạt, kế hoạch lớn tự đạt.</summary>
    public void EvaluateTask(int taskId, bool passed, string? comment, DateTime nowUtc)
    {
        EnsureNotEvaluated();
        FindTask(taskId).Evaluate(passed, comment, nowUtc);
        RecalculateStatus(nowUtc);
    }

    /// <summary>Nhân viên đánh dấu hoàn thành (kèm ghi chú tùy chọn) / chưa hoàn thành một kế hoạch nhỏ.</summary>
    public void SetTaskCompletion(int taskId, bool completed, string? note, DateTime nowUtc)
    {
        EnsureNotEvaluated();
        var task = FindTask(taskId);
        if (completed) task.MarkCompleted(nowUtc, note);
        else task.MarkIncomplete();
        RecalculateStatus();
    }

    public TaskAttachment AddTaskAttachment(int taskId, string fileName, string storedFileName,
        string contentType, long size, DateTime nowUtc)
    {
        EnsureNotEvaluated();
        return FindTask(taskId).AddAttachment(fileName, storedFileName, contentType, size, nowUtc);
    }

    public TaskAttachment RemoveTaskAttachment(int taskId, int attachmentId)
    {
        EnsureNotEvaluated();
        return FindTask(taskId).RemoveAttachment(attachmentId);
    }

    /// <summary>Mentor đặt lại deadline cho kế hoạch nhỏ đã quá hạn.</summary>
    public void ExtendTaskDeadline(int taskId, DateTime newDeadlineUtc, int changedById, string? reason, DateTime nowUtc)
    {
        EnsureNotEvaluated();
        var task = FindTask(taskId);
        if (newDeadlineUtc > Deadline)
            throw new DomainException(
                "Deadline mới vượt quá deadline của kế hoạch lớn. Hãy gia hạn kế hoạch lớn trước.");
        task.ExtendDeadline(newDeadlineUtc, changedById, reason, nowUtc);
    }

    /// <summary>Mentor gia hạn deadline của kế hoạch lớn (chỉ được lùi ra xa hơn, trước khi đánh giá).</summary>
    public void ExtendDeadline(DateTime newDeadlineUtc, int changedById, string? reason, DateTime nowUtc)
    {
        EnsureNotEvaluated();
        if (newDeadlineUtc <= nowUtc)
            throw new DomainException("Deadline mới phải ở tương lai.");
        if (newDeadlineUtc <= Deadline)
            throw new DomainException("Deadline mới phải sau deadline hiện tại của kế hoạch.");

        DeadlineChanges.Add(new PlanDeadlineChange
        {
            OldDeadline = Deadline,
            NewDeadline = newDeadlineUtc,
            ChangedById = changedById,
            ChangedAt = nowUtc,
            Reason = reason
        });
        Deadline = newDeadlineUtc;
    }

    /// <summary>
    /// Mentor đánh Fail cả kế hoạch lớn bất cứ lúc nào (kể cả khi nhân viên chưa hoàn thành
    /// hoặc kế hoạch nhỏ đã quá hạn). Bắt buộc có lý do.
    /// </summary>
    public void Fail(string reason, DateTime nowUtc)
    {
        EnsureNotEvaluated();
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Hãy nhập lý do Fail.");

        Status = PlanStatus.Failed;
        EvaluationComment = reason.Trim();
        EvaluatedAt = nowUtc;
    }

    // Trạng thái kế hoạch lớn suy ra từ các kế hoạch nhỏ:
    //  - còn việc chưa xong            -> InProgress
    //  - xong hết nhưng chưa đánh giá hết / có việc không đạt -> AwaitingEvaluation
    //  - xong hết và đều đạt           -> Passed (tự động, không cần mentor đánh giá kế hoạch lớn)
    private void RecalculateStatus(DateTime? nowUtc = null)
    {
        if (IsEvaluated) return;
        if (Tasks.Count == 0 || !Tasks.All(t => t.IsCompleted))
        {
            Status = PlanStatus.InProgress;
            return;
        }

        if (Tasks.All(t => t.IsPassed == true))
        {
            Status = PlanStatus.Passed;
            EvaluatedAt = nowUtc ?? DateTime.UtcNow;
        }
        else
        {
            Status = PlanStatus.AwaitingEvaluation;
        }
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
