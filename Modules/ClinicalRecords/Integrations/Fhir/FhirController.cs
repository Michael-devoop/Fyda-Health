using FydaHealth.Api.Common;
using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FydaHealth.Api.Modules.ClinicalRecords.Models;
using FydaHealth.Api.Modules.Intake.Models;
using FydaHealth.Api.Modules.Laboratory.Models;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.ClinicalRecords.Integrations.Fhir;

/// <summary>
/// FHIR R4 read endpoints (later stage, Dev 3). Canonical base is <c>/fhir/R4</c>;
/// the bare <c>/fhir/...</c> aliases from the endpoint table are also mapped.
/// Resource ids are internal Guids — a Fayda ID (FAN) is never accepted in a URL.
/// MedicationRequest/MedicationDispense belong to Dev 4 (prescriptions/dispenses),
/// so they currently return a consent-checked empty Bundle rather than inventing data.
/// </summary>
[ApiController]
[Route("fhir/R4")]
public sealed class FhirController(IClinicalRecordsService service) : ControllerBase
{
    private string Ip() => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    [HttpGet("Patient/{id:guid}")]
    [HttpGet("~/fhir/Patient/{id:guid}")]
    public async Task<IActionResult> GetPatient(Guid id)
    {
        var patient = await service.FhirGetPatient(id, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted);
        return FhirResult(PatientResource(patient));
    }

    [HttpGet("Encounter")]
    [HttpGet("~/fhir/Encounter")]
    public async Task<IActionResult> GetEncounters([FromQuery] string? patient)
    {
        var patientId = RequirePatientId(patient);
        var encounters = await service.FhirGetEncounters(patientId, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted);
        return FhirResult(Bundle(encounters.Select(visit => (object)EncounterResource(visit)).ToList(), $"Encounter?patient={patientId}"));
    }

    [HttpGet("Observation")]
    [HttpGet("~/fhir/Observation")]
    public async Task<IActionResult> GetObservations([FromQuery] string? patient)
    {
        var patientId = RequirePatientId(patient);
        var observations = await service.FhirGetObservations(patientId, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted);
        return FhirResult(Bundle(observations.Select(observation => (object)ObservationResource(observation, patientId)).ToList(), $"Observation?patient={patientId}"));
    }

    [HttpGet("MedicationRequest")]
    [HttpGet("~/fhir/MedicationRequest")]
    public async Task<IActionResult> GetMedicationRequests([FromQuery] string? patient)
    {
        var patientId = RequirePatientId(patient);
        var items = await service.FhirGetMedicationRequests(patientId, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted);
        return FhirResult(Bundle(items.Select(item => (object)ObservationResource(item, patientId)).ToList(), $"MedicationRequest?patient={patientId}"));
    }

    [HttpGet("MedicationDispense")]
    [HttpGet("~/fhir/MedicationDispense")]
    public async Task<IActionResult> GetMedicationDispenses([FromQuery] string? patient)
    {
        var patientId = RequirePatientId(patient);
        var items = await service.FhirGetMedicationDispenses(patientId, ActorContext.FromHttp(HttpContext), Ip(), HttpContext.RequestAborted);
        return FhirResult(Bundle(items.Select(item => (object)ObservationResource(item, patientId)).ToList(), $"MedicationDispense?patient={patientId}"));
    }

    private static Guid RequirePatientId(string? patient)
    {
        if (string.IsNullOrWhiteSpace(patient) || !Guid.TryParse(patient, out var id))
            throw new ClinicalRecordException(400, "Query parameter 'patient' must be an internal patient id.");
        return id;
    }

    private static JsonResult FhirResult(object payload) => new(payload) { ContentType = "application/fhir+json" };

    private static object Bundle(List<object> entries, string url) => new Dictionary<string, object?>
    {
        ["resourceType"] = "Bundle",
        ["type"] = "searchset",
        ["total"] = entries.Count,
        ["link"] = new object[] { new Dictionary<string, object?> { ["relation"] = "self", ["url"] = url } },
        ["entry"] = entries.Select(resource => new Dictionary<string, object?> { ["resource"] = resource }).ToArray()
    };

    private static object PatientResource(PatientDto patient) => new Dictionary<string, object?>
    {
        ["resourceType"] = "Patient",
        ["id"] = patient.PatientId.ToString(),
        ["identifier"] = new object[]
        {
            new Dictionary<string, object?>
            {
                ["system"] = "https://fhir.fydahealth.example/fayda-id",
                ["value"] = patient.FaydaId
            }
        },
        ["active"] = true,
        ["name"] = new object[]
        {
            new Dictionary<string, object?>
            {
                ["text"] = patient.FullName,
                ["family"] = patient.FullName.Split(' ').LastOrDefault() ?? patient.FullName,
                ["given"] = new[] { patient.FullName.Split(' ').FirstOrDefault() ?? patient.FullName }
            }
        },
        ["gender"] = patient.Sex.Trim().ToLowerInvariant() switch
        {
            "male" or "m" => "male",
            "female" or "f" => "female",
            "other" or "o" => "other",
            _ => "unknown"
        },
        ["birthDate"] = patient.DateOfBirth.ToString("yyyy-MM-dd"),
        ["telecom"] = new object[]
        {
            new Dictionary<string, object?> { ["system"] = "phone", ["value"] = patient.Phone }
        }
    };

    private static object EncounterResource(VisitDto visit)
    {
        var resource = new Dictionary<string, object?>
        {
            ["resourceType"] = "Encounter",
            ["id"] = visit.VisitId.ToString(),
            ["status"] = visit.Status switch
            {
                EncounterStatus.Closed => "finished",
                EncounterStatus.InQueue => "arrived",
                _ => "in-progress"
            },
            ["class"] = new Dictionary<string, object?>
            {
                ["system"] = "http://terminology.hl7.org/CodeSystem/v3-ActCode",
                ["code"] = "AMB"
            },
            ["subject"] = new Dictionary<string, object?> { ["reference"] = $"Patient/{visit.PatientId}" },
            ["period"] = new Dictionary<string, object?> { ["start"] = visit.CreatedAt }
        };
        if (!string.IsNullOrWhiteSpace(visit.Reason))
            resource["reasonCode"] = new object[] { new Dictionary<string, object?> { ["text"] = visit.Reason } };
        if (visit.SealedAt is not null)
            ((Dictionary<string, object?>)resource["period"]!)["end"] = visit.SealedAt;
        return resource;
    }

    private static object ObservationResource(FhirObservationDto observation, Guid patientId)
    {
        var isLoinc = observation.Code.Length > 0 && char.IsDigit(observation.Code[0]);
        var resource = new Dictionary<string, object?>
        {
            ["resourceType"] = "Observation",
            ["id"] = $"{observation.VisitId}-{observation.Code}",
            ["status"] = observation.Status,
            ["category"] = new object[]
            {
                new Dictionary<string, object?>
                {
                    ["coding"] = new object[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["system"] = "http://terminology.hl7.org/CodeSystem/observation-category",
                            ["code"] = observation.Kind == "Vital" ? "vital-signs" : "laboratory"
                        }
                    }
                }
            },
            ["code"] = new Dictionary<string, object?>
            {
                ["coding"] = new object[]
                {
                    new Dictionary<string, object?>
                    {
                        ["system"] = isLoinc ? "http://loinc.org" : "https://fhir.fydahealth.example/lab-codes",
                        ["code"] = observation.Code,
                        ["display"] = observation.Display
                    }
                },
                ["text"] = observation.Display
            },
            ["subject"] = new Dictionary<string, object?> { ["reference"] = $"Patient/{patientId}" },
            ["encounter"] = new Dictionary<string, object?> { ["reference"] = $"Encounter/{observation.VisitId}" },
            ["effectiveDateTime"] = observation.EffectiveAt
        };
        if (observation.Value.HasValue)
            resource["valueQuantity"] = new Dictionary<string, object?>
            {
                ["value"] = observation.Value.Value,
                ["unit"] = observation.Unit,
                ["system"] = "http://unitsofmeasure.org"
            };
        else if (!string.IsNullOrWhiteSpace(observation.TextValue))
            resource["valueString"] = observation.TextValue;
        if (!string.IsNullOrWhiteSpace(observation.ReferenceRange))
            resource["referenceRange"] = new object[]
            {
                new Dictionary<string, object?> { ["text"] = observation.ReferenceRange }
            };
        return resource;
    }
}
