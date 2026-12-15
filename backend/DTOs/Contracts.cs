using System.ComponentModel.DataAnnotations;
using ExamSphere.Models;

namespace ExamSphere.DTOs;

public sealed class LoginRequest
{
    [Required, StringLength(254)] public required string Email { get; init; }
    [Required, StringLength(128)] public required string Password { get; init; }
}

public class ProfileRequest
{
    [Required, StringLength(150)] public required string DisplayName { get; init; }
    [Required, EmailAddress, StringLength(254)] public required string Email { get; init; }
    [EnumDataType(typeof(UserRole))] public required UserRole Role { get; init; }
}

public sealed class CreateUserRequest : ProfileRequest
{
    [Required, StringLength(128, MinimumLength = 15)] public required string Password { get; init; }
}

public sealed class StatusRequest
{
    public required bool IsActive { get; init; }
}

public sealed class UserQuery
{
    [StringLength(150)] public string? Search { get; init; }
    [EnumDataType(typeof(UserRole))] public UserRole? Role { get; init; }
    public bool? IsActive { get; init; }
    [Range(1, 1000000)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 10;
}

public sealed record UserDto(long Id, string Email, string DisplayName, UserRole Role, bool IsActive, DateTime CreatedAtUtc)
{
    public static UserDto From(User user) =>
        new(user.Id, user.Email, user.DisplayName, user.Role, user.IsActive, user.CreatedAtUtc);
}

public sealed record SessionDto(string AccessToken, DateTime ExpiresAtUtc, UserDto User);
public sealed record UserPage(List<UserDto> Items, int Total, int Page, int PageSize);
