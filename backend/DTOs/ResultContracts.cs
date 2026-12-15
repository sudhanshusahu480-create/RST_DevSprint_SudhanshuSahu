using System.ComponentModel.DataAnnotations;

namespace ExamSphere.DTOs;

public sealed class ResultQuery : CatalogQuery
{
    [Range(1, long.MaxValue)] public long? ExamId { get; init; }
    public bool? Passed { get; init; }
}
public sealed record ResultView(long Id, long ExamId, string ExamTitle, string Subject, long StudentId, string StudentName,
    DateTime ExamDate, DateTime? SubmittedAtUtc, string SubmissionReason, bool Published,
    decimal AwardedMarks, decimal TotalMarks, decimal Percentage, bool Passed, int TotalQuestions, int Answered, int Correct)
{
    public int Unanswered => TotalQuestions - Answered;
    public int Incorrect => Answered - Correct;
}
public sealed record StudentActivity(string Title, string Action, DateTime Time);
public sealed record StudentDashboard(int Total, int Available, int Upcoming, int Completed, decimal? AverageScore,
    StudentActivity[] Activity, List<ResultView> RecentResults);
