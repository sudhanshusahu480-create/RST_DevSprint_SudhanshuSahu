namespace ExamSphere.Models;

public sealed class ExamActivityLog
{
    public long Id { get; set; }
    public long AttemptId { get; set; }
    public ExamAttempt Attempt { get; set; } = null!;
    public ExamActivityType EventType { get; set; }
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
    public string? WarningMessage { get; set; }
}
