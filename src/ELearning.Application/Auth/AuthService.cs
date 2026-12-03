using ELearning.Application.Common.Exceptions;
using ELearning.Application.Common.Interfaces;
using ELearning.Application.Employees;
using ELearning.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Auth;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<EmployeeDto> GetCurrentAsync(CancellationToken ct);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct);
}

public class AuthService : IAuthService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly ICurrentUser _user;

    public AuthService(IAppDbContext db, IPasswordHasher hasher, ITokenService tokens, ICurrentUser user)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
        _user = user;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var code = request.EmployeeCode.Trim().ToUpperInvariant();
        var employee = await _db.Employees.Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.EmployeeCode == code, ct);

        if (employee is null || !_hasher.Verify(request.Password, employee.PasswordHash))
            throw new UnauthorizedException("Mã nhân viên hoặc mật khẩu không đúng.");
        if (!employee.IsActive)
            throw new UnauthorizedException("Tài khoản đã bị vô hiệu hóa.");

        var (token, expires) = _tokens.CreateToken(employee);
        return new LoginResponse(token, expires, EmployeeMapper.ToDto(employee));
    }

    public async Task<EmployeeDto> GetCurrentAsync(CancellationToken ct)
    {
        var employee = await _db.Employees.AsNoTracking().Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Id == _user.Id, ct)
            ?? throw new NotFoundException("Không tìm thấy tài khoản.");
        return EmployeeMapper.ToDto(employee);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == _user.Id, ct)
            ?? throw new NotFoundException("Không tìm thấy tài khoản.");

        if (!_hasher.Verify(request.CurrentPassword, employee.PasswordHash))
            throw new DomainException("Mật khẩu hiện tại không đúng.");

        employee.PasswordHash = _hasher.Hash(request.NewPassword);
        await _db.SaveChangesAsync(ct);
    }
}
