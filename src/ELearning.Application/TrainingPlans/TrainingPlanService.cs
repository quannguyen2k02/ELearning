using ELearning.Application.Common.Exceptions;
using ELearning.Application.Common.Interfaces;
using ELearning.Application.Common.Models;
using ELearning.Domain.Common;
using ELearning.Domain.Entities;
using ELearning.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.TrainingPlans;

public interface ITrainingPlanService
{
    Task<PagedResult<TrainingPlanSummaryDto>> ListAsync(TrainingPlanQuery query, CancellationToken ct);
    Task<List<AssigneeDto>> ListAssigneesAsync(CancellationToken ct);
    Task<PlanNotificationDto> GetNotificationsAsync(CancellationToken ct);
    Task<TrainingPlanDetailDto> ExtendPlanDeadlineAsync(int planId, ExtendDeadlineRequest request, CancellationToken ct);
    Task<TrainingPlanDetailDto> GetAsync(int id, CancellationToken ct);
    Task<TrainingPlanDetailDto> CreateAsync(CreateTrainingPlanRequest request, CancellationToken ct);
    Task<TrainingPlanDetailDto> SetTaskCompletionAsync(int planId, int taskId, bool completed, CancellationToken ct);
    Task<TrainingPlanDetailDto> ExtendTaskDeadlineAsync(int planId, int taskId, ExtendDeadlineRequest request, CancellationToken ct);
    Task<TrainingPlanDetailDto> EvaluateAsync(int planId, EvaluateRequest request, CancellationToken ct);
    Task DeleteAsync(int planId, CancellationToken ct);
}

public class TrainingPlanService : ITrainingPlanService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public TrainingPlanService(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    // Quyền xem:
    //  - Admin: tất cả
    //  - Manager: mọi kế hoạch của nhân viên thuộc bộ phận mình
    //  - Mentor: chỉ kế hoạch do mình đề ra
    //  - IDL: chỉ kế hoạch được giao cho mình
    private IQueryable<TrainingPlan> Visible(IQueryable<TrainingPlan> q)
    {
        var me = _user.Id;
        var dept = _user.DepartmentId;
        return _user.Role switch
        {
            Role.Admin => q,
            Role.Manager => q.Where(p => p.Employee.DepartmentId == dept),
            Role.Mentor => q.Where(p => p.MentorId == me),
            _ => q.Where(p => p.EmployeeId == me)
        };
    }

    private static IQueryable<TrainingPlan> WithDetails(IQueryable<TrainingPlan> q) =>
        q.Include(p => p.Employee).ThenInclude(e => e.Department)
         .Include(p => p.Mentor)
         .Include(p => p.Tasks).ThenInclude(t => t.DeadlineChanges)
         .Include(p => p.DeadlineChanges);

    public async Task<PagedResult<TrainingPlanSummaryDto>> ListAsync(TrainingPlanQuery q, CancellationToken ct)
    {
        var page = Math.Max(1, q.Page);
        var pageSize = Math.Clamp(q.PageSize, 1, 100);

        var query = Visible(_db.TrainingPlans.AsNoTracking());

        if (q.Status.HasValue) query = query.Where(p => p.Status == q.Status);
        if (q.EmployeeId.HasValue) query = query.Where(p => p.EmployeeId == q.EmployeeId);

        if (_user.Role == Role.Admin && q.DepartmentId.HasValue)
        {
            var dep = q.DepartmentId.Value;
            query = query.Where(p => p.Employee.DepartmentId == dep);
        }
        if (q.From.HasValue)
        {
            var from = q.From.Value.ToUniversalTime();
            query = query.Where(p => p.CreatedAt >= from);
        }
        if (q.To.HasValue)
        {
            var to = q.To.Value.ToUniversalTime();
            query = query.Where(p => p.CreatedAt <= to);
        }

        var total = await query.CountAsync(ct);
        var plans = await query
            .Include(p => p.Employee).ThenInclude(e => e.Department)
            .Include(p => p.Mentor)
            .Include(p => p.Tasks)
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        var now = DateTime.UtcNow;
        return new PagedResult<TrainingPlanSummaryDto>(
            plans.Select(p => TrainingPlanMapper.ToSummary(p, now)).ToList(), total, page, pageSize);
    }

    public async Task<List<AssigneeDto>> ListAssigneesAsync(CancellationToken ct)
    {
        var me = _user.Id;
        var query = _db.Employees.AsNoTracking().Include(e => e.Department)
            .Where(e => e.IsActive && e.Id != me);

        if (_user.Role != Role.Admin)
        {
            var dept = _user.DepartmentId;
            query = query.Where(e => e.DepartmentId == dept); // Mentor chỉ giao cho nhân viên cùng bộ phận
        }

        var items = await query.OrderBy(e => e.EmployeeCode).ToListAsync(ct);
        return items.Select(e => new AssigneeDto(e.Id, e.EmployeeCode, e.FullName, e.Role, e.Department.Name)).ToList();
    }

    // Chấm đỏ: nhân viên có kế hoạch được giao mà chưa hoàn thành (kể cả đã quá hạn).
    public async Task<PlanNotificationDto> GetNotificationsAsync(CancellationToken ct)
    {
        var me = _user.Id;
        var plans = await _db.TrainingPlans.AsNoTracking().Include(p => p.Tasks)
            .Where(p => p.EmployeeId == me && p.Status == PlanStatus.InProgress)
            .ToListAsync(ct);

        var now = DateTime.UtcNow;
        var overduePlans = plans.Count(p => p.IsOverdue(now) || p.Tasks.Any(t => t.IsOverdue(now)));
        var overdueTasks = plans.Sum(p => p.Tasks.Count(t => t.IsOverdue(now)));
        return new PlanNotificationDto(plans.Count, overduePlans, overdueTasks);
    }

    public async Task<TrainingPlanDetailDto> ExtendPlanDeadlineAsync(int planId, ExtendDeadlineRequest r, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);
        EnsureMentorOrAdmin(plan);

        var now = DateTime.UtcNow;
        plan.ExtendDeadline(r.NewDeadline.ToUniversalTime(), _user.Id, r.Reason, now);
        await _db.SaveChangesAsync(ct);
        return TrainingPlanMapper.ToDetail(plan, now);
    }

    public async Task<TrainingPlanDetailDto> GetAsync(int id, CancellationToken ct)
    {
        var plan = await Visible(WithDetails(_db.TrainingPlans.AsNoTracking()))
            .FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy kế hoạch đào tạo.");
        return TrainingPlanMapper.ToDetail(plan, DateTime.UtcNow);
    }

    public async Task<TrainingPlanDetailDto> CreateAsync(CreateTrainingPlanRequest r, CancellationToken ct)
    {
        if (r.EmployeeId == _user.Id)
            throw new DomainException("Không thể tự giao kế hoạch đào tạo cho chính mình.");

        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == r.EmployeeId && e.IsActive, ct)
            ?? throw new NotFoundException("Không tìm thấy nhân viên (hoặc nhân viên đã bị vô hiệu hóa).");

        if (_user.Role != Role.Admin && employee.DepartmentId != _user.DepartmentId)
            throw new ForbiddenException("Bạn chỉ được giao kế hoạch cho nhân viên cùng bộ phận.");

        var now = DateTime.UtcNow;
        var plan = new TrainingPlan(r.Title.Trim(), r.Description, employee.Id, _user.Id, r.Deadline.ToUniversalTime(), now);
        foreach (var t in r.Tasks)
            plan.AddTask(t.Title.Trim(), t.Description, t.Deadline.ToUniversalTime(), now);

        _db.TrainingPlans.Add(plan);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(plan.Id, ct);
    }

    public async Task<TrainingPlanDetailDto> SetTaskCompletionAsync(int planId, int taskId, bool completed, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);

        // Chỉ nhân viên được giao mới đánh dấu hoàn thành.
        if (plan.EmployeeId != _user.Id)
            throw new ForbiddenException("Chỉ nhân viên được giao kế hoạch mới có thể đánh dấu hoàn thành.");

        var now = DateTime.UtcNow;
        plan.SetTaskCompletion(taskId, completed, now);
        await _db.SaveChangesAsync(ct);
        return TrainingPlanMapper.ToDetail(plan, now);
    }

    public async Task<TrainingPlanDetailDto> ExtendTaskDeadlineAsync(int planId, int taskId, ExtendDeadlineRequest r, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);
        EnsureMentorOrAdmin(plan);

        var now = DateTime.UtcNow;
        plan.ExtendTaskDeadline(taskId, r.NewDeadline.ToUniversalTime(), _user.Id, r.Reason, now);
        await _db.SaveChangesAsync(ct);
        return TrainingPlanMapper.ToDetail(plan, now);
    }

    public async Task<TrainingPlanDetailDto> EvaluateAsync(int planId, EvaluateRequest r, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);
        EnsureMentorOrAdmin(plan);

        var now = DateTime.UtcNow;
        plan.Evaluate(r.Passed, r.Comment, now);
        await _db.SaveChangesAsync(ct);
        return TrainingPlanMapper.ToDetail(plan, now);
    }

    public async Task DeleteAsync(int planId, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);
        EnsureMentorOrAdmin(plan);
        _db.TrainingPlans.Remove(plan);
        await _db.SaveChangesAsync(ct);
    }

    private async Task<TrainingPlan> LoadTrackedAsync(int id, CancellationToken ct) =>
        await Visible(WithDetails(_db.TrainingPlans)).FirstOrDefaultAsync(p => p.Id == id, ct)
        ?? throw new NotFoundException("Không tìm thấy kế hoạch đào tạo.");

    private void EnsureMentorOrAdmin(TrainingPlan plan)
    {
        if (_user.Role != Role.Admin && plan.MentorId != _user.Id)
            throw new ForbiddenException("Chỉ mentor đã giao kế hoạch này (hoặc Admin) mới có quyền thực hiện.");
    }
}
