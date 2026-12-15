namespace ExamSphere.Models;

public sealed class ExamAttempt
{
    public long Id { get; set; }
    public long ExamId { get; set; }
    public long StudentId { get; set; }
    public ExamAssignment Assignment { get; set; } = null!;
    public AttemptStatus Status { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime DeadlineAtUtc { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }

    public ICollection<StudentAnswer> Answers { get; } = new List<StudentAnswer>();
    public ExamResult? Result { get; set; }
    public ICollection<ExamActivityLog> ActivityLogs { get; } = new List<ExamActivityLog>();
}
