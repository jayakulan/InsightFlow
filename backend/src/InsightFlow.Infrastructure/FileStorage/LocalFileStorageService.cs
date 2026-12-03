using System.Text.RegularExpressions;
using InsightFlow.Application.Interfaces;
using Microsoft.Extensions.Hosting;

namespace InsightFlow.Infrastructure.FileStorage;

public sealed partial class LocalFileStorageService(IHostEnvironment hostEnvironment) : IFileStorageService
{
    private readonly string _rootDirectory = Path.GetFullPath(
        Path.Combine(hostEnvironment.ContentRootPath, "App_Data", "uploads"));

    public async Task<string> SaveAsync(
        Guid workspaceId,
        Guid datasetId,
        string originalFileName,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var workspaceDir = Path.Combine(_rootDirectory, workspaceId.ToString("N"));
        Directory.CreateDirectory(workspaceDir);

        var safeName = SanitizeFileName(Path.GetFileName(originalFileName));
        var fileName = $"{datasetId:N}_{safeName}";
        var fullPath = Path.GetFullPath(Path.Combine(workspaceDir, fileName));

        if (!fullPath.StartsWith(_rootDirectory, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Invalid file storage path.");
        }

        await using var fileStream = new FileStream(
            fullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        await content.CopyToAsync(fileStream, cancellationToken);
        return Path.Combine(workspaceId.ToString("N"), fileName);
    }

    public async Task<string> SaveBytesAsync(
        Guid workspaceId,
        string subFolder,
        string fileName,
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        var safeFolder = SanitizeFileName(subFolder);
        var dir = Path.Combine(_rootDirectory, workspaceId.ToString("N"), safeFolder);
        Directory.CreateDirectory(dir);

        var safeName = SanitizeFileName(Path.GetFileName(fileName));
        var fullPath = Path.GetFullPath(Path.Combine(dir, safeName));
        if (!fullPath.StartsWith(_rootDirectory, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Invalid file storage path.");
        }

        await File.WriteAllBytesAsync(fullPath, content, cancellationToken);
        return Path.Combine(workspaceId.ToString("N"), safeFolder, safeName);
    }

    public async Task<byte[]> ReadBytesAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_rootDirectory, storageKey));
        if (!fullPath.StartsWith(_rootDirectory, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
        {
            throw new FileNotFoundException("Stored file was not found.", storageKey);
        }

        return await File.ReadAllBytesAsync(fullPath, cancellationToken);
    }

    public Task DeleteIfExistsAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
        {
            return Task.CompletedTask;
        }

        var fullPath = Path.GetFullPath(Path.Combine(_rootDirectory, storageKey));
        if (fullPath.StartsWith(_rootDirectory, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private static string SanitizeFileName(string name)
    {
        var cleaned = InvalidCharRegex().Replace(name, "_");
        return string.IsNullOrWhiteSpace(cleaned) ? "dataset.bin" : cleaned;
    }

    [GeneratedRegex("[^a-zA-Z0-9._-]+")]
    private static partial Regex InvalidCharRegex();
}
