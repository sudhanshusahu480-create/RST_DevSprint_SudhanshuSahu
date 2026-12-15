using ExamSphere.DTOs;
using ExamSphere.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ExamSphere.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(IAuthService auth) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("login")]
    public async Task<ActionResult<SessionDto>> Login(LoginRequest request, CancellationToken cancellation)
    {
        var session = await auth.LoginAsync(request, cancellation);
        if (session is null)
            return Problem(statusCode: 401, title: "Invalid email or password.");
        return session;
    }

    [HttpGet("me"), Authorize]
    public ActionResult<UserDto> Me() => (UserDto)HttpContext.Items[typeof(UserDto)]!;
}
