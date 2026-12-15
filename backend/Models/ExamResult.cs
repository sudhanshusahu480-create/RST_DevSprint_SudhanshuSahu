namespace ExamSphere.Models;

public sealed class ExamResult
{
    public long Id { get; set; }
    public long AttemptId { get; set; }
    public ExamAttempt Attempt { get; set; } = null!;
    public decimal AwardedMarks { get; set; }
    public int? TotalQuestions { get; set; }
    public int? AnsweredQuestions { get; set; }
    public int? CorrectAnswers { get; set; }
    public decimal TotalMarks { get; set; }
    public decimal PassingMarks { get; set; }
    public decimal Percentage { get; set; }
    public bool Passed { get; set; }
    public DateTime EvaluatedAtUtc { get; set; } = DateTime.UtcNow;
    public ResultPublicationStatus PublicationStatus { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
}
