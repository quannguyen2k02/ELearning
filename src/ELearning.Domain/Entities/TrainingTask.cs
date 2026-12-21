using ELearning.Domain.Common;

namespace ELearning.Domain.Entities;

/// <summary>Kế hoạch nhỏ trong một kế hoạch đào tạo, có deadline (D.D).</summary>
public class TrainingTask
{
    public const int MaxAttachments = 10;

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

    /// <summary>Ghi chú của nhân viên khi hoàn thành (không bắt buộc).</summary>
    public string? CompletionNote { get; private set; }

    /// <summary>Mentor đánh giá kế hoạch nhỏ (chỉ sau khi nhân viên đã hoàn thành): true = đạt, false = không đạt.</summary>
    public bool? IsPassed { get; private set; }
    public string? EvaluationComment { get; private set; }
    public DateTime? EvaluatedAt { get; private set; }

    public ICollection<DeadlineChange> DeadlineChanges { get; private set; } = new List<DeadlineChange>();
    public ICollection<TaskAttachment> Attachments { get; private set; } = new List<TaskAttachment>();

    public bool IsOverdue(DateTime nowUtc) => !IsCompleted && Deadline < nowUtc;

    /// <summary>Đánh dấu hoàn thành. Gọi lại khi đã hoàn thành để sửa ghi chú.</summary>
    internal void MarkCompleted(DateTime nowUtc, string? note)
    {
        if (!IsCompleted)
        {
            if (IsOverdue(nowUtc))
                throw new DomainException("Kế hoạch nhỏ đã quá hạn, cần mentor đặt lại deadline mới.");
            IsCompleted = true;
            CompletedAt = nowUtc;
        }
        CompletionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }

    internal void MarkIncomplete()
    {
        IsCompleted = false;
        CompletedAt = null;
        ClearEvaluation(); // bỏ hoàn thành thì đánh giá cũ không còn giá trị
    }

    /// <summary>Mentor sửa nội dung / deadline. Nếu đổi deadline thì ghi lại lịch sử.</summary>
    internal void Update(string title, string? description, DateTime deadlineUtc, int changedById, DateTime nowUtc)
    {
        Title = title;
        Description = description;
        if (deadlineUtc != Deadline)
        {
            DeadlineChanges.Add(new DeadlineChange
            {
                OldDeadline = Deadline,
                NewDeadline = deadlineUtc,
                ChangedById = changedById,
                ChangedAt = nowUtc,
                Reason = "Mentor chỉnh sửa kế hoạch nhỏ"
            });
            Deadline = deadlineUtc;
        }
    }

    /// <summary>Mentor đánh giá Đạt / Không đạt. Được đánh giá lại nhiều lần cho đến khi kế hoạch lớn kết thúc.</summary>
    internal void Evaluate(bool passed, string? comment, DateTime nowUtc)
    {
        if (!IsCompleted)
            throw new DomainException("Chỉ đánh giá được kế hoạch nhỏ mà nhân viên đã hoàn thành.");
        if (!passed && string.IsNullOrWhiteSpace(comment))
            throw new DomainException("Hãy nhập lý do khi đánh giá Không đạt.");

        IsPassed = passed;
        EvaluationComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        EvaluatedAt = nowUtc;
    }

    private void ClearEvaluation()
    {
        IsPassed = null;
        EvaluationComment = null;
        EvaluatedAt = null;
    }

    internal TaskAttachment AddAttachment(string fileName, string storedFileName, string contentType, long size, DateTime nowUtc)
    {
        if (!IsCompleted)
            throw new DomainException("Chỉ đính kèm tệp cho kế hoạch nhỏ đã hoàn thành.");
        if (Attachments.Count >= MaxAttachments)
            throw new DomainException($"Mỗi kế hoạch nhỏ chỉ được đính kèm tối đa {MaxAttachments} tệp.");

        var attachment = new TaskAttachment
        {
            FileName = fileName,
            StoredFileName = storedFileName,
            ContentType = contentType,
            FileSize = size,
            UploadedAt = nowUtc
        };
        Attachments.Add(attachment);
        return attachment;
    }

    internal TaskAttachment RemoveAttachment(int attachmentId)
    {
        var attachment = Attachments.FirstOrDefault(a => a.Id == attachmentId)
            ?? throw new DomainException("Không tìm thấy tệp đính kèm.");
        Attachments.Remove(attachment);
        return attachment;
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
