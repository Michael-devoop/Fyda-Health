using System.Net;
using FaydHealth.Api.Shared.Notifications;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace FydaHealth.Api.Tests;

public sealed class ResendNotificationSenderTests
{
    [Fact]
    public async Task OtpIsEmailedToTheConfiguredInbox()
    {
        var handler = new Handler(HttpStatusCode.OK);

        await Create(handler).SendOtpAsync("0911000001", "123987", "StaffMfa");

        Assert.Equal("Bearer test-key", handler.Authorization);
        Assert.Contains("owner@example.com", handler.Body);
        Assert.Contains("123987", handler.Body);
        Assert.DoesNotContain("0911000001", handler.Body);
    }

    [Fact]
    public async Task RejectedEmailThrows()
    {
        await Assert.ThrowsAsync<HttpRequestException>(
            () => Create(new Handler(HttpStatusCode.Forbidden)).SendOtpAsync("0911000001", "123987", "StaffMfa"));
    }

    private static ResendNotificationSender Create(Handler handler) => new(
        new HttpClient(handler),
        Options.Create(new ResendOptions { ApiKey = "test-key", To = "owner@example.com" }),
        NullLogger<ResendNotificationSender>.Instance,
        NullLogger<LoggingNotificationSender>.Instance);

    private sealed class Handler(HttpStatusCode status) : HttpMessageHandler
    {
        public string Body { get; private set; } = "";
        public string Authorization { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            Authorization = request.Headers.Authorization!.ToString();
            return new HttpResponseMessage(status);
        }
    }
}
