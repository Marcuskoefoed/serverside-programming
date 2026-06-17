using System.ComponentModel.DataAnnotations;

namespace SecureFileTransfer.Models.ViewModels;

public class TwoFactorViewModel
{
    [Required]
    [StringLength(7, MinimumLength = 6)]
    [Display(Name = "Authenticator code")]
    public string Code { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }

    public bool RememberMachine { get; set; }
}
