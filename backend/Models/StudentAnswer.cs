namespace ExamSphere.Models;

public sealed class StudentAnswer
{
    public long Id { get; set; }
    public long AttemptId { get; set; }
    public ExamAttempt Attempt { get; set; } = null!;
    public long ExamId { get; set; }
    public long QuestionId { get; set; }
    public ExamQuestion ExamQuestion { get; set; } = null!;
    public long? SelectedOptionId { get; set; }
    public QuestionOption? SelectedOption { get; set; }
    public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;
}
