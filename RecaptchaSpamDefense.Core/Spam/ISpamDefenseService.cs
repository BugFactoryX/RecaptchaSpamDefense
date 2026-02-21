namespace RecaptchaSpamDefense.Core.Spam;

public interface ISpamDefenseService
{
  Task<SpamDefenseResult> EvaluateAsync(
    SpamDefenseRequest request,
    CancellationToken cancellationToken = default);
}
