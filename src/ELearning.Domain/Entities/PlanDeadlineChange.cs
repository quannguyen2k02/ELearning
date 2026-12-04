namespace ELearning.Domain.Entities;

/// <summary>Lịch sử gia hạn deadline của kế hoạch đào tạo (kế hoạch lớn).</summary>
public class PlanDeadlineChange
{
    public int Id { get; set; }
    public int PlanId { get; set; }
    public DateTime OldDeadline { get; set; }
    public DateTime NewDeadline { get; set; }
    public DateTime ChangedAt { get; set; }
    public int ChangedById { get; set; }
    public string? Reason { get; set; }
}
