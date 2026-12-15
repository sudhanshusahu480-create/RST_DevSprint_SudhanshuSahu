using System.Linq.Expressions;
using ExamSphere.Data;
using ExamSphere.DTOs;
using ExamSphere.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ExamSphere.Services;

public sealed class QuestionBankService(AppDbContext db, IHttpContextAccessor http)
{
    private UserDto Actor => (UserDto)http.HttpContext!.Items[typeof(UserDto)]!;
    private bool IsAdmin => Actor.Role == UserRole.Administrator;
    private IQueryable<Subject> Subjects
    {
        get
        {
            var userId = Actor.Id;
            return IsAdmin ? db.Subjects : db.Subjects.Where(s =>
                db.SubjectExaminers.Any(a => a.SubjectId == s.Id && a.ExaminerId == userId));
        }
    }
    private IQueryable<Question> Questions => db.Questions.Where(q => Subjects.Any(s => s.Id == q.SubjectId));

    private Expression<Func<Subject, SubjectDto>> SubjectView()
    {
        var includeExaminers = IsAdmin;
        return subject => new SubjectDto(subject.Id, subject.Name, subject.Description,
            includeExaminers ? db.SubjectExaminers.Where(a => a.SubjectId == subject.Id)
                .OrderBy(a => a.ExaminerId).Select(a => a.ExaminerId).ToArray() : null);
    }

    private static readonly Expression<Func<Question, QuestionDto>> QuestionView = question =>
        new QuestionDto(question.Id, question.SubjectId, question.Subject.Name, question.Prompt,
            question.Difficulty, question.DefaultMarks, question.IsFrozen,
            question.Options.OrderBy(option => option.Position)
                .Select(option => new OptionDto(option.Text, option.IsCorrect)).ToArray());

    public Task<CatalogPage<SubjectDto>> ListSubjects(CatalogQuery query, CancellationToken ct)
    {
        var subjects = Subjects.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            subjects = subjects.Where(s => s.Name.ToLower().Contains(term));
        }
        return Page(subjects.OrderBy(s => s.Name).ThenBy(s => s.Id).Select(SubjectView()), query, ct);
    }

    public async Task<SubjectDto> GetSubject(long id, CancellationToken ct) =>
        await Subjects.AsNoTracking().Where(s => s.Id == id).Select(SubjectView()).SingleOrDefaultAsync(ct)
            ?? throw new ApiError(404, "Subject not found.");

    public Task<SubjectDto> SaveSubject(long? id, SubjectRequest request, CancellationToken ct) =>
        Write(async () =>
        {
            var subject = id.HasValue
                ? await db.Subjects.FindAsync([id.Value], ct) ?? throw new ApiError(404, "Subject not found.")
                : new Subject { Name = request.Name.Trim() };
            subject.Name = request.Name.Trim();
            subject.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
            if (!id.HasValue) db.Subjects.Add(subject);
            await db.SaveChangesAsync(ct);

            if (request.ExaminerIds is { } ids)
            {
                var existing = await db.SubjectExaminers.Where(a => a.SubjectId == subject.Id).ToListAsync(ct);
                var additions = ids.Except(existing.Select(a => a.ExaminerId)).ToArray();
                if (ids.Distinct().Count() != ids.Length || ids.Any(value => value < 1) ||
                    await db.Users.CountAsync(u => additions.Contains(u.Id) && u.Role == UserRole.Examiner && u.IsActive, ct)
                        != additions.Length)
                    throw new ApiError(400, "Choose unique, active examiners for new assignments.");
                db.SubjectExaminers.RemoveRange(existing.Where(a => !ids.Contains(a.ExaminerId)));
                db.SubjectExaminers.AddRange(additions.Select(examiner => new SubjectExaminer
                    { SubjectId = subject.Id, ExaminerId = examiner }));
                await db.SaveChangesAsync(ct);
            }
            return await GetSubject(subject.Id, ct);
        }, ct);

    public Task<int> DeleteSubject(long id, CancellationToken ct) => Write(async () =>
    {
        var deleted = await db.Subjects.Where(s => s.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? throw new ApiError(404, "Subject not found.") : deleted;
    }, ct);

    public Task<CatalogPage<QuestionDto>> ListQuestions(QuestionQuery query, CancellationToken ct)
    {
        var questions = Questions.AsNoTracking();
        if (query.SubjectId.HasValue) questions = questions.Where(q => q.SubjectId == query.SubjectId);
        if (query.Difficulty.HasValue) questions = questions.Where(q => q.Difficulty == query.Difficulty);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            questions = questions.Where(q => q.Prompt.ToLower().Contains(term));
        }
        return Page(questions.OrderBy(q => q.Id).Select(QuestionView), query, ct);
    }

    public async Task<QuestionDto> GetQuestion(long id, CancellationToken ct) =>
        await Questions.AsNoTracking().Where(q => q.Id == id).Select(QuestionView).SingleOrDefaultAsync(ct)
            ?? throw new ApiError(404, "Question not found.");

    public Task<QuestionDto> SaveQuestion(long? id, QuestionRequest request, CancellationToken ct)
    {
        if (request.Marks is < 0.01m or > 9999999999.99m || decimal.Round(request.Marks, 2) != request.Marks)
            throw new ApiError(400, "Marks must be positive with up to two decimal places.");
        if (request.Options.Length != 4 || request.Options.Any(o => o is null || string.IsNullOrWhiteSpace(o.Text)) ||
            request.Options.Count(o => o.IsCorrect) != 1 ||
            request.Options.Select(o => o.Text.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 4)
            throw new ApiError(400, "Provide four different, nonblank options and select exactly one correct answer.");

        return Write(async () =>
        {
            var question = id.HasValue ? await LockEditableQuestion(id.Value, ct)
                : new Question { Prompt = request.Prompt.Trim() };
            if (!await Subjects.AnyAsync(s => s.Id == request.SubjectId, ct))
                throw new ApiError(IsAdmin ? 400 : 404, IsAdmin ? "Choose an existing subject." : "Subject not found.");

            if (id.HasValue && question.SubjectId != request.SubjectId &&
                await db.ExamQuestions.AnyAsync(q => q.QuestionId == question.Id, ct))
                throw new ApiError(409, "An exam already uses this question. Its subject cannot change.");

            question.Prompt = request.Prompt.Trim();
            question.SubjectId = request.SubjectId;
            question.Difficulty = request.Difficulty;
            question.DefaultMarks = request.Marks;
            if (!id.HasValue)
            {
                db.Questions.Add(question);
                for (short index = 0; index < 4; index++)
                    question.Options.Add(new QuestionOption
                    {
                        Position = (short)(index + 1), Text = request.Options[index].Text.Trim(),
                        IsCorrect = request.Options[index].IsCorrect
                    });
            }
            else
            {
                var options = db.QuestionOptions.Where(o => o.QuestionId == question.Id);
                await options.Where(o => o.IsCorrect).ExecuteUpdateAsync(
                    setters => setters.SetProperty(o => o.IsCorrect, false), ct);
                var existing = await options.ToDictionaryAsync(o => o.Position, ct);
                for (short position = 1; position <= 4; position++)
                {
                    if (!existing.TryGetValue(position, out var option))
                    {
                        option = new QuestionOption { Position = position, Text = "", QuestionId = question.Id };
                        db.QuestionOptions.Add(option);
                    }
                    option.Text = request.Options[position - 1].Text.Trim();
                    option.IsCorrect = request.Options[position - 1].IsCorrect;
                }
            }

            await db.SaveChangesAsync(ct);
            return await GetQuestion(question.Id, ct);
        }, ct);
    }

    public Task<int> DeleteQuestion(long id, CancellationToken ct) => Write(async () =>
    {
        var question = await LockEditableQuestion(id, ct);
        if (await db.ExamQuestions.AnyAsync(q => q.QuestionId == id, ct))
            throw new ApiError(409, "An exam already uses this question.");
        await db.QuestionOptions.Where(o => o.QuestionId == id).ExecuteDeleteAsync(ct);
        db.Questions.Remove(question);
        return await db.SaveChangesAsync(ct);
    }, ct);

    private async Task<Question> LockEditableQuestion(long id, CancellationToken ct)
    {
        if (!await Questions.AnyAsync(q => q.Id == id, ct))
            throw new ApiError(404, "Question not found.");

        // Publication uses the same row lock. Inspect the latest row after obtaining it.
        var locked = await db.Questions.FromSql($"""
            SELECT * FROM "Questions" WHERE "Id" = {id} FOR UPDATE
            """).ToListAsync(ct);
        var question = locked.SingleOrDefault() ?? throw new ApiError(404, "Question not found.");
        if (question.IsFrozen)
            throw new ApiError(409, "Published content is read-only. Create a new question for a revision.");
        return question;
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
            // Align grant changes with account changes and serialize catalog writes with access checks.
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(4732004)", ct);
            var actor = Actor;
            if (!await db.Users.AnyAsync(u => u.Id == actor.Id && u.IsActive && u.Role == actor.Role, ct))
                throw new ApiError(403, "Your management access has changed.");
            var result = await action();
            await transaction.CommitAsync(ct);
            return result;
        }
        catch (Exception error) when ((error as PostgresException ?? error.InnerException as PostgresException)
            is { SqlState: "23503" or "23001" or "23505" or "23514" or "40P01" } postgres)
        {
            throw postgres.ConstraintName switch
            {
                "IX_Subjects_NormalizedName" => new ApiError(409, "A subject with this name already exists."),
                "CK_Questions_CompleteOptions" => new ApiError(400, "Provide four different options with one correct answer."),
                _ => new ApiError(409, "This change conflicts with related records or a concurrent update.")
            };
        }
    }
}
