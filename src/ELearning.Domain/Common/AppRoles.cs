namespace ELearning.Domain.Common;

/// <summary>Tên role dùng trong [Authorize(Roles = ...)] – trùng với tên enum Role.</summary>
public static class AppRoles
{
    public const string Manager = "Manager";
    public const string IDL = "IDL";
    public const string Mentor = "Mentor";
    public const string Admin = "Admin";
}
