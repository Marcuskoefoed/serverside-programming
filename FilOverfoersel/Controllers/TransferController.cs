using FilOverfoersel.Models.ViewModels;
using FilOverfoersel.Services;
using Microsoft.AspNetCore.Mvc;

namespace FilOverfoersel.Controllers;

public class TransferController : Controller
{
  private readonly SecureFileUploadClient _uploadClient;

  public TransferController(SecureFileUploadClient uploadClient)
  {
    _uploadClient = uploadClient;
  }

  [HttpGet]
  public IActionResult Index() => View(new TransferFileViewModel());

  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Index(TransferFileViewModel model, CancellationToken cancellationToken)
  {
    if (!ModelState.IsValid || model.File is null)
    {
      return View(model);
    }

    try
    {
      var result = await _uploadClient.SendEncryptedFileAsync(
        model.File,
        model.EncryptionMethod,
        cancellationToken);

      model.Result = new TransferResultViewModel
      {
        Success = result.Success,
        FileName = result.FileName,
        AuthenticationStatus = result.AuthenticationStatus,
        StoredForUser = result.StoredForUser,
        Message = result.Message,
        PublicKeyFingerprint = result.PublicKeyFingerprint,
        EncryptionMethod = result.EncryptionMethod
      };
    }
    catch (Exception ex)
    {
      model.Result = new TransferResultViewModel
      {
        Success = false,
        AuthenticationStatus = "Contaminated",
        Message = ex.Message
      };
    }

    return View(model);
  }
}
