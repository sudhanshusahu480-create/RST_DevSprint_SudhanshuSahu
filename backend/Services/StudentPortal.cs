using ExamSphere.Data;
using ExamSphere.DTOs;
using ExamSphere.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Services;

public sealed class StudentPortal(AppDbContext db, TimeProvider clock, IHttpContextAccessor http, AttemptGate gate, AttemptFinalizer finalizer)
{
    private long StudentId => ((UserDto)http.HttpContext!.Items[typeof(UserDto)]!).Id;
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<List<StudentExam>> Exams(CancellationToken ct)
    {
        await finalizer.Reconcile(db.ExamAttempts.Where(a => a.StudentId == StudentId), ct);
        var now = Now;
        return await db.ExamAssignments.AsNoTracking().Where(a => a.StudentId == StudentId &&
            a.Exam.PublicationStatus == ExamPublicationStatus.Published).OrderByDescending(a => a.Exam.StartsAtUtc)
            .Select(a => new StudentExam(a.ExamId, a.Exam.Title, a.Exam.Subject.Name, a.Exam.Instructions,
                a.Exam.ExamQuestions.Count, a.Exam.TotalMarks, a.Exam.PassingMarks, a.Exam.DurationMinutes,
                a.Exam.StartsAtUtc, a.Exam.EndsAtUtc,
                a.Attempt != null ? a.Attempt.Status != AttemptStatus.InProgress ? "Submitted" :
                    a.Attempt.DeadlineAtUtc <= now ? "Closed" : "In Progress" :
                    now < a.Exam.StartsAtUtc ? "Upcoming" : now >= a.Exam.EndsAtUtc ? "Closed" : "Available",
                a.Attempt == null ? null : a.Attempt.StartedAtUtc, a.Attempt == null ? null : a.Attempt.SubmittedAtUtc,
                a.Attempt != null && a.Attempt.Result != null && a.Attempt.Result.PublicationStatus == ResultPublicationStatus.Published
                    ? a.Attempt.Result.Id : null)).ToListAsync(ct);
    }

    public Task<AttemptView> Open(long examId, bool start, CancellationToken ct) =>
        gate.Run(examId, StudentId, async attempt =>
        {
            var exam = await db.Examinations.AsNoTracking().SingleAsync(e => e.Id == examId, ct);
            var now = Now;
            if (attempt is null)
            {
                if (!start) throw new ApiError(404, "Attempt not found.");
                if (now < exam.StartsAtUtc || now >= exam.EndsAtUtc) throw new ApiError(409, "This exam is outside its scheduled window.");
                attempt = new ExamAttempt { ExamId = examId, StudentId = StudentId, StartedAtUtc = now,
                    DeadlineAtUtc = ExamSchedule.CalculateDeadline(exam.EndsAtUtc, now, exam.DurationMinutes) };
                db.ExamAttempts.Add(attempt);
                await db.SaveChangesAsync(ct);
            }
            await finalizer.ResolveLocked(attempt, false, ct);
            var active = attempt.Status == AttemptStatus.InProgress;
            var questions = active ? await db.ExamQuestions.Where(q => q.ExamId == examId).OrderBy(q => q.Position)
                .Select(q => new StudentQuestion(q.QuestionId, q.Question.Prompt, q.Marks,
                    q.Question.Options.OrderBy(o => o.Position).Select(o => new StudentOption(o.Id, o.Text)).ToArray(),
                    q.Answers.Where(a => a.AttemptId == attempt.Id).Select(a => a.SelectedOptionId).SingleOrDefault())).ToArrayAsync(ct) : [];
            var published = await db.ExamResults.Where(r => r.AttemptId == attempt.Id && r.PublicationStatus == ResultPublicationStatus.Published)
                .Select(r => (long?)r.Id).SingleOrDefaultAsync(ct);
            return new AttemptView(attempt.Id, exam.Title, active ? "In Progress" : "Submitted", attempt.DeadlineAtUtc, now, questions, published);
        }, ct);

    public async Task Save(long examId, long questionId, AnswerRequest input, CancellationToken ct)
    {
        var accepted = await gate.Run(examId, StudentId, async attempt =>
        {
            if (attempt is null) throw new ApiError(404, "Attempt not found.");
            await finalizer.ResolveLocked(attempt, false, ct);
            if (attempt.Status != AttemptStatus.InProgress) return false;
            if (!await db.ExamQuestions.AnyAsync(q => q.ExamId == examId && q.QuestionId == questionId, ct) ||
                (input.SelectedOptionId.HasValue && !await db.QuestionOptions.AnyAsync(o =>
                    o.QuestionId == questionId && o.Id == input.SelectedOptionId, ct)))
                throw new ApiError(400, "Choose an option belonging to this exam question.");
            var answer = await db.StudentAnswers.SingleOrDefaultAsync(a => a.AttemptId == attempt.Id && a.QuestionId == questionId, ct);
            var now = Now;
            if (now >= attempt.DeadlineAtUtc)
            {
                await finalizer.ResolveLocked(attempt, false, ct);
                return false;
            }
            if (answer is null)
            {
                answer = new StudentAnswer { AttemptId = attempt.Id, ExamId = examId, QuestionId = questionId };
                db.StudentAnswers.Add(answer);
            }
            answer.SelectedOptionId = input.SelectedOptionId;
            answer.SavedAtUtc = now;
            return true;
        }, ct);
        if (!accepted) throw new ApiError(409, "The attempt is closed.");
    }
}
