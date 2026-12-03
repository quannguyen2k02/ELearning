using ELearning.Domain.Common;

namespace ELearning.Domain.Entities;

/// <summary>Kế hoạch nhỏ trong một kế hoạch đào tạo, có deadline (D.D).</summary>
public class TrainingTask
{
    private TrainingTask() { } // EF Core

    internal TrainingTask(string title, string? description, DateTime deadlineUtc)
    {
        Title = title;
        Description = description;
        Deadline = deadlineUtc;
    }

    public int Id { get; private set; }
    public int PlanId { get; private set; }
    public string Title { get; private set; } = "";
    public string? Description { get; private set; }
    public DateTime Deadline { get; private set; }
    public bool IsCompleted { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public ICollection<DeadlineChange> DeadlineChanges { get; private set; } = new List<DeadlineChange>();

    public bool IsOverdue(DateTime nowUtc) => !IsCompleted && Deadline < nowUtc;

    internal void MarkCompleted(DateTime nowUtc)
    {
        if (IsCompleted) return;
        if (IsOverdue(nowUtc))
            throw new DomainException("Kế hoạch nhỏ đã quá hạn, cần mentor đặt lại deadline mới.");
        IsCompleted = true;
        CompletedAt = nowUtc;
    }

    internal void MarkIncomplete()
    {
        IsCompleted = false;
        CompletedAt = null;
    }

    internal void ExtendDeadline(DateTime newDeadlineUtc, int changedById, string? reason, DateTime nowUtc)
    {
        if (!IsOverdue(nowUtc))
            throw new DomainException("Chỉ được đặt lại deadline cho kế hoạch nhỏ đã quá hạn.");
        if (newDeadlineUtc <= nowUtc)
            throw new DomainException("Deadline mới phải ở tương lai.");

        DeadlineChanges.Add(new DeadlineChange
        {
            OldDeadline = Deadline,
            NewDeadline = newDeadlineUtc,
            ChangedById = changedById,
            ChangedAt = nowUtc,
            Reason = reason
        });
        Deadline = newDeadlineUtc;
    }
}
