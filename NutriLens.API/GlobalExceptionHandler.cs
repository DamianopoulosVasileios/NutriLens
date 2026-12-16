using Microsoft.AspNetCore.Diagnostics;
using System.Diagnostics;

namespace NutriLens.API;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;

        if (exception is BadHttpRequestException { StatusCode: >= 400 and < 500 } badRequest)
        {
            await Results
                .Problem(statusCode: badRequest.StatusCode)
                .ExecuteAsync(httpContext);
            return true;
        }

        logger.LogError(
            exception,
            "Unhandled exception. TraceId: {TraceId}",
            traceId);

        await Results
            .Problem(statusCode: StatusCodes.Status500InternalServerError,
                title: "An unexpected error occurred.",
                extensions: new Dictionary<string, object?>
                {
                    [IdForTracing] = traceId
                })
            .ExecuteAsync(httpContext);

        return true;
    }
    public sealed class RuntimeDiagnosticsOptions
    {
        public int SlowRequestThresholdMs { get; set; }
    }

    public const string IdForTracing = "traceId";
}