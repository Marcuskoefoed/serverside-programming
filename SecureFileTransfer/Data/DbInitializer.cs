using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SecureFileTransfer.Models;
using SecureFileTransfer.Services;

namespace SecureFileTransfer.Data;

public static class DbInitializer
{
  public const string AdminRole = "Admin";
  public const string AdminUsername = "admin";
  public const string AdminPassword = "Admin123!";

  public static async Task InitializeAsync(IServiceProvider services)
  {
    using var scope = services.CreateScope();
    var provider = scope.ServiceProvider;

    var identityDb = provider.GetRequiredService<ApplicationDbContext>();
    var metadataDb = provider.GetRequiredService<FileMetadataDbContext>();
    var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
    var fileStorage = provider.GetRequiredService<IFileStorageService>();

    await identityDb.Database.MigrateAsync();
    await metadataDb.Database.MigrateAsync();

    fileStorage.EnsureFilesRootExists();

    if (!await roleManager.RoleExistsAsync(AdminRole))
    {
      await roleManager.CreateAsync(new IdentityRole(AdminRole));
    }

    var admin = await userManager.FindByNameAsync(AdminUsername);
    if (admin is null)
    {
      admin = new ApplicationUser
      {
        UserName = AdminUsername,
        EmailHash = "admin-placeholder",
        EmailSalt = "admin-placeholder",
        Email = "admin@local",
        EmailConfirmed = true,
        TwoFactorEnabled = false
      };

      var result = await userManager.CreateAsync(admin, AdminPassword);
      if (!result.Succeeded)
      {
        throw new InvalidOperationException(
          $"Failed to create admin user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
      }

      await userManager.AddToRoleAsync(admin, AdminRole);
      fileStorage.EnsureUserFolderExists(AdminUsername);
    }
  }
}
