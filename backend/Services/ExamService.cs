using ExamSphere.Data;
using ExamSphere.DTOs;
using ExamSphere.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ExamSphere.Services;

public sealed class ExamService(AppDbContext db, IHttpContextAccessor http, TimeProvider clock)
{
    private const decimal MaxMarks = 9999999999.99m;
    private UserDto Actor => (UserDto)http.HttpContext!.Items[typeof(UserDto)]!;
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private IQueryable<Subject> Subjects
    {
        get
        {
            var actor = Actor;
            return actor.Role == UserRole.Administrator ? db.Subjects : db.Subjects.Where(s =>
                db.SubjectExaminers.Any(a => a.SubjectId == s.Id && a.ExaminerId == actor.Id));
        }
    }
    private IQueryable<Examination> Exams
    {
        get
        {
            var actor = Actor;
            return actor.Role == UserRole.Administrator ? db.Examinations : db.Examinations.Where(e =>
                e.ExaminerId == actor.Id && Subjects.Any(s => s.Id == e.SubjectId));
        }
    }

    public async Task<ExamPage> List(ExamQuery query, CancellationToken ct)
    {
        var now = Now;
        var exams = Exams.AsNoTracking();
        if (query.SubjectId.HasValue) exams = exams.Where(e => e.SubjectId == query.SubjectId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var text = query.Search.Trim().ToLowerInvariant();
            exams = exams.Where(e => e.Title.ToLower().Contains(text));
        }
        exams = query.Status switch
        {
            ExamLifecycle.Draft => exams.Where(e => e.PublicationStatus == ExamPublicationStatus.Draft),
            ExamLifecycle.Upcoming => exams.Where(e => e.PublicationStatus == ExamPublicationStatus.Published && e.StartsAtUtc > now),
            ExamLifecycle.Active => exams.Where(e => e.PublicationStatus == ExamPublicationStatus.Published && e.StartsAtUtc <= now && e.EndsAtUtc > now),
            ExamLifecycle.Completed => exams.Where(e => e.PublicationStatus == ExamPublicationStatus.Published && e.EndsAtUtc <= now),
            _ => exams
        };
        var page = await Page(exams.OrderByDescending(e => e.Id).Select(e => new ExamSummary(
            e.Id, e.Title, e.SubjectId, e.Subject.Name, e.ExaminerId, e.StartsAtUtc, e.EndsAtUtc,
            e.TotalMarks, e.Assignments.Count, ExamSchedule.Status(e.PublicationStatus == ExamPublicationStatus.Published,
                e.StartsAtUtc, e.EndsAtUtc, now), e.PublicationStatus == ExamPublicationStatus.Published)), query, ct);
        return new(page.Items, page.Total, page.Page, page.PageSize, now);
    }

    public async Task<ExamDetails> Get(long id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        var details = await Details(id, ct);
        await transaction.CommitAsync(ct);
        return details;
    }

    public async Task<CatalogPage<ExamQuestionChoice>> QuestionChoices(long subjectId, ExamQuestionQuery query, CancellationToken ct)
    {
        await RequireSubject(subjectId, ct);
        var choices = db.Questions.Where(q => q.SubjectId == subjectId && Subjects.Any(s => s.Id == q.SubjectId)
            && q.Options.Count == 4 && q.Options.Count(o => o.IsCorrect) == 1 && q.DefaultMarks > 0);
        if (query.Difficulty.HasValue) choices = choices.Where(q => q.Difficulty == query.Difficulty);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var text = query.Search.Trim().ToLowerInvariant();
            choices = choices.Where(q => q.Prompt.ToLower().Contains(text));
        }
        return await Page(choices.OrderBy(q => q.Id).Select(q =>
            new ExamQuestionChoice(q.Id, q.Prompt, q.Difficulty, q.DefaultMarks)), query, ct);
    }

    public async Task<CatalogPage<ExamStudentChoice>> EligibleStudents(long subjectId, CatalogQuery query, CancellationToken ct)
    {
        await RequireSubject(subjectId, ct);
        var students = db.Users.Where(u => u.IsActive && u.Role == UserRole.Student && Subjects.Any(s => s.Id == subjectId));
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var text = query.Search.Trim().ToLowerInvariant();
            students = students.Where(u => u.DisplayName.ToLower().Contains(text) || u.NormalizedEmail.Contains(text));
        }
        return await Page(students.OrderBy(u => u.DisplayName).ThenBy(u => u.Id).Select(u =>
            new ExamStudentChoice(u.Id, u.DisplayName, u.Email, true)), query, ct);
    }

    public Task<ExamDetails> Save(long? id, ExamDraftRequest input, CancellationToken ct) => Write(async () =>
    {
        var exam = id.HasValue ? await LockDraft(id.Value, ct)
            : new Examination { Title = "", ExaminerId = Actor.Id, CreatedAtUtc = Now };
        var starts = NormalizeTimestamp(input.StartsAtUtc);
        var ends = NormalizeTimestamp(input.EndsAtUtc);
        if (starts >= ends) throw new ApiError(400, "The start time must be before the end time.");
        if (input.DurationMinutes is <= 0) throw new ApiError(400, "Duration must be positive.");
        await RequireSubject(input.SubjectId, ct);
        var questions = await SelectedQuestions(input.SubjectId, input.QuestionIds, ct);
        await RequireStudents(input.StudentIds, ct);
        var total = questions.Sum(q => q.Marks);
        ValidateMarking(total, input.PassingMarks, input.UnansweredQuestionMarks, questions.Length == 0 ? null : questions.Min(q => q.Marks));

        exam.Title = input.Title.Trim();
        exam.Description = input.Description?.Trim();
        exam.Instructions = input.Instructions?.Trim();
        exam.SubjectId = input.SubjectId;
        exam.StartsAtUtc = starts;
        exam.EndsAtUtc = ends;
        exam.DurationMinutes = input.DurationMinutes;
        exam.TotalMarks = total;
        exam.PassingMarks = input.PassingMarks;
        exam.UnansweredQuestionMarks = input.UnansweredQuestionMarks;
        if (!id.HasValue) db.Examinations.Add(exam);
        await db.SaveChangesAsync(ct);
        await SetQuestions(exam.Id, questions, ct);
        await SetStudents(exam.Id, input.StudentIds, ct);
        return await Details(exam.Id, ct);
    }, ct);

    public Task<ExamDetails> ReplaceQuestions(long id, ExamQuestionsRequest input, CancellationToken ct) => Write(async () =>
    {
        var exam = await LockDraft(id, ct);
        var questions = await SelectedQuestions(exam.SubjectId, input.QuestionIds, ct);
        var total = questions.Sum(q => q.Marks);
        ValidateMarking(total, input.PassingMarks, exam.UnansweredQuestionMarks, questions.Length == 0 ? null : questions.Min(q => q.Marks));
        exam.TotalMarks = total;
        exam.PassingMarks = input.PassingMarks;
        await db.SaveChangesAsync(ct);
        await SetQuestions(id, questions, ct);
        return await Details(id, ct);
    }, ct);

    public Task<ExamDetails> ReplaceStudents(long id, ExamStudentsRequest input, CancellationToken ct) => Write(async () =>
    {
        await LockDraft(id, ct);
        await RequireStudents(input.StudentIds, ct);
        await SetStudents(id, input.StudentIds, ct);
        return await Details(id, ct);
    }, ct);

    public Task<ExamDetails> Publish(long id, CancellationToken ct) => Write(async () =>
    {
        var exam = await LockDraft(id, ct);
        var review = await Details(id, ct);
        if (review.PublicationIssues.Length > 0)
            throw new ApiError(409, string.Join(" ", review.PublicationIssues));
        exam.PublishedAtUtc = review.ServerTimeUtc;
        exam.PublicationStatus = ExamPublicationStatus.Published;
        await db.SaveChangesAsync(ct);
        return await Details(id, ct);
    }, ct);

    public Task<int> Delete(long id, CancellationToken ct) => Write(async () =>
    {
        var exam = await LockDraft(id, ct);
        await db.ExamAssignments.Where(a => a.ExamId == id).ExecuteDeleteAsync(ct);
        await db.ExamQuestions.Where(q => q.ExamId == id).ExecuteDeleteAsync(ct);
        db.Examinations.Remove(exam);
        return await db.SaveChangesAsync(ct);
    }, ct);

    private async Task<ExamDetails> Details(long id, CancellationToken ct)
    {
        var exam = await Exams.AsNoTracking().Include(e => e.Subject)
            .SingleOrDefaultAsync(e => e.Id == id, ct) ?? throw new ApiError(404, "Examination not found.");
        var questions = await db.ExamQuestions.Where(q => q.ExamId == id).OrderBy(q => q.Position).Select(q => new
        {
            Choice = new ExamQuestionChoice(q.QuestionId, q.Question.Prompt, q.Question.Difficulty, q.Marks),
            Valid = q.Question.SubjectId == exam.SubjectId && q.Marks > 0 && q.Question.Options.Count == 4
                && q.Question.Options.Count(o => o.IsCorrect) == 1
        }).ToListAsync(ct);
        var students = await db.ExamAssignments.Where(a => a.ExamId == id).OrderBy(a => a.StudentId)
            .Select(a => new ExamStudentChoice(a.StudentId, a.Student.DisplayName, a.Student.Email,
                a.Student.IsActive && a.Student.Role == UserRole.Student)).ToArrayAsync(ct);
        var now = Now;
        var published = exam.PublicationStatus == ExamPublicationStatus.Published;
        var issues = new List<string>();
        if (!published)
        {
            if (exam.EndsAtUtc <= now) issues.Add("The scheduled end must be in the future.");
            if (questions.Count == 0) issues.Add("Select at least one question.");
            if (questions.Any(q => !q.Valid)) issues.Add("All questions must belong to this subject and have four options with one correct answer.");
            if (questions.Sum(q => q.Choice.Marks) != exam.TotalMarks) issues.Add("The saved total does not match the selected questions.");
            if (questions.Count > 0 && exam.UnansweredQuestionMarks > questions.Min(q => q.Choice.Marks))
                issues.Add("Unanswered marks cannot exceed the smallest selected question value.");
            if (students.Length == 0) issues.Add("Assign at least one active student.");
            if (students.Any(s => !s.IsEligible)) issues.Add("Remove any students who are no longer eligible.");
        }
        var summary = new ExamSummary(exam.Id, exam.Title, exam.SubjectId, exam.Subject.Name, exam.ExaminerId,
            exam.StartsAtUtc, exam.EndsAtUtc, exam.TotalMarks, students.Length,
            ExamSchedule.Status(published, exam.StartsAtUtc, exam.EndsAtUtc, now), published);
        return new(summary, exam.Description, exam.Instructions, exam.DurationMinutes, exam.PassingMarks,
            exam.UnansweredQuestionMarks, exam.PublishedAtUtc, questions.Select(q => q.Choice).ToArray(), students, issues.ToArray(), now);
    }

    private async Task<Examination> LockDraft(long id, CancellationToken ct)
    {
        if (!await Exams.AnyAsync(e => e.Id == id, ct)) throw new ApiError(404, "Examination not found.");
        var rows = await db.Examinations.FromSql($"""SELECT * FROM "Examinations" WHERE "Id" = {id} FOR UPDATE""").ToListAsync(ct);
        var exam = rows.SingleOrDefault() ?? throw new ApiError(404, "Examination not found.");
        if (exam.PublicationStatus == ExamPublicationStatus.Published)
            throw new ApiError(409, "Published examinations are read-only.");
        return exam;
    }

    private async Task RequireSubject(long id, CancellationToken ct)
    {
        if (!await Subjects.AnyAsync(s => s.Id == id, ct))
            throw new ApiError(Actor.Role == UserRole.Administrator ? 400 : 404, "Choose an authorized subject.");
    }

    private async Task<ExamQuestionChoice[]> SelectedQuestions(long subjectId, long[]? ids, CancellationToken ct)
    {
        ValidateIds(ids, "question");
        var choices = await db.Questions.Where(q => q.SubjectId == subjectId && ids!.Contains(q.Id)
            && q.Options.Count == 4 && q.Options.Count(o => o.IsCorrect) == 1 && q.DefaultMarks > 0)
            .Select(q => new ExamQuestionChoice(q.Id, q.Prompt, q.Difficulty, q.DefaultMarks)).ToDictionaryAsync(q => q.Id, ct);
        if (choices.Count != ids!.Length) throw new ApiError(400, "Select valid questions belonging to the examination subject.");
        return ids.Select(id => choices[id]).ToArray();
    }

    private async Task RequireStudents(long[]? ids, CancellationToken ct)
    {
        ValidateIds(ids, "student");
        if (await db.Users.CountAsync(u => u.Role == UserRole.Student && u.IsActive && ids!.Contains(u.Id), ct) != ids!.Length)
            throw new ApiError(400, "Assignments must reference active student accounts.");
    }

    private async Task SetQuestions(long id, ExamQuestionChoice[] questions, CancellationToken ct)
    {
        await db.ExamQuestions.Where(q => q.ExamId == id).ExecuteDeleteAsync(ct);
        db.ExamQuestions.AddRange(questions.Select((q, index) => new ExamQuestion
            { ExamId = id, QuestionId = q.Id, Marks = q.Marks, Position = index + 1 }));
        await db.SaveChangesAsync(ct);
    }

    private async Task SetStudents(long id, long[] ids, CancellationToken ct)
    {
        var rows = db.ExamAssignments.Where(a => a.ExamId == id);
        var existing = await rows.Select(a => a.StudentId).ToArrayAsync(ct);
        await rows.Where(a => !ids.Contains(a.StudentId)).ExecuteDeleteAsync(ct);
        db.ExamAssignments.AddRange(ids.Except(existing).Select(studentId => new ExamAssignment
            { ExamId = id, StudentId = studentId, AssignedAtUtc = Now }));
        await db.SaveChangesAsync(ct);
    }

    private static DateTime NormalizeTimestamp(DateTime time)
    {
        if (time.Kind != DateTimeKind.Utc || time == DateTime.MaxValue || time == DateTime.MinValue)
            throw new ApiError(400, "Send schedule timestamps in UTC with a Z suffix.");
        return time.AddTicks(-(time.Ticks % 10));
    }

    private static void ValidateIds(long[]? ids, string kind)
    {
        if (ids is null || ids.Any(id => id < 1) || ids.Distinct().Count() != ids.Length)
            throw new ApiError(400, $"Supply unique, valid {kind} IDs.");
    }

    private static void ValidateMarking(decimal total, decimal passing, decimal unanswered, decimal? smallest)
    {
        if (total > MaxMarks || passing < 0 || passing > total || decimal.Round(passing, 2) != passing)
            throw new ApiError(400, "Passing marks must be between zero and the question total, with up to two decimal places.");
        if (unanswered < -MaxMarks || unanswered > (smallest ?? MaxMarks) || decimal.Round(unanswered, 2) != unanswered)
            throw new ApiError(400, "Unanswered marks must fit the marks range and cannot exceed the smallest selected question value.");
    }

    private static async Task<CatalogPage<T>> Page<T>(IQueryable<T> source, CatalogQuery query, CancellationToken ct)
    {
        var total = await source.CountAsync(ct);
        var items = await source.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }

    private async Task<T> Write<T>(Func<Task<T>> action, CancellationToken ct)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            // Share the account and catalog lock so grants, eligibility and question edits cannot change mid-write.
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(4732004)", ct);
            var actor = Actor;
            var version = Guid.Parse(http.HttpContext!.User.FindFirst("version")!.Value);
            if (!await db.Users.AnyAsync(u => u.Id == actor.Id && u.IsActive && u.Role == actor.Role && u.SecurityVersion == version, ct))
                throw new ApiError(403, "Your examination management access has changed.");
            var result = await action();
            await transaction.CommitAsync(ct);
            return result;
        }
        catch (Exception error) when ((error as PostgresException ?? error.InnerException as PostgresException)
            is { SqlState: "23503" or "23001" or "23505" or "23514" or "40P01" or "40001" })
        {
            throw new ApiError(409, "This examination change conflicts with related records or a concurrent update.");
        }
    }
}
