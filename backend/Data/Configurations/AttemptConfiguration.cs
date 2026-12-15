using ExamSphere.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExamSphere.Data.Configurations;

public sealed class ExamAttemptConfiguration : IEntityTypeConfiguration<ExamAttempt>
{
    public void Configure(EntityTypeBuilder<ExamAttempt> builder)
    {
        builder.ToTable("ExamAttempts", table =>
        {
            table.HasCheckConstraint("CK_ExamAttempts_Deadline", "\"DeadlineAtUtc\" > \"StartedAtUtc\"");
            table.HasCheckConstraint("CK_ExamAttempts_Submission", """
                ("Status" = 0 AND "SubmittedAtUtc" IS NULL)
                OR ("Status" IN (1, 2) AND "SubmittedAtUtc" IS NOT NULL AND "SubmittedAtUtc" >= "StartedAtUtc")
                """);
        });

        builder.HasAlternateKey(attempt => new { attempt.Id, attempt.ExamId });
        builder.HasIndex(attempt => new { attempt.Status, attempt.DeadlineAtUtc });
        builder.HasOne(attempt => attempt.Assignment).WithOne(assignment => assignment.Attempt)
            .HasForeignKey<ExamAttempt>(attempt => new { attempt.ExamId, attempt.StudentId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class StudentAnswerConfiguration : IEntityTypeConfiguration<StudentAnswer>
{
    public void Configure(EntityTypeBuilder<StudentAnswer> builder)
    {
        builder.Property(answer => answer.SavedAtUtc).HasDefaultValueSql("now()");
        builder.HasIndex(answer => new { answer.AttemptId, answer.QuestionId }).IsUnique();

        // Sharing ExamId ties the answer to the same exam as both the attempt and the exam question.
        builder.HasOne(answer => answer.Attempt).WithMany(attempt => attempt.Answers)
            .HasForeignKey(answer => new { answer.AttemptId, answer.ExamId })
            .HasPrincipalKey(attempt => new { attempt.Id, attempt.ExamId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(answer => answer.ExamQuestion).WithMany(question => question.Answers)
            .HasForeignKey(answer => new { answer.ExamId, answer.QuestionId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(answer => answer.SelectedOption).WithMany()
            .HasForeignKey(answer => new { answer.QuestionId, answer.SelectedOptionId })
            .HasPrincipalKey(option => new { option.QuestionId, option.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ExamResultConfiguration : IEntityTypeConfiguration<ExamResult>
{
    public void Configure(EntityTypeBuilder<ExamResult> builder)
    {
        builder.ToTable("ExamResults", table =>
        {
            table.HasCheckConstraint("CK_ExamResults_Marks", """
                "TotalMarks" > 0 AND "TotalMarks" <> 'NaN'::numeric
                AND "PassingMarks" BETWEEN 0 AND "TotalMarks"
                AND "AwardedMarks" <= "TotalMarks" AND "Percentage" <= 100
                AND "Passed" = ("AwardedMarks" >= "PassingMarks")
                """);
            table.HasCheckConstraint("CK_ExamResults_Publication", """
                ("PublicationStatus" = 0 AND "PublishedAtUtc" IS NULL)
                OR ("PublicationStatus" = 1 AND "PublishedAtUtc" IS NOT NULL AND "PublishedAtUtc" >= "EvaluatedAtUtc")
                """);
        });

        builder.Property(result => result.AwardedMarks).HasPrecision(12, 2);
        builder.Property(result => result.TotalMarks).HasPrecision(12, 2);
        builder.Property(result => result.PassingMarks).HasPrecision(12, 2);
        builder.Property(result => result.Percentage).HasPrecision(18, 4);
        builder.Property(result => result.EvaluatedAtUtc).HasDefaultValueSql("now()");
        builder.HasOne(result => result.Attempt).WithOne(attempt => attempt.Result)
            .HasForeignKey<ExamResult>(result => result.AttemptId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ExamActivityLogConfiguration : IEntityTypeConfiguration<ExamActivityLog>
{
    public void Configure(EntityTypeBuilder<ExamActivityLog> builder)
    {
        builder.ToTable("ExamActivityLogs", table =>
            table.HasCheckConstraint("CK_ExamActivityLogs_EventType", "\"EventType\" BETWEEN 1 AND 6"));

        builder.Property(log => log.RecordedAtUtc).HasDefaultValueSql("now()");
        builder.Property(log => log.WarningMessage).HasMaxLength(500);
        builder.HasIndex(log => new { log.AttemptId, log.RecordedAtUtc });
        builder.HasOne(log => log.Attempt).WithMany(attempt => attempt.ActivityLogs)
            .HasForeignKey(log => log.AttemptId).OnDelete(DeleteBehavior.Restrict);
    }
}
