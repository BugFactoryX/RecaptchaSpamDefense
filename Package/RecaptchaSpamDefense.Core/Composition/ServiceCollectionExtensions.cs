using RecaptchaSpamDefense.Core.Spam;

namespace RecaptchaSpamDefense.Core.Composition;

public static class ServiceCollectionExtensions
{
  public static IServiceCollection AddRecaptcha(this IServiceCollection services, IConfiguration configuration)
  {
    ArgumentNullException.ThrowIfNull(services);
    ArgumentNullException.ThrowIfNull(configuration);
    if (services.Any(descriptor => descriptor.ServiceType == typeof(RegistrationMarker)))
    {
      return services;
    }

    services.AddSingleton(new RegistrationMarker());

    services.AddSingleton<IRateLimitStore, InMemoryRateLimitStore>();

    services.AddRecaptchaSnapshot(configuration);


    services.AddHttpClient<GoogleRecaptchaClient>(client =>
    {
      client.BaseAddress = new Uri("https://www.google.com/recaptcha/api/");
      client.Timeout = TimeSpan.FromSeconds(10);
    });

    services.AddTransient<IRecaptchaVerifier, RecaptchaVerifier>();
    services.AddTransient<ISpamDefenseService, SpamDefenseService>();

    return services;
  }

  private sealed class RegistrationMarker { }
}
