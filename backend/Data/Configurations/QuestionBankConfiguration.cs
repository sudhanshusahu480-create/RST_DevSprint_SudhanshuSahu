using ExamSphere.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExamSphere.Data.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", table =>
        {
            table.HasCheckConstraint("CK_Users_Email", "btrim(\"Email\") <> ''");
            table.HasCheckConstraint("CK_Users_DisplayName", "btrim(\"DisplayName\") <> ''");
            table.HasCheckConstraint("CK_Users_Role", "\"Role\" IN (1, 2, 3)");
        });

        builder.Property(user => user.Email).HasMaxLength(254).IsRequired();
        builder.Property(user => user.NormalizedEmail).HasMaxLength(254).IsRequired()
            .HasComputedColumnSql("lower(btrim(\"Email\"))", stored: true);
        builder.Property(user => user.DisplayName).HasMaxLength(150).IsRequired();
        builder.Property(user => user.IsActive).HasDefaultValue(true);
        builder.Property(user => user.CreatedAtUtc).HasDefaultValueSql("now()");
        builder.HasIndex(user => user.NormalizedEmail).IsUnique();
    }
}

public sealed class SubjectConfiguration : IEntityTypeConfiguration<Subject>
{
    public void Configure(EntityTypeBuilder<Subject> builder)
    {
        builder.ToTable("Subjects", table =>
            table.HasCheckConstraint("CK_Subjects_Name", "btrim(\"Name\") <> ''"));

        builder.Property(subject => subject.Name).HasMaxLength(120).IsRequired();
        builder.Property<string>("NormalizedName")
            .HasComputedColumnSql("lower(btrim(\"Name\"))", stored: true);
        builder.HasIndex("NormalizedName").IsUnique();
        builder.Property(subject => subject.Description).HasMaxLength(1000);
        builder.Property(subject => subject.CreatedAtUtc).HasDefaultValueSql("now()");
    }
}

public sealed class SubjectExaminerConfiguration : IEntityTypeConfiguration<SubjectExaminer>
{
    public void Configure(EntityTypeBuilder<SubjectExaminer> builder)
    {
        builder.ToTable("SubjectExaminers");
        builder.HasKey(assignment => new { assignment.SubjectId, assignment.ExaminerId });
        builder.HasOne<Subject>().WithMany().HasForeignKey(assignment => assignment.SubjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(assignment => assignment.ExaminerId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.ToTable("Questions", table =>
        {
            table.HasCheckConstraint("CK_Questions_Prompt", "btrim(\"Prompt\") <> ''");
            table.HasCheckConstraint("CK_Questions_Difficulty", "\"Difficulty\" IN (1, 2, 3)");
            table.HasCheckConstraint("CK_Questions_DefaultMarks", """
                "DefaultMarks" > 0 AND "DefaultMarks" <> 'NaN'::numeric
                """);
        });

        builder.Property(question => question.Prompt).HasMaxLength(4000).IsRequired();
        builder.Property(question => question.DefaultMarks).HasPrecision(12, 2);
        builder.Property(question => question.IsFrozen).HasDefaultValue(false);
        builder.Property(question => question.CreatedAtUtc).HasDefaultValueSql("now()");
        builder.HasOne(question => question.Subject).WithMany(subject => subject.Questions)
            .HasForeignKey(question => question.SubjectId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class QuestionOptionConfiguration : IEntityTypeConfiguration<QuestionOption>
{
    public void Configure(EntityTypeBuilder<QuestionOption> builder)
    {
        builder.ToTable("QuestionOptions", table =>
        {
            table.HasCheckConstraint("CK_QuestionOptions_Position", "\"Position\" BETWEEN 1 AND 4");
            table.HasCheckConstraint("CK_QuestionOptions_Text", "btrim(\"Text\") <> ''");
        });

        builder.Property(option => option.Text).HasMaxLength(1000).IsRequired();
        builder.HasAlternateKey(option => new { option.QuestionId, option.Id });
        builder.HasIndex(option => new { option.QuestionId, option.Position }).IsUnique();
        builder.HasIndex(option => option.QuestionId).IsUnique().HasFilter("\"IsCorrect\" = TRUE");
        builder.HasOne(option => option.Question).WithMany(question => question.Options)
            .HasForeignKey(option => option.QuestionId).OnDelete(DeleteBehavior.Restrict);
    }
}
