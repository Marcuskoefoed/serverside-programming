namespace SecureFileTransfer.Services;

public interface IHashingService
{
  string HashSha2(string input, string algorithm = "SHA256");

  string HashHmac(string input, string key, string algorithm = "SHA256");

  (string Hash, string Salt) HashPbkdf2(string input, int iterations = 100_000, int saltSize = 16, int hashSize = 32);

  bool VerifyPbkdf2(string input, string hash, string salt, int iterations = 100_000, int hashSize = 32);

  string HashBcrypt(string input, int workFactor = 12);

  bool VerifyBcrypt(string input, string hash);

  string HashEmail(string email);

  bool VerifyEmailHash(string email, string hash, string salt);

  (string Hash, string Key) CreateFileVerificationHash(byte[] fileContent);

  bool VerifyFileIntegrity(byte[] fileContent, string expectedHash, string key);
}
