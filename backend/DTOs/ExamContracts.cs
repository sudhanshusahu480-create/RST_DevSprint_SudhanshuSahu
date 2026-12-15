using System.ComponentModel.DataAnnotations;
using ExamSphere.Models;

namespace ExamSphere.DTOs;

public enum ExamLifecycle { Draft = 1, Upcoming, Active, Completed }

public sealed class ExamQuery : CatalogQuery
{
    [Range(1, long.MaxValue)] public long? SubjectId { get; init; }
    [EnumDataType(typeof(ExamLifecycle))] public ExamLifecycle? Status { get; init; }
}

public sealed class ExamQuestionQuery : CatalogQuery
{
    [EnumDataType(typeof(QuestionDifficulty))] public QuestionDifficulty? Difficulty { get; init; }
}

public sealed class ExamDraftRequest
{
    [Required, StringLength(200)] public required string Title { get; init; }
    [StringLength(2000)] public string? Description { get; init; }
    [StringLength(4000)] public string? Instructions { get; init; }
    [Range(1, long.MaxValue)] public required long SubjectId { get; init; }
    public required DateTime StartsAtUtc { get; init; }
    public required DateTime EndsAtUtc { get; init; }
    [Range(1, int.MaxValue)] public int? DurationMinutes { get; init; }
    public decimal PassingMarks { get; init; }
    public decimal UnansweredQuestionMarks { get; init; }
    [MaxLength(500)] public long[] QuestionIds { get; init; } = [];
    [MaxLength(2000)] public long[] StudentIds { get; init; } = [];
}

public sealed class ExamQuestionsRequest
{
    [Required, MaxLength(500)] public required long[] QuestionIds { get; init; }
    public required decimal PassingMarks { get; init; }
}

public sealed class ExamStudentsRequest
{
    [Required, MaxLength(2000)] public required long[] StudentIds { get; init; }
}

public sealed record ExamQuestionChoice(long Id, string Prompt, QuestionDifficulty Difficulty, decimal Marks);
public sealed record ExamStudentChoice(long Id, string DisplayName, string Email, bool IsEligible);
public sealed record ExamSummary(long Id, string Title, long SubjectId, string SubjectName, long OwnerId,
    DateTime StartsAtUtc, DateTime EndsAtUtc, decimal TotalMarks, int AssignedStudentCount,
    ExamLifecycle Status, bool IsPublished);
public sealed record ExamDetails(ExamSummary Exam, string? Description, string? Instructions,
    int? DurationMinutes, decimal PassingMarks, decimal UnansweredQuestionMarks, DateTime? PublishedAtUtc,
    ExamQuestionChoice[] Questions, ExamStudentChoice[] Students, string[] PublicationIssues, DateTime ServerTimeUtc);
public sealed record ExamPage(List<ExamSummary> Items, int Total, int Page, int PageSize, DateTime ServerTimeUtc);
