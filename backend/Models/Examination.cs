namespace ExamSphere.Models;

public sealed class Examination
{
    public long Id { get; set; }
    public long SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;
    public long ExaminerId { get; set; }
    public User Examiner { get; set; } = null!;
    public required string Title { get; set; }
    public string? Description { get; set; }
    public string? Instructions { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public int? DurationMinutes { get; set; }
    public ExamPublicationStatus PublicationStatus { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public decimal TotalMarks { get; set; }
    public decimal PassingMarks { get; set; }
    public decimal UnansweredQuestionMarks { get; set; }

    public ICollection<ExamQuestion> ExamQuestions { get; } = new List<ExamQuestion>();
    public ICollection<ExamAssignment> Assignments { get; } = new List<ExamAssignment>();
}
