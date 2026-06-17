using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SecureFileTransfer.Controllers;

public class HomeController : Controller
{
  [AllowAnonymous]
  public IActionResult Index()
  {
    if (User.Identity?.IsAuthenticated == true)
    {
      return RedirectToAction("Index", "Files");
    }

    return RedirectToAction("Login", "Account");
  }

  [AllowAnonymous]
  public IActionResult Privacy() => View();
}
