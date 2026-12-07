using System.Text.RegularExpressions;
using ClaimsWorkbench.Api.Services;

namespace ClaimsWorkbench.Api.Infrastructure.Storage;

/// <summary>
/// <see cref="IFileStorage"/> on the local disk, under <c>FileStorage:RootPath</c> (relative paths are
/// resolved against the content root; the folder is git-ignored). Stored names must be 32 hex characters
/// (a GUID in "N" format), so a name can never contain a path.
/// </summary>
public sealed partial class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configured = configuration["FileStorage:RootPath"] ?? "storage/documents";
        _root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, configured));
        Directory.CreateDirectory(_root);
    }

    public async Task SaveAsync(string storedName, Stream content, CancellationToken ct)
    {
        await using var file = new FileStream(PathFor(storedName), FileMode.CreateNew, FileAccess.Write, FileShare.None,
            bufferSize: 81920, useAsync: true);
        await content.CopyToAsync(file, ct);
    }

    public Stream? OpenRead(string storedName)
    {
        var path = PathFor(storedName);
        return File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true)
            : null;
    }

    public void Delete(string storedName)
    {
        var path = PathFor(storedName);
        if (File.Exists(path)) File.Delete(path);
    }

    /// <summary>Defence in depth: only generated names are accepted, so no path traversal is possible.</summary>
    private string PathFor(string storedName) =>
        StoredNameFormat().IsMatch(storedName)
            ? Path.Combine(_root, storedName)
            : throw new ArgumentException("Invalid stored file name.", nameof(storedName));

    [GeneratedRegex("^[0-9a-f]{32}$")]
    private static partial Regex StoredNameFormat();
}
