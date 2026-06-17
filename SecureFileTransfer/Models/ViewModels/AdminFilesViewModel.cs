using SecureFileTransfer.Models;

namespace SecureFileTransfer.Models.ViewModels;

public class AdminFilesViewModel
{
  public UploadFileViewModel Upload { get; set; } = new();

  public List<FileMetadata> ReceivedFiles { get; set; } = [];
}
