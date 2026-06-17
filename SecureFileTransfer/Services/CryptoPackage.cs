using System.Buffers.Binary;
using System.Text;

namespace SecureFileTransfer.Services;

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

  public static (string Magic, string FileName, byte[] EncryptedKey, byte[] IvOrNonce, byte[] Ciphertext, byte[]? Tag) Unpack(byte[] package)
  {
    using var stream = new MemoryStream(package);
    var magic = ReadString(stream);
    var fileName = Encoding.UTF8.GetString(ReadBytesWithLength(stream));
    var encryptedKey = ReadBytesWithLength(stream);
    var ivOrNonce = ReadBytesWithLength(stream);
    var ciphertext = ReadBytesWithLength(stream);
    byte[]? tag = stream.Position < stream.Length ? ReadBytesWithLength(stream) : null;

    return (magic, fileName, encryptedKey, ivOrNonce, ciphertext, tag);
  }

  private static void WriteString(Stream stream, string value)
  {
    var bytes = Encoding.UTF8.GetBytes(value);
    WriteBytesWithLength(stream, bytes);
  }

  private static string ReadString(Stream stream) =>
    Encoding.UTF8.GetString(ReadBytesWithLength(stream));

  private static void WriteBytesWithLength(Stream stream, byte[] data)
  {
    var lengthBytes = new byte[4];
    BinaryPrimitives.WriteInt32BigEndian(lengthBytes, data.Length);
    stream.Write(lengthBytes);
    stream.Write(data);
  }

  private static byte[] ReadBytesWithLength(Stream stream)
  {
    var lengthBytes = new byte[4];
    if (stream.Read(lengthBytes, 0, 4) != 4)
    {
      throw new InvalidDataException("Invalid encrypted package.");
    }

    var length = BinaryPrimitives.ReadInt32BigEndian(lengthBytes);
    var data = new byte[length];
    var read = stream.Read(data, 0, length);
    if (read != length)
    {
      throw new InvalidDataException("Invalid encrypted package.");
    }

    return data;
  }
}
