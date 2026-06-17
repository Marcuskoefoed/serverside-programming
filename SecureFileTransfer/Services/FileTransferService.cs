using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SecureFileTransfer.Data;
using SecureFileTransfer.Models;
using SecureFileTransfer.Models.ViewModels;

namespace SecureFileTransfer.Services;

public class FileTransferService
{
  private readonly FileMetadataDbContext _metadataDb;
  private readonly IFileStorageService _fileStorage;
  private readonly IHashingService _hashingService;
  private readonly UserManager<ApplicationUser> _userManager;

  public FileTransferService(
    FileMetadataDbContext metadataDb,
    IFileStorageService fileStorage,
    IHashingService hashingService,
    UserManager<ApplicationUser> userManager)
  {
    _metadataDb = metadataDb;
    _fileStorage = fileStorage;
    _hashingService = hashingService;
    _userManager = userManager;
  }

  public async Task UploadFileAsync(string targetUserId, string targetUsername, IFormFile file)
  {
    await using var stream = file.OpenReadStream();
    using var memory = new MemoryStream();
    await stream.CopyToAsync(memory);
    await StoreFileAsync(targetUserId, targetUsername, file.FileName, file.ContentType, memory.ToArray());
  }

  public async Task StoreFileAsync(
    string targetUserId,
    string targetUsername,
    string fileName,
    string? contentType,
    byte[] content)
  {
    var (hash, key) = _hashingService.CreateFileVerificationHash(content);

    await _fileStorage.SaveFileAsync(targetUsername, fileName, new MemoryStream(content));

    _metadataDb.FileMetadata.Add(new FileMetadata
    {
      TargetUserId = targetUserId,
      FileName = fileName,
      FileType = contentType ?? "application/octet-stream",
      VerificationHash = hash,
      VerificationKey = key,
      UploadedAt = DateTime.UtcNow
    });

    await _metadataDb.SaveChangesAsync();
  }

  public async Task<List<FileMetadata>> GetUserFilesAsync(string userId) =>
    await _metadataDb.FileMetadata
      .Where(f => f.TargetUserId == userId)
      .OrderByDescending(f => f.UploadedAt)
      .ToListAsync();

  public async Task<(byte[] Content, DownloadResultViewModel Result)> DownloadAndVerifyAsync(
    string userId,
    string username,
    int fileId)
  {
    var metadata = await _metadataDb.FileMetadata
      .FirstOrDefaultAsync(f => f.Id == fileId && f.TargetUserId == userId)
      ?? throw new FileNotFoundException("File not found.");

    var content = await _fileStorage.ReadFileAsync(username, metadata.FileName);
    var isContaminated = !_hashingService.VerifyFileIntegrity(
      content,
      metadata.VerificationHash,
      metadata.VerificationKey);

    var result = new DownloadResultViewModel
    {
      FileName = metadata.FileName,
      IntegrityStatus = isContaminated ? "Contaminated" : "No contamination detected",
      IsContaminated = isContaminated
    };

    _fileStorage.DeleteFile(username, metadata.FileName);
    _metadataDb.FileMetadata.Remove(metadata);
    await _metadataDb.SaveChangesAsync();

    return (content, result);
  }

  public async Task ReceiveExternalFileAsync(string fileName, byte[] content)
  {
    var admin = await _userManager.FindByNameAsync(DbInitializer.AdminUsername)
      ?? throw new InvalidOperationException("Default admin user was not found.");

    await StoreFileAsync(admin.Id, admin.UserName!, fileName, "application/octet-stream", content);
  }
}
