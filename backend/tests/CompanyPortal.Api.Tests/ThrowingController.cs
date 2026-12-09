using Microsoft.AspNetCore.Mvc;

namespace CompanyPortal.Api.Tests;

[ApiController]
[Route("api/test")]
public class ThrowingController : ControllerBase
{
    [HttpGet("throw")]
    public IActionResult Throw() => throw new InvalidOperationException("secret detail");
}
