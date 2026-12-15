namespace ExamSphere.Models;

public sealed class ExamQuestion
{
    public long ExamId { get; set; }
    public Examination Exam { get; set; } = null!;
    public long QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    public int Position { get; set; }
    public decimal Marks { get; set; }

    public ICollection<StudentAnswer> Answers { get; } = new List<StudentAnswer>();
}
