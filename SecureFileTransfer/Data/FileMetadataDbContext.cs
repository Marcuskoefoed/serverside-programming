using Microsoft.EntityFrameworkCore;
using SecureFileTransfer.Models;

namespace SecureFileTransfer.Data;

public class FileMetadataDbContext(DbContextOptions<FileMetadataDbContext> options) : DbContext(options)
{
  public DbSet<FileMetadata> FileMetadata => Set<FileMetadata>();
}
