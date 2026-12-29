using System.Text.Json.Serialization;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.Laboratory.Models;

namespace FydaHealth.Api.Modules.Intake.DTOs;

public sealed class RegisterPatientRequest
{
    public string FaydaId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Sex { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
}

public sealed class LookupPatientRequest
{
    public string FaydaId { get; set; } = string.Empty;
}

public sealed class DoctorSummaryDto
{
    public string DoctorId { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
}

public sealed class PatientDto
{
    public Guid PatientId { get; init; }
    public string FaydaId { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public DateOnly DateOfBirth { get; init; }
    public string Sex { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public string Region { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
}

/// <summary>
/// POST /api/v1/intake/visits body. Identify the patient by patientId (internal Guid)
/// or by faydaId in the BODY (a FAN must never appear in a URL). OTP is policy-checked
/// through otpVerified / otpCode; consent through consentGranted (nullable so an
/// explicit refusal can be told apart from "not asserted").
/// </summary>
public sealed class OpenVisitRequest
{
    public Guid? PatientId { get; set; }
    public string? FaydaId { get; set; }
    public string FacilityId { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string? DoctorId { get; set; }
    public string? NurseId { get; set; }
    public string? OtpCode { get; set; }
    public bool? OtpVerified { get; set; }
    public bool? FaydaVerified { get; set; }
    public bool? ConsentGranted { get; set; }
}

public sealed class VisitDto
{
    public Guid VisitId { get; init; }
    public Guid EncounterId => VisitId;
    public Guid PatientId { get; init; }
    public string FacilityId { get; init; } = string.Empty;
    public string DoctorId { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string IntakeBy { get; init; } = string.Empty;
    public EncounterStatus Status { get; init; }
    public Guid? FacilityHistoryId { get; init; }
    public bool IsNewFacilityHistory { get; init; }
    public bool FaydaVerified { get; init; }
    public bool OtpVerified { get; init; }
    public bool ConsentVerified { get; init; }
    public DateTimeOffset? RoutedAt { get; init; }
    public DateTimeOffset? SealedAt { get; init; }
    public string SealedBy { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
}

public sealed class VisitDetailDto
{
    public VisitDto Visit { get; init; } = new();
    public IReadOnlyList<VitalsDto> Vitals { get; init; } = [];
    public IReadOnlyList<ClinicalEntryDto> Entries { get; init; } = [];
    public IReadOnlyList<LabOrderDto> LabOrders { get; init; } = [];
    public IReadOnlyList<LabResultDto> LabResults { get; init; } = [];
    public IReadOnlyList<AttachmentDto> Attachments { get; init; } = [];
}

public sealed class FacilityHistoryDto
{
    public Guid PatientId { get; init; }
    public string FacilityId { get; init; } = string.Empty;
    public Guid? HistoryId { get; init; }
    public bool Exists { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
    public DateTimeOffset? LastVisitAt { get; init; }
    public IReadOnlyList<VisitDto> Visits { get; init; } = [];
    public IReadOnlyList<PatientHistoryItemDto> History { get; init; } = [];
}

public sealed class RecordVitalsRequest
{
    private decimal? _weightKg;
    private decimal? _heightCm;
    private decimal? _temperatureC;
    private int? _pulseBpm;
    private decimal? _oxygenPct;

    public decimal? WeightKg { get => _weightKg; set => _weightKg = value; }
    [JsonPropertyName("weight")] public decimal? Weight { get => _weightKg; set => _weightKg = value; }

    public decimal? HeightCm { get => _heightCm; set => _heightCm = value; }
    [JsonPropertyName("height")] public decimal? Height { get => _heightCm; set => _heightCm = value; }

    public int? BpSystolic { get; set; }
    [JsonPropertyName("systolic")] public int? Systolic { get => BpSystolic; set => BpSystolic = value; }
    [JsonPropertyName("systolicMmHg")] public int? SystolicMmHg { get => BpSystolic; set => BpSystolic = value; }

    public int? BpDiastolic { get; set; }
    [JsonPropertyName("diastolic")] public int? Diastolic { get => BpDiastolic; set => BpDiastolic = value; }
    [JsonPropertyName("diastolicMmHg")] public int? DiastolicMmHg { get => BpDiastolic; set => BpDiastolic = value; }

    [JsonPropertyName("bloodPressure")] public string? BloodPressure { get; set; }

    public decimal? TemperatureC { get => _temperatureC; set => _temperatureC = value; }
    [JsonPropertyName("temperature")] public decimal? Temperature { get => _temperatureC; set => _temperatureC = value; }

    public int? PulseBpm { get => _pulseBpm; set => _pulseBpm = value; }
    [JsonPropertyName("pulse")] public int? Pulse { get => _pulseBpm; set => _pulseBpm = value; }

    public decimal? OxygenSaturationPct { get => _oxygenPct; set => _oxygenPct = value; }
    [JsonPropertyName("oxygen")] public decimal? Oxygen { get => _oxygenPct; set => _oxygenPct = value; }
    [JsonPropertyName("oxygenLevel")] public decimal? OxygenLevel { get => _oxygenPct; set => _oxygenPct = value; }
    [JsonPropertyName("spo2")] public decimal? SpO2 { get => _oxygenPct; set => _oxygenPct = value; }

    public string? RecordedBy { get; set; }
    public string? FacilityId { get; set; }
    public bool? ConsentGranted { get; set; }
}

public sealed class VitalsDto
{
    public Guid VitalsId { get; init; }
    public Guid VisitId { get; init; }
    public string FacilityId { get; init; } = string.Empty;
    public string RecordedBy { get; init; } = string.Empty;
    public decimal? WeightKg { get; init; }
    public decimal? HeightCm { get; init; }
    public int? SystolicMmHg { get; init; }
    public int? DiastolicMmHg { get; init; }
    public string? BloodPressure => SystolicMmHg is { } s && DiastolicMmHg is { } d ? $"{s}/{d}" : null;
    public decimal? TemperatureC { get; init; }
    public int? PulseBpm { get; init; }
    public decimal? OxygenSaturationPct { get; init; }
    public DateTimeOffset RecordedAt { get; init; }
    public string Hash { get; init; } = string.Empty;
}

public sealed class RouteVisitRequest
{
    public string DoctorId { get; set; } = string.Empty;
    public string? RoutedBy { get; set; }
    public string? Message { get; set; }
    public bool? ConsentGranted { get; set; }
}

public sealed class SealVisitRequest
{
    public string? SealedBy { get; set; }
    public string? AuthorId { get; set; }
    public bool? ConsentGranted { get; set; }
}

public sealed class DoctorQueueItemDto
{
    public Guid VisitId { get; init; }
    public Guid EncounterId => VisitId;
    public Guid PatientId { get; init; }
    public string FacilityId { get; init; } = string.Empty;
    public string DoctorId { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public EncounterStatus Status { get; init; }
    public DateTimeOffset? RoutedAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public VitalsDto? LatestVitals { get; init; }
}
