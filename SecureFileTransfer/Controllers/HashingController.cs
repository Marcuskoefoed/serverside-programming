using Microsoft.AspNetCore.Mvc;
using SecureFileTransfer.Services;

namespace SecureFileTransfer.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HashingController : ControllerBase
{
  private readonly IHashingService _hashingService;

  public HashingController(IHashingService hashingService)
  {
    _hashingService = hashingService;
  }

  [HttpPost("sha2")]
  public IActionResult Sha2([FromBody] HashInputRequest request) =>
    Ok(new { hash = _hashingService.HashSha2(request.Input, request.Algorithm ?? "SHA256") });

  [HttpPost("hmac")]
  public IActionResult Hmac([FromBody] HmacInputRequest request) =>
    Ok(new { hash = _hashingService.HashHmac(request.Input, request.Key, request.Algorithm ?? "SHA256") });

  [HttpPost("pbkdf2")]
  public IActionResult Pbkdf2([FromBody] HashInputRequest request)
  {
    var (hash, salt) = _hashingService.HashPbkdf2(request.Input, request.Iterations ?? 100_000);
    return Ok(new { hash, salt });
  }

  [HttpPost("bcrypt")]
  public IActionResult Bcrypt([FromBody] HashInputRequest request) =>
    Ok(new { hash = _hashingService.HashBcrypt(request.Input, request.WorkFactor ?? 12) });
}

public class HashInputRequest
{
  public string Input { get; set; } = string.Empty;

  public string? Algorithm { get; set; }

  public int? Iterations { get; set; }

  public int? WorkFactor { get; set; }
}

public class HmacInputRequest
{
  public string Input { get; set; } = string.Empty;

  public string Key { get; set; } = string.Empty;

  public string? Algorithm { get; set; }
}
