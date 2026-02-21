namespace RecaptchaSpamDefense.Web.Controllers;

[ApiController]
[Route("[controller]")]
public class ContactController : ControllerBase
{
  [HttpPost("RecapchaV2")]
  public IActionResult RecapchaV2()
  {

    return Ok("RecapchaV2 endpoint hit.");
  }

  [HttpPost("RecapchaV3")]
  public IActionResult RecapchaV3()
  {

    return Ok("RecapchaV3 endpoint hit.");
  }
}
