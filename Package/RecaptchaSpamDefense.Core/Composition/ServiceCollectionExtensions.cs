namespace RecaptchaSpamDefense.Core.Composition;

public static class ServiceCollectionExtensions
{
  public static IServiceCollection AddRecaptcha(this IServiceCollection services, IConfiguration configuration)
  {
    services.AddSingleton<IValidateOptions<RecaptchaOptions>, RecaptchaOptionsValidator>();
    services.AddSingleton<IValidateOptions<SpamDefenseOptions>, SpamDefenseOptionsValidator>();
    services.AddSingleton<IRateLimitStore, InMemoryRateLimitStore>();

    services.AddOptions<RecaptchaOptions>()
      .Bind(configuration.GetSection(RecaptchaOptions.SectionName))
      .ValidateOnStart();

    services.AddOptions<SpamDefenseOptions>()
      .Bind(configuration.GetSection(SpamDefenseOptions.SectionName))
      .ValidateOnStart();


    services.AddHttpClient<GoogleRecaptchaClient>(client =>
    {
      client.BaseAddress = new Uri("https://www.google.com/recaptcha/api/");
      client.Timeout = TimeSpan.FromSeconds(10);
    });

    services.AddSingleton<IRecaptchaVerifier, RecaptchaVerifier>();

    return services;
  }
}
