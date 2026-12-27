using SectorSystem.Models;
using SectorSystem.Services;
using SectorSystem.ViewModels;

internal static class FilterPinChecks
{
    public static async Task RunAsync(string root, Action<bool, string> check)
    {
        var lab = Directory.CreateDirectory(Path.Combine(root, "filter-fixture"));
        try
        {
            string path = lab.FullName;
            string nested = lab.CreateSubdirectory("Folder.jpg").FullName;
            string[] names = ["Photos.JPG", "photo.png", "video.mkv", "music.flac", "letter.docx", "page.pdf",
                "items.7z", "setup.msi", "site.url", "no-extension"];
            foreach (var name in names) File.WriteAllText(Path.Combine(path, name), "");
            File.WriteAllText(Path.Combine(nested, "deep.png"), "");
            string hidden = Path.Combine(path, "hidden.jpg");
            File.WriteAllText(hidden, "");
            File.SetAttributes(hidden, FileAttributes.Hidden);
            var sample = new FileEntry("hidden.jpg", hidden, false, "JPEG", Bytes: 2048, Modified: DateTime.Today);
            check(sample.ToString() == sample.Name && !sample.DescribeItem(false).Contains(path) &&
                  sample.DescribeItem(true) == $"{path}, {sample.Kind}, {sample.ModifiedText}, {sample.SizeText}",
                "Folder rows have short accessible names and search descriptions include the parent folder");
            int reads = 0;
            using var tab = new TabViewModel((folder, token) =>
            {
                reads++;
                return FileSystemBrowser.ReadAsync(folder, token);
            });
            var pane = tab.Left;
            await pane.NavigateAsync(path);
            await tab.Right.NavigateAsync(path);
            var listing = pane.Entries.ToArray();
            check(new[] { "a.PNG", "a.mp4", "a.flac", "a.pdf" }.All(ViewFilter.SupportsThumbnail) &&
                  !new[] { "a.exe", "a.txt", "a.zip", "a" }.Any(ViewFilter.SupportsThumbnail),
                "thumbnail probes target media and PDF files only");
            var jpeg = listing.Single(x => x.Name == "Photos.JPG");
            var other = tab.Right.Entries.Single(x => x.Name == jpeg.Name);
            string original = jpeg.Kind;
            var selected = new HashSet<FileEntry> { jpeg };
            jpeg.TypeLabel.Text = "Test association";
            check(other.Kind == "Test association" && selected.Contains(jpeg) && reads == 2,
                "both panes follow a new type description without losing selection identity or rereading");
            await ShellIconPixels.RefreshTypesAsync(CancellationToken.None);
            check(jpeg.Kind == original && other.Kind == original, "refresh restores the actual Shell type");
            foreach (var (group, expected) in new (FileGroup, string[])[]
            {
                (FileGroup.Folders, ["Folder.jpg"]), (FileGroup.Images, ["Photos.JPG", "photo.png"]),
                (FileGroup.Videos, ["video.mkv"]), (FileGroup.Audio, ["music.flac"]),
                (FileGroup.Documents, ["letter.docx"]), (FileGroup.Pdf, ["page.pdf"]),
                (FileGroup.Archives, ["items.7z"]), (FileGroup.Applications, ["setup.msi"]),
                (FileGroup.Shortcuts, ["site.url"]), (FileGroup.Other, ["no-extension"])
            })
            {
                pane.SetFilter(new(group));
                check(pane.Entries.Select(x => x.Name).ToHashSet().SetEquals(expected), $"include only {group}");
                pane.SetFilter(new(Exclude: group));
                check(pane.Entries.SequenceEqual(listing.Where(x => !expected.Contains(x.Name))),
                    $"excluding {group} preserves the order of all remaining entries");
            }
            pane.SetFilter(ViewFilter.All);
            check(pane.Entries.SequenceEqual(listing) && reads == 2 && tab.Right.Entries.SequenceEqual(listing),
                "clearing every filter restores the listing without rereading either pane");
            pane.SetFilter(new(FileGroup.Images | FileGroup.Videos, FileGroup.Custom, "PNG, .PNG"));
            check(pane.Entries.Select(x => x.Name).ToHashSet().SetEquals(["Photos.JPG", "video.mkv"]) &&
                pane.Message == "2 of 11 items", "view filters union includes, exclude custom extensions and respect hidden items");
            check(tab.Right.Entries.Count == 11 && !tab.Right.Filter.Active && reads == 2,
                "filter changes do not reread the folder or change its other pane");
            pane.SetFilter(new(Exclude: FileGroup.Folders | FileGroup.Archives));
            check(pane.Entries.Count == 9 && pane.Entries.All(e => !e.IsDirectory && e.Name != "items.7z"),
                "exclusions work without includes");
            pane.SetFilter(new(FileGroup.Custom, Extensions: ".pdf; URL"));
            check(pane.Entries.Count == 2, "custom extensions accept separators, mixed case and optional dots");
            pane.SetFilter(new(FileGroup.Images));
            pane.SortEntries("Name", true);
            await pane.RefreshAsync();
            check(pane.Filter.Active && pane.Entries.Count == 2, "F5 retains filtering");
            pane.SetItemVisibility(true, false);
            check(pane.Entries.Count == 3, "hidden visibility composes with filters");
            pane.SetItemVisibility(false, false);
            await pane.SearchAsync(".");
            check(pane.SearchResults.Count == 3 && pane.SearchResults.Any(e => e.Name == "deep.png"),
                "file filters apply to recursive results without pruning folder traversal");
            pane.SetFilter(new(FileGroup.Videos));
            check(pane.SearchResults.Single().Name == "video.mkv" && pane.SearchStatus.Contains("1 of "),
                "search results can be refiltered immediately");
            pane.SetFilter(ViewFilter.All);
            check(pane.SearchResults.Count > 3, "clearing filters restores the original search");
            pane.ExitSearch();
            var groups = new[] { FileGroup.Folders, FileGroup.Images, FileGroup.Videos, FileGroup.Audio, FileGroup.Documents,
                FileGroup.Pdf, FileGroup.Archives, FileGroup.Applications, FileGroup.Shortcuts, FileGroup.Other };
            check(groups.All(group => new ViewFilter(group).Apply(pane.Entries).Count() == (group == FileGroup.Images ? 2 : 1)),
                "all file categories classify independently, including dotted directories and extensionless files");
            pane.SetFilter(new(FileGroup.Images, FileGroup.Custom, "jpg,png"));
            check(pane.Entries.Count == 0 && pane.Message == "0 of 11 items", "zero-match filters retain the visible denominator");
            await pane.NavigateAsync(Path.Combine(path, "missing"));
            check(pane.Filter.Active, "failed navigation leaves filters intact");
            await pane.NavigateAsync(nested);
            check(!pane.Filter.Active, "successful navigation clears transient filters");
            var service = new SettingsService(Path.Combine(path, "settings.json"));
            var settings = new AppSettings { Folders = [] };
            var draft = new SettingsDraft(settings);
            service.SaveFilter(settings, path, new(FileGroup.Archives));
            draft.Apply(settings, service.Save);
            var loaded = service.Load();
            pane.SavedFilter = loaded.FilterFor;
            await pane.BackAsync();
            check(pane.Entries.Single().Name == "items.7z" && loaded.FilterFor(path.ToUpperInvariant() + "\\").Active,
                "explicit folder filter survives a settings draft, restart, case and trailing separators");
            service.SaveFilter(loaded, path, ViewFilter.All);
            check(service.Load().FolderFilters.Count == 0, "clearing a saved filter removes the path");
            var editor = new SidebarEditor([]);
            check(editor.PinFolders([path, nested, path.ToUpperInvariant() + "\\"]) == 2 &&
                editor.PinFolders([nested]) == 0, "multi-pin deduplicates within and across drops");
            var first = editor.Items[0];
            first.Visible = false;
            first.Name = "Alias";
            check(editor.PinFolders([path]) == 1 && first.Visible && editor.Items.Count == 2,
                "repinning unhides the saved shortcut and preserves its identity");
            var last = editor.Items[1];
            check(editor.MovePin(first.Id, last.Id, true) && editor.Items.Last() == first &&
                !editor.MovePin(first.Id, first.Id, true), "reorder places a pin after its target and ignores self drops");
            editor.Commit(loaded, service.Save);
            var restored = service.Load();
            check(restored.Folders.Last().Name == "Alias" && restored.Folders.First().Id == last.Id,
                "quick access order and names survive restart");
            check(editor.MovePin(first.Id, last.Id, false) && editor.RemoveCustom(last) &&
                File.Exists(Path.Combine(nested, "deep.png")), "moving before a pin and unpinning leave files intact");
            try { editor.Commit(restored, _ => throw new IOException()); } catch (IOException) { }
            check(restored.Folders.Count == 2, "pin save failure rolls back the sidebar");

            var placed = new SidebarEditor(restored.Folders);
            var alpha = lab.CreateSubdirectory("Alpha").FullName;
            var beta = lab.CreateSubdirectory("Beta").FullName;
            var hiddenPin = placed.AddCustom("Keep this label", beta);
            hiddenPin.Visible = false;
            check(placed.PinFolders([alpha, path, beta, alpha], first.Id) == 2 &&
                placed.Items.Select(item => item.Name).SequenceEqual([last.Name, "Alpha", "Keep this label", "Alias"]) &&
                placed.Items[2].Id == hiddenPin.Id && hiddenPin.Visible,
                "insertion keeps batch order and hidden identity, skipping duplicates and visible pins");
            var gamma = lab.CreateSubdirectory("Gamma").FullName;
            check(placed.PinFolders([gamma], last.Id, true) == 1 && placed.Items[1].Name == "Gamma",
                "dropping below the first pin inserts before the next one");
            placed.Commit(restored, service.Save);
            check(service.Load().Folders.Select(f => f.Id).SequenceEqual(placed.Items.Select(f => f.Id)) &&
                Directory.Exists(alpha) && Directory.Exists(beta) && Directory.Exists(gamma),
                "inserted order persists without moving source folders");
            bool rejected = false;
            try { placed.PinFolders([Path.Combine(path, "Missing")], Guid.NewGuid()); }
            catch (ArgumentException) { rejected = true; }
            check(rejected && placed.Items.Count == 5, "a stale insertion target cannot silently append");
        }
        finally { lab.Delete(true); }
    }
}
