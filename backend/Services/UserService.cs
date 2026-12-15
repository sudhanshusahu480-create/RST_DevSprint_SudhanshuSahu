using ExamSphere.Data;
using ExamSphere.DTOs;
using ExamSphere.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ExamSphere.Services;

public sealed class ApiError(int status, string title) : Exception(title)
{
    public int Status { get; } = status;
}

public interface IUserService
{
    Task<UserPage> ListAsync(UserQuery query, CancellationToken ct);
    Task<UserDto> GetAsync(long id, CancellationToken ct);
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct);
    Task<UserDto> UpdateAsync(long id, ProfileRequest request, CancellationToken ct);
    Task<UserDto> SetStatusAsync(long id, bool active, CancellationToken ct);
}

public sealed class UserService(AppDbContext db, IPasswordHasher<User> hasher) : IUserService
{
    public async Task<UserPage> ListAsync(UserQuery query, CancellationToken ct)
    {
        var users = db.Users.AsNoTracking();
        if (query.Role.HasValue) users = users.Where(u => u.Role == query.Role);
        if (query.IsActive.HasValue) users = users.Where(u => u.IsActive == query.IsActive);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            users = users.Where(u => u.DisplayName.ToLower().Contains(term) || u.NormalizedEmail.Contains(term));
        }
        var total = await users.CountAsync(ct);
        var items = await users.OrderBy(u => u.Id).Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => new UserDto(u.Id, u.Email, u.DisplayName, u.Role, u.IsActive, u.CreatedAtUtc))
            .ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }

    private async Task<User> FindAsync(long id, CancellationToken ct) =>
        await db.Users.SingleOrDefaultAsync(u => u.Id == id, ct) ?? throw new ApiError(404, "User not found.");

    public async Task<UserDto> GetAsync(long id, CancellationToken ct) => UserDto.From(await FindAsync(id, ct));

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct)
    {
        var user = new User
        {
            DisplayName = request.DisplayName.Trim(),
            Email = request.Email.Trim(),
            Role = request.Role
        };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        db.Users.Add(user);
        await SaveAsync(ct);
        return UserDto.From(user);
    }

    public Task<UserDto> UpdateAsync(long id, ProfileRequest request, CancellationToken ct) =>
        ChangeAsync(id, user =>
        {
            user.DisplayName = request.DisplayName.Trim();
            user.Email = request.Email.Trim();
            user.Role = request.Role;
        }, ct);

    public Task<UserDto> SetStatusAsync(long id, bool active, CancellationToken ct) =>
        ChangeAsync(id, user => user.IsActive = active, ct);

    private async Task<UserDto> ChangeAsync(long id, Action<User> change, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Serialize role/status decisions across API instances before reading the admin count.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(4732004)", ct);
        var user = await FindAsync(id, ct);
        var previousRole = user.Role;
        var wasActive = user.IsActive;
        change(user);
        if (previousRole != user.Role || wasActive != user.IsActive)
        {
            if (wasActive && previousRole == UserRole.Administrator &&
                !await db.Users.AnyAsync(u => u.Id != id && u.IsActive && u.Role == UserRole.Administrator, ct))
                throw new ApiError(409, "Keep at least one active administrator.");
            user.SecurityVersion = Guid.NewGuid();
        }
        await SaveAsync(ct);
        await transaction.CommitAsync(ct);
        return UserDto.From(user);
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: "23505", ConstraintName: "IX_Users_NormalizedEmail" })
        {
            throw new ApiError(409, "This email is already in use.");
        }
    }
}
