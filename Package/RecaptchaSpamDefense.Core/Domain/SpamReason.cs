namespace RecaptchaSpamDefense.Core.Domain;

public enum SpamReason
{
  None = 0,
  InvalidRequest = 10,
  RateLimited = 20,
  HoneypotTriggered = 21,
  RecaptchaTokenMissing = 30,
  RecaptchaVerifyFailed = 31,
  RecaptchaLowScore = 32,
  RecaptchaActionMismatch = 33
}
