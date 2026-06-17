namespace SecureFileTransfer.Services;

public class FileStorageService : IFileStorageService
{
  public string FilesRootPath { get; }

  public FileStorageService(IWebHostEnvironment environment)
  {
    FilesRootPath = Path.Combine(environment.ContentRootPath, "Files");
  }

  public void EnsureFilesRootExists() => Directory.CreateDirectory(FilesRootPath);

  public string GetUserFolderPath(string username) =>
    Path.Combine(FilesRootPath, username);

  public void EnsureUserFolderExists(string username) =>
    Directory.CreateDirectory(GetUserFolderPath(username));

  public async Task SaveFileAsync(string username, string fileName, Stream content)
  {
    EnsureUserFolderExists(username);
    var path = Path.Combine(GetUserFolderPath(username), fileName);

    await using var fileStream = new FileStream(path, FileMode.Create, FileAccess.Write);
    await content.CopyToAsync(fileStream);
  }

  public async Task<byte[]> ReadFileAsync(string username, string fileName)
  {
    var path = Path.Combine(GetUserFolderPath(username), fileName);
    return await File.ReadAllBytesAsync(path);
  }

  public void DeleteFile(string username, string fileName)
  {
    var path = Path.Combine(GetUserFolderPath(username), fileName);
    if (File.Exists(path))
    {
      File.Delete(path);
    }
  }

  public IReadOnlyList<string> ListUserFiles(string username)
  {
    var folder = GetUserFolderPath(username);
    if (!Directory.Exists(folder))
    {
      return [];
    }

    return Directory.GetFiles(folder)
      .Select(Path.GetFileName)
      .Where(name => !string.IsNullOrEmpty(name))
      .Cast<string>()
      .OrderBy(name => name)
      .ToList();
  }
}
