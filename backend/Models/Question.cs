namespace ExamSphere.Models;

public sealed class Question
{
    public long Id { get; set; }
    public long SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;
    public required string Prompt { get; set; }
    public QuestionDifficulty Difficulty { get; set; }
    public decimal DefaultMarks { get; set; }
    public bool IsFrozen { get; private set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<QuestionOption> Options { get; } = new List<QuestionOption>();
    public ICollection<ExamQuestion> ExamQuestions { get; } = new List<ExamQuestion>();
}
