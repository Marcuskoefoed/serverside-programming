using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace SecureFileTransfer.Models;

public class ApplicationUser : IdentityUser
{
    [MaxLength(10)]
    public override string? UserName { get; set; }

    public string EmailHash { get; set; } = string.Empty;

    public string EmailSalt { get; set; } = string.Empty;
}
