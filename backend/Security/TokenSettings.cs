using Microsoft.IdentityModel.Tokens;

namespace ExamSphere.Security;

public sealed class TokenSettings
{
    public string Issuer { get; init; } = "ExamSphere";
    public string Audience { get; init; } = "ExamSphere.Web";
    public int Minutes { get; init; } = 15;

    public SymmetricSecurityKey ReadKey(string? secret)
    {
        var bytes = new byte[128];
        if (Minutes is < 1 or > 30 || string.IsNullOrWhiteSpace(Issuer) ||
            string.IsNullOrWhiteSpace(Audience) || secret is null ||
            !Convert.TryFromBase64String(secret, bytes, out var length) ||
            length < 32 || bytes.Take(length).Distinct().Count() < 16)
            throw new InvalidOperationException("Check Jwt settings and provide JWT_SECRET as a random Base64 key of at least 32 bytes.");
        return new SymmetricSecurityKey(bytes[..length]);
    }
}
