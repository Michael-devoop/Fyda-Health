namespace FaydHealth.Api.Shared.Notifications;

/// <summary>SMS delivery through SMSEthiopia. Keep ApiKey in user secrets or an environment variable.</summary>
public sealed class SmsEthiopiaOptions
{
    public const string SectionName = "SmsEthiopia";

    public string ApiKey { get; set; } = "";
    public string Endpoint { get; set; } = "https://smsethiopia.com/api/sms/send";
    /// <summary>
    /// When set, every code goes to this number instead of the account's. Required in demo mode,
    /// where the seeded numbers are made up and could belong to strangers.
    /// </summary>
    public string OverrideTo { get; set; } = "";
}
