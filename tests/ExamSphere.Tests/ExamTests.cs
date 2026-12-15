using System.Net.Http.Headers;
using System.Net.Http.Json;
using ExamSphere.Data;
using ExamSphere.DTOs;
using ExamSphere.Models;
using ExamSphere.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ExamSphere.Tests;

public sealed partial class ApiTests
{
    private const string Exams = "/api/exams";
    private readonly TestClock examClock = new();
    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed record Draft(string Title, long SubjectId, DateTime StartsAtUtc, DateTime EndsAtUtc,
        int? DurationMinutes, decimal PassingMarks, long[] QuestionIds, long[] StudentIds);

    private Draft NewDraft(long subjectId) =>
        new("Test examination", subjectId, examClock.Now.UtcDateTime.AddHours(1),
            examClock.Now.UtcDateTime.AddHours(2), 20, 0, [], []);

    private static long ExamId(System.Text.Json.JsonElement details) =>
        details.GetProperty("exam").GetProperty("id").GetInt64();

    [Fact]
    public async Task ExamCrudAndOwnerIsolation()
    {
        await PrepareAsync();
        var admin = await SignIn("Administrator");
        var owner = await SignIn("Examiner");
        var student = await SignIn("Student");
        var ownerId = (await Request(HttpMethod.Get, Me, 200, token: owner)).GetProperty("id").GetInt64();
        var peer = await Request(HttpMethod.Post, Users, 201, new
        {
            email = "peer@example.test", displayName = "Peer", role = "Examiner", password
        }, admin);
        var peerId = peer.GetProperty("id").GetInt64();
        var peerToken = await SignIn("peer");
        var subject = await Request(HttpMethod.Post, Subjects, 201,
            new { name = Guid.NewGuid().ToString(), examinerIds = new[] { ownerId, peerId } }, admin);
        var subjectId = subject.GetProperty("id").GetInt64();
        var draft = NewDraft(subjectId);
        var exam = await Request(HttpMethod.Post, Exams, 201, draft, owner);
        var path = Exams + "/" + ExamId(exam);
        try
        {
            var list = await Request(HttpMethod.Get, Exams + "?status=Draft&search=Test", 200, token: peerToken);
            Assert.Equal(0, list.GetProperty("total").GetInt32());
            await Request(HttpMethod.Get, path, 404, token: peerToken);
            await Request(HttpMethod.Put, path, 404, draft, peerToken);
            await Request(HttpMethod.Delete, path, 404, token: peerToken);
            await Request(HttpMethod.Post, path + "/publish", 404, token: peerToken);
            await Request(HttpMethod.Get, Exams, 403, token: student);
            await Request(HttpMethod.Get, path, 403, token: student);
            await Request(HttpMethod.Get, Exams + $"/eligible-students?subjectId={subjectId}", 403, token: student);
            await Request(HttpMethod.Get, Exams + $"/eligible-students?subjectId={subjectId}", 200, token: owner);
            await Request(HttpMethod.Post, Exams, 400, draft with { SubjectId = long.MaxValue }, admin);
            await Request(HttpMethod.Post, Exams, 404, draft with { SubjectId = long.MaxValue }, owner);
            await Request(HttpMethod.Put, path, 200, draft with { Title = "Updated" }, admin);
            var edited = await Request(HttpMethod.Get, path, 200, token: owner);
            Assert.Equal("Updated", edited.GetProperty("exam").GetProperty("title").GetString());
            await Request(HttpMethod.Put, Subjects + "/" + subjectId, 200,
                new { name = subject.GetProperty("name").GetString(), examinerIds = Array.Empty<long>() }, admin);
            await Request(HttpMethod.Get, path, 404, token: owner);
        }
        finally
        {
            await Request(HttpMethod.Delete, path, 204, token: admin);
            await Request(HttpMethod.Delete, Subjects + "/" + subjectId, 204, token: admin);
        }
    }

    [Fact]
    public async Task ExamValidationPublicationAndSchedule()
    {
        await PrepareAsync();
        var admin = await SignIn("Administrator");
        var studentToken = await SignIn("Student");
        var studentId = (await Request(HttpMethod.Get, Me, 200, token: studentToken)).GetProperty("id").GetInt64();
        var subject = await Request(HttpMethod.Post, Subjects, 201, new { name = Guid.NewGuid().ToString() }, admin);
        var subjectId = subject.GetProperty("id").GetInt64();
        var other = await Request(HttpMethod.Post, Subjects, 201, new { name = Guid.NewGuid().ToString() }, admin);
        var otherId = other.GetProperty("id").GetInt64();
        var question = await Request(HttpMethod.Post, Questions, 201, ValidQuestion(subjectId), admin);
        var qid = question.GetProperty("id").GetInt64();
        var otherQuestion = await Request(HttpMethod.Post, Questions, 201, ValidQuestion(otherId), admin);
        var otherQuestionId = otherQuestion.GetProperty("id").GetInt64();
        var draft = NewDraft(subjectId);
        var created = await Request(HttpMethod.Post, Exams, 201, draft, admin);
        var id = ExamId(created);
        var path = Exams + "/" + id;
        try
        {
            await Request(HttpMethod.Post, path + "/publish", 409, token: admin);
            foreach (var invalid in new[] {
                draft with { EndsAtUtc = draft.StartsAtUtc },
                draft with { StartsAtUtc = DateTime.SpecifyKind(draft.StartsAtUtc, DateTimeKind.Unspecified) },
                draft with { DurationMinutes = 0 },
                draft with { QuestionIds = [otherQuestionId] },
                draft with { QuestionIds = [qid, qid] },
                draft with { QuestionIds = [qid], PassingMarks = 2 },
                draft with { QuestionIds = [qid], PassingMarks = .001m },
                draft with { StudentIds = [studentId, studentId] },
                draft with { StudentIds = [long.MaxValue] },
            })
                await Request(HttpMethod.Put, path, 400, invalid, admin);
            await Request(HttpMethod.Put, path, 400, new
            {
                draft.Title, draft.SubjectId, draft.StartsAtUtc, draft.EndsAtUtc, totalMarks = 500
            }, admin);
            var unchanged = await Request(HttpMethod.Get, path, 200, token: admin);
            Assert.Equal(0, unchanged.GetProperty("exam").GetProperty("totalMarks").GetDecimal());
            var choices = await Request(HttpMethod.Get, Exams + $"/question-choices?subjectId={subjectId}&difficulty=Easy", 200, token: admin);
            Assert.Equal(1, choices.GetProperty("total").GetInt32());
            Assert.DoesNotContain("isCorrect", choices.ToString());
            var selected = await Request(HttpMethod.Put, path + "/questions", 200,
                new { questionIds = new[] { qid }, passingMarks = 1 }, admin);
            Assert.Equal(1.25m, selected.GetProperty("exam").GetProperty("totalMarks").GetDecimal());
            await Request(HttpMethod.Put, path + "/students", 200, new { studentIds = new[] { studentId } }, admin);
            await Request(HttpMethod.Patch, Users + "/" + studentId + "/status", 200, new { isActive = false }, admin);
            await Request(HttpMethod.Put, path + "/students", 400, new { studentIds = new[] { studentId } }, admin);
            await Request(HttpMethod.Post, path + "/publish", 409, token: admin);
            await Request(HttpMethod.Patch, Users + "/" + studentId + "/status", 200, new { isActive = true }, admin);
            examClock.Now = draft.EndsAtUtc;
            await Request(HttpMethod.Post, path + "/publish", 409, token: admin);
            examClock.Now = draft.StartsAtUtc.AddMinutes(-1);

            async Task<int> Publish()
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, path + "/publish");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
                using var response = await client.SendAsync(request);
                return (int)response.StatusCode;
            }
            async Task<int> Update()
            {
                using var request = new HttpRequestMessage(HttpMethod.Put, path);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
                request.Content = JsonContent.Create(draft with
                {
                    Title = "Concurrent edit", QuestionIds = [qid], StudentIds = [studentId], PassingMarks = 1
                });
                using var response = await client.SendAsync(request);
                return (int)response.StatusCode;
            }
            var update = Update();
            var statuses = await Task.WhenAll(Publish(), Publish());
            Assert.Equal(new[] { 200, 409 }, statuses.Order());
            var updateStatus = await update;
            Assert.Contains(updateStatus, new[] { 200, 409 });

            foreach (var (time, status) in new[] {
                (draft.StartsAtUtc.AddMinutes(-1), "Upcoming"),
                (draft.StartsAtUtc, "Active"),
                (draft.EndsAtUtc, "Completed"),
            })
            {
                examClock.Now = time;
                var review = await Request(HttpMethod.Get, path + "/review", 200, token: admin);
                Assert.Equal(status, review.GetProperty("exam").GetProperty("status").GetString());
                Assert.Equal(updateStatus == 200 ? "Concurrent edit" : draft.Title,
                    review.GetProperty("exam").GetProperty("title").GetString());
                Assert.Equal(time, review.GetProperty("serverTimeUtc").GetDateTime());
                Assert.DoesNotContain("isCorrect", review.ToString());
                var list = await Request(HttpMethod.Get, Exams + $"?status={status}&subjectId={subjectId}", 200, token: admin);
                Assert.Equal(1, list.GetProperty("total").GetInt32());
            }
            await Request(HttpMethod.Put, path, 409, draft, admin);
            await Request(HttpMethod.Put, path + "/questions", 409, new { questionIds = Array.Empty<long>(), passingMarks = 0 }, admin);
            await Request(HttpMethod.Put, path + "/students", 409, new { studentIds = Array.Empty<long>() }, admin);
            await Request(HttpMethod.Delete, path, 409, token: admin);
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            RequireTestDatabase(db.Database.GetConnectionString());
            await using var cleanup = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE "Examinations" DISABLE TRIGGER examsphere_guard_examination;
                ALTER TABLE "ExamQuestions" DISABLE TRIGGER examsphere_guard_exam_question;
                ALTER TABLE "Questions" DISABLE TRIGGER examsphere_guard_frozen_question;
                ALTER TABLE "QuestionOptions" DISABLE TRIGGER examsphere_guard_question_option;
                ALTER TABLE "QuestionOptions" DISABLE TRIGGER examsphere_check_question_options;
                """);
            await db.ExamAssignments.Where(a => a.ExamId == id).ExecuteDeleteAsync();
            await db.ExamQuestions.Where(q => q.ExamId == id).ExecuteDeleteAsync();
            await db.Examinations.Where(e => e.Id == id).ExecuteDeleteAsync();
            await db.Questions.Where(q => q.Id == qid).ExecuteUpdateAsync(q => q.SetProperty(question => question.IsFrozen, false));
            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE "Examinations" ENABLE TRIGGER examsphere_guard_examination;
                ALTER TABLE "ExamQuestions" ENABLE TRIGGER examsphere_guard_exam_question;
                ALTER TABLE "Questions" ENABLE TRIGGER examsphere_guard_frozen_question;
                ALTER TABLE "QuestionOptions" ENABLE TRIGGER examsphere_guard_question_option;
                ALTER TABLE "QuestionOptions" ENABLE TRIGGER examsphere_check_question_options;
                """);
            await cleanup.CommitAsync();
            await Request(HttpMethod.Delete, Questions + "/" + qid, 204, token: admin);
            await Request(HttpMethod.Delete, Questions + "/" + otherQuestionId, 204, token: admin);
            await Request(HttpMethod.Delete, Subjects + "/" + subjectId, 204, token: admin);
            await Request(HttpMethod.Delete, Subjects + "/" + otherId, 204, token: admin);
        }
    }

    [Fact]
    public void DeadlineUsesEarliestScheduleBoundary()
    {
        var start = examClock.Now.UtcDateTime;
        var end = start.AddHours(1);
        Assert.Equal(start.AddMinutes(10), ExamSchedule.CalculateDeadline(end, start, 10));
        Assert.Equal(end, ExamSchedule.CalculateDeadline(end, start, 60));
        Assert.Equal(end, ExamSchedule.CalculateDeadline(end, start, int.MaxValue));
        Assert.Equal(end, ExamSchedule.CalculateDeadline(end, start, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => ExamSchedule.CalculateDeadline(end, end, 1));
    }

    [Fact]
    public async Task ActiveAttemptAutomaticFinalizationIsAtomicAndIdempotent()
    {
        await PrepareAsync();
        var admin = await SignIn("Administrator");
        var studentToken = await SignIn("Student");
        var studentId = (await Request(HttpMethod.Get, Me, 200, token: studentToken)).GetProperty("id").GetInt64();
        var subject = await Request(HttpMethod.Post, Subjects, 201, new { name = Guid.NewGuid().ToString() }, admin);
        var subjectId = subject.GetProperty("id").GetInt64();
        var question = await Request(HttpMethod.Post, Questions, 201, ValidQuestion(subjectId), admin);
        var questionId = question.GetProperty("id").GetInt64();
        var draft = NewDraft(subjectId);
        var created = await Request(HttpMethod.Post, Exams, 201, draft, admin);
        var examId = ExamId(created);
        var examPath = Exams + "/" + examId;

        try
        {
            await Request(HttpMethod.Put, examPath + "/questions", 200,
                new { questionIds = new[] { questionId }, passingMarks = 1 }, admin);
            await Request(HttpMethod.Put, examPath + "/students", 200,
                new { studentIds = new[] { studentId } }, admin);
            await Request(HttpMethod.Post, examPath + "/publish", 200, token: admin);
            examClock.Now = draft.StartsAtUtc;
            var started = await Request(HttpMethod.Post, "/api/student/exams/" + examId + "/start", 200, token: studentToken);
            var attemptId = started.GetProperty("id").GetInt64();
            var firstQuestion = started.GetProperty("questions")[0];
            var optionId = firstQuestion.GetProperty("options")[0].GetProperty("id").GetInt64();
            await Request(HttpMethod.Put, "/api/student/exams/" + examId + "/answers/" + questionId,
                204, new { selectedOptionId = optionId }, studentToken);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var attempt = await db.ExamAttempts.SingleAsync(a => a.Id == attemptId);
                attempt.DeadlineAtUtc = examClock.Now.UtcDateTime.AddSeconds(1);
                await db.SaveChangesAsync();
                examClock.Now = attempt.DeadlineAtUtc;
                var finalizer = scope.ServiceProvider.GetRequiredService<AttemptFinalizer>();
                await finalizer.Reconcile(db.ExamAttempts.Where(a => a.Id == attemptId), CancellationToken.None);
            }

            await Request(HttpMethod.Post, "/api/student/exams/" + examId + "/submit", 204, token: studentToken);
            await Request(HttpMethod.Put, "/api/student/exams/" + examId + "/answers/" + questionId,
                409, new { selectedOptionId = (long?)null }, studentToken);
            await Request(HttpMethod.Post, "/api/attempts/" + attemptId + "/activity",
                409, new { eventType = "Copy" }, studentToken);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var attempt = await db.ExamAttempts.AsNoTracking().SingleAsync(a => a.Id == attemptId);
                Assert.Equal(AttemptStatus.AutomaticallySubmitted, attempt.Status);
                Assert.Single(await db.ExamResults.Where(r => r.AttemptId == attemptId).ToListAsync());
            }
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await using var cleanup = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE "Examinations" DISABLE TRIGGER examsphere_guard_examination;
                ALTER TABLE "ExamQuestions" DISABLE TRIGGER examsphere_guard_exam_question;
                ALTER TABLE "Questions" DISABLE TRIGGER examsphere_guard_frozen_question;
                """);
            await db.StudentAnswers.Where(a => a.ExamId == examId).ExecuteDeleteAsync();
            await db.ExamResults.Where(r => r.Attempt.ExamId == examId).ExecuteDeleteAsync();
            await db.ExamActivityLogs.Where(a => a.Attempt.ExamId == examId).ExecuteDeleteAsync();
            await db.ExamAttempts.Where(a => a.ExamId == examId).ExecuteDeleteAsync();
            await db.ExamAssignments.Where(a => a.ExamId == examId).ExecuteDeleteAsync();
            await db.ExamQuestions.Where(q => q.ExamId == examId).ExecuteDeleteAsync();
            await db.Examinations.Where(e => e.Id == examId).ExecuteDeleteAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"""UPDATE "Questions" SET "IsFrozen" = FALSE WHERE "Id" = {questionId}""");
            await db.QuestionOptions.Where(o => o.QuestionId == questionId).ExecuteDeleteAsync();
            await db.Questions.Where(q => q.Id == questionId).ExecuteDeleteAsync();
            await db.Subjects.Where(s => s.Id == subjectId).ExecuteDeleteAsync();
            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE "Examinations" ENABLE TRIGGER examsphere_guard_examination;
                ALTER TABLE "ExamQuestions" ENABLE TRIGGER examsphere_guard_exam_question;
                ALTER TABLE "Questions" ENABLE TRIGGER examsphere_guard_frozen_question;
                """);
            await cleanup.CommitAsync();
        }
    }
}
