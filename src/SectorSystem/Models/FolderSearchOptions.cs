namespace SectorSystem.Models;

public enum SearchItemKind { Any, Files, Folders }

public sealed record FolderSearchOptions(
    SearchItemKind Kind = SearchItemKind.Any,
    string Extension = "",
    bool IncludeSubfolders = true,
    DateOnly? ModifiedFrom = null,
    DateOnly? ModifiedThrough = null,
    long? MinimumBytes = null,
    long? MaximumBytes = null)
{
    public string NormalizedExtension => Kind == SearchItemKind.Folders ? "" : Extension.Trim().TrimStart('.');
    public bool HasModifiedFilter => ModifiedFrom.HasValue || ModifiedThrough.HasValue;
    public bool HasSizeFilter => Kind != SearchItemKind.Folders && (MinimumBytes.HasValue || MaximumBytes.HasValue);
    public bool HasItemFilter => Kind != SearchItemKind.Any || NormalizedExtension.Length != 0 || HasModifiedFilter || HasSizeFilter;
}
