using System.Security.Cryptography;

namespace FilOverfoersel.Services;

public class AesGcmHandler
{
  public byte[] EncryptFile(byte[] plaintext, string fileName, RSA recipientPublicKey)
  {
    var key = RandomNumberGenerator.GetBytes(32);
    var nonce = RandomNumberGenerator.GetBytes(AesGcm.NonceByteSizes.MaxSize);
    var ciphertext = new byte[plaintext.Length];
    var tag = new byte[AesGcm.TagByteSizes.MaxSize];

    using var aesGcm = new AesGcm(key, AesGcm.TagByteSizes.MaxSize);
    aesGcm.Encrypt(nonce, plaintext, ciphertext, tag);

    var encryptedKey = recipientPublicKey.Encrypt(key, RSAEncryptionPadding.OaepSHA256);

    return CryptoPackage.Pack(
      CryptoPackage.AesGcmMagic,
      fileName,
      encryptedKey,
      nonce,
      ciphertext,
      tag);
  }
}
