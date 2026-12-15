using System.ComponentModel.DataAnnotations;
using ExamSphere.DTOs;
using ExamSphere.Models;
using ExamSphere.Services;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Data;

public static class DemoSeed
{
    public static async Task RunAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException("Demo initialization requires Development.");
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<IUserService>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(4732004)");
        foreach (var role in Enum.GetValues<UserRole>())
        {
            var section = app.Configuration.GetSection($"Demo:{role}");
            var request = new CreateUserRequest
            {
                DisplayName = $"Demo {role}", Role = role,
                Email = section["Email"]?.Trim() ?? "", Password = section["Password"] ?? ""
            };
            Validator.ValidateObject(request, new ValidationContext(request), true);
            var email = request.Email;
            var existing = await db.Users.SingleOrDefaultAsync(u =>
                u.NormalizedEmail == EF.Functions.Collate(email, "default").ToLower());
            if (existing is null)
                await users.CreateAsync(request, CancellationToken.None);
            else if (existing.Role != role || existing.PasswordHash is null)
                throw new InvalidOperationException("Demo email conflicts with an existing account.");
        }
        await transaction.CommitAsync();
    }
}
