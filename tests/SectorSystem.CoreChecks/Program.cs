using SectorSystem.Models;
using SectorSystem.Services;
using SectorSystem.ViewModels;
var root = Path.Combine(Path.GetTempPath(), "SectorSystem-check-" + Guid.NewGuid());
Directory.CreateDirectory(Path.Combine(root, "one"));
Directory.CreateDirectory(Path.Combine(root, "two"));
File.WriteAllText(Path.Combine(root, "one", "sample.txt"), "test");
try
{
    var tabA = new TabViewModel();
    var tabB = new TabViewModel();
    await tabA.Left.NavigateAsync(Path.Combine(root, "one"));
    await tabA.Right.NavigateAsync(Path.Combine(root, "two"));
    await tabB.Left.NavigateAsync(root);
    Check(tabA.Left.Entries.Single().Name == "sample.txt", "left pane listing");
    Check(tabA.Right.Entries.Count == 0, "right pane independence");
    Check(tabB.Left.Entries.Count == 2, "tab independence");
    await tabA.Left.NavigateAsync(Path.Combine(root, "missing"));
    Check(tabA.Left.Location == Path.Combine(root, "one"), "failed navigation preserves current location");
    Check(tabA.Left.Entries.Single().Name == "sample.txt", "failed navigation preserves listing");
    await tabA.Left.UpAsync();
    Check(tabA.Left.Location == root, "parent navigation");
    var resolver = new KnownFolderService();
    var custom = new KnownFolder { Mode = FolderLocationMode.Custom, CustomPath = root };
    Check(resolver.Resolve(custom) == root, "custom location resolves without OS change");
    custom.Mode = FolderLocationMode.OriginalLocal; custom.LocalRelativePath = "Documents";
    Check(resolver.Resolve(custom) == Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Documents"), "original local location");
    Check(KnownFolderService.Defaults().Select(f => f.Id).Distinct().Count() == 8, "distinct Known Folder identities");
    Console.WriteLine("PASS: 9 core checks");
}
finally { Directory.Delete(root, true); }
static void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException("FAIL: " + name);
    Console.WriteLine("PASS: " + name);
}
