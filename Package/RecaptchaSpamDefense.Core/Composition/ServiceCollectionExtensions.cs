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

    return services;
  }
}
