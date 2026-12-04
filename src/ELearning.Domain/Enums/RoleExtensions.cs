namespace ELearning.Domain.Enums;

public static class RoleExtensions
{
    /// <summary>Cấp bậc: Admin (4) &gt; Manager (3) &gt; Mentor (2) &gt; IDL (1). Cấp trên giao được cho cấp dưới.</summary>
    public static int Rank(this Role role) => role switch
    {
        Role.Admin => 4,
        Role.Manager => 3,
        Role.Mentor => 2,
        _ => 1
    };
}
