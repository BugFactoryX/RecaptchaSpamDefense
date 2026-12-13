namespace RecaptchaSpamDefense.Core.Infrastructure.Spam;

public sealed class Entry
{
  public int Count;
  public DateTimeOffset WindowStartUtc;
  public int WindowSeconds;
  internal int ExpirationIndex { get; set; }

  public Entry(int windowSeconds, DateTimeOffset nowUtc)
  {
    Count = 0;
    WindowSeconds = windowSeconds;
    WindowStartUtc = nowUtc;
  }

  internal bool TryCountAttempt(int maxAttempts)
  {
    if (Count >= maxAttempts)
    {
      return false;
    }

    Count++;
    return true;
  }
}
