using ExamSphere.Data;
using ExamSphere.DTOs;
using ExamSphere.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Services;

public sealed class MonitoringService(AppDbContext db, TimeProvider clock, IHttpContextAccessor http)
{
    private UserDto Actor => (UserDto)http.HttpContext!.Items[typeof(UserDto)]!;

    private IQueryable<ExamAttempt> ManagedAttempts
    {
        get
        {
            var actor = Actor;
            return actor.Role == UserRole.Administrator ? db.ExamAttempts : db.ExamAttempts.Where(a =>
                a.Assignment.Exam.ExaminerId == actor.Id &&
                db.SubjectExaminers.Any(g => g.SubjectId == a.Assignment.Exam.SubjectId && g.ExaminerId == actor.Id));
        }
    }

    private IQueryable<Examination> ManagedExams
    {
        get
        {
            var actor = Actor;
            return actor.Role == UserRole.Administrator ? db.Examinations : db.Examinations.Where(e =>
                e.ExaminerId == actor.Id &&
                db.SubjectExaminers.Any(g => g.SubjectId == e.SubjectId && g.ExaminerId == actor.Id));
        }
    }

    public async Task<ActivityView> Record(long attemptId, ActivityRequest input, CancellationToken ct)
    {
        var actor = Actor;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var attempt = await db.ExamAttempts.Include(a => a.Assignment).ThenInclude(a => a.Exam)
            .Include(a => a.Assignment).ThenInclude(a => a.Student)
            .SingleOrDefaultAsync(a => a.Id == attemptId, ct)
            ?? throw new ApiError(404, "Attempt not found.");
        if (attempt.StudentId != actor.Id)
            throw new ApiError(404, "Attempt not found.");
        if (attempt.Status != AttemptStatus.InProgress)
            throw new ApiError(409, "The attempt is closed.");
        var now = clock.GetUtcNow().UtcDateTime;
        if (now >= attempt.DeadlineAtUtc)
            throw new ApiError(409, "The attempt deadline has passed.");
        if (!Enum.IsDefined(input.EventType))
            throw new ApiError(400, "Unsupported activity event.");

        var recentCutoff = now.AddSeconds(-2);
        if (await db.ExamActivityLogs.AnyAsync(a =>
            a.AttemptId == attemptId && a.EventType == input.EventType && a.RecordedAtUtc >= recentCutoff, ct))
        {
            var existing = await db.ExamActivityLogs.Where(a =>
                a.AttemptId == attemptId && a.EventType == input.EventType && a.RecordedAtUtc >= recentCutoff)
                .OrderByDescending(a => a.RecordedAtUtc).FirstAsync(ct);
            await transaction.CommitAsync(ct);
            return View(existing, attempt);
        }

        var log = new ExamActivityLog
        {
            AttemptId = attemptId,
            EventType = input.EventType,
            RecordedAtUtc = now,
            WarningMessage = input.WarningMessage
        };
        db.ExamActivityLogs.Add(log);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return View(log, attempt);
    }

    public async Task<ActivityPage> ListExam(long examId, ActivityQuery query, CancellationToken ct)
    {
        if (!await ManagedExams.AnyAsync(e => e.Id == examId, ct))
            throw new ApiError(404, "Examination not found.");
        var rows = db.ExamActivityLogs.Where(a => a.Attempt.ExamId == examId).AsQueryable();
        if (Actor.Role != UserRole.Administrator)
            rows = rows.Where(a => ManagedAttempts.Any(m => m.Id == a.AttemptId));
        return await ListRows(rows, query, ct);
    }

    public async Task<ActivityPage> ListAttempt(long attemptId, ActivityQuery query, CancellationToken ct)
    {
        if (!await ManagedAttempts.AnyAsync(a => a.Id == attemptId, ct))
            throw new ApiError(404, "Attempt not found.");
        return await ListRows(db.ExamActivityLogs.Where(a => a.AttemptId == attemptId), query, ct);
    }

    private async Task<ActivityPage> ListRows(IQueryable<ExamActivityLog> rows, ActivityQuery query, CancellationToken ct)
    {
        if (query.EventType.HasValue) rows = rows.Where(a => a.EventType == query.EventType.Value);
        if (query.StudentId.HasValue) rows = rows.Where(a => a.Attempt.StudentId == query.StudentId.Value);
        var all = await rows.ToListAsync(ct);
        var summary = new ActivitySummary(
            all.Count(a => a.EventType == ExamActivityType.TabSwitch),
            all.Count(a => a.EventType == ExamActivityType.WindowBlur),
            all.Count(a => a.EventType == ExamActivityType.FullscreenExit),
            all.Count(a => a.EventType == ExamActivityType.Copy),
            all.Count(a => a.EventType == ExamActivityType.Paste),
            all.Count(a => a.EventType == ExamActivityType.ContextMenu));
        var total = all.Count;
        var items = await rows.OrderByDescending(a => a.RecordedAtUtc).ThenByDescending(a => a.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(a => new ActivityView(a.Id, a.AttemptId, a.Attempt.ExamId, a.Attempt.StudentId,
                a.Attempt.Assignment.Student.DisplayName, a.Attempt.Assignment.Exam.Title,
                a.Attempt.Status.ToString(), a.EventType, a.RecordedAtUtc, a.WarningMessage))
            .ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize, summary);
    }

    private static ActivityView View(ExamActivityLog log, ExamAttempt attempt) => new(log.Id, log.AttemptId,
        attempt.ExamId, attempt.StudentId, attempt.Assignment.Student.DisplayName,
        attempt.Assignment.Exam.Title, attempt.Status.ToString(), log.EventType,
        log.RecordedAtUtc, log.WarningMessage);
}
