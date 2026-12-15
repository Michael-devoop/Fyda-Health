namespace FydaHealth.Api.Modules.ClinicalRecords.Services;

public sealed class ClinicalRecordException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
