using System.Security.Claims;
using ELearning.Application.Common.Interfaces;
using ELearning.Domain.Enums;
using ELearning.Infrastructure.Services;

namespace ELearning.API.Services;

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;
    public CurrentUser(IHttpContextAccessor accessor) => _accessor = accessor;

    private ClaimsPrincipal? Principal => _accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public int Id => int.TryParse(Principal?.FindFirstValue(JwtClaims.Id), out var id) ? id : 0;

    public int DepartmentId => int.TryParse(Principal?.FindFirstValue(JwtClaims.DepartmentId), out var d) ? d : 0;

    public Role Role => Enum.TryParse<Role>(Principal?.FindFirstValue(JwtClaims.Role), out var r) ? r : Role.IDL;
}
