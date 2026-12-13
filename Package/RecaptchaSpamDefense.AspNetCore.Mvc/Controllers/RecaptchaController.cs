using Microsoft.AspNetCore.Mvc;
using RecaptchaSpamDefense.Core.Recaptcha;
using RecaptchaSpamDefense.Core.Spam;
using RecaptchaSpamDefense.Core.Domain;
using RecaptchaSpamDefense.AspNetCore.Mvc.Models;

namespace RecaptchaSpamDefense.AspNetCore.Mvc.Controllers;

[Route("recaptcha")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RecaptchaController(ISpamDefenseService spamDefense) : Controller
{
  [HttpGet("v2")]
  public IActionResult V2() => View(new RecaptchaDemoModel());

  [HttpGet("v3")]
  public IActionResult V3() => View(new RecaptchaDemoModel());

  [HttpPost("v2"), ValidateAntiForgeryToken]
  public Task<IActionResult> V2(RecaptchaDemoModel model, CancellationToken cancellationToken)
    => Evaluate(model, RecaptchaVersion.V2, "V2", cancellationToken);

  [HttpPost("v3"), ValidateAntiForgeryToken]
  public Task<IActionResult> V3(RecaptchaDemoModel model, CancellationToken cancellationToken)
    => Evaluate(model, RecaptchaVersion.V3, "V3", cancellationToken);

  private async Task<IActionResult> Evaluate(RecaptchaDemoModel model, RecaptchaVersion expectedVersion,
    string view, CancellationToken cancellationToken)
  {
    // Version is selected by the action; the form model has no version property.
    if (ModelState.IsValid)
    {
      model.Evaluation = await spamDefense.EvaluateAsync(new SpamDefenseRequest(
        Email: model.Email,
        RemoteIp: HttpContext.Connection.RemoteIpAddress?.ToString(),
        Honeypot: model.Honeypot,
        RecaptchaToken: model.RecaptchaToken)
      {
        Version = expectedVersion
      }, cancellationToken);

      var decision = model.Evaluation.Decision;
      if (!decision.IsAllowed)
      {
        ModelState.AddModelError(string.Empty, decision.Message ?? "Submission blocked. Please try again.");
      }
      if (decision.Reason == SpamReason.RateLimited)
      {
        Response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (decision.RetryAfterSeconds is { } retryAfter)
        {
          Response.Headers.RetryAfter = retryAfter.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
      }
    }

    // Tokens are single-use; neither successful nor failed POSTs render a previous token.
    model.RecaptchaToken = null;
    return View(view, model);
  }
}
