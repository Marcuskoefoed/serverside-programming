using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SecureFileTransfer.Models;
using SecureFileTransfer.Models.ViewModels;
using SecureFileTransfer.Services;

namespace SecureFileTransfer.Controllers;

public class AccountController : Controller
{
  private readonly UserManager<ApplicationUser> _userManager;
  private readonly SignInManager<ApplicationUser> _signInManager;
  private readonly IHashingService _hashingService;
  private readonly IFileStorageService _fileStorage;
  private readonly IConfiguration _configuration;

  public AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IHashingService hashingService,
    IFileStorageService fileStorage,
    IConfiguration configuration)
  {
    _userManager = userManager;
    _signInManager = signInManager;
    _hashingService = hashingService;
    _fileStorage = fileStorage;
    _configuration = configuration;
  }

  [HttpGet]
  public IActionResult Register() => View();

  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Register(RegisterViewModel model)
  {
    if (!ModelState.IsValid)
    {
      return View(model);
    }

    var pepper = _configuration["HASHING_PEPPER"]
                 ?? Environment.GetEnvironmentVariable("HASHING_PEPPER")
                 ?? string.Empty;
    var (emailHash, emailSalt) = _hashingService.HashPbkdf2(
      $"{model.Email.Trim().ToLowerInvariant()}{pepper}",
      iterations: 150_000);

    var user = new ApplicationUser
    {
      UserName = model.Username,
      EmailHash = emailHash,
      EmailSalt = emailSalt,
      Email = $"{model.Username}@hashed.local",
      EmailConfirmed = true
    };

    var result = await _userManager.CreateAsync(user, model.Password);
    if (!result.Succeeded)
    {
      foreach (var error in result.Errors)
      {
        ModelState.AddModelError(string.Empty, error.Description);
      }

      return View(model);
    }

    _fileStorage.EnsureUserFolderExists(model.Username);
    TempData["PendingTwoFactorUserId"] = user.Id;
    return RedirectToAction(nameof(SetupTwoFactor));
  }

  [HttpGet]
  public async Task<IActionResult> SetupTwoFactor()
  {
    var userId = TempData["PendingTwoFactorUserId"]?.ToString();
    if (string.IsNullOrEmpty(userId))
    {
      return RedirectToAction(nameof(Login));
    }

    TempData.Keep("PendingTwoFactorUserId");

    var user = await _userManager.FindByIdAsync(userId);
    if (user is null)
    {
      return RedirectToAction(nameof(Login));
    }

    await _userManager.ResetAuthenticatorKeyAsync(user);
    var key = await _userManager.GetAuthenticatorKeyAsync(user) ?? string.Empty;

    var model = new SetupTwoFactorViewModel
    {
      SharedKey = FormatKey(key),
      AuthenticatorUri = GenerateQrCodeUri(user.UserName!, key)
    };

    return View(model);
  }

  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> SetupTwoFactor(SetupTwoFactorViewModel model)
  {
    var userId = TempData["PendingTwoFactorUserId"]?.ToString();
    if (string.IsNullOrEmpty(userId))
    {
      return RedirectToAction(nameof(Login));
    }

    if (!ModelState.IsValid)
    {
      TempData.Keep("PendingTwoFactorUserId");
      return View(model);
    }

    var user = await _userManager.FindByIdAsync(userId);
    if (user is null)
    {
      return RedirectToAction(nameof(Login));
    }

    var isValid = await _userManager.VerifyTwoFactorTokenAsync(
      user,
      _userManager.Options.Tokens.AuthenticatorTokenProvider,
      model.Code.Replace(" ", string.Empty));

    if (!isValid)
    {
      ModelState.AddModelError(string.Empty, "Invalid verification code.");
      TempData.Keep("PendingTwoFactorUserId");
      var key = await _userManager.GetAuthenticatorKeyAsync(user);
      model.SharedKey = FormatKey(key!);
      model.AuthenticatorUri = GenerateQrCodeUri(user.UserName!, key!);
      return View(model);
    }

    await _userManager.SetTwoFactorEnabledAsync(user, true);
    TempData["Message"] = "Registration complete. Please log in with your authenticator app.";
    return RedirectToAction(nameof(Login));
  }

  [HttpGet]
  public IActionResult Login(string? returnUrl = null) =>
    View(new LoginViewModel { ReturnUrl = returnUrl });

  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Login(LoginViewModel model)
  {
    if (!ModelState.IsValid)
    {
      return View(model);
    }

    var result = await _signInManager.PasswordSignInAsync(
      model.Username,
      model.Password,
      isPersistent: false,
      lockoutOnFailure: false);

    if (result.RequiresTwoFactor)
    {
      TempData["ReturnUrl"] = model.ReturnUrl;
      return RedirectToAction(nameof(TwoFactorLogin));
    }

    if (result.Succeeded)
    {
      return RedirectToLocal(model.ReturnUrl);
    }

    ModelState.AddModelError(string.Empty, "Invalid login attempt.");
    return View(model);
  }

  [HttpGet]
  public IActionResult TwoFactorLogin()
  {
    return View(new TwoFactorViewModel
    {
      ReturnUrl = TempData["ReturnUrl"]?.ToString()
    });
  }

  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> TwoFactorLogin(TwoFactorViewModel model)
  {
    if (!ModelState.IsValid)
    {
      return View(model);
    }

    var code = model.Code.Replace(" ", string.Empty);
    var result = await _signInManager.TwoFactorAuthenticatorSignInAsync(
      code,
      model.RememberMachine,
      rememberClient: false);

    if (result.Succeeded)
    {
      return RedirectToLocal(model.ReturnUrl);
    }

    ModelState.AddModelError(string.Empty, "Invalid authenticator code.");
    return View(model);
  }

  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Logout()
  {
    await _signInManager.SignOutAsync();
    return RedirectToAction("Index", "Home");
  }

  private IActionResult RedirectToLocal(string? returnUrl)
  {
    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
    {
      return Redirect(returnUrl);
    }

    return RedirectToAction("Index", "Home");
  }

  private static string FormatKey(string key) =>
    string.Join(" ", Enumerable.Range(0, key.Length / 4 + (key.Length % 4 == 0 ? 0 : 1))
      .Select(i => key.Substring(i * 4, Math.Min(4, key.Length - i * 4))));

  private static string GenerateQrCodeUri(string username, string key) =>
    $"otpauth://totp/SecureFileTransfer:{username}?secret={key}&issuer=SecureFileTransfer&digits=6";
}
