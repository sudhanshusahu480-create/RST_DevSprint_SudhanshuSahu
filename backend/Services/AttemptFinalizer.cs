using ExamSphere.Data;
using ExamSphere.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Services;

public sealed class AttemptFinalizer(AppDbContext db, AttemptGate gate, TimeProvider clock)
{
    // Caller holds the assignment lock until result creation and status changes commit together.
    public async Task ResolveLocked(ExamAttempt attempt, bool manual, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expired = now >= attempt.DeadlineAtUtc;
        if (attempt.Status == AttemptStatus.InProgress)
        {
            if (!manual && !expired) return;
            attempt.Status = expired ? AttemptStatus.AutomaticallySubmitted : AttemptStatus.Submitted;
            attempt.SubmittedAtUtc = expired ? attempt.DeadlineAtUtc : now;
        }
        if (await db.ExamResults.AnyAsync(r => r.AttemptId == attempt.Id, ct)) return;

        var exam = await db.Examinations.AsNoTracking().SingleAsync(e => e.Id == attempt.ExamId, ct);
        var questions = await db.ExamQuestions.Where(q => q.ExamId == exam.Id).Select(q => new
        {
            q.Marks,
            Answer = q.Answers.Where(a => a.AttemptId == attempt.Id && a.SelectedOptionId != null)
                .Select(a => (bool?)a.SelectedOption!.IsCorrect).SingleOrDefault()
        }).ToListAsync(ct);
        var answered = questions.Count(q => q.Answer.HasValue);
        var awarded = questions.Sum(q => q.Answer switch { true => q.Marks, false => 0m, null => exam.UnansweredQuestionMarks });
        db.ExamResults.Add(new ExamResult
        {
            AttemptId = attempt.Id, TotalQuestions = questions.Count, AnsweredQuestions = answered,
            CorrectAnswers = questions.Count(q => q.Answer == true), AwardedMarks = awarded,
            TotalMarks = exam.TotalMarks, PassingMarks = exam.PassingMarks,
            Percentage = decimal.Round(awarded / exam.TotalMarks * 100m, 4, MidpointRounding.AwayFromZero),
            Passed = awarded >= exam.PassingMarks, EvaluatedAtUtc = now,
            PublicationStatus = ResultPublicationStatus.Unpublished
        });
        await db.SaveChangesAsync(ct);
    }

    public Task<int> Submit(long examId, long studentId, CancellationToken ct) =>
        gate.Run(examId, studentId, async attempt =>
        {
            if (attempt is null) throw new ApiError(404, "Attempt not found.");
            await ResolveLocked(attempt, true, ct);
            return 1;
        }, ct);

    public async Task Reconcile(IQueryable<ExamAttempt> scope, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var due = await scope.AsNoTracking().Where(a =>
            (a.Status == AttemptStatus.InProgress && a.DeadlineAtUtc <= now) ||
            (a.Status != AttemptStatus.InProgress && a.Result == null))
            .OrderBy(a => a.DeadlineAtUtc).ThenBy(a => a.Id)
            .Select(a => new { a.ExamId, a.StudentId }).Take(50).ToListAsync(ct);
        foreach (var key in due)
        {
            await gate.Run(key.ExamId, key.StudentId, async attempt =>
            {
                if (attempt != null) await ResolveLocked(attempt, false, ct);
                return 0;
            }, ct);
            db.ChangeTracker.Clear();
        }
    }
}
