using RecaptchaSpamDefense.Core.Spam;

namespace RecaptchaSpamDefense.Core.Composition;

public static class ServiceCollectionExtensions
{
  public static IServiceCollection AddRecaptcha(this IServiceCollection services, IConfiguration configuration)
  {

    services.AddSingleton<IRateLimitStore, InMemoryRateLimitStore>();

    services.AddRecaptchaSnapshot(configuration);


    services.AddHttpClient<GoogleRecaptchaClient>(client =>
    {
      client.BaseAddress = new Uri("https://www.google.com/recaptcha/api/");
      client.Timeout = TimeSpan.FromSeconds(10);
    });

    services.AddSingleton<IRecaptchaVerifier, RecaptchaVerifier>();
    services.AddSingleton<ISpamDefenseService, SpamDefenseService>();

    return services;
  }
}
