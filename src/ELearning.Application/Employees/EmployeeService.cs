using ELearning.Application.Common.Exceptions;
using ELearning.Application.Common.Interfaces;
using ELearning.Application.Common.Models;
using ELearning.Domain.Common;
using ELearning.Domain.Entities;
using ELearning.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Employees;

public interface IEmployeeService
{
    Task<PagedResult<EmployeeDto>> ListAsync(EmployeeQuery query, CancellationToken ct);
    Task<EmployeeDto> GetAsync(int id, CancellationToken ct);
    Task<EmployeeDto> CreateAsync(SaveEmployeeRequest request, CancellationToken ct);
    Task<EmployeeDto> UpdateAsync(int id, SaveEmployeeRequest request, CancellationToken ct);
    Task SetActiveAsync(int id, bool isActive, CancellationToken ct);
    Task ResetPasswordAsync(int id, string newPassword, CancellationToken ct);
}

public class EmployeeService : IEmployeeService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly ICurrentUser _user;

    public EmployeeService(IAppDbContext db, IPasswordHasher hasher, ICurrentUser user)
    {
        _db = db;
        _hasher = hasher;
        _user = user;
    }

    public async Task<PagedResult<EmployeeDto>> ListAsync(EmployeeQuery q, CancellationToken ct)
    {
        var page = Math.Max(1, q.Page);
        var pageSize = Math.Clamp(q.PageSize, 1, 200);

        var query = _db.Employees.AsNoTracking().Include(e => e.Department).AsQueryable();

        // Manager chỉ xem nhân viên của bộ phận mình; Admin xem tất cả.
        if (_user.Role != Role.Admin)
        {
            var dept = _user.DepartmentId;
            query = query.Where(e => e.DepartmentId == dept);
        }

        if (!string.IsNullOrWhiteSpace(q.Keyword))
        {
            var pattern = $"%{q.Keyword.Trim()}%";
            query = query.Where(e => EF.Functions.Like(e.FullName, pattern) || EF.Functions.Like(e.EmployeeCode, pattern));
        }
        if (q.DepartmentId.HasValue) query = query.Where(e => e.DepartmentId == q.DepartmentId);
        if (q.Role.HasValue) query = query.Where(e => e.Role == q.Role);
        if (q.IsActive.HasValue) query = query.Where(e => e.IsActive == q.IsActive);

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(e => e.EmployeeCode)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<EmployeeDto>(items.Select(EmployeeMapper.ToDto).ToList(), total, page, pageSize);
    }

    public async Task<EmployeeDto> GetAsync(int id, CancellationToken ct)
    {
        var e = await _db.Employees.AsNoTracking().Include(x => x.Department)
            .FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy nhân viên.");
        if (_user.Role != Role.Admin && e.DepartmentId != _user.DepartmentId)
            throw new NotFoundException("Không tìm thấy nhân viên.");
        return EmployeeMapper.ToDto(e);
    }

    public async Task<EmployeeDto> CreateAsync(SaveEmployeeRequest r, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.Password))
            throw new DomainException("Vui lòng nhập mật khẩu cho nhân viên mới (tối thiểu 6 ký tự).");

        var code = r.EmployeeCode.Trim().ToUpperInvariant();
        if (await _db.Employees.AnyAsync(e => e.EmployeeCode == code, ct))
            throw new ConflictException($"Mã nhân viên '{code}' đã tồn tại.");
        await EnsureDepartmentAsync(r.DepartmentId, ct);

        var entity = new Employee { EmployeeCode = code, PasswordHash = _hasher.Hash(r.Password!) };
        Apply(entity, r);
        _db.Employees.Add(entity);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(entity.Id, ct);
    }

    public async Task<EmployeeDto> UpdateAsync(int id, SaveEmployeeRequest r, CancellationToken ct)
    {
        var entity = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy nhân viên.");

        var code = r.EmployeeCode.Trim().ToUpperInvariant();
        if (await _db.Employees.AnyAsync(e => e.EmployeeCode == code && e.Id != id, ct))
            throw new ConflictException($"Mã nhân viên '{code}' đã tồn tại.");
        await EnsureDepartmentAsync(r.DepartmentId, ct);

        if (id == _user.Id && r.Role != entity.Role)
            throw new DomainException("Bạn không thể tự thay đổi chức vụ của chính mình.");

        entity.EmployeeCode = code;
        Apply(entity, r);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task SetActiveAsync(int id, bool isActive, CancellationToken ct)
    {
        if (id == _user.Id && !isActive)
            throw new DomainException("Bạn không thể vô hiệu hóa chính tài khoản của mình.");

        var entity = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy nhân viên.");
        entity.IsActive = isActive;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ResetPasswordAsync(int id, string newPassword, CancellationToken ct)
    {
        var entity = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy nhân viên.");
        entity.PasswordHash = _hasher.Hash(newPassword);
        await _db.SaveChangesAsync(ct);
    }

    private static void Apply(Employee e, SaveEmployeeRequest r)
    {
        e.FullName = r.FullName.Trim();
        e.DateOfBirth = r.DateOfBirth;
        e.Gender = r.Gender;
        e.Phone = r.Phone;
        e.Email = r.Email;
        e.Address = r.Address;
        e.JoinDate = r.JoinDate;
        e.Role = r.Role;
        e.DepartmentId = r.DepartmentId;
    }

    private async Task EnsureDepartmentAsync(int departmentId, CancellationToken ct)
    {
        if (!await _db.Departments.AnyAsync(d => d.Id == departmentId, ct))
            throw new DomainException("Bộ phận không tồn tại.");
    }
}
