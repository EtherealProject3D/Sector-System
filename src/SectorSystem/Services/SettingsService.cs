using System.Text.Json;
using SectorSystem.Models;
namespace SectorSystem.Services;
public sealed class AppSettings
{
    public double[] DetailsWidths { get; set; } = [360, 170, 160, 100];
    public DetailsColumn[] DetailsColumnOrder { get; set; } = Enum.GetValues<DetailsColumn>();
    public DetailsColumn[] HiddenDetailsColumns { get; set; } = [];

    public bool IsDetailsColumnVisible(DetailsColumn column) => !HiddenDetailsColumns.Contains(column);

    public bool SetDetailsColumnVisibility(DetailsColumn column, bool visible)
    {
        if (!Enum.IsDefined(column) || column == DetailsColumn.Name || visible == IsDetailsColumnVisible(column))
            return false;
        HiddenDetailsColumns = visible
            ? HiddenDetailsColumns.Where(hidden => hidden != column).ToArray()
            : [.. HiddenDetailsColumns, column];
        return true;
    }

    public bool MoveDetailsColumn(DetailsColumn source, DetailsColumn target, bool after)
    {
        if (source == target || !IsDetailsColumnVisible(source) || !IsDetailsColumnVisible(target) ||
            !DetailsColumnOrder.Contains(source) || !DetailsColumnOrder.Contains(target))
            return false;

        var order = DetailsColumnOrder.ToList();
        order.Remove(source);
        order.Insert(order.IndexOf(target) + (after ? 1 : 0), source);
        if (order.SequenceEqual(DetailsColumnOrder)) return false;
        DetailsColumnOrder = order.ToArray();
        return true;
    }

    public SidebarLayout LeftSidebar { get; set; } = new();
    public SidebarLayout RightSidebar { get; set; } = new();
    public string[] HiddenCommands { get; set; } = [];
    public Dictionary<string, string> KeyboardShortcuts { get; set; } = new();
    public bool ShowPreviewPane { get; set; }
    public bool ShowMetadataPane { get; set; }
    public bool ShowHiddenItems { get; set; }
    public bool ShowProtectedSystemItems { get; set; }
    public InterfaceDensity Density { get; set; } = InterfaceDensity.Standard;
    public bool ClassicDriveLayout { get; set; }
    public bool DualPane { get; set; }
    public List<KnownFolder> Folders { get; set; } = KnownFolderService.Defaults();
    public StartupMode Startup { get; set; } = StartupMode.ThisPc;
    public string StartupFolder { get; set; } = "";
    public bool RememberWindow { get; set; } = true;
    public WindowPlacement? Window { get; set; }
    public WindowPlacement? SettingsWindowPlacement { get; set; }
    internal AppSettings ShallowCopy() => (AppSettings)MemberwiseClone();
    public AppearanceSettings Appearance { get; set; } = new();
    public ItemView DefaultFolderView { get; set; } = ItemView.MediumIcons;
    public Dictionary<string,ItemView> FolderViews { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, ViewFilter> FolderFilters { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public ViewFilter FilterFor(string path) => FolderFilters.GetValueOrDefault(FolderViewKey(path), ViewFilter.All);
    public ItemView ViewFor(string path)=>FolderViews.TryGetValue(FolderViewKey(path),out var view)?view:DefaultFolderView;
    public static string FolderViewKey(string path)
    {
        if(string.IsNullOrWhiteSpace(path)||!Path.IsPathFullyQualified(path))throw new ArgumentException("A folder view requires a full folder path.");
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }
}
public sealed class SettingsService
{
    private readonly string path;
    private bool preserveExistingOnSave;
    public SettingsService(string? path = null) => this.path = Path.GetFullPath(path ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SectorSystem", "settings.json"));
    public string? Warning { get; private set; }
    public AppSettings Load()
    {
        Warning = null;
        try
        {
            if (!File.Exists(path)) return new();
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var settings = document.Deserialize<AppSettings>()
                ?? throw new JsonException("Settings document is null.");
            var repaired = settings.LeftSidebar is null || settings.RightSidebar is null;
            if (settings.HiddenCommands is null) { settings.HiddenCommands = []; repaired = true; }
            if (settings.KeyboardShortcuts is null) { settings.KeyboardShortcuts = new(); repaired = true; }
            if (!document.RootElement.TryGetProperty(nameof(AppSettings.Density), out _) &&
                document.RootElement.TryGetProperty("CompactSpacing", out var legacySpacing) &&
                legacySpacing.ValueKind == JsonValueKind.True)
                settings.Density = InterfaceDensity.Compact;
            if (!Enum.IsDefined(settings.Density))
            {
                settings.Density = InterfaceDensity.Standard;
                repaired = true;
            }
            settings.LeftSidebar ??= new();
            settings.RightSidebar ??= new();
            repaired |= settings.LeftSidebar.Repair();
            repaired |= settings.RightSidebar.Repair();
            if (settings.DetailsWidths is not { Length: 4 } || settings.DetailsWidths.Any(w => !double.IsFinite(w) || w < 64 || w > 2048))
            {
                settings.DetailsWidths = new AppSettings().DetailsWidths;
                repaired = true;
            }
            var columns = Enum.GetValues<DetailsColumn>();
            var order = (settings.DetailsColumnOrder ?? []).Where(Enum.IsDefined).Concat(columns).Distinct().ToArray();
            var hidden = (settings.HiddenDetailsColumns ?? [])
                .Where(column => Enum.IsDefined(column) && column != DetailsColumn.Name).Distinct().ToArray();
            if (settings.DetailsColumnOrder is null || !settings.DetailsColumnOrder.SequenceEqual(order) ||
                settings.HiddenDetailsColumns is null || !settings.HiddenDetailsColumns.SequenceEqual(hidden))
                repaired = true;
            settings.DetailsColumnOrder = order;
            settings.HiddenDetailsColumns = hidden;

            if(!Enum.IsDefined(settings.DefaultFolderView)){settings.DefaultFolderView=ItemView.MediumIcons;repaired=true;}
            var views=new Dictionary<string,ItemView>(StringComparer.OrdinalIgnoreCase);
            foreach(var entry in settings.FolderViews??new())
            {
                try{if(!Enum.IsDefined(entry.Value))throw new ArgumentException();views[AppSettings.FolderViewKey(entry.Key)]=entry.Value;}
                catch(Exception ex)when(ex is ArgumentException or NotSupportedException or IOException){repaired=true;}
            }
            if(settings.FolderViews is null)repaired=true;
            settings.FolderViews=views;
            var filters = new Dictionary<string, ViewFilter>(StringComparer.OrdinalIgnoreCase);
            foreach (var (folder, filter) in settings.FolderFilters ?? new())
            {
                try
                {
                    if (filter is not { Active: true }) throw new ArgumentException();
                    filters[AppSettings.FolderViewKey(folder)] = filter.Normalize();
                }
                catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException) { repaired = true; }
            }
            settings.FolderFilters = filters;
            try { settings.Appearance = (settings.Appearance ?? throw new ArgumentException()).Normalize(); }
            catch (ArgumentException) { settings.Appearance = new(); repaired = true; }
            if (!Enum.IsDefined(settings.Startup)) { settings.Startup = StartupMode.ThisPc; repaired = true; }
            if (settings.Folders is null) { settings.Folders = KnownFolderService.Defaults(); repaired = true; }
            else if (settings.Folders.Any(f => f is null)) { settings.Folders = settings.Folders.Where(f => f is not null).ToList(); repaired = true; }
            var identities = new HashSet<Guid>();
            var folders = new List<KnownFolder>();
            foreach (var folder in settings.Folders)
            {
                if (folder.Id == Guid.Empty && (folder.IsCustomShortcut || folder.Mode == FolderLocationMode.Custom))
                { folder.IsCustomShortcut = true; folder.Id = Guid.NewGuid(); repaired = true; }
                if (folder.Id == Guid.Empty) { repaired = true; continue; }
                if (!identities.Add(folder.Id))
                {
                    if (!folder.IsCustomShortcut) { repaired = true; continue; }
                    folder.Id = Guid.NewGuid(); identities.Add(folder.Id); repaired = true;
                }
                if (folder.IsCustomShortcut && folder.Mode != FolderLocationMode.Custom)
                { folder.Mode = FolderLocationMode.Custom; repaired = true; }
                if (!Enum.IsDefined(folder.Mode)) { folder.Mode = FolderLocationMode.FollowWindows; repaired = true; }
                if (string.IsNullOrWhiteSpace(folder.Name)) { folder.Name = folder.IsCustomShortcut ? "Custom folder" : "Folder"; repaired = true; }
                folder.CustomPath ??= ""; folder.LocalRelativePath ??= "";
                try { folder.IconPath = AppearanceSettings.IconFile(folder.IconPath); }
                catch (ArgumentException) { folder.IconPath = ""; repaired = true; }
                folders.Add(folder);
            }
            settings.Folders = folders;
            settings.StartupFolder ??= "";
            if (settings.Window is not null && !WindowLayout.IsUsable(settings.Window)) { settings.Window = null; repaired = true; }
            if (settings.SettingsWindowPlacement is not null && !WindowLayout.IsUsable(settings.SettingsWindowPlacement))
            { settings.SettingsWindowPlacement = null; repaired = true; }
            if (!settings.RememberWindow) settings.Window = null;
            if (repaired)
            {
                Warning = "Some saved preferences were invalid and have been reset.";
                preserveExistingOnSave = true;
            }
            return settings;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Warning = "Settings could not be loaded. Defaults are in use. " + ex.Message;
            preserveExistingOnSave = true;
            return new();
        }
    }
    public void SaveAppearance(AppSettings settings, AppearanceSettings draft)
    {
        var replacement = draft.Normalize();
        var previous = settings.Appearance;
        settings.Appearance = replacement;
        try { Save(settings); }
        catch { settings.Appearance = previous; throw; }
    }
    public void SaveFilter(AppSettings settings, string folder, ViewFilter filter)
    {
        var key = AppSettings.FolderViewKey(folder);
        var candidate = settings.ShallowCopy();
        candidate.FolderFilters = new(settings.FolderFilters, StringComparer.OrdinalIgnoreCase);
        if (filter.Active) candidate.FolderFilters[key] = filter.Normalize();
        else candidate.FolderFilters.Remove(key);
        Save(candidate);
        settings.FolderFilters = candidate.FolderFilters;
    }

    public void SaveFolderView(AppSettings settings,string folder,ItemView view)
    {
        if(!Enum.IsDefined(view))throw new ArgumentException("Choose a supported folder view.");
        var key=AppSettings.FolderViewKey(folder);var had=settings.FolderViews.TryGetValue(key,out var old);
        settings.FolderViews[key]=view;
        try{Save(settings);}catch{if(had)settings.FolderViews[key]=old;else settings.FolderViews.Remove(key);throw;}
    }
    public void SaveDefaultFolderView(AppSettings settings,ItemView view)
    {
        if(!Enum.IsDefined(view))throw new ArgumentException("Choose a supported default view.");
        var old=settings.DefaultFolderView;settings.DefaultFolderView=view;
        try{Save(settings);}catch{settings.DefaultFolderView=old;throw;}
    }
    public void Save(AppSettings settings)
    {
        if (!settings.RememberWindow) settings.Window = null;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (preserveExistingOnSave && File.Exists(path))
        {
            // Retain the original before a clean shutdown replaces damaged preferences.
            File.Copy(path, path + ".recovered-" + Guid.NewGuid().ToString("N") + ".bak", false);
            preserveExistingOnSave = false;
        }
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, path, true);
        }
        finally
        {
            // Only our uniquely named temporary file is eligible for cleanup.
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}

// A Settings window owns these preferences only. Saving a draft must not roll back
// live browser changes such as per-folder views, tab state or window geometry.
public sealed class SettingsDraft
{
    private readonly AppSettings baseline;
    public AppSettings Values { get; }
    public SidebarEditor Sidebar { get; private set; }

    public SettingsDraft(AppSettings current)
    {
        baseline = current.ShallowCopy();
        baseline.Appearance = current.Appearance.Clone();
        baseline.Folders = current.Folders.Select(folder => folder.Clone()).ToList();
        Values = new AppSettings
        {
            HiddenCommands = current.HiddenCommands?.ToArray() ?? [],
            KeyboardShortcuts = new(current.KeyboardShortcuts ?? new()),
            Startup = current.Startup,
            StartupFolder = current.StartupFolder,
            RememberWindow = current.RememberWindow,
            DualPane = current.DualPane,
            Density = current.Density,
            ShowHiddenItems = current.ShowHiddenItems,
            ShowProtectedSystemItems = current.ShowProtectedSystemItems,
            DefaultFolderView = current.DefaultFolderView,
            Appearance = current.Appearance.Clone()
        };
        Sidebar = new SidebarEditor(baseline.Folders);
    }

    public void ResetSidebar() => Sidebar = new SidebarEditor(KnownFolderService.Defaults());

    public void Apply(AppSettings current, Action<AppSettings> save)
    {
        var candidate = current.ShallowCopy();
        if (Values.Startup != baseline.Startup || Values.StartupFolder != baseline.StartupFolder)
        {
            if (!Enum.IsDefined(Values.Startup)) throw new ArgumentException("Choose a startup location.");
            var folder = Values.StartupFolder;
            if (Values.Startup == StartupMode.CustomFolder &&
                !StartupPolicy.TryNormalizeFolder(folder, out folder))
                throw new ArgumentException("Enter a full path for the custom startup folder.");
            candidate.Startup = Values.Startup;
            candidate.StartupFolder = folder;
        }

        if (Values.RememberWindow != baseline.RememberWindow) candidate.RememberWindow = Values.RememberWindow;
        if (Values.DualPane != baseline.DualPane) candidate.DualPane = Values.DualPane;
        if (Values.Density != baseline.Density)
        {
            if (!Enum.IsDefined(Values.Density)) throw new ArgumentException("Choose a supported spacing preset.");
            candidate.Density = Values.Density;
        }
        if (Values.ShowHiddenItems != baseline.ShowHiddenItems) candidate.ShowHiddenItems = Values.ShowHiddenItems;
        if (Values.ShowProtectedSystemItems != baseline.ShowProtectedSystemItems)
            candidate.ShowProtectedSystemItems = Values.ShowProtectedSystemItems;
        if (Values.DefaultFolderView != baseline.DefaultFolderView)
        {
            if (!Enum.IsDefined(Values.DefaultFolderView)) throw new ArgumentException("Choose a supported folder view.");
            candidate.DefaultFolderView = Values.DefaultFolderView;
        }
        if (!Same(Values.HiddenCommands, baseline.HiddenCommands)) candidate.HiddenCommands = Values.HiddenCommands;
        if (!Same(Values.KeyboardShortcuts, baseline.KeyboardShortcuts)) candidate.KeyboardShortcuts = Values.KeyboardShortcuts;
        if (!Same(Values.Appearance, baseline.Appearance)) candidate.Appearance = Values.Appearance.Normalize();
        if (!Same<IEnumerable<KnownFolder>>(Sidebar.Items, baseline.Folders)) candidate.Folders = Sidebar.Export();

        save(candidate);
        current.Startup = candidate.Startup;
        current.StartupFolder = candidate.StartupFolder;
        current.RememberWindow = candidate.RememberWindow;
        current.Window = candidate.Window;
        current.DualPane = candidate.DualPane;
        current.Density = candidate.Density;
        current.ShowHiddenItems = candidate.ShowHiddenItems;
        current.ShowProtectedSystemItems = candidate.ShowProtectedSystemItems;
        current.DefaultFolderView = candidate.DefaultFolderView;
        current.Appearance = candidate.Appearance;
        current.Folders = candidate.Folders;
        current.HiddenCommands = candidate.HiddenCommands;
        current.KeyboardShortcuts = candidate.KeyboardShortcuts;
    }

    private static bool Same<T>(T left, T right) =>
        JsonSerializer.Serialize(left) == JsonSerializer.Serialize(right);
}
