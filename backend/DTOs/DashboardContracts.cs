namespace ExamSphere.DTOs;

public sealed record DashboardMetricItem(string Label, int Value);

public sealed record DashboardExam(long Id, string Title, string Subject, string Status,
    DateTime StartsAtUtc, DateTime EndsAtUtc, int Assignments, int SubmittedAttempts);

public sealed record DashboardActivity(long Id, string StudentName, string ExamTitle,
    string EventType, DateTime RecordedAtUtc);

public sealed record RoleDashboard(
    int TotalStudents,
    int TotalExaminers,
    int TotalSubjects,
    int AssignedSubjects,
    int TotalExaminations,
    int UpcomingExaminations,
    int ActiveExaminations,
    int CompletedExaminations,
    int AssignedStudents,
    int Participation,
    int SubmittedAttempts,
    int PendingAttempts,
    int PublishedResults,
    int UnpublishedResults,
    int PassedResults,
    int FailedResults,
    int MonitoringEvents,
    DashboardExam[] RecentExaminations,
    DashboardActivity[] RecentActivity);
