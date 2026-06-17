using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SecureFileTransfer.Models.ViewModels;

public class UploadFileViewModel
{
    [Required]
    [Display(Name = "Select user")]
    public string TargetUsername { get; set; } = string.Empty;

    [Required]
    [Display(Name = "File")]
    public IFormFile? File { get; set; }

    public List<SelectListItem> Users { get; set; } = [];
}
