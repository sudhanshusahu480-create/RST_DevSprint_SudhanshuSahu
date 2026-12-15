using System.ComponentModel.DataAnnotations;
using ExamSphere.Models;

namespace ExamSphere.DTOs;

public sealed class ActivityRequest
{
    [Required] public ExamActivityType EventType { get; init; }
    [MaxLength(500)] public string? WarningMessage { get; init; }
}

public sealed class ActivityQuery : CatalogQuery
{
    public ExamActivityType? EventType { get; init; }
    [Range(1, long.MaxValue)] public long? StudentId { get; init; }
}

public sealed record ActivityView(long Id, long AttemptId, long ExamId, long StudentId, string StudentName,
    string ExamTitle, string AttemptStatus, ExamActivityType EventType, DateTime RecordedAtUtc,
    string? WarningMessage);

public sealed record ActivitySummary(int TabSwitches, int WindowFocusLosses, int FullscreenExits,
    int CopyEvents, int PasteEvents, int ContextMenuEvents);

public sealed record ActivityPage(List<ActivityView> Items, int Total, int Page, int PageSize,
    ActivitySummary Summary);
