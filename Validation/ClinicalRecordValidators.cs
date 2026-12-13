using FydaHealth.Api.DTOs;
using FluentValidation;

namespace FydaHealth.Api.Validation;

public sealed class CreateClinicalEntryValidator : AbstractValidator<CreateClinicalEntryRequest>
{
    public CreateClinicalEntryValidator() { RuleFor(item => item.Type).NotEmpty().MaximumLength(50); RuleFor(item => item.Content).NotEmpty().MaximumLength(10000); RuleFor(item => item.AuthorId).NotEmpty(); RuleFor(item => item.FacilityId).NotEmpty(); }
}

public sealed class CreateAddendumValidator : AbstractValidator<CreateAddendumRequest>
{
    public CreateAddendumValidator() { RuleFor(item => item.Content).NotEmpty().MaximumLength(10000); RuleFor(item => item.AuthorId).NotEmpty(); RuleFor(item => item.FacilityId).NotEmpty(); }
}
