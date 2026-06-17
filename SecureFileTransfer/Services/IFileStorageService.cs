namespace SecureFileTransfer.Services;

public interface IFileStorageService
{
  string FilesRootPath { get; }

  void EnsureFilesRootExists();

  string GetUserFolderPath(string username);

  void EnsureUserFolderExists(string username);

  Task SaveFileAsync(string username, string fileName, Stream content);

  Task<byte[]> ReadFileAsync(string username, string fileName);

  void DeleteFile(string username, string fileName);

  IReadOnlyList<string> ListUserFiles(string username);
}
