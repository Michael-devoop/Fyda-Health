using Microsoft.Extensions.Logging;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Realtime seam (FR-508/FR-606 events for the patient portal). Standalone, the module
/// ships a logging implementation so the event flow stays observable; when merged into
/// the host, replace this registration with the host's SignalR IHubPusher (one line in
/// Program.cs).
/// </summary>
public interface IHubPusher
{
    Task PushToUserAsync(Guid userId, string eventName, object payload);
    Task PushToGroupAsync(string groupName, string eventName, object payload);
}

public sealed class LoggingHubPusher(ILogger<LoggingHubPusher> logger) : IHubPusher
{
    public Task PushToUserAsync(Guid userId, string eventName, object payload)
    {
        logger.LogInformation("[hub] user {UserId} ← {Event}: {Payload}", userId, eventName, payload);
        return Task.CompletedTask;
    }

    public Task PushToGroupAsync(string groupName, string eventName, object payload)
    {
        logger.LogInformation("[hub] group {Group} ← {Event}: {Payload}", groupName, eventName, payload);
        return Task.CompletedTask;
    }
}
