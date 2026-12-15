using ExamSphere.DTOs;

namespace ExamSphere.Services;

public static class ExamSchedule
{
    public static ExamLifecycle Status(bool published, DateTime starts, DateTime ends, DateTime now) =>
        !published ? ExamLifecycle.Draft
        : now >= ends ? ExamLifecycle.Completed
        : now >= starts ? ExamLifecycle.Active
        : ExamLifecycle.Upcoming;

    public static DateTime CalculateDeadline(DateTime scheduledEndUtc, DateTime attemptStartUtc, int? durationMinutes)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(scheduledEndUtc, attemptStartUtc);
        if (durationMinutes is null) return scheduledEndUtc;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationMinutes.Value);

        var duration = TimeSpan.FromMinutes(durationMinutes.Value);
        return duration >= scheduledEndUtc - attemptStartUtc ? scheduledEndUtc : attemptStartUtc.Add(duration);
    }
}
