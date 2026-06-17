using System.ComponentModel.DataAnnotations;

namespace SecureFileTransfer.Models.ViewModels;

public class SetupTwoFactorViewModel
{
    public string SharedKey { get; set; } = string.Empty;

    public string AuthenticatorUri { get; set; } = string.Empty;

    [Required]
    [StringLength(7, MinimumLength = 6)]
    [Display(Name = "Verification code")]
    public string Code { get; set; } = string.Empty;
}
