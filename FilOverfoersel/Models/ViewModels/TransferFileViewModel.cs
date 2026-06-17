using System.ComponentModel.DataAnnotations;

namespace FilOverfoersel.Models.ViewModels;

public class TransferFileViewModel
{
  [Required]
  [Display(Name = "File")]
  public IFormFile? File { get; set; }

  [Required]
  [Display(Name = "Encryption method")]
  public string EncryptionMethod { get; set; } = "rsa-hybrid";

  public TransferResultViewModel? Result { get; set; }
}

public class TransferResultViewModel
{
  public bool Success { get; set; }

  public string? FileName { get; set; }

  public string? AuthenticationStatus { get; set; }

  public string? StoredForUser { get; set; }

  public string Message { get; set; } = string.Empty;

  public string? PublicKeyFingerprint { get; set; }

  public string? EncryptionMethod { get; set; }
}
