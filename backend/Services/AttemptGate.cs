using ExamSphere.Data;
using ExamSphere.Models;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Services;

public sealed class AttemptGate(AppDbContext db)
{
    // Start, save, submit and expiry all serialize on the same durable assignment row.
    public async Task<T> Run<T>(long examId, long studentId, Func<ExamAttempt?, Task<T>> action, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var rows = await db.ExamAssignments.FromSql($"""
            SELECT a.* FROM "ExamAssignments" a JOIN "Examinations" e ON e."Id" = a."ExamId"
            WHERE a."ExamId" = {examId} AND a."StudentId" = {studentId} AND e."PublicationStatus" = 1
            FOR UPDATE OF a
            """).AsNoTracking().ToListAsync(ct);
        if (rows.Count == 0) throw new ApiError(404, "Examination not found.");
        var attempt = await db.ExamAttempts.SingleOrDefaultAsync(a => a.ExamId == examId && a.StudentId == studentId, ct);
        var result = await action(attempt);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return result;
    }
}
