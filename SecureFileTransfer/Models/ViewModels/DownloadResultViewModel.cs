namespace SecureFileTransfer.Models.ViewModels;

public class DownloadResultViewModel
{
    public string FileName { get; set; } = string.Empty;

    public string IntegrityStatus { get; set; } = string.Empty;

    public bool IsContaminated { get; set; }
}
