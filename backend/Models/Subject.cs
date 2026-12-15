namespace ExamSphere.Models;

public sealed class Subject
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<Question> Questions { get; } = new List<Question>();
    public ICollection<Examination> Examinations { get; } = new List<Examination>();
}
