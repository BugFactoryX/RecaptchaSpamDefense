using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using RecaptchaSpamDefense.Core.Spam;

namespace RecaptchaSpamDefense.AspNetCore.Mvc.Models;

public sealed class RecaptchaDemoModel
{
  [Required, StringLength(100)]
  public string Name { get; set; } = "";

  [Required, EmailAddress, StringLength(254)]
  public string Email { get; set; } = "";

  [Required, StringLength(2000, MinimumLength = 5)]
  public string Message { get; set; } = "";

  public string? RecaptchaToken { get; set; }

  public string? Honeypot { get; set; }

  [BindNever]
  public SpamDefenseResult? Evaluation { get; set; }
}
