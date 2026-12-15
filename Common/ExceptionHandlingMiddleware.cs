using FydaHealth.Api.Modules.ClinicalRecords.Services;
using Microsoft.AspNetCore.Http;

namespace FydaHealth.Api.Common;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext http)
    {
        try
        {
            await next(http);
        }
        catch (ClinicalRecordException ex)
        {
            logger.LogWarning("Clinical request refused: {Status} {Message}", ex.StatusCode, ex.Message);
            await WriteProblem(http, ex.StatusCode, ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error");
            await WriteProblem(http, 500, "An unexpected server error occurred.");
        }
    }

    private static async Task WriteProblem(HttpContext http, int status, string title)
    {
        if (http.Response.HasStarted) return;
        http.Response.StatusCode = status;
        http.Response.ContentType = "application/problem+json";
        await http.Response.WriteAsJsonAsync(new
        {
            type = $"https://httpstatuses.io/{status}",
            title,
            status,
            traceId = http.TraceIdentifier
        });
    }
}
