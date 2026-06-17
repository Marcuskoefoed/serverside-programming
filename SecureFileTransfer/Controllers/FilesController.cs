using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SecureFileTransfer.Data;
using SecureFileTransfer.Models;
using SecureFileTransfer.Models.ViewModels;
using SecureFileTransfer.Services;

namespace SecureFileTransfer.Controllers;

[Authorize]
public class FilesController : Controller
{
  private readonly UserManager<ApplicationUser> _userManager;
  private readonly FileTransferService _fileTransferService;

  public FilesController(UserManager<ApplicationUser> userManager, FileTransferService fileTransferService)
  {
    _userManager = userManager;
    _fileTransferService = fileTransferService;
  }

  [HttpGet]
  public async Task<IActionResult> Index()
  {
    var user = await _userManager.GetUserAsync(User);
    if (user is null)
    {
      return Challenge();
    }

    if (await _userManager.IsInRoleAsync(user, DbInitializer.AdminRole))
    {
      return RedirectToAction(nameof(Upload));
    }

    var files = await _fileTransferService.GetUserFilesAsync(user.Id);
    return View(files);
  }

  [Authorize(Roles = DbInitializer.AdminRole)]
  [HttpGet]
  public async Task<IActionResult> Upload()
  {
    var admin = await _userManager.GetUserAsync(User);
    if (admin is null)
    {
      return Challenge();
    }

    var users = await GetNonAdminUsersAsync();
    var receivedFiles = await _fileTransferService.GetUserFilesAsync(admin.Id);

    return View(new AdminFilesViewModel
    {
      Upload = new UploadFileViewModel { Users = users },
      ReceivedFiles = receivedFiles
    });
  }

  [Authorize(Roles = DbInitializer.AdminRole)]
  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Upload(AdminFilesViewModel model)
  {
    var admin = await _userManager.GetUserAsync(User);
    if (admin is null)
    {
      return Challenge();
    }

    model.Upload.Users = await GetNonAdminUsersAsync();
    var receivedFiles = await _fileTransferService.GetUserFilesAsync(admin.Id);

    if (!ModelState.IsValid || model.Upload.File is null)
    {
      model.ReceivedFiles = receivedFiles;
      return View(model);
    }

    var targetUser = await _userManager.FindByNameAsync(model.Upload.TargetUsername);
    if (targetUser is null)
    {
      ModelState.AddModelError($"{nameof(model.Upload)}.{nameof(model.Upload.TargetUsername)}", "Selected user was not found.");
      model.ReceivedFiles = receivedFiles;
      return View(model);
    }

    await _fileTransferService.UploadFileAsync(targetUser.Id, targetUser.UserName!, model.Upload.File);
    TempData["Message"] = $"File '{model.Upload.File.FileName}' uploaded to {targetUser.UserName}.";
    return RedirectToAction(nameof(Upload));
  }

  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Download(int id)
  {
    var user = await _userManager.GetUserAsync(User);
    if (user is null)
    {
      return Challenge();
    }

    try
    {
      var (content, result) = await _fileTransferService.DownloadAndVerifyAsync(
        user.Id,
        user.UserName!,
        id);

      var token = Guid.NewGuid().ToString("N");
      var tempPath = Path.Combine(Path.GetTempPath(), $"sft-{token}-{result.FileName}");
      await System.IO.File.WriteAllBytesAsync(tempPath, content);

      TempData["DownloadToken"] = token;
      TempData["DownloadTempPath"] = tempPath;
      TempData["DownloadFileName"] = result.FileName;
      TempData["DownloadResult"] = result.IntegrityStatus;
      TempData["IsContaminated"] = result.IsContaminated;

      return RedirectToAction(nameof(DownloadResult));
    }
    catch (FileNotFoundException)
    {
      return NotFound();
    }
  }

  [HttpGet]
  public IActionResult DownloadResult()
  {
    if (TempData["DownloadResult"] is null)
    {
      return RedirectToAction(nameof(Index));
    }

    TempData.Keep("DownloadToken");
    TempData.Keep("DownloadTempPath");
    TempData.Keep("DownloadFileName");

    return View(new DownloadResultViewModel
    {
      FileName = TempData["DownloadFileName"]?.ToString() ?? string.Empty,
      IntegrityStatus = TempData["DownloadResult"]?.ToString() ?? string.Empty,
      IsContaminated = TempData["IsContaminated"] is true
    });
  }

  [HttpGet]
  public IActionResult GetVerifiedFile()
  {
    var tempPath = TempData["DownloadTempPath"]?.ToString();
    var fileName = TempData["DownloadFileName"]?.ToString();

    if (string.IsNullOrEmpty(tempPath) || string.IsNullOrEmpty(fileName) || !System.IO.File.Exists(tempPath))
    {
      return RedirectToAction(nameof(Index));
    }

    var bytes = System.IO.File.ReadAllBytes(tempPath);
    System.IO.File.Delete(tempPath);

    return File(bytes, "application/octet-stream", fileName);
  }

  private async Task<List<SelectListItem>> GetNonAdminUsersAsync()
  {
    var allUsers = _userManager.Users.OrderBy(u => u.UserName).ToList();
    var items = new List<SelectListItem>();

    foreach (var user in allUsers)
    {
      if (await _userManager.IsInRoleAsync(user, DbInitializer.AdminRole))
      {
        continue;
      }

      items.Add(new SelectListItem(user.UserName, user.UserName));
    }

    return items;
  }
}
