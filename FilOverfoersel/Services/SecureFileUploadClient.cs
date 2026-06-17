using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace FilOverfoersel.Services;

public class SecureFileUploadClient
{
  private readonly HttpClient _httpClient;
  private readonly AesHandler _aesHandler;
  private readonly AesGcmHandler _aesGcmHandler;
  private readonly IConfiguration _configuration;

  public SecureFileUploadClient(
    HttpClient httpClient,
    AesHandler aesHandler,
    AesGcmHandler aesGcmHandler,
    IConfiguration configuration)
  {
    _httpClient = httpClient;
    _aesHandler = aesHandler;
    _aesGcmHandler = aesGcmHandler;
    _configuration = configuration;
  }

  public async Task<PublicKeyInfo> GetPublicKeyAsync(CancellationToken cancellationToken = default)
  {
    var response = await _httpClient.GetAsync("api/crypto/public-key", cancellationToken);
    response.EnsureSuccessStatusCode();

    var json = await response.Content.ReadAsStringAsync(cancellationToken);
    var keyResponse = JsonSerializer.Deserialize<PublicKeyInfo>(json, JsonOptions)
      ?? throw new InvalidOperationException("Could not read public key from upload app.");

    return keyResponse;
  }

  public async Task<TransferResult> SendEncryptedFileAsync(
    IFormFile file,
    string encryptionMethod,
    CancellationToken cancellationToken = default)
  {
    var publicKeyInfo = await GetPublicKeyAsync(cancellationToken);
    ValidateFingerprint(publicKeyInfo);

    await using var stream = file.OpenReadStream();
    using var memory = new MemoryStream();
    await stream.CopyToAsync(memory, cancellationToken);
    var plaintext = memory.ToArray();

    using var rsa = RSA.Create();
    rsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKeyInfo.PublicKey), out _);

    var encryptedPackage = encryptionMethod.Equals("aes-gcm", StringComparison.OrdinalIgnoreCase)
      ? _aesGcmHandler.EncryptFile(plaintext, file.FileName, rsa)
      : _aesHandler.EncryptFile(plaintext, file.FileName, rsa);

    var endpoint = encryptionMethod.Equals("aes-gcm", StringComparison.OrdinalIgnoreCase)
      ? "api/crypto/receive-aes-gcm"
      : "api/crypto/receive-rsa";

    using var content = new MultipartFormDataContent();
    var fileContent = new ByteArrayContent(encryptedPackage);
    fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
    content.Add(fileContent, "file", $"{file.FileName}.enc");

    var response = await _httpClient.PostAsync(endpoint, content, cancellationToken);
    response.EnsureSuccessStatusCode();

    var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
    var result = JsonSerializer.Deserialize<TransferResult>(responseJson, JsonOptions)
      ?? throw new InvalidOperationException("Could not read transfer response.");

    result.PublicKeyFingerprint = publicKeyInfo.Fingerprint;
    result.EncryptionMethod = encryptionMethod;
    return result;
  }

  private void ValidateFingerprint(PublicKeyInfo publicKeyInfo)
  {
    var expectedFingerprint = _configuration["UploadApp:ExpectedPublicKeyFingerprint"];
    if (string.IsNullOrWhiteSpace(expectedFingerprint))
    {
      return;
    }

    if (!string.Equals(expectedFingerprint, publicKeyInfo.Fingerprint, StringComparison.OrdinalIgnoreCase))
    {
      throw new InvalidOperationException(
        "Public key fingerprint does not match the trusted value. Possible man-in-the-middle attack.");
    }
  }

  private static readonly JsonSerializerOptions JsonOptions = new()
  {
    PropertyNameCaseInsensitive = true
  };
}

public class PublicKeyInfo
{
  public string PublicKey { get; set; } = string.Empty;

  public string KeyFormat { get; set; } = string.Empty;

  public string Padding { get; set; } = string.Empty;

  public string Fingerprint { get; set; } = string.Empty;
}

public class TransferResult
{
  public bool Success { get; set; }

  public string? FileName { get; set; }

  public string? AuthenticationStatus { get; set; }

  public string? StoredForUser { get; set; }

  public string Message { get; set; } = string.Empty;

  public string? PublicKeyFingerprint { get; set; }

  public string? EncryptionMethod { get; set; }
}
