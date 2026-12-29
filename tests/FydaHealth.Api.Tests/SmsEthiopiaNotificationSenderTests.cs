using System.Net;
using FaydHealth.Api.Shared.Notifications;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace FydaHealth.Api.Tests;

public sealed class SmsEthiopiaNotificationSenderTests
{
    [Theory]
    [InlineData("0911000001", "251911000001")]
    [InlineData("+251 911 000 001", "251911000001")]
    [InlineData("711000001", "251711000001")]
    public void PhoneNumbersUseTheCountryCode(string input, string expected) =>
        Assert.Equal(expected, SmsEthiopiaNotificationSender.ToMsisdn(input));

    [Theory]
    [InlineData("", "251911000001")]
    [InlineData("0922000002", "251922000002")]
    public async Task OtpGoesToTheAccountUnlessOverridden(string overrideTo, string expected)
    {
        var handler = new Handler(HttpStatusCode.OK);

        await Create(handler, overrideTo).SendOtpAsync("0911000001", "123987", "StaffMfa");

        Assert.Equal("test-key", handler.Key);
        Assert.Contains(expected, handler.Body);
        Assert.Contains("123987", handler.Body);
    }

    [Fact]
    public async Task RejectedMessageThrows()
    {
        await Assert.ThrowsAsync<HttpRequestException>(
            () => Create(new Handler(HttpStatusCode.Unauthorized), "").SendOtpAsync("0911000001", "123987", "StaffMfa"));
    }

    [Fact]
    public async Task UnsentReplyThrows()
    {
        await Assert.ThrowsAsync<HttpRequestException>(
            () => Create(new Handler(HttpStatusCode.OK, """{"sent":false}"""), "").SendOtpAsync("0911000001", "123987", "StaffMfa"));
    }

    private static SmsEthiopiaNotificationSender Create(Handler handler, string overrideTo) => new(
        new HttpClient(handler),
        Options.Create(new SmsEthiopiaOptions { ApiKey = "test-key", OverrideTo = overrideTo }),
        NullLogger<SmsEthiopiaNotificationSender>.Instance,
        NullLogger<LoggingNotificationSender>.Instance);

    private sealed class Handler(HttpStatusCode status, string reply = """{"sent":true}""") : HttpMessageHandler
    {
        public string Body { get; private set; } = "";
        public string Key { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            Key = request.Headers.GetValues("KEY").Single();
            return new HttpResponseMessage(status) { Content = new StringContent(reply) };
        }
    }
}
