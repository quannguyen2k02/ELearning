namespace ELearning.Domain.Common;

/// <summary>Vi phạm quy tắc nghiệp vụ (được API chuyển thành HTTP 400).</summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
