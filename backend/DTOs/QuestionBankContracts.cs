using System.ComponentModel.DataAnnotations;
using ExamSphere.Models;

namespace ExamSphere.DTOs;

public class CatalogQuery
{
    [StringLength(150)] public string? Search { get; init; }
    [Range(1, 1000000)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 10;
}

public sealed class QuestionQuery : CatalogQuery
{
    [Range(1, long.MaxValue)] public long? SubjectId { get; init; }
    [EnumDataType(typeof(QuestionDifficulty))] public QuestionDifficulty? Difficulty { get; init; }
}

public sealed class SubjectRequest
{
    [Required, StringLength(120)] public required string Name { get; init; }
    [StringLength(1000)] public string? Description { get; init; }
    [MaxLength(100)] public long[]? ExaminerIds { get; init; }
}

public sealed class QuestionRequest
{
    [Range(1, long.MaxValue)] public required long SubjectId { get; init; }
    [Required, StringLength(4000)] public required string Prompt { get; init; }
    [EnumDataType(typeof(QuestionDifficulty))] public required QuestionDifficulty Difficulty { get; init; }
    public required decimal Marks { get; init; }
    [Required, MinLength(4), MaxLength(4)] public required OptionRequest[] Options { get; init; }
}

public sealed class OptionRequest
{
    [Required, StringLength(1000)] public required string Text { get; init; }
    public required bool IsCorrect { get; init; }
}

public sealed record SubjectDto(long Id, string Name, string? Description, long[]? ExaminerIds);
public sealed record QuestionDto(long Id, long SubjectId, string SubjectName, string Prompt,
    QuestionDifficulty Difficulty, decimal Marks, bool IsFrozen, OptionDto[] Options);
public sealed record OptionDto(string Text, bool IsCorrect);
public sealed record CatalogPage<T>(List<T> Items, int Total, int Page, int PageSize);
