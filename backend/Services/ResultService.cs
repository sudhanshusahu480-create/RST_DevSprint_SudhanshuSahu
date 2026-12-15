using System.Linq.Expressions;
using ExamSphere.Data;
using ExamSphere.DTOs;
using ExamSphere.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Services;

public sealed class ResultService(AppDbContext db, TimeProvider clock, IHttpContextAccessor http, AttemptFinalizer finalizer)
{
    private UserDto Actor => (UserDto)http.HttpContext!.Items[typeof(UserDto)]!;
    private IQueryable<Examination> ManagedExams
    {
        get
        {
            var actor = Actor;
            return actor.Role == UserRole.Administrator ? db.Examinations : db.Examinations.Where(e =>
                e.ExaminerId == actor.Id && db.SubjectExaminers.Any(g => g.SubjectId == e.SubjectId && g.ExaminerId == actor.Id));
        }
    }

    private IQueryable<ExamResult> Visible(bool student)
    {
        var actor = Actor;
        return student ? db.ExamResults.Where(r => r.Attempt.StudentId == actor.Id &&
            r.PublicationStatus == ResultPublicationStatus.Published) :
            db.ExamResults.Where(r => ManagedExams.Any(e => e.Id == r.Attempt.ExamId));
    }

    // Legacy scored rows may predate stored counts. Their published question set is immutable.
    private static readonly Expression<Func<ExamResult, ResultView>> View = r => new ResultView(
        r.Id, r.Attempt.ExamId, r.Attempt.Assignment.Exam.Title, r.Attempt.Assignment.Exam.Subject.Name,
        r.Attempt.StudentId, r.Attempt.Assignment.Student.DisplayName, r.Attempt.Assignment.Exam.StartsAtUtc,
        r.Attempt.SubmittedAtUtc, r.Attempt.Status == AttemptStatus.AutomaticallySubmitted ? "Automatic" : "Manual",
        r.PublicationStatus == ResultPublicationStatus.Published, r.AwardedMarks, r.TotalMarks, r.Percentage, r.Passed,
        r.TotalQuestions ?? r.Attempt.Assignment.Exam.ExamQuestions.Count,
        r.AnsweredQuestions ?? r.Attempt.Answers.Count(a => a.SelectedOptionId != null),
        r.CorrectAnswers ?? r.Attempt.Answers.Count(a => a.SelectedOption != null && a.SelectedOption.IsCorrect));

    public async Task<CatalogPage<ResultView>> List(ResultQuery query, bool student, long? examId, CancellationToken ct)
    {
        var filter = examId ?? query.ExamId;
        if (!student && filter.HasValue && !await ManagedExams.AnyAsync(e => e.Id == filter, ct))
            throw new ApiError(404, "Examination not found.");
        var actorId = Actor.Id;
        var attempts = student ? db.ExamAttempts.Where(a => a.StudentId == actorId) :
            db.ExamAttempts.Where(a => ManagedExams.Any(e => e.Id == a.ExamId));
        if (filter.HasValue) attempts = attempts.Where(a => a.ExamId == filter);
        await finalizer.Reconcile(attempts, ct);
        var rows = Visible(student);
        if (filter.HasValue) rows = rows.Where(r => r.Attempt.ExamId == filter);
        if (query.Passed.HasValue) rows = rows.Where(r => r.Passed == query.Passed);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            rows = rows.Where(r => r.Attempt.Assignment.Exam.Title.ToLower().Contains(term) ||
                r.Attempt.Assignment.Student.DisplayName.ToLower().Contains(term));
        }
        var total = await rows.CountAsync(ct);
        var items = await rows.OrderByDescending(r => r.EvaluatedAtUtc).ThenByDescending(r => r.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).Select(View).ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }

    public async Task<ResultView> Detail(long id, bool student, CancellationToken ct) =>
        await Visible(student).Where(r => r.Id == id).Select(View).SingleOrDefaultAsync(ct)
        ?? throw new ApiError(404, "Result not found.");

    public async Task<ResultView> Publish(long id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(4732004)", ct);
        var actor = Actor;
        var version = Guid.Parse(http.HttpContext!.User.FindFirst("version")!.Value);
        if (!await db.Users.AnyAsync(u => u.Id == actor.Id && u.Role == actor.Role && u.IsActive && u.SecurityVersion == version, ct))
            throw new ApiError(403, "Your access has changed.");
        var result = await Visible(false).SingleOrDefaultAsync(r => r.Id == id, ct) ?? throw new ApiError(404, "Result not found.");
        if (result.PublicationStatus != ResultPublicationStatus.Published)
        {
            result.PublicationStatus = ResultPublicationStatus.Published;
            result.PublishedAtUtc = clock.GetUtcNow().UtcDateTime;
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        return await Detail(id, false, ct);
    }

    public async Task<StudentDashboard> Dashboard(StudentPortal portal, CancellationToken ct)
    {
        var exams = await portal.Exams(ct);
        var results = Visible(true);
        var recent = await results.OrderByDescending(r => r.PublishedAtUtc).ThenByDescending(r => r.Id).Take(5).Select(View).ToListAsync(ct);
        var average = await results.AverageAsync(r => (decimal?)r.Percentage, ct);
        var activity = exams.Where(e => e.StartedAtUtc.HasValue).Select(e =>
            new StudentActivity(e.Title, "Started", e.StartedAtUtc!.Value)).Concat(
            exams.Where(e => e.SubmittedAtUtc.HasValue).Select(e => new StudentActivity(e.Title, "Submitted", e.SubmittedAtUtc!.Value)))
            .OrderByDescending(a => a.Time).Take(5).ToArray();
        return new(exams.Count, exams.Count(e => e.Status == "Available"), exams.Count(e => e.Status == "Upcoming"),
            exams.Count(e => e.Status == "Submitted"), average, activity, recent);
    }
}
