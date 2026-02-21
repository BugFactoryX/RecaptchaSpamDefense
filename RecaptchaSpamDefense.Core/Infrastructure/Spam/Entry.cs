namespace RecaptchaSpamDefense.Core.Infrastructure.Spam;

public sealed class Entry
{
  public int Count;
  public DateTimeOffset WindowStartUtc;
  public int WindowSeconds;

  public Entry(int windowSeconds, DateTimeOffset nowUtc)
  {
    Count = 0;
    WindowSeconds = windowSeconds;
    WindowStartUtc = nowUtc;
  }
}