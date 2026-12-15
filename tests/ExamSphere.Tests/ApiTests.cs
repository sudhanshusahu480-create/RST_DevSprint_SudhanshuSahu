using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using ExamSphere.Data;
using ExamSphere.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]

namespace ExamSphere.Tests;

public sealed partial class ApiTests : IDisposable
{
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;
    private readonly string password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    private readonly byte[] key = RandomNumberGenerator.GetBytes(48);
    private const string Users = "/api/users";
    private const string Me = "/api/auth/me";
    private const string Login = "/api/auth/login";

    public ApiTests()
    {
        var connection = Environment.GetEnvironmentVariable("DATABASE_CONNECTION_STRING");
        RequireTestDatabase(connection);
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("DATABASE_CONNECTION_STRING", connection);
            builder.UseSetting("JWT_SECRET", Convert.ToBase64String(key));
            builder.UseSetting("SeedDemo", "false");
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(examClock));
        });
        client = factory.CreateClient();
    }

    private static void RequireTestDatabase(string? connection)
    {
        var target = new NpgsqlConnectionStringBuilder(connection);
        if (target.Database != "examsphere_phase4_test" || target.Host is not ("localhost" or "127.0.0.1" or "::1"))
            throw new InvalidOperationException("Use the dedicated local test database.");
    }

    private async Task PrepareAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        RequireTestDatabase(db.Database.GetConnectionString());
        await db.Database.ExecuteSqlRawAsync("""
            ALTER TABLE "Examinations" DISABLE TRIGGER examsphere_guard_examination;
            ALTER TABLE "ExamQuestions" DISABLE TRIGGER examsphere_guard_exam_question;
            ALTER TABLE "Questions" DISABLE TRIGGER examsphere_guard_frozen_question;
            ALTER TABLE "QuestionOptions" DISABLE TRIGGER examsphere_guard_question_option;
            ALTER TABLE "QuestionOptions" DISABLE TRIGGER examsphere_check_question_options;
            """);
        await db.StudentAnswers.ExecuteDeleteAsync();
        await db.ExamActivityLogs.ExecuteDeleteAsync();
        await db.ExamResults.ExecuteDeleteAsync();
        await db.ExamAttempts.ExecuteDeleteAsync();
        await db.ExamAssignments.ExecuteDeleteAsync();
        await db.ExamQuestions.ExecuteDeleteAsync();
        await db.Examinations.ExecuteDeleteAsync();
        await db.QuestionOptions.ExecuteDeleteAsync();
        await db.Questions.ExecuteDeleteAsync();
        await db.SubjectExaminers.ExecuteDeleteAsync();
        await db.Subjects.ExecuteDeleteAsync();
        await db.Database.ExecuteSqlRawAsync("""
            ALTER TABLE "Examinations" ENABLE TRIGGER examsphere_guard_examination;
            ALTER TABLE "ExamQuestions" ENABLE TRIGGER examsphere_guard_exam_question;
            ALTER TABLE "Questions" ENABLE TRIGGER examsphere_guard_frozen_question;
            ALTER TABLE "QuestionOptions" ENABLE TRIGGER examsphere_guard_question_option;
            ALTER TABLE "QuestionOptions" ENABLE TRIGGER examsphere_check_question_options;
            """);
        await db.Users.ExecuteDeleteAsync();
        foreach (var role in Enum.GetValues<UserRole>())
        {
            var user = new User { Role = role, Email = $"{role}@example.test", DisplayName = role.ToString() };
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
            db.Users.Add(user);
        }
        await db.SaveChangesAsync();
    }

    private async Task<JsonElement> Request(HttpMethod method, string url, int status,
        object? body = null, string? token = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body != null) request.Content = JsonContent.Create(body);
        if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request);
        Assert.Equal(status, (int)response.StatusCode);
        Assert.True(response.Headers.Contains("X-Correlation-ID"));
        var content = await response.Content.ReadAsStringAsync();
        if (status == 204) return default;
        Assert.False(content.Contains(password) || content.Contains("passwordHash", StringComparison.OrdinalIgnoreCase)
            || content.Contains("securityVersion", StringComparison.OrdinalIgnoreCase) || content.Contains("Npgsql"));
        return JsonDocument.Parse(content).RootElement.Clone();
    }

    private async Task<string> SignIn(string role) =>
        (await Request(HttpMethod.Post, Login, 200, new { email = $" {role}@example.test ", password }))
            .GetProperty("accessToken").GetString()!;

    [Fact]
    public async Task LoginAndAccessControl()
    {
        await PrepareAsync();
        await Request(HttpMethod.Get, Me, 401);
        await Request(HttpMethod.Get, Me, 401, token: "invalid");
        foreach (var role in new[] { "Student", "Examiner", "Administrator" })
        {
            var token = await SignIn(role.ToLowerInvariant());
            var me = await Request(HttpMethod.Get, Me, 200, token: token);
            Assert.Equal(role, me.GetProperty("role").GetString());
            await Request(HttpMethod.Get, Users, role == "Administrator" ? 200 : 403, token: token);
            if (role != "Administrator")
                await Request(HttpMethod.Post, Users, 403, new { }, token);
        }
        var valid = await SignIn("Student");
        var parts = valid.Split('.');
        parts[2] = (parts[2][0] == 'x' ? "y" : "x") + parts[2][1..];
        await Request(HttpMethod.Get, Me, 401, token: string.Join('.', parts));
        var handler = new JwtSecurityTokenHandler();
        var claims = handler.ReadJwtToken(valid).Claims.Where(c => c.Type is "sub" or "role" or "version");
        var expired = new JwtSecurityToken("ExamSphere", "ExamSphere.Web", claims,
            expires: DateTime.UtcNow.AddMinutes(-1),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256));
        await Request(HttpMethod.Get, Me, 401, token: handler.WriteToken(expired));
    }

    [Fact]
    public async Task InvalidCredentialsAndRateLimit()
    {
        await PrepareAsync();
        foreach (var email in new[] { "Student@example.test", "missing@example.test", "' OR 1=1 --" })
        {
            var problem = await Request(HttpMethod.Post, Login, 401, new { email, password = "incorrect" });
            Assert.Equal("Invalid email or password.", problem.GetProperty("title").GetString());
        }
        for (int i = 3; i < 10; i++)
            await Request(HttpMethod.Post, Login, 401, new { email = "missing@example.test", password });
        await Request(HttpMethod.Post, Login, 429, new { email = "missing@example.test", password });
    }

    [Fact]
    public async Task UserLifecycleAndRevocation()
    {
        await PrepareAsync();
        var admin = await SignIn("Administrator");
        var profile = new { email = "new@example.test", displayName = "New", role = "Student", password };
        var created = await Request(HttpMethod.Post, Users, 201, profile, admin);
        var path = Users + "/" + created.GetProperty("id").GetInt64();
        await Request(HttpMethod.Get, path, 200, token: admin);
        await Request(HttpMethod.Get, Users + "/-1", 404, token: admin);
        await Request(HttpMethod.Post, Users, 409, profile with { email = "NEW@example.test" }, admin);
        await Request(HttpMethod.Post, Users, 400, profile with { password = "short" }, admin);
        await Request(HttpMethod.Post, Users, 400, profile with { role = "Owner" }, admin);
        await Request(HttpMethod.Patch, path + "/status", 400, new { isActive = true, role = "Administrator" }, admin);
        await Request(HttpMethod.Get, Users + "?pageSize=101", 400, token: admin);
        var page = await Request(HttpMethod.Get, Users + "?search=new&role=Student&isActive=true&pageSize=1", 200, token: admin);
        Assert.Equal(1, page.GetProperty("total").GetInt32());
        var first = await SignIn("new");
        await Request(HttpMethod.Put, path, 200, new { profile.email, displayName = "Edited", role = "Examiner" }, admin);
        await Request(HttpMethod.Get, Me, 401, token: first);
        var second = await SignIn("new");
        await Request(HttpMethod.Patch, path + "/status", 200, new { isActive = false }, admin);
        await Request(HttpMethod.Get, Me, 401, token: second);
        await Request(HttpMethod.Post, Login, 401, new { profile.email, password });
        await Request(HttpMethod.Patch, path + "/status", 200, new { isActive = true }, admin);
        await Request(HttpMethod.Get, Me, 401, token: second);
        await SignIn("new");
    }

    [Fact]
    public async Task ConcurrentAdminRemovalLeavesOneAdministrator()
    {
        await PrepareAsync();
        var admin = await SignIn("Administrator");
        var me = await Request(HttpMethod.Get, Me, 200, token: admin);
        var path = Users + "/" + me.GetProperty("id").GetInt64();
        await Request(HttpMethod.Patch, path + "/status", 409, new { isActive = false }, admin);
        await Request(HttpMethod.Put, path, 409, new { email = "admin@example.test", displayName = "Admin", role = "Student" }, admin);
        var other = await Request(HttpMethod.Post, Users, 201,
            new { email = "second@example.test", displayName = "Second", role = "Administrator", password }, admin);
        var second = await SignIn("second");
        async Task<int> Disable(string url, string token)
        {
            using var request = new HttpRequestMessage(HttpMethod.Patch, url + "/status");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Content = JsonContent.Create(new { isActive = false });
            using var result = await client.SendAsync(request);
            return (int)result.StatusCode;
        }
        var statuses = await Task.WhenAll(Disable(path, admin), Disable(Users + "/" + other.GetProperty("id").GetInt64(), second));
        Assert.Equal(new[] { 200, 409 }, statuses.Order());
    }

    [Fact]
    public async Task FailedDatabaseRequestsAreSanitized()
    {
        using var broken = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("DATABASE_CONNECTION_STRING", "invalid-configuration"));
        using var http = broken.CreateClient();
        using var health = await http.GetAsync("/api/health");
        Assert.Equal(503, (int)health.StatusCode);
        using var failure = await http.PostAsJsonAsync(Login, new { email = "example@example.test", password });
        Assert.Equal(500, (int)failure.StatusCode);
        var body = await failure.Content.ReadAsStringAsync();
        Assert.Contains("correlationId", body);
        Assert.False(body.Contains(password) || body.Contains("Exception") || body.Contains("invalid-configuration"));
    }

    [Fact]
    public async Task EmptyStudentDashboardReturnsValidZeroState()
    {
        await PrepareAsync();
        var student = await SignIn("Student");
        var dashboard = await Request(HttpMethod.Get, "/api/student/dashboard", 200, token: student);
        Assert.Equal(0, dashboard.GetProperty("total").GetInt32());
        Assert.Equal(0, dashboard.GetProperty("available").GetInt32());
        Assert.Equal(0, dashboard.GetProperty("upcoming").GetInt32());
        Assert.Equal(0, dashboard.GetProperty("completed").GetInt32());
        Assert.True(dashboard.TryGetProperty("averageScore", out var average) && average.ValueKind == JsonValueKind.Null);
        Assert.Equal(0, dashboard.GetProperty("activity").GetArrayLength());
        Assert.Equal(0, dashboard.GetProperty("recentResults").GetArrayLength());
    }

    [Fact]
    public async Task RoleDashboardsRespectAuthorizationAndReturnData()
    {
        await PrepareAsync();
        var admin = await SignIn("Administrator");
        var examiner = await SignIn("Examiner");
        var student = await SignIn("Student");

        var adminDashboard = await Request(HttpMethod.Get, "/api/dashboard/administrator", 200, token: admin);
        Assert.True(adminDashboard.TryGetProperty("totalExaminations", out _));
        Assert.True(adminDashboard.TryGetProperty("recentExaminations", out var recent) && recent.GetArrayLength() >= 0);

        var examinerDashboard = await Request(HttpMethod.Get, "/api/dashboard/examiner", 200, token: examiner);
        Assert.True(examinerDashboard.TryGetProperty("assignedSubjects", out _));
        Assert.True(examinerDashboard.TryGetProperty("recentExaminations", out var examinerRecent) && examinerRecent.GetArrayLength() >= 0);

        await Request(HttpMethod.Get, "/api/dashboard/administrator", 403, token: examiner);
        await Request(HttpMethod.Get, "/api/dashboard/examiner", 403, token: student);
        await Request(HttpMethod.Get, "/api/dashboard/administrator", 403, token: student);
    }

    [Fact]
    public async Task NetworkAndDocumentation()
    {
        await Request(HttpMethod.Get, "/api/health", 200);
        foreach (var origin in new[] { "http://localhost:5173", "https://untrusted.invalid" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Options, Users);
            request.Headers.Add("Origin", origin);
            request.Headers.Add("Access-Control-Request-Method", "GET");
            using var response = await client.SendAsync(request);
            Assert.Equal(origin.StartsWith("http:"), response.Headers.Contains("Access-Control-Allow-Origin"));
        }
        var swagger = await client.GetStringAsync("/swagger/v1/swagger.json");
        Assert.Contains("Bearer", swagger);
        using var production = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("FrontendOrigin", "https://school.example");
        });
        using var http = production.CreateClient();
        Assert.Equal(400, (int)(await http.GetAsync(Me)).StatusCode);
        Assert.False((await http.GetAsync("https://localhost/swagger/v1/swagger.json")).IsSuccessStatusCode);
    }

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
    }
}
