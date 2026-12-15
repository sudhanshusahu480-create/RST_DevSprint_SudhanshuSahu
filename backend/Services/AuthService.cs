using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ExamSphere.Data;
using ExamSphere.DTOs;
using ExamSphere.Models;
using ExamSphere.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace ExamSphere.Services;

public interface IAuthService
{
    Task<SessionDto?> LoginAsync(LoginRequest request, CancellationToken cancellation);
}

public sealed class AuthService(AppDbContext db, IPasswordHasher<User> hasher,
    TokenSettings settings, SymmetricSecurityKey key) : IAuthService
{
    private static readonly User Dummy = new() { Email = "", DisplayName = "" };
    private static readonly string DummyHash = new PasswordHasher<User>().HashPassword(Dummy, Guid.NewGuid().ToString());

    public async Task<SessionDto?> LoginAsync(LoginRequest request, CancellationToken cancellation)
    {
        var email = request.Email.Trim();
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(
            u => u.NormalizedEmail == EF.Functions.Collate(email, "default").ToLower(), cancellation);
        var result = hasher.VerifyHashedPassword(user ?? Dummy, user?.PasswordHash ?? DummyHash, request.Password);
        if (user is not { IsActive: true, PasswordHash: not null } || result == PasswordVerificationResult.Failed)
            return null;

        var expires = DateTime.UtcNow.AddMinutes(settings.Minutes);
        var token = new JwtSecurityToken(settings.Issuer, settings.Audience,
        [
            new Claim("sub", user.Id.ToString()),
            new Claim("role", user.Role.ToString()),
            new Claim("version", user.SecurityVersion.ToString())
        ], expires: expires, signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new SessionDto(new JwtSecurityTokenHandler().WriteToken(token), expires, UserDto.From(user));
    }
}
