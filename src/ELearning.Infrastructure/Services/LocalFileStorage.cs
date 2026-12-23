using ELearning.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace ELearning.Infrastructure.Services;

/// <summary>Lưu file trên đĩa cục bộ. Có thể thay bằng Azure Blob / S3 mà không đụng tới Application.</summary>
public class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IConfiguration config, IHostEnvironment env)
    {
        var configured = config["Storage:RootPath"] ?? "uploads";
        _root = Path.IsPathRooted(configured) ? configured : Path.Combine(env.ContentRootPath, configured);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default)
    {
        var name = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        try
        {
            await using var target = new FileStream(PathOf(name), FileMode.CreateNew, FileAccess.Write, FileShare.None,
                bufferSize: 81920, useAsync: true);
            await content.CopyToAsync(target, ct);
            return name;
        }
        catch
        {
            Delete(name); // upload bị ngắt giữa chừng: không để lại file dở dang
            throw;
        }
    }

    public Stream Open(string storedFileName)
    {
        var path = PathOf(storedFileName);
        if (!File.Exists(path)) throw new FileNotFoundException("File không còn tồn tại trên máy chủ.");
        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
    }

    public void Delete(string storedFileName)
    {
        var path = PathOf(storedFileName);
        if (File.Exists(path)) File.Delete(path);
    }

    // Path.GetFileName chặn path traversal (../..)
    private string PathOf(string storedFileName) => Path.Combine(_root, Path.GetFileName(storedFileName));
}
