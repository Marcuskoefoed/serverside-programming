using System.Buffers.Binary;
using System.Text;

namespace FilOverfoersel.Services;

public static class CryptoPackage
{
  public const string AesCbcMagic = "SFT1";
  public const string AesGcmMagic = "SFT2";

  public static byte[] Pack(string magic, string fileName, byte[] encryptedKey, byte[] ivOrNonce, byte[] ciphertext, byte[]? tag)
  {
    var fileNameBytes = Encoding.UTF8.GetBytes(fileName);

    using var stream = new MemoryStream();
    WriteString(stream, magic);
    WriteBytesWithLength(stream, fileNameBytes);
    WriteBytesWithLength(stream, encryptedKey);
    WriteBytesWithLength(stream, ivOrNonce);
    WriteBytesWithLength(stream, ciphertext);

    if (tag is not null)
    {
      WriteBytesWithLength(stream, tag);
    }

    return stream.ToArray();
  }

  private static void WriteString(Stream stream, string value)
  {
    var bytes = Encoding.UTF8.GetBytes(value);
    WriteBytesWithLength(stream, bytes);
  }

  private static void WriteBytesWithLength(Stream stream, byte[] data)
  {
    var lengthBytes = new byte[4];
    BinaryPrimitives.WriteInt32BigEndian(lengthBytes, data.Length);
    stream.Write(lengthBytes);
    stream.Write(data);
  }
}
