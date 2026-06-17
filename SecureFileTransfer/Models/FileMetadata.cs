namespace SecureFileTransfer.Models;

public class FileMetadata
{
    public int Id { get; set; }

    public string TargetUserId { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string FileType { get; set; } = string.Empty;

    public string VerificationHash { get; set; } = string.Empty;

    public string VerificationKey { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
