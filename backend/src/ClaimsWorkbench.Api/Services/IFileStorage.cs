namespace ClaimsWorkbench.Api.Services;

/// <summary>
/// Outside system: where document bytes live (CLAUDE.md §4). The local-disk adapter is
/// <c>Infrastructure/Storage/LocalFileStorage</c>; a blob store would be a drop-in replacement.
/// Files are addressed only by a generated name, never the user's file name (CLAUDE.md §8).
/// </summary>
public interface IFileStorage
{
    Task SaveAsync(string storedName, Stream content, CancellationToken ct);

    /// <summary>The file's content, or null if it doesn't exist.</summary>
    Stream? OpenRead(string storedName);

    /// <summary>Removes the file if it exists (used to clean up when saving the metadata fails).</summary>
    void Delete(string storedName);
}
