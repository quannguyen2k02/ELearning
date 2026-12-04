namespace ELearning.Domain.Enums;

/// <summary>Chức vụ của nhân viên.</summary>
public enum Role
{
    Manager = 1,
    IDL = 2,
    Mentor = 3,
    Admin = 4
}

public enum Gender
{
    Unspecified = 0,
    Male = 1,
    Female = 2,
    Other = 3
}

/// <summary>Trạng thái kế hoạch đào tạo.</summary>
public enum PlanStatus
{
    /// <summary>Đang thực hiện (còn kế hoạch nhỏ chưa hoàn thành).</summary>
    InProgress = 1,
    /// <summary>Nhân viên đã hoàn thành hết, chờ mentor đánh giá.</summary>
    AwaitingEvaluation = 2,
    Passed = 3,
    Failed = 4
}

/// <summary>Phân loại tài liệu: tổng quan hoặc chuyên môn.</summary>
public enum DocumentCategory
{
    Overview = 1,
    Professional = 2
}

public enum DocumentKind
{
    Other = 0,
    Pdf = 1,
    Video = 2,
    Excel = 3,
    Word = 4,
    PowerPoint = 5,
    Image = 6,
    Audio = 7,
    Archive = 8,
    Text = 9
}
