using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using ExamSphere.Data;
using ExamSphere.DTOs;
using ExamSphere.Middleware;
using ExamSphere.Models;
using ExamSphere.Security;
using ExamSphere.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var services = builder.Services;
var development = builder.Environment.IsDevelopment();
var connection = config["DATABASE_CONNECTION_STRING"];
if (string.IsNullOrWhiteSpace(connection)) connection = config.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connection)) throw new InvalidOperationException("Database configuration required.");
try
{
    var database = new Npgsql.NpgsqlConnectionStringBuilder(connection);
    if (string.IsNullOrWhiteSpace(database.Host) || string.IsNullOrWhiteSpace(database.Database))
        throw new ArgumentException();
}
catch (Exception error) when (error is ArgumentException or FormatException or OverflowException)
{
    if (!development) throw new InvalidOperationException("Database configuration is invalid.");
    // Keep the development health endpoint available without passing malformed settings to the provider.
    connection = null;
}
var origin = config["FrontendOrigin"] ?? "http://localhost:5173";
if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) || origin != uri.GetLeftPart(UriPartial.Authority)
    || uri.Scheme != "https" && !(development && uri.IsLoopback && uri.Scheme == "http"))
    throw new InvalidOperationException("Configure a trusted FrontendOrigin.");
if (development && config["API_PORT"] is { } port)
    builder.WebHost.UseUrls($"http://localhost:{int.Parse(port)}");

var settings = config.GetSection("Jwt").Get<TokenSettings>() ?? new TokenSettings();
var key = settings.ReadKey(config["JWT_SECRET"]);
services.AddSingleton(settings);
services.AddSingleton(key);
services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connection));
services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
services.AddScoped<IAuthService, AuthService>();
services.AddScoped<IUserService, UserService>();
services.AddHttpContextAccessor();
services.AddScoped<QuestionBankService>();
services.AddScoped<ExamService>();
services.AddScoped<StudentPortal>();
services.AddScoped<AttemptGate>();
services.AddScoped<AttemptFinalizer>();
services.AddScoped<ResultService>();
services.AddScoped<MonitoringService>();
services.AddScoped<DashboardService>();
services.AddHostedService<ExpiryWorker>();
services.AddSingleton(TimeProvider.System);
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);
builder.Logging.AddFilter("Microsoft.AspNetCore.Authentication", LogLevel.None);
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.TraceIdentifier);
services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter<UserRole>(allowIntegerValues: false));
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter<QuestionDifficulty>(allowIntegerValues: false));
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter<ExamLifecycle>(allowIntegerValues: false));
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter<ExamActivityType>(allowIntegerValues: false));
}).ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = context =>
    new BadRequestObjectResult(new ProblemDetails
    {
        Status = 400, Title = "Check the submitted fields.",
        Extensions = { ["correlationId"] = context.HttpContext.TraceIdentifier }
    }));

services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.IncludeErrorDetails = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true, IssuerSigningKey = key,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ValidateIssuer = true, ValidIssuer = settings.Issuer,
        ValidateAudience = true, ValidAudience = settings.Audience,
        ValidateLifetime = true, RequireExpirationTime = true, ClockSkew = TimeSpan.Zero,
        RoleClaimType = "role"
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var principal = context.Principal!;
            if (!long.TryParse(principal.FindFirst("sub")?.Value, out var id) ||
                !Guid.TryParse(principal.FindFirst("version")?.Value, out var version))
            {
                context.Fail("Invalid session.");
                return;
            }
            var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(
                u => u.Id == id && u.IsActive && u.SecurityVersion == version, context.HttpContext.RequestAborted);
            if (user is null || user.Role.ToString() != principal.FindFirst("role")?.Value)
                context.Fail("Invalid session.");
            else
                context.HttpContext.Items[typeof(UserDto)] = UserDto.From(user);
        }
    };
});
services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    options.AddPolicy("ManageUsers", policy => policy.RequireRole(nameof(UserRole.Administrator)));
    options.AddPolicy("ManageQuestionBank", policy => policy.RequireRole(nameof(UserRole.Administrator), nameof(UserRole.Examiner)));
    options.AddPolicy("ManageExams", policy => policy.RequireRole(nameof(UserRole.Administrator), nameof(UserRole.Examiner)));
});
services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});
services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(origin).WithHeaders("Content-Type", "Authorization").WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")));
services.AddEndpointsApiExplorer();
services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();
if (config.GetValue<bool>("SeedDemoData"))
{
    await DemoSeed.RunAsync(app);
    await DemoDatasetSeed.RunAsync(app);
    return;
}
if (config.GetValue<bool>("SeedDemo"))
{
    await DemoSeed.RunAsync(app);
    return;
}
app.UseMiddleware<ApiMiddleware>();
app.UseStatusCodePages();
if (development)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else app.UseHsts();
app.UseRouting();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program { }
