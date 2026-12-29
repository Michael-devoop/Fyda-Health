namespace FaydHealth.Api.Shared.Notifications;

/// <summary>Email delivery through Resend. Keep ApiKey in user secrets or an environment variable.</summary>
public sealed class ResendOptions
{
    public const string SectionName = "Resend";

    public string ApiKey { get; set; } = "";
    public string From { get; set; } = "Fyda Health <onboarding@resend.dev>";
    /// <summary>
    /// The one inbox that receives every code. Accounts are identified by phone number, and
    /// without a verified domain Resend only delivers to the account owner's address.
    /// </summary>
    public string To { get; set; } = "";
}
