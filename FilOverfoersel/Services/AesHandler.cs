using System.Security.Cryptography;

namespace FilOverfoersel.Services;

public class AesHandler
{
  public byte[] EncryptFile(byte[] plaintext, string fileName, RSA recipientPublicKey)
  {
    using var aes = Aes.Create();
    aes.KeySize = 256;
    aes.GenerateKey();
    aes.GenerateIV();

    using var encryptor = aes.CreateEncryptor();
    var ciphertext = encryptor.TransformFinalBlock(plaintext, 0, plaintext.Length);
    var encryptedKey = recipientPublicKey.Encrypt(aes.Key, RSAEncryptionPadding.OaepSHA256);

    return CryptoPackage.Pack(
      CryptoPackage.AesCbcMagic,
      fileName,
      encryptedKey,
      aes.IV,
      ciphertext,
      tag: null);
  }
}
