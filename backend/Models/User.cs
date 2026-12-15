namespace ExamSphere.Models;

public sealed class User
{
    public string? PasswordHash { get; set; }
    public Guid SecurityVersion { get; set; } = Guid.NewGuid();
    public long Id { get; set; }
    public required string Email { get; set; }
    public string NormalizedEmail { get; private set; } = null!;
    public required string DisplayName { get; set; }
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<Examination> OwnedExaminations { get; } = new List<Examination>();
    public ICollection<ExamAssignment> ExamAssignments { get; } = new List<ExamAssignment>();
}
