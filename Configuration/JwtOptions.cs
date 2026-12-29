using System.ComponentModel.DataAnnotations;

namespace FaydHealth.Api.Configuration;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    [Required]
    [MinLength(32)]
    public string SigningKey { get; init; } = string.Empty;

    [Range(1, 240)]
    public int TokenLifetimeMinutes { get; init; } = 15;

    [Range(1, 30)]
    public int RefreshTokenLifetimeDays { get; init; } = 7;

    [Range(10, 60)]
    public int RefreshTokenGraceSeconds { get; init; } = 15;
}
