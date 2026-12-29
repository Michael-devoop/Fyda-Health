using System.ComponentModel.DataAnnotations;

namespace FaydHealth.Api.Configuration;

public sealed class ConsentOptions
{
    public const string SectionName = "Consent";

    [Range(1, 1440)]
    public int DefaultConsentMinutes { get; init; } = 15;

    [Range(1, 365)]
    public int StandingConsentDays { get; init; } = 30;

    [Range(1, 240)]
    public int EmergencyAccessMinutes { get; init; } = 15;

    [Range(1, 60)]
    public int RequestLifetimeMinutes { get; init; } = 10;

    [Range(1, 60)]
    public int ApprovalLifetimeMinutes { get; init; } = 5;

    [Required]
    public string DevFaydaLoginUrl { get; init; } = "http://localhost:5211/dev/fayda/login";

    [Required]
    public string DevFaydaCallbackUrl { get; init; } = "http://localhost:5173/consent/fayda/callback";

    [Required]
    [MinLength(4)]
    [MaxLength(64)]
    public string DevFaydaCode { get; init; } = "FydaDev2468";
}
