using System.Security.Cryptography;
using System.Text;

namespace SecureFileTransfer.Services;

public class HashingService : IHashingService
{
  private readonly string _pepper;

  public HashingService(IConfiguration configuration)
  {
    _pepper = configuration["HASHING_PEPPER"]
              ?? Environment.GetEnvironmentVariable("HASHING_PEPPER")
              ?? throw new InvalidOperationException(
                "HASHING_PEPPER must be set as an environment variable or configuration value.");
  }

  public string HashSha2(string input, string algorithm = "SHA256")
  {
    var bytes = Encoding.UTF8.GetBytes(input);
    var hash = algorithm.ToUpperInvariant() switch
    {
      "SHA256" => SHA256.HashData(bytes),
      "SHA384" => SHA384.HashData(bytes),
      "SHA512" => SHA512.HashData(bytes),
      _ => throw new ArgumentException($"Unsupported SHA-2 algorithm: {algorithm}")
    };

    return Convert.ToHexString(hash);
  }

  public string HashHmac(string input, string key, string algorithm = "SHA256")
  {
    var keyBytes = Encoding.UTF8.GetBytes(key);
    var inputBytes = Encoding.UTF8.GetBytes(input);

    using HMAC hmac = algorithm.ToUpperInvariant() switch
    {
      "SHA256" => new HMACSHA256(keyBytes),
      "SHA384" => new HMACSHA384(keyBytes),
      "SHA512" => new HMACSHA512(keyBytes),
      _ => throw new ArgumentException($"Unsupported HMAC algorithm: {algorithm}")
    };

    return Convert.ToHexString(hmac.ComputeHash(inputBytes));
  }

  public (string Hash, string Salt) HashPbkdf2(string input, int iterations = 100_000, int saltSize = 16, int hashSize = 32)
  {
    var saltBytes = RandomNumberGenerator.GetBytes(saltSize);
    var hashBytes = Rfc2898DeriveBytes.Pbkdf2(
      Encoding.UTF8.GetBytes(input),
      saltBytes,
      iterations,
      HashAlgorithmName.SHA256,
      hashSize);

    return (Convert.ToBase64String(hashBytes), Convert.ToBase64String(saltBytes));
  }

  public bool VerifyPbkdf2(string input, string hash, string salt, int iterations = 100_000, int hashSize = 32)
  {
    var saltBytes = Convert.FromBase64String(salt);
    var expectedHash = Convert.FromBase64String(hash);
    var actualHash = Rfc2898DeriveBytes.Pbkdf2(
      Encoding.UTF8.GetBytes(input),
      saltBytes,
      iterations,
      HashAlgorithmName.SHA256,
      hashSize);

    return CryptographicOperations.FixedTimeEquals(expectedHash, actualHash);
  }

  public string HashBcrypt(string input, int workFactor = 12) =>
    BCrypt.Net.BCrypt.HashPassword(input, workFactor);

  public bool VerifyBcrypt(string input, string hash) =>
    BCrypt.Net.BCrypt.Verify(input, hash);

  public string HashEmail(string email)
  {
    var saltedInput = $"{email.Trim().ToLowerInvariant()}{_pepper}";
    var (hash, salt) = HashPbkdf2(saltedInput, iterations: 150_000);
    return $"{hash}|{salt}";
  }

  public bool VerifyEmailHash(string email, string hash, string salt)
  {
    var saltedInput = $"{email.Trim().ToLowerInvariant()}{_pepper}";
    return VerifyPbkdf2(saltedInput, hash, salt, iterations: 150_000);
  }

  public (string Hash, string Key) CreateFileVerificationHash(byte[] fileContent)
  {
    var keyBytes = RandomNumberGenerator.GetBytes(32);
    var key = Convert.ToBase64String(keyBytes);

    using var hmac = new HMACSHA256(keyBytes);
    var hash = Convert.ToHexString(hmac.ComputeHash(fileContent));

    return (hash, key);
  }

  public bool VerifyFileIntegrity(byte[] fileContent, string expectedHash, string key)
  {
    var keyBytes = Convert.FromBase64String(key);
    using var hmac = new HMACSHA256(keyBytes);
    var actualHash = Convert.ToHexString(hmac.ComputeHash(fileContent));
    return CryptographicOperations.FixedTimeEquals(
      Convert.FromHexString(expectedHash),
      Convert.FromHexString(actualHash));
  }
}
