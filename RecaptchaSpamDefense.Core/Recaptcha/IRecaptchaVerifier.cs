namespace RecaptchaSpamDefense.Core.Recaptcha;

public interface IRecaptchaVerifier
{
  Task<RecaptchaVerificationResult> VerifyAsync(RecaptchaVerificationRequest request,
    CancellationToken cancellationToken = default);
}