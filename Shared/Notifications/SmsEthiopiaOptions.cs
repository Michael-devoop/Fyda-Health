namespace FaydHealth.Api.Shared.Notifications;

/// <summary>SMS delivery through SMSEthiopia. Keep ApiKey in user secrets or an environment variable.</summary>
public sealed class SmsEthiopiaOptions
{
    public const string SectionName = "SmsEthiopia";

    public string ApiKey { get; set; } = "";
    public string Endpoint { get; set; } = "https://smsethiopia.com/api/sms/send";
    /// <summary>
    /// Receives the codes for the made-up seed numbers; real numbers get their own. Required in
    /// demo mode, where those seed numbers could belong to strangers.
    /// </summary>
    public string PlaceholderTo { get; set; } = "";
}
