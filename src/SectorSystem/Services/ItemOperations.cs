namespace SectorSystem.Services;
public static class ItemOperations
{
    public static string Rename(string source, string name)
    {
        var leaf = name.Trim();
        if (leaf.Length == 0 || leaf is "." or ".." || leaf.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || leaf.Contains('/') || leaf.Contains('\\')) throw new ArgumentException("Enter a valid file name, without a folder path.");
        source = Path.GetFullPath(source);
        var target = Path.Combine(Path.GetDirectoryName(source) ?? throw new ArgumentException("A drive root cannot be renamed here."), leaf);
        if (source == target) return source;
        if (Directory.Exists(source)) Directory.Move(source, target);
        else File.Move(source, target); // Never overwrite an existing destination.
        return target;
    }
}
