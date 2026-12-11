namespace SectorSystem.Models;

public enum SearchItemKind { Any, Files, Folders }

public sealed record FolderSearchOptions(
    SearchItemKind Kind = SearchItemKind.Any,
    string Extension = "",
    bool IncludeSubfolders = true)
{
    public string NormalizedExtension => Kind == SearchItemKind.Folders ? "" : Extension.Trim().TrimStart('.');
    public bool HasItemFilter => Kind != SearchItemKind.Any || NormalizedExtension.Length != 0;
}
