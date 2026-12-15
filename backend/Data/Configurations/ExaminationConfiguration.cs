using ExamSphere.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExamSphere.Data.Configurations;

public sealed class ExaminationConfiguration : IEntityTypeConfiguration<Examination>
{
    public void Configure(EntityTypeBuilder<Examination> builder)
    {
        builder.ToTable("Examinations", table =>
        {
            table.HasCheckConstraint("CK_Examinations_Title", "btrim(\"Title\") <> ''");
            table.HasCheckConstraint("CK_Examinations_Schedule", "\"EndsAtUtc\" > \"StartsAtUtc\" AND (\"DurationMinutes\" IS NULL OR \"DurationMinutes\" > 0)");
            table.HasCheckConstraint("CK_Examinations_Marks", """
                "TotalMarks" >= 0 AND "TotalMarks" <> 'NaN'::numeric
                AND "PassingMarks" BETWEEN 0 AND "TotalMarks"
                AND "UnansweredQuestionMarks" <> 'NaN'::numeric
                """);
            table.HasCheckConstraint("CK_Examinations_Publication", """
                ("PublicationStatus" = 0 AND "PublishedAtUtc" IS NULL)
                OR ("PublicationStatus" = 1 AND "PublishedAtUtc" IS NOT NULL AND "PublishedAtUtc" >= "CreatedAtUtc")
                """);
        });

        builder.Property(exam => exam.Title).HasMaxLength(200).IsRequired();
        builder.Property(exam => exam.Description).HasMaxLength(2000);
        builder.Property(exam => exam.Instructions).HasMaxLength(4000);
        builder.Property(exam => exam.CreatedAtUtc).HasDefaultValueSql("now()");
        builder.Property(exam => exam.TotalMarks).HasPrecision(12, 2);
        builder.Property(exam => exam.PassingMarks).HasPrecision(12, 2);
        builder.Property(exam => exam.UnansweredQuestionMarks).HasPrecision(12, 2).HasDefaultValue(0m);
        builder.HasIndex(exam => new { exam.PublicationStatus, exam.StartsAtUtc });
        builder.HasOne(exam => exam.Subject).WithMany(subject => subject.Examinations)
            .HasForeignKey(exam => exam.SubjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(exam => exam.Examiner).WithMany(user => user.OwnedExaminations)
            .HasForeignKey(exam => exam.ExaminerId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ExamQuestionConfiguration : IEntityTypeConfiguration<ExamQuestion>
{
    public void Configure(EntityTypeBuilder<ExamQuestion> builder)
    {
        builder.ToTable("ExamQuestions", table =>
            table.HasCheckConstraint("CK_ExamQuestions_PositionAndMarks", """
                "Position" > 0 AND "Marks" > 0 AND "Marks" <> 'NaN'::numeric
                """));

        builder.HasKey(question => new { question.ExamId, question.QuestionId });
        builder.HasIndex(question => new { question.ExamId, question.Position }).IsUnique();
        builder.Property(question => question.Marks).HasPrecision(12, 2);
        builder.HasOne(question => question.Exam).WithMany(exam => exam.ExamQuestions)
            .HasForeignKey(question => question.ExamId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(examQuestion => examQuestion.Question).WithMany(question => question.ExamQuestions)
            .HasForeignKey(examQuestion => examQuestion.QuestionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ExamAssignmentConfiguration : IEntityTypeConfiguration<ExamAssignment>
{
    public void Configure(EntityTypeBuilder<ExamAssignment> builder)
    {
        builder.HasKey(assignment => new { assignment.ExamId, assignment.StudentId });
        builder.Property(assignment => assignment.AssignedAtUtc).HasDefaultValueSql("now()");
        builder.HasOne(assignment => assignment.Exam).WithMany(exam => exam.Assignments)
            .HasForeignKey(assignment => assignment.ExamId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(assignment => assignment.Student).WithMany(user => user.ExamAssignments)
            .HasForeignKey(assignment => assignment.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}
