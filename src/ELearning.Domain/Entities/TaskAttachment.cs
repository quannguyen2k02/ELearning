namespace ELearning.Domain.Entities;

/// <summary>Tệp đính kèm khi nhân viên hoàn thành một kế hoạch nhỏ.</summary>
public class TaskAttachment
{
    public int Id { get; set; }
    public int TaskId { get; set; }
    public string FileName { get; set; } = "";
    public string StoredFileName { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public long FileSize { get; set; }
    public DateTime UploadedAt { get; set; }
}
