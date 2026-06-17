using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using SecureFileTransfer.Data;
using SecureFileTransfer.Services;

namespace SecureFileTransfer.Controllers;

[ApiController]
[Route("api/crypto")]
public class CryptoController : ControllerBase
{
  private readonly RsaHandler _rsaHandler;
  private readonly FileTransferService _fileTransferService;

  public CryptoController(RsaHandler rsaHandler, FileTransferService fileTransferService)
  {
    _rsaHandler = rsaHandler;
    _fileTransferService = fileTransferService;
  }

  [HttpGet("public-key")]
  public IActionResult GetPublicKey() =>
    Ok(new PublicKeyResponse
    {
      PublicKey = _rsaHandler.ExportPublicKeySpkiBase64(),
      KeyFormat = _rsaHandler.PublicKeyFormat,
      Padding = _rsaHandler.EncryptionPadding,
      Fingerprint = _rsaHandler.PublicKeyFingerprint
    });

  [HttpPost("receive-rsa")]
  [RequestSizeLimit(100_000_000)]
  public async Task<IActionResult> ReceiveRsaEncryptedFile(IFormFile file)
  {
    if (file is null || file.Length == 0)
    {
      return BadRequest(new TransferResponse
      {
        Success = false,
        Message = "No encrypted file was uploaded."
      });
    }

    await using var stream = file.OpenReadStream();
    using var memory = new MemoryStream();
    await stream.CopyToAsync(memory);
    var package = memory.ToArray();

    try
    {
      var (plaintext, fileName) = _rsaHandler.DecryptAesCbcPackage(package);
      await _fileTransferService.ReceiveExternalFileAsync(fileName, plaintext);

      return Ok(new TransferResponse
      {
        Success = true,
        FileName = fileName,
        AuthenticationStatus = "No contamination detected",
        StoredForUser = DbInitializer.AdminUsername,
        Message = "File decrypted with RSA hybrid encryption and stored for admin."
      });
    }
    catch (Exception ex) when (ex is CryptographicException or InvalidDataException)
    {
      return Ok(new TransferResponse
      {
        Success = false,
        AuthenticationStatus = "Contaminated",
        Message = "Encrypted file could not be decrypted or verified."
      });
    }
  }

  [HttpPost("receive-aes-gcm")]
  [RequestSizeLimit(100_000_000)]
  public async Task<IActionResult> ReceiveAesGcmEncryptedFile(IFormFile file)
  {
    if (file is null || file.Length == 0)
    {
      return BadRequest(new TransferResponse
      {
        Success = false,
        Message = "No encrypted file was uploaded."
      });
    }

    await using var stream = file.OpenReadStream();
    using var memory = new MemoryStream();
    await stream.CopyToAsync(memory);
    var package = memory.ToArray();

    if (!_rsaHandler.TryDecryptAesGcmPackage(package, out var plaintext, out var fileName) ||
        plaintext is null || fileName is null)
    {
      return Ok(new TransferResponse
      {
        Success = false,
        AuthenticationStatus = "Contaminated",
        Message = "AES-GCM authentication failed. File may have been tampered with."
      });
    }

    await _fileTransferService.ReceiveExternalFileAsync(fileName, plaintext);

    return Ok(new TransferResponse
    {
      Success = true,
      FileName = fileName,
      AuthenticationStatus = "No contamination detected",
      StoredForUser = DbInitializer.AdminUsername,
      Message = "File decrypted with AES-GCM hybrid encryption and stored for admin."
    });
  }
}

public class PublicKeyResponse
{
  public string PublicKey { get; set; } = string.Empty;

  public string KeyFormat { get; set; } = string.Empty;

  public string Padding { get; set; } = string.Empty;

  public string Fingerprint { get; set; } = string.Empty;
}

public class TransferResponse
{
  public bool Success { get; set; }

  public string? FileName { get; set; }

  public string? AuthenticationStatus { get; set; }

  public string? StoredForUser { get; set; }

  public string Message { get; set; } = string.Empty;
}
