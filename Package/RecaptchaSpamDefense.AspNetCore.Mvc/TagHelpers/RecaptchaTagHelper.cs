using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using RecaptchaSpamDefense.Core.Options;
using RecaptchaSpamDefense.Core.Recaptcha;

namespace RecaptchaSpamDefense.AspNetCore.Mvc.TagHelpers;

/// <summary>Place one helper inside each protected form. The endpoint selects its own expected version.</summary>
[HtmlTargetElement("recaptcha", TagStructure = TagStructure.WithoutEndTag)]
public sealed class RecaptchaTagHelper(RecaptchaSettingsProvider settings) : TagHelper
{
  private static readonly object ScriptIncluded = new();
  public const string TokenFieldName = "RecaptchaToken";

  public RecaptchaVersion Version { get; set; } = RecaptchaVersion.Default;
  public string FieldName { get; set; } = TokenFieldName;

  [ViewContext, HtmlAttributeNotBound]
  public ViewContext ViewContext { get; set; } = null!;

  public override void Process(TagHelperContext context, TagHelperOutput output)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(FieldName);
    var version = settings.ResolveVersion(Version);
    var options = settings.GetSettings(version);
    output.TagName = "div";
    output.TagMode = TagMode.StartTagAndEndTag;
    output.Attributes.RemoveAll("version");
    output.Attributes.RemoveAll("field-name");
    output.Attributes.SetAttribute("data-rsd", version.ToString());
    // Deliberately project public values; never serialize settings/Keys into markup.
    output.Attributes.SetAttribute("data-sitekey", options.Keys.SiteKey);
    if (version == RecaptchaVersion.V3)
    {
      output.Attributes.SetAttribute("data-action", options.Validations.ExpectedAction);
    }

    var token = new TagBuilder("input") { TagRenderMode = TagRenderMode.SelfClosing };
    token.Attributes["type"] = "hidden";
    token.Attributes["name"] = FieldName;
    token.Attributes["value"] = "";
    token.Attributes["data-rsd-token"] = "";
    var widget = new TagBuilder("div");
    widget.Attributes["data-rsd-widget"] = "";
    var error = new TagBuilder("p");
    error.Attributes["data-rsd-error"] = "";
    error.Attributes["role"] = "alert";
    error.Attributes["hidden"] = "hidden";
    var noScript = new TagBuilder("noscript");
    noScript.InnerHtml.Append("JavaScript is required to complete reCAPTCHA and submit this form.");
    output.Content.SetHtmlContent(token);
    output.Content.AppendHtml(widget).AppendHtml(error).AppendHtml(noScript);

    var http = ViewContext.HttpContext;
    if (!http.Items.ContainsKey(ScriptIncluded))
    {
      http.Items[ScriptIncluded] = true;
      var script = new TagBuilder("script");
      script.Attributes["src"] = http.Request.PathBase + "/recaptcha.js";
      script.Attributes["defer"] = "defer";
      output.PostElement.AppendHtml(script);
    }
  }
}
