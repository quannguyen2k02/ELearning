using ELearning.Application.Common.Exceptions;
using ELearning.Application.Common.Interfaces;
using ELearning.Application.Common.Models;
using ELearning.Application.Documents;
using ELearning.Domain.Common;
using ELearning.Domain.Entities;
using ELearning.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.TrainingPlans;

public interface ITrainingPlanService
{
    Task<PagedResult<TrainingPlanSummaryDto>> ListAsync(TrainingPlanQuery query, CancellationToken ct);
    Task<TrainingPlanStatsDto> GetStatsAsync(CancellationToken ct);
    Task<TrainingPlanDashboardDto> GetDashboardAsync(DateTime? from, DateTime? to, CancellationToken ct);
    Task<List<AssigneeDto>> ListAssigneesAsync(CancellationToken ct);
    Task<PlanNotificationDto> GetNotificationsAsync(CancellationToken ct);
    Task<TrainingPlanDetailDto> GetAsync(int id, CancellationToken ct);
    Task<TrainingPlanDetailDto> CreateAsync(CreateTrainingPlanRequest request, CancellationToken ct);
    Task<TrainingPlanDetailDto> SetTaskCompletionAsync(int planId, int taskId, SetCompletionCommand command, CancellationToken ct);
    Task<TrainingPlanDetailDto> RemoveAttachmentAsync(int planId, int taskId, int attachmentId, CancellationToken ct);
    Task<DocumentFile> OpenAttachmentAsync(int planId, int taskId, int attachmentId, CancellationToken ct);
    Task<TrainingPlanDetailDto> ExtendPlanDeadlineAsync(int planId, ExtendDeadlineRequest request, CancellationToken ct);
    Task<TrainingPlanDetailDto> ExtendTaskDeadlineAsync(int planId, int taskId, ExtendDeadlineRequest request, CancellationToken ct);
    Task<TrainingPlanDetailDto> AddTaskAsync(int planId, CreateTaskRequest request, CancellationToken ct);
    Task<TrainingPlanDetailDto> UpdateTaskAsync(int planId, int taskId, CreateTaskRequest request, CancellationToken ct);
    Task<TrainingPlanDetailDto> RemoveTaskAsync(int planId, int taskId, CancellationToken ct);
    Task<TrainingPlanDetailDto> EvaluateTaskAsync(int planId, int taskId, EvaluateTaskRequest request, CancellationToken ct);
    Task<TrainingPlanDetailDto> FailAsync(int planId, FailPlanRequest request, CancellationToken ct);
    Task DeleteAsync(int planId, CancellationToken ct);
}

public class TrainingPlanService : ITrainingPlanService
{
    private const int MaxFilesPerRequest = 5;
    private const long MaxAttachmentBytes = 50L * 1024 * 1024;
    private const int MaxNoteLength = 2000;

    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;
    private readonly IFileStorage _storage;

    public TrainingPlanService(IAppDbContext db, ICurrentUser user, IFileStorage storage)
    {
        _db = db;
        _user = user;
        _storage = storage;
    }

    // Quyền xem:
    //  - Admin: tất cả
    //  - Manager: mọi kế hoạch của nhân viên thuộc bộ phận mình
    //  - Mentor: kế hoạch do mình giao hoặc được giao cho mình
    //  - IDL: kế hoạch được giao cho mình
    private IQueryable<TrainingPlan> Visible(IQueryable<TrainingPlan> q)
    {
        var me = _user.Id;
        var dept = _user.DepartmentId;
        return _user.Role switch
        {
            Role.Admin => q,
            Role.Manager => q.Where(p => p.Employee.DepartmentId == dept),
            Role.Mentor => q.Where(p => p.MentorId == me || p.EmployeeId == me),
            _ => q.Where(p => p.EmployeeId == me)
        };
    }

    private static IQueryable<TrainingPlan> WithDetails(IQueryable<TrainingPlan> q) =>
        q.Include(p => p.Employee).ThenInclude(e => e.Department)
         .Include(p => p.Mentor)
         .Include(p => p.Tasks).ThenInclude(t => t.DeadlineChanges)
         .Include(p => p.Tasks).ThenInclude(t => t.Attachments)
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

    // Dashboard:
    //  - Received: Admin/Manager xem tổng quan theo phạm vi quyền; Mentor/IDL chỉ kế hoạch được giao cho mình.
    //  - Given: kế hoạch chính người đăng nhập đã giao cho người khác (Mentor/Manager/Admin).
    public async Task<TrainingPlanStatsDto> GetStatsAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var visible = Visible(_db.TrainingPlans.AsNoTracking());
        var me = _user.Id;

        var receivedQuery = _user.Role is Role.Admin or Role.Manager
            ? visible
            : visible.Where(p => p.EmployeeId == me);

        var received = await LoadStatsGroupAsync(receivedQuery, now, ct);
        var given = await LoadStatsGroupAsync(visible.Where(p => p.MentorId == me), now, ct);
        return new TrainingPlanStatsDto(received, given);
    }

    // Đếm một nhóm kế hoạch (kèm kế hoạch nhỏ) ở phía database.
    private static async Task<PlanStatsGroupDto> LoadStatsGroupAsync(
        IQueryable<TrainingPlan> query, DateTime now, CancellationToken ct)
    {
        var rows = await query.Select(p => new
        {
            p.Status,
            IsOverdue = p.Status == PlanStatus.InProgress && p.Deadline < now,
            TotalTasks = p.Tasks.Count,
            CompletedTasks = p.Tasks.Count(t => t.IsCompleted),
            OverdueTasks = p.Tasks.Count(t => !t.IsCompleted && t.Deadline < now)
        }).ToListAsync(ct);

        // Quá hạn = kế hoạch hoặc kế hoạch nhỏ quá hạn, chỉ tính khi chưa kết thúc (chưa bị đánh giá).
        static bool IsLate(PlanStatus status, bool isOverdue, int overdueTasks) =>
            status is (PlanStatus.InProgress or PlanStatus.AwaitingEvaluation) && (isOverdue || overdueTasks > 0);

        return new PlanStatsGroupDto(
            TotalPlans: rows.Count,
            CompletedPlans: rows.Count(r => r.Status is PlanStatus.Passed or PlanStatus.Failed),
            RemainingPlans: rows.Count(r => r.Status is PlanStatus.InProgress or PlanStatus.AwaitingEvaluation),
            InProgressPlans: rows.Count(r => r.Status == PlanStatus.InProgress),
            AwaitingEvaluationPlans: rows.Count(r => r.Status == PlanStatus.AwaitingEvaluation),
            PassedPlans: rows.Count(r => r.Status == PlanStatus.Passed),
            FailedPlans: rows.Count(r => r.Status == PlanStatus.Failed),
            OverduePlans: rows.Count(r => IsLate(r.Status, r.IsOverdue, r.OverdueTasks)),
            TotalTasks: rows.Sum(r => r.TotalTasks),
            CompletedTasks: rows.Sum(r => r.CompletedTasks),
            OverdueTasks: rows.Sum(r => r.OverdueTasks));
    }

    // Trang Tổng quan riêng: phạm vi theo vai trò, lọc theo khoảng ngày giao.
    //  - Admin: tất cả (thêm ByDepartment)   - Manager: nhân viên trong bộ phận mình
    //  - Mentor: kế hoạch do mình giao       - IDL: kế hoạch được giao cho mình (MyPlans)
    public async Task<TrainingPlanDashboardDto> GetDashboardAsync(DateTime? from, DateTime? to, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var me = _user.Id;

        var scope = _user.Role == Role.Mentor
            ? _db.TrainingPlans.AsNoTracking().Where(p => p.MentorId == me)
            : Visible(_db.TrainingPlans.AsNoTracking());

        if (from.HasValue)
        {
            var f = from.Value.ToUniversalTime();
            scope = scope.Where(p => p.CreatedAt >= f);
        }
        if (to.HasValue)
        {
            var t = to.Value.ToUniversalTime();
            scope = scope.Where(p => p.CreatedAt <= t);
        }

        var raw = await scope.Select(p => new
        {
            p.Status,
            IsOverdue = p.Status == PlanStatus.InProgress && p.Deadline < now,
            TotalTasks = p.Tasks.Count,
            CompletedTasks = p.Tasks.Count(x => x.IsCompleted),
            OverdueTasks = p.Tasks.Count(x => !x.IsCompleted && x.Deadline < now),
            p.EmployeeId, p.Employee.EmployeeCode, p.Employee.FullName, p.Employee.Role,
            p.Employee.DepartmentId, DepartmentName = p.Employee.Department.Name
        }).ToListAsync(ct);

        var rows = raw.Select(r => new DashboardStatRow(
            r.Status, r.IsOverdue, r.TotalTasks, r.CompletedTasks, r.OverdueTasks,
            r.EmployeeId, r.EmployeeCode, r.FullName, r.Role, r.DepartmentId, r.DepartmentName)).ToList();

        var byDepartment = _user.Role == Role.Admin
            ? rows.GroupBy(r => r.DepartmentId)
                .Select(g => new DepartmentStatsDto(g.Key, g.First().DepartmentName, AggregateStats(g)))
                .OrderBy(d => d.DepartmentName).ToList()
            : new List<DepartmentStatsDto>();

        var byEmployee = _user.Role == Role.IDL
            ? new List<EmployeeStatsDto>()
            : rows.GroupBy(r => r.EmployeeId)
                .Select(g =>
                {
                    var first = g.First();
                    return new EmployeeStatsDto(first.EmployeeId, first.EmployeeCode, first.FullName,
                        first.Role, first.DepartmentId, first.DepartmentName, AggregateStats(g));
                })
                .OrderByDescending(e => e.Stats.OverduePlans)
                .ThenBy(e => e.Stats.TotalTasks == 0 ? 1d : (double)e.Stats.CompletedTasks / e.Stats.TotalTasks)
                .ThenBy(e => e.FullName)
                .ToList();

        var myPlans = new List<TrainingPlanSummaryDto>();
        if (_user.Role == Role.IDL)
        {
            var plans = await scope
                .Include(p => p.Employee).ThenInclude(e => e.Department)
                .Include(p => p.Mentor)
                .Include(p => p.Tasks)
                .ToListAsync(ct);
            myPlans = plans
                .OrderByDescending(p => IsLatePlan(p, now))
                .ThenBy(p => p.Status switch
                {
                    PlanStatus.InProgress => 0,
                    PlanStatus.AwaitingEvaluation => 1,
                    PlanStatus.Passed => 2,
                    _ => 3
                })
                .ThenBy(p => p.Deadline)
                .Select(p => TrainingPlanMapper.ToSummary(p, now))
                .ToList();
        }

        return new TrainingPlanDashboardDto(AggregateStats(rows), byDepartment, byEmployee, myPlans);
    }

    private sealed record DashboardStatRow(
        PlanStatus Status, bool IsOverdue, int TotalTasks, int CompletedTasks, int OverdueTasks,
        int EmployeeId, string EmployeeCode, string FullName, Role Role, int DepartmentId, string DepartmentName);

    private static PlanStatsGroupDto AggregateStats(IEnumerable<DashboardStatRow> rows)
    {
        var list = rows.ToList();
        static bool IsLate(PlanStatus status, bool isOverdue, int overdueTasks) =>
            status is (PlanStatus.InProgress or PlanStatus.AwaitingEvaluation) && (isOverdue || overdueTasks > 0);

        return new PlanStatsGroupDto(
            TotalPlans: list.Count,
            CompletedPlans: list.Count(r => r.Status is PlanStatus.Passed or PlanStatus.Failed),
            RemainingPlans: list.Count(r => r.Status is PlanStatus.InProgress or PlanStatus.AwaitingEvaluation),
            InProgressPlans: list.Count(r => r.Status == PlanStatus.InProgress),
            AwaitingEvaluationPlans: list.Count(r => r.Status == PlanStatus.AwaitingEvaluation),
            PassedPlans: list.Count(r => r.Status == PlanStatus.Passed),
            FailedPlans: list.Count(r => r.Status == PlanStatus.Failed),
            OverduePlans: list.Count(r => IsLate(r.Status, r.IsOverdue, r.OverdueTasks)),
            TotalTasks: list.Sum(r => r.TotalTasks),
            CompletedTasks: list.Sum(r => r.CompletedTasks),
            OverdueTasks: list.Sum(r => r.OverdueTasks));
    }

    private static bool IsLatePlan(TrainingPlan p, DateTime now) =>
        p.Status is (PlanStatus.InProgress or PlanStatus.AwaitingEvaluation)
        && (p.IsOverdue(now) || p.Tasks.Any(t => t.IsOverdue(now)));

    // Cấp trên giao cho cấp dưới: Admin > Manager > Mentor > IDL.
    // Admin giao cho mọi bộ phận; Manager / Mentor chỉ giao cho nhân viên cùng bộ phận.
    public async Task<List<AssigneeDto>> ListAssigneesAsync(CancellationToken ct)
    {
        var me = _user.Id;
        var myRank = _user.Role.Rank();
        var query = _db.Employees.AsNoTracking().Include(e => e.Department)
            .Where(e => e.IsActive && e.Id != me);

        if (_user.Role != Role.Admin)
        {
            var dept = _user.DepartmentId;
            query = query.Where(e => e.DepartmentId == dept);
        }

        var items = await query.OrderBy(e => e.EmployeeCode).ToListAsync(ct);
        return items.Where(e => e.Role.Rank() < myRank)
            .Select(e => new AssigneeDto(e.Id, e.EmployeeCode, e.FullName, e.Role, e.Department.Name))
            .ToList();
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

        if (_user.Role.Rank() <= employee.Role.Rank())
            throw new ForbiddenException("Bạn chỉ được giao kế hoạch cho nhân viên cấp dưới (Admin > Manager > Mentor > IDL).");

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

    public async Task<TrainingPlanDetailDto> SetTaskCompletionAsync(int planId, int taskId, SetCompletionCommand cmd, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);

        // Chỉ nhân viên được giao mới đánh dấu hoàn thành.
        if (plan.EmployeeId != _user.Id)
            throw new ForbiddenException("Chỉ nhân viên được giao kế hoạch mới có thể đánh dấu hoàn thành.");

        var note = cmd.Note?.Trim();
        if (note is { Length: > MaxNoteLength })
            throw new DomainException($"Ghi chú tối đa {MaxNoteLength} ký tự.");
        if (cmd.Files.Count > MaxFilesPerRequest)
            throw new DomainException($"Mỗi lần chỉ được đính kèm tối đa {MaxFilesPerRequest} tệp.");
        if (!cmd.Completed && cmd.Files.Count > 0)
            throw new DomainException("Chỉ đính kèm tệp khi hoàn thành kế hoạch nhỏ.");

        var now = DateTime.UtcNow;
        plan.SetTaskCompletion(taskId, cmd.Completed, note, now); // kiểm tra quy tắc nghiệp vụ trước khi lưu file

        var saved = new List<string>();
        try
        {
            foreach (var f in cmd.Files)
            {
                if (f.Length <= 0) throw new DomainException($"Tệp '{f.FileName}' rỗng.");
                if (f.Length > MaxAttachmentBytes)
                    throw new DomainException($"Tệp '{f.FileName}' vượt quá {MaxAttachmentBytes / 1024 / 1024} MB.");

                var ext = Path.GetExtension(f.FileName);
                if (!FileTypes.TryGet(ext, out _, out var contentType))
                    throw new DomainException($"Định dạng '{ext}' không được hỗ trợ.");

                var stored = await _storage.SaveAsync(f.Content, ext, ct);
                saved.Add(stored);
                plan.AddTaskAttachment(taskId, Path.GetFileName(f.FileName), stored, contentType, f.Length, now);
            }
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            foreach (var s in saved) _storage.Delete(s); // không để lại file mồ côi
            throw;
        }

        return TrainingPlanMapper.ToDetail(plan, now);
    }

    public async Task<TrainingPlanDetailDto> RemoveAttachmentAsync(int planId, int taskId, int attachmentId, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);
        if (plan.EmployeeId != _user.Id)
            throw new ForbiddenException("Chỉ nhân viên được giao kế hoạch mới có thể xóa tệp đính kèm.");

        var attachment = plan.RemoveTaskAttachment(taskId, attachmentId);
        _db.TaskAttachments.Remove(attachment);
        await _db.SaveChangesAsync(ct);
        _storage.Delete(attachment.StoredFileName);
        return TrainingPlanMapper.ToDetail(plan, DateTime.UtcNow);
    }

    public async Task<DocumentFile> OpenAttachmentAsync(int planId, int taskId, int attachmentId, CancellationToken ct)
    {
        var plan = await Visible(WithDetails(_db.TrainingPlans.AsNoTracking()))
            .FirstOrDefaultAsync(p => p.Id == planId, ct)
            ?? throw new NotFoundException("Không tìm thấy kế hoạch đào tạo.");

        var attachment = plan.Tasks.FirstOrDefault(t => t.Id == taskId)
            ?.Attachments.FirstOrDefault(a => a.Id == attachmentId)
            ?? throw new NotFoundException("Không tìm thấy tệp đính kèm.");

        return new DocumentFile(_storage.Open(attachment.StoredFileName), attachment.ContentType, attachment.FileName);
    }

    public async Task<TrainingPlanDetailDto> ExtendPlanDeadlineAsync(int planId, ExtendDeadlineRequest r, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);
        EnsureAssignerOrAdmin(plan);

        var now = DateTime.UtcNow;
        plan.ExtendDeadline(r.NewDeadline.ToUniversalTime(), _user.Id, r.Reason, now);
        await _db.SaveChangesAsync(ct);
        return TrainingPlanMapper.ToDetail(plan, now);
    }

    public async Task<TrainingPlanDetailDto> ExtendTaskDeadlineAsync(int planId, int taskId, ExtendDeadlineRequest r, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);
        EnsureAssignerOrAdmin(plan);

        var now = DateTime.UtcNow;
        plan.ExtendTaskDeadline(taskId, r.NewDeadline.ToUniversalTime(), _user.Id, r.Reason, now);
        await _db.SaveChangesAsync(ct);
        return TrainingPlanMapper.ToDetail(plan, now);
    }

    // ---- Mentor quản lý kế hoạch nhỏ sau khi kế hoạch đã được giao ----

    public async Task<TrainingPlanDetailDto> AddTaskAsync(int planId, CreateTaskRequest r, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);
        EnsureAssignerOrAdmin(plan);

        var now = DateTime.UtcNow;
        plan.AddTask(r.Title.Trim(), r.Description, r.Deadline.ToUniversalTime(), now);
        await _db.SaveChangesAsync(ct);
        return TrainingPlanMapper.ToDetail(plan, now);
    }

    public async Task<TrainingPlanDetailDto> UpdateTaskAsync(int planId, int taskId, CreateTaskRequest r, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);
        EnsureAssignerOrAdmin(plan);

        var now = DateTime.UtcNow;
        plan.UpdateTask(taskId, r.Title.Trim(), r.Description, r.Deadline.ToUniversalTime(), _user.Id, now);
        await _db.SaveChangesAsync(ct);
        return TrainingPlanMapper.ToDetail(plan, now);
    }

    public async Task<TrainingPlanDetailDto> RemoveTaskAsync(int planId, int taskId, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);
        EnsureAssignerOrAdmin(plan);

        var files = plan.Tasks.FirstOrDefault(t => t.Id == taskId)?.Attachments
            .Select(a => a.StoredFileName).ToList() ?? new List<string>();
        var removed = plan.RemoveTask(taskId);
        _db.TrainingTasks.Remove(removed);
        await _db.SaveChangesAsync(ct);
        foreach (var f in files) _storage.Delete(f);
        return TrainingPlanMapper.ToDetail(plan, DateTime.UtcNow);
    }

    public async Task<TrainingPlanDetailDto> EvaluateTaskAsync(int planId, int taskId, EvaluateTaskRequest r, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);
        EnsureAssignerOrAdmin(plan);

        var now = DateTime.UtcNow;
        plan.EvaluateTask(taskId, r.Passed, r.Comment, now);
        await _db.SaveChangesAsync(ct);
        return TrainingPlanMapper.ToDetail(plan, now);
    }

    public async Task<TrainingPlanDetailDto> FailAsync(int planId, FailPlanRequest r, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);
        EnsureAssignerOrAdmin(plan);

        var now = DateTime.UtcNow;
        plan.Fail(r.Reason, now);
        await _db.SaveChangesAsync(ct);
        return TrainingPlanMapper.ToDetail(plan, now);
    }

    public async Task DeleteAsync(int planId, CancellationToken ct)
    {
        var plan = await LoadTrackedAsync(planId, ct);
        EnsureAssignerOrAdmin(plan);

        var files = plan.Tasks.SelectMany(t => t.Attachments).Select(a => a.StoredFileName).ToList();
        _db.TrainingPlans.Remove(plan);
        await _db.SaveChangesAsync(ct);
        foreach (var f in files) _storage.Delete(f);
    }

    private async Task<TrainingPlan> LoadTrackedAsync(int id, CancellationToken ct) =>
        await Visible(WithDetails(_db.TrainingPlans)).FirstOrDefaultAsync(p => p.Id == id, ct)
        ?? throw new NotFoundException("Không tìm thấy kế hoạch đào tạo.");

    // Người giao kế hoạch (MentorId lưu người giao) hoặc Admin mới được gia hạn / đánh giá / xóa.
    private void EnsureAssignerOrAdmin(TrainingPlan plan)
    {
        if (_user.Role != Role.Admin && plan.MentorId != _user.Id)
            throw new ForbiddenException("Chỉ người đã giao kế hoạch này (hoặc Admin) mới có quyền thực hiện.");
    }
}
