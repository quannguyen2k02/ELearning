namespace ELearning.Domain.Entities;

/// <summary>Lịch sử đặt lại deadline của một kế hoạch nhỏ.</summary>
public class DeadlineChange
{
    public int Id { get; set; }
    public int TaskId { get; set; }
    public DateTime OldDeadline { get; set; }
    public DateTime NewDeadline { get; set; }
    public DateTime ChangedAt { get; set; }
    public int ChangedById { get; set; }
    public string? Reason { get; set; }
}
