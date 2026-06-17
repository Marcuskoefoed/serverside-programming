using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace SecureFileTransfer.Services;

public class RsaHandler
{
  private readonly RSA _rsa;
  private readonly string _publicKeyFingerprint;

  public RsaHandler(IDataProtectionProvider dataProtection, IWebHostEnvironment environment)
  {
    var protector = dataProtection.CreateProtector("SecureFileTransfer.RsaPrivateKey.v1");
    var keyDirectory = Path.Combine(environment.ContentRootPath, "App_Data");
    Directory.CreateDirectory(keyDirectory);
    var keyPath = Path.Combine(keyDirectory, "rsa-private.key");

    if (File.Exists(keyPath))
    {
      var protectedKey = File.ReadAllBytes(keyPath);
      var privateKey = protector.Unprotect(protectedKey);
      _rsa = RSA.Create();
      _rsa.ImportPkcs8PrivateKey(privateKey, out _);
    }
    else
    {
      _rsa = RSA.Create(4096);
      var privateKey = _rsa.ExportPkcs8PrivateKey();
      File.WriteAllBytes(keyPath, protector.Protect(privateKey));
    }

    var publicKeySpki = _rsa.ExportSubjectPublicKeyInfo();
    _publicKeyFingerprint = Convert.ToHexString(SHA256.HashData(publicKeySpki));
  }

  public string PublicKeyFormat => "SPKI";

  public string EncryptionPadding => "RSA-OAEP-SHA256";

  public string PublicKeyFingerprint => _publicKeyFingerprint;

  public string ExportPublicKeySpkiBase64() =>
    Convert.ToBase64String(_rsa.ExportSubjectPublicKeyInfo());

  public RSA GetPublicKey()
  {
    var publicKey = RSA.Create();
    publicKey.ImportSubjectPublicKeyInfo(_rsa.ExportSubjectPublicKeyInfo(), out _);
    return publicKey;
  }

  public byte[] DecryptKey(byte[] encryptedKey) =>
    _rsa.Decrypt(encryptedKey, RSAEncryptionPadding.OaepSHA256);

  public (byte[] Plaintext, string FileName) DecryptAesCbcPackage(byte[] package)
  {
    var (magic, fileName, encryptedKey, iv, ciphertext, _) = CryptoPackage.Unpack(package);
    if (magic != CryptoPackage.AesCbcMagic)
    {
      throw new InvalidDataException("Unexpected package type for AES-CBC hybrid decryption.");
    }

    var aesKey = DecryptKey(encryptedKey);

    using var aes = Aes.Create();
    aes.Key = aesKey;
    aes.IV = iv;
    aes.Mode = CipherMode.CBC;
    aes.Padding = PaddingMode.PKCS7;

    using var decryptor = aes.CreateDecryptor();
    var plaintext = decryptor.TransformFinalBlock(ciphertext, 0, ciphertext.Length);
    return (plaintext, fileName);
  }

  public (byte[] Plaintext, string FileName) DecryptAesGcmPackage(byte[] package)
  {
    var (magic, fileName, encryptedKey, nonce, ciphertext, tag) = CryptoPackage.Unpack(package);
    if (magic != CryptoPackage.AesGcmMagic || tag is null)
    {
      throw new InvalidDataException("Unexpected package type for AES-GCM hybrid decryption.");
    }

    var aesKey = DecryptKey(encryptedKey);
    var plaintext = new byte[ciphertext.Length];

    using var aesGcm = new AesGcm(aesKey, AesGcm.TagByteSizes.MaxSize);
    aesGcm.Decrypt(nonce, ciphertext, tag, plaintext);

    return (plaintext, fileName);
  }

  public bool TryDecryptAesGcmPackage(byte[] package, out byte[]? plaintext, out string? fileName)
  {
    plaintext = null;
    fileName = null;

    try
    {
      (plaintext, fileName) = DecryptAesGcmPackage(package);
      return true;
    }
    catch (CryptographicException)
    {
      return false;
    }
  }
}
