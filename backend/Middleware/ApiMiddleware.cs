using ExamSphere.Services;

namespace ExamSphere.Middleware;

public sealed class ApiMiddleware(RequestDelegate next, ILogger<ApiMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, IWebHostEnvironment environment)
    {
        var response = context.Response;
        response.Headers["X-Correlation-ID"] = context.TraceIdentifier;
        response.Headers["X-Content-Type-Options"] = "nosniff";
        response.Headers["X-Frame-Options"] = "DENY";
        response.Headers["Referrer-Policy"] = "no-referrer";
        response.Headers.CacheControl = "no-store";
        try
        {
            if (!environment.IsDevelopment() && !context.Request.IsHttps)
                throw new ApiError(400, "HTTPS is required.");
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
        catch (Exception exception) when (!response.HasStarted)
        {
            var known = exception as ApiError;
            if (known is null)
                logger.LogError("Request {CorrelationId} failed with {ErrorType}", context.TraceIdentifier, exception.GetType().Name);
            await Results.Problem(statusCode: known?.Status ?? 500,
                title: known?.Message ?? "The request could not be completed.").ExecuteAsync(context);
        }
        finally
        {
            logger.LogInformation("{Method} {Endpoint} returned {Status} ({CorrelationId})",
                context.Request.Method, context.GetEndpoint()?.DisplayName, response.StatusCode, context.TraceIdentifier);
        }
    }
}
