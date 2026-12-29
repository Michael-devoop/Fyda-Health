using System.Text.Encodings.Web;
using FaydHealth.Api.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FaydHealth.Api.Modules.IdentityConsent.Controllers;

/// <summary>
/// Local development stand-in for the Fayda hosted login page. It never authenticates a
/// real identity; it only lets a developer continue the canonical redirect/callback flow.
/// </summary>
[ApiController]
[Authorize]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class DevelopmentFaydaController(
    IOptions<ConsentOptions> options,
    IHostEnvironment environment,
    ILogger<DevelopmentFaydaController> logger) : ControllerBase
{
    private readonly ConsentOptions _options = options.Value;

    [HttpGet("/dev/fayda/login")]
    [AllowAnonymous]
    public IActionResult Login([FromQuery] string? state, [FromQuery] string? nonce)
    {
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(state) || string.IsNullOrWhiteSpace(nonce))
        {
            return BadRequest("The fake Fayda login link is incomplete.");
        }

        var callbackBase = new Uri(_options.DevFaydaCallbackUrl).GetLeftPart(UriPartial.Path);
        var callbackUrl = QueryHelpers.AddQueryString(
            callbackBase,
            new Dictionary<string, string?>
            {
                ["state"] = state,
                ["code"] = _options.DevFaydaCode
            });
        logger.LogInformation(
            "[DEV FAKE FAYDA] page opened: code={Code} state={State} callbackUrl={CallbackUrl}",
            _options.DevFaydaCode,
            state,
            callbackUrl);

        var encodedState = HtmlEncoder.Default.Encode(state);
        var encodedCode = HtmlEncoder.Default.Encode(_options.DevFaydaCode);
        var encodedCallback = HtmlEncoder.Default.Encode(callbackBase);
        var encodedDevCode = HtmlEncoder.Default.Encode(_options.DevFaydaCode);

        var html = $$"""
            <!doctype html>
            <html lang="en">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>Fake Fayda login (development)</title>
              <style>
                body { font-family: system-ui, sans-serif; margin: 0; min-height: 100vh; display: grid; place-items: center; background: #eef8ff; color: #12212f; }
                main { width: min(30rem, calc(100% - 2rem)); background: #fff; border: 1px solid #d8e5ef; border-radius: 1rem; padding: 2rem; box-shadow: 0 12px 40px rgba(18, 33, 47, .12); }
                .badge { display: inline-block; padding: .25rem .6rem; border-radius: 999px; background: #fff3cd; color: #664d03; font-size: .75rem; font-weight: 600; }
                h1 { font-size: 1.4rem; margin: 1rem 0 .5rem; }
                p { color: #536273; line-height: 1.5; }
                button { width: 100%; border: 0; border-radius: .75rem; padding: .9rem 1rem; background: #0b6e99; color: #fff; font-weight: 600; font-size: 1rem; cursor: pointer; }
                code { background: #f1f5f9; padding: .1rem .35rem; border-radius: .3rem; }
              </style>
            </head>
            <body>
              <main>
                <span class="badge">Development only</span>
                <h1>Fake Fayda login</h1>
                <p>This local page simulates Fayda authentication. No real identity provider is contacted.</p>
                <p>Signing in as <strong>Almaz Bekele</strong> (dev code <code>{{encodedDevCode}}</code>).</p>
                <form method="get" action="{{encodedCallback}}">
                  <input type="hidden" name="state" value="{{encodedState}}">
                  <input type="hidden" name="code" value="{{encodedCode}}">
                  <button type="submit">Continue as Almaz Bekele</button>
                </form>
              </main>
            </body>
            </html>
            """;

        return Content(html, "text/html; charset=utf-8");
    }
}
