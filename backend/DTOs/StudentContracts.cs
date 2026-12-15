namespace ExamSphere.DTOs;

public sealed record StudentExam(long Id, string Title, string Subject, string? Instructions, int QuestionCount,
    decimal TotalMarks, decimal PassingMarks, int? DurationMinutes, DateTime StartsAtUtc, DateTime EndsAtUtc,
    string Status, DateTime? StartedAtUtc, DateTime? SubmittedAtUtc, long? PublishedResultId);
public sealed record StudentOption(long Id, string Text);
public sealed record StudentQuestion(long Id, string Prompt, decimal Marks, StudentOption[] Options, long? SelectedOptionId);
public sealed record AttemptView(long Id, string Title, string Status, DateTime DeadlineAtUtc, DateTime ServerTimeUtc,
    StudentQuestion[] Questions, long? PublishedResultId);
public sealed class AnswerRequest
{
    public required long? SelectedOptionId { get; init; }
}
