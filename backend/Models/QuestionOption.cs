namespace ExamSphere.Models;

public sealed class QuestionOption
{
    public long Id { get; set; }
    public long QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    public short Position { get; set; }
    public required string Text { get; set; }
    public bool IsCorrect { get; set; }
}
