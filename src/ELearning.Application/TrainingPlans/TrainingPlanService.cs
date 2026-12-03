using ELearning.Application.Common.Exceptions;
using ELearning.Application.Common.Interfaces;
using ELearning.Domain.Common;
using ELearning.Domain.Entities;
using ELearning.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.TrainingPlans;

public interface ITrainingPlanService
{
    Task<List<TrainingPlanSummaryDto>> ListAsync(TrainingPlanQuery query, CancellationToken ct);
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

    // Admin & Manager thấy tất cả; Mentor thấy kế hoạch mình giao (và được giao); IDL chỉ thấy kế hoạch của mình.
    private IQueryable<TrainingPlan> Visible(IQueryable<TrainingPlan> q)
    {
        var me = _user.Id;
        return _user.Role switch
        {
            Role.Admin or Role.Manager => q,
            Role.Mentor => q.Where(p => p.MentorId == me || p.EmployeeId == me),
            _ => q.Where(p => p.EmployeeId == me)
        };
    }

    private IQueryable<TrainingPlan> WithDetails(IQueryable<TrainingPlan> q) =>
        q.Include(p => p.Employee).Include(p => p.Mentor)
         .Include(p => p.Tasks).ThenInclude(t => t.DeadlineChanges);

    public async Task<List<TrainingPlanSummaryDto>> ListAsync(TrainingPlanQuery q, CancellationToken ct)
    {
        var query = Visible(_db.TrainingPlans.AsNoTracking()
            .Include(p => p.Employee).Include(p => p.Mentor).Include(p => p.Tasks));

        if (q.Status.HasValue) query = query.Where(p => p.Status == q.Status);
        if (q.EmployeeId.HasValue) query = query.Where(p => p.EmployeeId == q.EmployeeId);

        var plans = await query.OrderByDescending(p => p.CreatedAt).ToListAsync(ct);
        var now = DateTime.UtcNow;
        return plans.Select(p => TrainingPlanMapper.ToSummary(p, now)).ToList();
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

        var now = DateTime.UtcNow;
        var plan = new TrainingPlan(r.Title.Trim(), r.Description, employee.Id, _user.Id, now);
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
