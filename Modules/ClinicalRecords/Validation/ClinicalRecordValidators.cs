using FydaHealth.Api.Modules.ClinicalRecords.DTOs;
using FydaHealth.Api.Modules.Intake.DTOs;
using FluentValidation;

namespace FydaHealth.Api.Modules.ClinicalRecords.Validation;

public sealed class CreateClinicalEntryValidator : AbstractValidator<CreateClinicalEntryRequest>
{
    public CreateClinicalEntryValidator()
    {
        RuleFor(item => item.Type).NotEmpty().MaximumLength(50);
        RuleFor(item => item.Content).MaximumLength(10000)
            .NotEmpty().When(item => string.IsNullOrWhiteSpace(item.DiagnosisCode)
                && (item.Allergies is null || item.Allergies.Count == 0)
                && (item.Procedures is null || item.Procedures.Count == 0));
        RuleFor(item => item.DiagnosisCode).MaximumLength(10);
    }
}

public sealed class CreateAddendumValidator : AbstractValidator<CreateAddendumRequest>
{
    public CreateAddendumValidator() { RuleFor(item => item.Content).NotEmpty().MaximumLength(10000); }
}

public sealed class OpenVisitValidator : AbstractValidator<OpenVisitRequest>
{
    public OpenVisitValidator()
    {
        RuleFor(item => item.Reason).NotEmpty().MaximumLength(500);
        RuleFor(item => item.FacilityId).MaximumLength(100);
        RuleFor(item => item)
            .Must(item => item.PatientId is not null || !string.IsNullOrWhiteSpace(item.FaydaId))
            .WithMessage("Patient ID or Fayda ID is required.");
    }
}

public sealed class RecordVitalsValidator : AbstractValidator<RecordVitalsRequest>
{
    public RecordVitalsValidator()
    {
        RuleFor(item => item.WeightKg).InclusiveBetween(0.1m, 500m).When(item => item.WeightKg.HasValue);
        RuleFor(item => item.HeightCm).InclusiveBetween(10m, 300m).When(item => item.HeightCm.HasValue);
        RuleFor(item => item.TemperatureC).InclusiveBetween(25m, 45m).When(item => item.TemperatureC.HasValue);
        RuleFor(item => item.OxygenSaturationPct).InclusiveBetween(50m, 100m).When(item => item.OxygenSaturationPct.HasValue);
    }
}
