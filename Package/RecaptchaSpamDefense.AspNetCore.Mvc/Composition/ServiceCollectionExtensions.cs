using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RecaptchaSpamDefense.AspNetCore.Mvc.TagHelpers;
using RecaptchaSpamDefense.Core.Composition;

namespace RecaptchaSpamDefense.AspNetCore.Mvc.Composition;

public static class ServiceCollectionExtensions
{
  /// <summary>Registers MVC, Core verification/spam defense, options, and the Tag Helper.</summary>
  public static IServiceCollection AddRecaptchaSpamDefenseMvc(this IServiceCollection services, IConfiguration configuration)
  {
    services.AddControllersWithViews();
    services.AddRecaptcha(configuration);
    return services.AddRecaptchaMvc();
  }

  /// <summary>Call after AddRecaptcha(configuration) and AddControllersWithViews().</summary>
  public static IServiceCollection AddRecaptchaMvc(this IServiceCollection services)
  {
    services.TryAddTransient<RecaptchaTagHelper>();
    return services;
  }
}
