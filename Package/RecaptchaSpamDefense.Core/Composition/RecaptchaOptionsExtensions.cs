namespace RecaptchaSpamDefense.Core.Composition;

internal static class RecaptchaOptionsExtensions
{
  internal static IServiceCollection AddRecaptchaSnapshot(this IServiceCollection services, IConfiguration configuration)
  {
    services.AddSingleton<IValidateOptions<SpamDefenseOptions>, SpamDefenseOptionsValidator>();
    services.AddSingleton<IValidateOptions<RecaptchaSettings>, RecaptchaOptionsValidator>();

    services.AddOptions<SpamDefenseOptions>()
        .Bind(configuration.GetSection(SpamDefenseOptions.SectionName))
        .ValidateOnStart();

    services.Configure<RecaptchaSettings>(RecaptchaSettings.Named.Default,
        configuration.GetSection($"{RecaptchaSettings.SectionName}:{RecaptchaSettings.Named.Default}"));
    services.Configure<RecaptchaSettings>(RecaptchaSettings.Named.V1,
        configuration.GetSection($"{RecaptchaSettings.SectionName}:{RecaptchaSettings.Named.V1}"));
    services.Configure<RecaptchaSettings>(RecaptchaSettings.Named.V2,
        configuration.GetSection($"{RecaptchaSettings.SectionName}:{RecaptchaSettings.Named.V2}"));

    services.PostConfigureAll<RecaptchaSettings>(settings =>
    {
      var defaultSettings = new RecaptchaSettings();
      configuration.GetSection($"{RecaptchaSettings.SectionName}:{RecaptchaSettings.Named.Default}")
          .Bind(defaultSettings);

      if (string.IsNullOrWhiteSpace(settings.Keys.SiteKey))
        settings.Keys.SiteKey = defaultSettings.Keys.SiteKey;
      if (string.IsNullOrWhiteSpace(settings.Keys.SecretKey))
        settings.Keys.SecretKey = defaultSettings.Keys.SecretKey;
      if (settings.Validations == null)
        settings.Validations = defaultSettings.Validations;
      else if (defaultSettings.Validations != null)
      {
        settings.Validations = new RecaptchaSettings.ValidationOptions
        {
          ScoreThreshold = settings.Validations.ScoreThreshold == 0
                ? defaultSettings.Validations.ScoreThreshold
                : settings.Validations.ScoreThreshold,
          ExpectedAction = string.IsNullOrWhiteSpace(settings.Validations.ExpectedAction)
                ? defaultSettings.Validations.ExpectedAction
                : settings.Validations.ExpectedAction,
          ValidateHostname = settings.Validations.ValidateHostname,
          ExpectedHostname = string.IsNullOrWhiteSpace(settings.Validations.ExpectedHostname)
                ? defaultSettings.Validations.ExpectedHostname
                : settings.Validations.ExpectedHostname
        };
      }
      if (string.IsNullOrWhiteSpace(settings.VersionName))
        settings.VersionName = defaultSettings.VersionName;
    });

    return services;
  }
}