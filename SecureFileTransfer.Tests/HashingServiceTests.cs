using Microsoft.Extensions.Configuration;
using SecureFileTransfer.Services;

namespace SecureFileTransfer.Tests;

public class HashingServiceTests
{
  private static HashingService CreateService(string pepper = "test-pepper-value")
  {
    var config = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["HASHING_PEPPER"] = pepper
      })
      .Build();

    return new HashingService(config);
  }

  [Fact]
  public void HashSha2_ReturnsDeterministicHash()
  {
    var service = CreateService();
    var hash1 = service.HashSha2("hello");
    var hash2 = service.HashSha2("hello");

    Assert.Equal(hash1, hash2);
    Assert.NotEqual(service.HashSha2("world"), hash1);
  }

  [Fact]
  public void HashHmac_RequiresKey()
  {
    var service = CreateService();
    var hash = service.HashHmac("data", "secret-key");

    Assert.False(string.IsNullOrWhiteSpace(hash));
    Assert.NotEqual(service.HashHmac("data", "other-key"), hash);
  }

  [Fact]
  public void HashPbkdf2_ProducesUniqueSalts()
  {
    var service = CreateService();
    var first = service.HashPbkdf2("password");
    var second = service.HashPbkdf2("password");

    Assert.NotEqual(first.Salt, second.Salt);
    Assert.True(service.VerifyPbkdf2("password", first.Hash, first.Salt, iterations: 100_000));
  }

  [Fact]
  public void HashBcrypt_CanBeVerified()
  {
    var service = CreateService();
    var hash = service.HashBcrypt("password");

    Assert.True(service.VerifyBcrypt("password", hash));
    Assert.False(service.VerifyBcrypt("wrong", hash));
  }

  [Fact]
  public void VerifyFileIntegrity_DetectsTampering()
  {
    var service = CreateService();
    var content = "sensitive file content"u8.ToArray();
    var (hash, key) = service.CreateFileVerificationHash(content);

    Assert.True(service.VerifyFileIntegrity(content, hash, key));

    content[0] ^= 0xFF;
    Assert.False(service.VerifyFileIntegrity(content, hash, key));
  }
}
