namespace ExamSphere.Models;

public sealed class ExamAssignment
{
    public long ExamId { get; set; }
    public Examination Exam { get; set; } = null!;
    public long StudentId { get; set; }
    public User Student { get; set; } = null!;
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;

    public ExamAttempt? Attempt { get; set; }
}
