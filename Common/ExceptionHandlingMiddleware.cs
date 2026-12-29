using FydaHealth.Api.Modules.ClinicalRecords.Services;
using PharmServices = FaydaHealth.Pharmacy.Services;
using RxServices = FaydaHealth.Prescriptions.Services;
using FaydHealth.Api.Shared.Notifications;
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
        catch (PharmServices.AppException ex)
        {
            var status = PharmacyStatus(ex);
            logger.LogWarning("Pharmacy request refused: {Status} {Message}", status, ex.Message);
            await WriteProblem(http, status, ex.Message);
        }
        catch (RxServices.AppException ex)
        {
            var status = PrescriptionStatus(ex);
            logger.LogWarning("Prescription request refused: {Status} {Message}", status, ex.Message);
            await WriteProblem(http, status, ex.Message);
        }
        catch (SmsDeliveryException)
        {
            // Already logged by the sender.
            await WriteProblem(http, 502, "We could not send the SMS code to this phone number.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error");
            await WriteProblem(http, 500, "An unexpected server error occurred.");
        }
    }

    private static int PharmacyStatus(PharmServices.AppException ex) => ex switch
    {
        PharmServices.NotFoundException => 404,
        PharmServices.ForbiddenError => 403,
        PharmServices.BadRequestError => 400,
        PharmServices.ConflictError => 409,
        _ => 500
    };

    private static int PrescriptionStatus(RxServices.AppException ex) => ex switch
    {
        RxServices.NotFoundException => 404,
        RxServices.ForbiddenError => 403,
        RxServices.BadRequestError => 400,
        RxServices.ConflictError => 409,
        _ => 500
    };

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
