using ExamSphere.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ExamSphere.Tests;

public sealed partial class ApiTests
{
    private const string Subjects = "/api/subjects";
    private const string Questions = "/api/questions";

    [Fact]
    public async Task SubjectCrudAndExaminerScope()
    {
        await PrepareAsync();
        var admin = await SignIn("Administrator");
        var examiner = await SignIn("Examiner");
        var student = await SignIn("Student");
        using var preflight = new HttpRequestMessage(HttpMethod.Options, Subjects + "/1");
        preflight.Headers.Add("Origin", "http://localhost:5173");
        preflight.Headers.Add("Access-Control-Request-Method", "DELETE");
        using var cors = await client.SendAsync(preflight);
        Assert.Contains("DELETE", string.Join(",", cors.Headers.GetValues("Access-Control-Allow-Methods")));
        var examinerId = (await Request(HttpMethod.Get, Me, 200, token: examiner)).GetProperty("id").GetInt64();
        var peer = await Request(HttpMethod.Post, Users, 201, new
        {
            email = "peer@example.test", displayName = "Peer Examiner", role = "Examiner", password
        }, admin);
        var peerId = peer.GetProperty("id").GetInt64();
        var peerToken = await SignIn("peer");
        var name = "Scope " + Guid.NewGuid().ToString("N");
        var assigned = await Request(HttpMethod.Post, Subjects, 201, new { name, examinerIds = new[] { examinerId } }, admin);
        var id = assigned.GetProperty("id").GetInt64();
        var path = Subjects + "/" + id;
        var hidden = await Request(HttpMethod.Post, Subjects, 201, new { name = name + " Other", examinerIds = new[] { peerId } }, admin);
        var hiddenId = hidden.GetProperty("id").GetInt64();
        try
        {
            await Request(HttpMethod.Post, Subjects, 409, new { name = " " + name.ToUpperInvariant() }, admin);
            var list = await Request(HttpMethod.Get, Subjects + "?pageSize=1&search=" + Uri.EscapeDataString(name), 200, token: examiner);
            Assert.Equal(1, list.GetProperty("total").GetInt32());
            await Request(HttpMethod.Get, path, 200, token: examiner);
            await Request(HttpMethod.Get, Subjects + "/" + hiddenId, 404, token: examiner);
            await Request(HttpMethod.Put, path, 403, new { name }, examiner);
            await Request(HttpMethod.Get, Subjects, 403, token: student);
            await Request(HttpMethod.Get, Questions, 403, token: student);
            await Request(HttpMethod.Post, Questions, 404, ValidQuestion(hiddenId), examiner);
            var privateQuestion = await Request(HttpMethod.Post, Questions, 201, ValidQuestion(hiddenId), peerToken);
            var questionPath = Questions + "/" + privateQuestion.GetProperty("id").GetInt64();
            try
            {
                await Request(HttpMethod.Get, questionPath, 404, token: examiner);
                await Request(HttpMethod.Put, questionPath, 404, ValidQuestion(id), examiner);
                await Request(HttpMethod.Delete, questionPath, 404, token: examiner);
                await Request(HttpMethod.Put, questionPath, 404, ValidQuestion(id), peerToken);
                await Request(HttpMethod.Delete, Subjects + "/" + hiddenId, 409, token: admin);
            }
            finally { await Request(HttpMethod.Delete, questionPath, 204, token: admin); }
            await Request(HttpMethod.Put, path, 400, new { name = name + " lost", examinerIds = new[] { -1L } }, admin);
            Assert.Equal(name, (await Request(HttpMethod.Get, path, 200, token: admin)).GetProperty("name").GetString());
            await Request(HttpMethod.Put, path, 200, new { name = name + " edited", examinerIds = Array.Empty<long>() }, admin);
            await Request(HttpMethod.Get, path, 404, token: examiner);
        }
        finally
        {
            await Request(HttpMethod.Delete, path, 204, token: admin);
            await Request(HttpMethod.Delete, Subjects + "/" + hiddenId, 204, token: admin);
        }
    }

    private sealed record Option(string Text, bool IsCorrect);
    private sealed record QuestionInput(long SubjectId, string Prompt, string Difficulty, decimal Marks, Option[] Options);
    private static QuestionInput ValidQuestion(long subjectId) =>
        new(subjectId, "Which value is first?", "Easy", 1.25m,
            [new("First", true), new("Second", false), new("Third", false), new("Fourth", false)]);

    [Fact]
    public async Task QuestionCrudValidationAndDatabaseRollback()
    {
        await PrepareAsync();
        var admin = await SignIn("Administrator");
        var examiner = await SignIn("Examiner");
        var examinerId = (await Request(HttpMethod.Get, Me, 200, token: examiner)).GetProperty("id").GetInt64();
        var subject = await Request(HttpMethod.Post, Subjects, 201, new { name = Guid.NewGuid().ToString(), examinerIds = new[] { examinerId } }, admin);
        var id = subject.GetProperty("id").GetInt64();
        var input = ValidQuestion(id);
        foreach (var invalid in new[] {
            input with { Options = input.Options[..3] },
            input with { Options = [.. input.Options, new("Fifth", false)] },
            input with { Options = [new("First", false), .. input.Options[1..]] },
            input with { Options = [input.Options[0], new("Second", true), .. input.Options[2..]] },
            input with { Marks = 0 }, input with { Marks = .001m }, input with { Difficulty = "Impossible" },
            input with { SubjectId = long.MaxValue },
            input with { Options = [input.Options[0], new(" FIRST ", false), .. input.Options[2..]] }
        })
            await Request(HttpMethod.Post, Questions, 400, invalid, admin);
        var made = await Request(HttpMethod.Post, Questions, 201, input, examiner);
        var qid = made.GetProperty("id").GetInt64();
        var path = Questions + "/" + qid;
        try
        {
            var listing = await Request(HttpMethod.Get, Questions + $"?subjectId={id}&difficulty=Easy&search=first", 200, token: examiner);
            Assert.Equal(1, listing.GetProperty("total").GetInt32());
            var edited = input with { Prompt = "Second choice", Options = [
                new("First", false), new("Second", true), .. input.Options[2..]] };
            await Request(HttpMethod.Put, path, 200, edited, examiner);
            await Request(HttpMethod.Put, path, 400, edited with { Marks = -1 }, examiner);
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await using var transaction = await db.Database.BeginTransactionAsync();
                await db.QuestionOptions.Where(o => o.QuestionId == qid && o.IsCorrect)
                    .ExecuteUpdateAsync(update => update.SetProperty(o => o.IsCorrect, false));
                var failure = await Assert.ThrowsAsync<PostgresException>(() => transaction.CommitAsync());
                Assert.Equal("CK_Questions_CompleteOptions", failure.ConstraintName);
            }
            var saved = await Request(HttpMethod.Get, path, 200, token: examiner);
            Assert.Equal("Second choice", saved.GetProperty("prompt").GetString());
            Assert.True(saved.GetProperty("options")[1].GetProperty("isCorrect").GetBoolean());
        }
        finally
        {
            await Request(HttpMethod.Delete, path, 204, token: examiner);
            await Request(HttpMethod.Delete, Subjects + "/" + id, 204, token: admin);
        }
    }

    [Fact]
    public async Task PublishedQuestionRemainsImmutable()
    {
        await PrepareAsync();
        var admin = await SignIn("Administrator");
        var owner = await SignIn("Examiner");
        var ownerId = (await Request(HttpMethod.Get, Me, 200, token: owner)).GetProperty("id").GetInt64();
        var subject = await Request(HttpMethod.Post, Subjects, 201, new { name = Guid.NewGuid().ToString() }, admin);
        var subjectId = subject.GetProperty("id").GetInt64();
        var question = await Request(HttpMethod.Post, Questions, 201, ValidQuestion(subjectId), admin);
        var questionId = question.GetProperty("id").GetInt64();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // The HTTP requests use separate connections and must see the committed exam.
        var exam = new ExamSphere.Models.Examination
        {
            Title = "Published fixture", SubjectId = subjectId, ExaminerId = ownerId,
            StartsAtUtc = DateTime.UtcNow, EndsAtUtc = DateTime.UtcNow.AddHours(1),
            TotalMarks = 1.25m
        };
        db.Examinations.Add(exam);
        await db.SaveChangesAsync();
        db.ExamQuestions.Add(new ExamSphere.Models.ExamQuestion { ExamId = exam.Id, QuestionId = questionId, Position = 1, Marks = 1.25m });
        await db.SaveChangesAsync();
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE "Examinations" SET "PublicationStatus" = 1, "PublishedAtUtc" = now() WHERE "Id" = {exam.Id}
                """);
            var path = Questions + "/" + questionId;
            await Request(HttpMethod.Put, path, 409, ValidQuestion(subjectId) with { Prompt = "Changed" }, admin);
            await Request(HttpMethod.Delete, path, 409, token: admin);
            await Request(HttpMethod.Delete, Subjects + "/" + subjectId, 409, token: admin);
        }
        finally
        {
            await using var cleanup = await db.Database.BeginTransactionAsync();
            try
            {
                await db.Database.ExecuteSqlRawAsync("""
                    ALTER TABLE "Examinations" DISABLE TRIGGER examsphere_guard_examination;
                    ALTER TABLE "ExamQuestions" DISABLE TRIGGER examsphere_guard_exam_question;
                    ALTER TABLE "Questions" DISABLE TRIGGER examsphere_guard_frozen_question;
                    """);
                await db.ExamQuestions.Where(q => q.ExamId == exam.Id).ExecuteDeleteAsync();
                await db.Examinations.Where(e => e.Id == exam.Id).ExecuteDeleteAsync();
                await db.Database.ExecuteSqlInterpolatedAsync($"""UPDATE "Questions" SET "IsFrozen" = FALSE WHERE "Id" = {questionId}""");
                await db.Database.ExecuteSqlRawAsync("""
                    ALTER TABLE "Examinations" ENABLE TRIGGER examsphere_guard_examination;
                    ALTER TABLE "ExamQuestions" ENABLE TRIGGER examsphere_guard_exam_question;
                    ALTER TABLE "Questions" ENABLE TRIGGER examsphere_guard_frozen_question;
                    """);
                await cleanup.CommitAsync();
            }
            catch { await cleanup.RollbackAsync(); throw; }
            await Request(HttpMethod.Delete, Questions + "/" + questionId, 204, token: admin);
            await Request(HttpMethod.Delete, Subjects + "/" + subjectId, 204, token: admin);
        }
    }
}
