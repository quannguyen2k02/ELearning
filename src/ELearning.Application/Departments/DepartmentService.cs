using System.ComponentModel.DataAnnotations;
using ELearning.Application.Common.Exceptions;
using ELearning.Application.Common.Interfaces;
using ELearning.Domain.Common;
using ELearning.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Departments;

public record DepartmentDto(int Id, string Code, string Name, string? Description, int EmployeeCount, int DocumentCount);

public class SaveDepartmentRequest
{
    [Required, MaxLength(20)] public string Code { get; set; } = "";
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(500)] public string? Description { get; set; }
}

public interface IDepartmentService
{
    Task<List<DepartmentDto>> ListAsync(CancellationToken ct);
    Task<DepartmentDto> CreateAsync(SaveDepartmentRequest request, CancellationToken ct);
    Task<DepartmentDto> UpdateAsync(int id, SaveDepartmentRequest request, CancellationToken ct);
    Task DeleteAsync(int id, CancellationToken ct);
}

public class DepartmentService : IDepartmentService
{
    private readonly IAppDbContext _db;
    public DepartmentService(IAppDbContext db) => _db = db;

    public Task<List<DepartmentDto>> ListAsync(CancellationToken ct) =>
        _db.Departments.AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto(d.Id, d.Code, d.Name, d.Description, d.Employees.Count, d.Documents.Count))
            .ToListAsync(ct);

    public async Task<DepartmentDto> CreateAsync(SaveDepartmentRequest request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.Departments.AnyAsync(d => d.Code == code, ct))
            throw new ConflictException($"Mã bộ phận '{code}' đã tồn tại.");

        var entity = new Department { Code = code, Name = request.Name.Trim(), Description = request.Description };
        _db.Departments.Add(entity);
        await _db.SaveChangesAsync(ct);
        return new DepartmentDto(entity.Id, entity.Code, entity.Name, entity.Description, 0, 0);
    }

    public async Task<DepartmentDto> UpdateAsync(int id, SaveDepartmentRequest request, CancellationToken ct)
    {
        var entity = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy bộ phận.");

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.Departments.AnyAsync(d => d.Code == code && d.Id != id, ct))
            throw new ConflictException($"Mã bộ phận '{code}' đã tồn tại.");

        entity.Code = code;
        entity.Name = request.Name.Trim();
        entity.Description = request.Description;
        await _db.SaveChangesAsync(ct);

        return await _db.Departments.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new DepartmentDto(d.Id, d.Code, d.Name, d.Description, d.Employees.Count, d.Documents.Count))
            .FirstAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var entity = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy bộ phận.");

        var inUse = await _db.Employees.AnyAsync(e => e.DepartmentId == id, ct)
                    || await _db.Documents.AnyAsync(d => d.DepartmentId == id, ct);
        if (inUse)
            throw new DomainException("Không thể xóa bộ phận đang có nhân viên hoặc tài liệu.");

        _db.Departments.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }
}
