using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;
using SecureFileTransfer.Services;

namespace SecureFileTransfer.Tests;

public class FileStorageServiceTests
{
  [Fact]
  public void EnsureUserFolderExists_CreatesFolderUnderFilesRoot()
  {
    var environment = new Mock<IWebHostEnvironment>();
    environment.Setup(e => e.ContentRootPath).Returns(Path.GetTempPath());

    var service = new FileStorageService(environment.Object);
    service.EnsureFilesRootExists();
    service.EnsureUserFolderExists("testuser");

    Assert.True(Directory.Exists(service.GetUserFolderPath("testuser")));
  }
}
