using ExamSphere.Data;
using ExamSphere.DTOs;
using ExamSphere.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Services;

public sealed class DashboardService(AppDbContext db, TimeProvider clock, IHttpContextAccessor http)
{
    private UserDto Actor => (UserDto)http.HttpContext!.Items[typeof(UserDto)]!;

    public async Task<RoleDashboard> Get(CancellationToken ct)
    {
        var actor = Actor;
        var now = clock.GetUtcNow().UtcDateTime;
        var examiner = actor.Role == UserRole.Examiner;

        var exams = db.Examinations.AsNoTracking();
        if (examiner)
        {
            exams = exams.Where(e => e.ExaminerId == actor.Id &&
                db.SubjectExaminers.Any(g => g.SubjectId == e.SubjectId && g.ExaminerId == actor.Id));
        }
        exams = exams.Where(e => e.PublicationStatus == ExamPublicationStatus.Published);

        var examIds = exams.Select(e => e.Id);
        var assignments = db.ExamAssignments.AsNoTracking().Where(a => examIds.Contains(a.ExamId));
        var attempts = db.ExamAttempts.AsNoTracking().Where(a => examIds.Contains(a.ExamId));
        var results = db.ExamResults.AsNoTracking().Where(r => attempts.Any(a => a.Id == r.AttemptId));
        var activity = db.ExamActivityLogs.AsNoTracking().Where(a => attempts.Any(t => t.Id == a.AttemptId));

        var totalStudents = await db.Users.AsNoTracking().CountAsync(u => u.Role == UserRole.Student, ct);
        var totalExaminers = await db.Users.AsNoTracking().CountAsync(u => u.Role == UserRole.Examiner, ct);
        var totalSubjects = await db.Subjects.AsNoTracking().CountAsync(ct);
        var assignedSubjects = examiner
            ? await db.SubjectExaminers.AsNoTracking().CountAsync(g => g.ExaminerId == actor.Id, ct)
            : await db.Subjects.AsNoTracking().CountAsync(ct);

        var totalExaminations = await exams.CountAsync(ct);
        var upcoming = await exams.CountAsync(e => now < e.StartsAtUtc, ct);
        var active = await exams.CountAsync(e => now >= e.StartsAtUtc && now < e.EndsAtUtc, ct);
        var completed = await exams.CountAsync(e => now >= e.EndsAtUtc, ct);

        var assignedStudents = await (examiner
            ? assignments.Select(a => a.StudentId).Distinct().CountAsync(ct)
            : assignments.Select(a => a.StudentId).Distinct().CountAsync(ct));
        var participation = await assignments.CountAsync(ct);
        var submitted = await attempts.CountAsync(a =>
            a.Status == AttemptStatus.Submitted || a.Status == AttemptStatus.AutomaticallySubmitted, ct);
        var pending = await attempts.CountAsync(a => a.Status == AttemptStatus.InProgress, ct);
        var publishedResults = await results.CountAsync(r => r.PublicationStatus == ResultPublicationStatus.Published, ct);
        var unpublishedResults = await results.CountAsync(r => r.PublicationStatus == ResultPublicationStatus.Unpublished, ct);
        var passedResults = await results.CountAsync(r =>
            r.PublicationStatus == ResultPublicationStatus.Published && r.Passed, ct);
        var failedResults = await results.CountAsync(r =>
            r.PublicationStatus == ResultPublicationStatus.Published && !r.Passed, ct);
        var monitoringEvents = await activity.CountAsync(ct);

        var recentExams = await exams.OrderByDescending(e => e.CreatedAtUtc).Take(5)
            .Select(e => new
            {
                e.Id,
                e.Title,
                Subject = e.Subject.Name,
                e.StartsAtUtc,
                e.EndsAtUtc,
                Assignments = e.Assignments.Count,
                SubmittedAttempts = e.Assignments.Count(a =>
                    a.Attempt != null && (a.Attempt.Status == AttemptStatus.Submitted ||
                        a.Attempt.Status == AttemptStatus.AutomaticallySubmitted))
            }).ToListAsync(ct);
        var recentExamRows = recentExams.Select(e => new DashboardExam(
            e.Id, e.Title, e.Subject,
            now >= e.EndsAtUtc ? "Completed" : now >= e.StartsAtUtc ? "Active" : "Upcoming",
            e.StartsAtUtc, e.EndsAtUtc, e.Assignments, e.SubmittedAttempts)).ToArray();

        var recentActivityRows = await activity
            .OrderByDescending(a => a.RecordedAtUtc).Take(5)
            .Select(a => new
            {
                a.Id,
                StudentName = a.Attempt.Assignment.Student.DisplayName,
                ExamTitle = a.Attempt.Assignment.Exam.Title,
                a.EventType,
                a.RecordedAtUtc
            }).ToListAsync(ct);
        var recentActivity = recentActivityRows.Select(a =>
            new DashboardActivity(a.Id, a.StudentName, a.ExamTitle, a.EventType.ToString(), a.RecordedAtUtc)).ToArray();

        return new RoleDashboard(
            examiner ? 0 : totalStudents,
            examiner ? 0 : totalExaminers,
            examiner ? 0 : totalSubjects,
            assignedSubjects,
            totalExaminations,
            upcoming,
            active,
            completed,
            assignedStudents,
            participation,
            submitted,
            pending,
            publishedResults,
            unpublishedResults,
            passedResults,
            failedResults,
            monitoringEvents,
            recentExamRows,
            recentActivity);
    }
}
