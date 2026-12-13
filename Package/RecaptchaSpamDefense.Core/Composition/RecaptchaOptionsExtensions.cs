namespace RecaptchaSpamDefense.Core.Composition;

internal static class RecaptchaOptionsExtensions
{
  internal static IServiceCollection AddRecaptchaSnapshot(this IServiceCollection services, IConfiguration configuration)
  {
    services.AddSingleton<IValidateOptions<SpamDefenseOptions>, SpamDefenseOptionsValidator>();
    services.AddSingleton<IValidateOptions<RecaptchaSettings>, RecaptchaOptionsValidator>();
    services.AddOptions<SpamDefenseOptions>()
      .Bind(configuration.GetSection(SpamDefenseOptions.SectionName)).ValidateOnStart();

    var root = configuration.GetSection(RecaptchaSettings.SectionName);
    var legacy = root.GetSection(RecaptchaSettings.Named.Default);
    services.AddOptions<RecaptchaDefaults>()
      .Configure(options =>
      {
        if (Enum.TryParse<RecaptchaVersion>(legacy["VersionName"], true, out var version))
        {
          options.DefaultVersion = version;
        }
      })
      .Bind(root)
      .Validate(options => options.DefaultVersion is RecaptchaVersion.V2 or RecaptchaVersion.V3,
        "RecaptchaSettings:DefaultVersion must be V2 or V3.")
      .Validate<IOptionsMonitor<RecaptchaSettings>>((options, monitor) =>
        options.DefaultVersion is RecaptchaVersion.V2 or RecaptchaVersion.V3 &&
        monitor.Get(options.DefaultVersion.ToString()).Enabled,
        "RecaptchaSettings:DefaultVersion must select a configured, enabled version.")
      .ValidateOnStart();

    foreach (var version in new[] { RecaptchaVersion.V2, RecaptchaVersion.V3 })
    {
      var name = version.ToString();
      var section = root.GetSection(name);
      services.AddOptions<RecaptchaSettings>(name)
        .Configure(options =>
        {
          // Bind inherited values first so explicit false and zero remain meaningful.
          legacy.GetSection("Validations").Bind(options.Validations);
          var legacyMatches = string.Equals(legacy["VersionName"], name, StringComparison.OrdinalIgnoreCase);
          // A version must never inherit another version's keys.
          if (legacyMatches)
          {
            legacy.GetSection("Keys").Bind(options.Keys);
          }
          options.Enabled = section.Exists() || legacyMatches;
          options.VersionName = name;
        })
        .Bind(section)
        .ValidateOnStart();
    }

    services.AddSingleton<RecaptchaSettingsProvider>();
    return services;
  }
}
