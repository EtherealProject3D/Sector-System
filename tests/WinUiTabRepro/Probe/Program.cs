using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows.Automation;

if (args.Length != 3 || !long.TryParse(args[0], out long handle) || handle == 0)
{
    Console.Error.WriteLine("Usage: AutomationProbe <window handle> <expected automation id> <report path>");
    return 2;
}

try
{
    var elapsed = Stopwatch.StartNew();
    var root = AutomationElement.FromHandle(new IntPtr(handle));
    var cache = new CacheRequest();
    cache.Add(AutomationElement.AutomationIdProperty);
    cache.Add(AutomationElement.NameProperty);
    cache.Add(AutomationElement.ControlTypeProperty);
    cache.Add(AutomationElement.IsOffscreenProperty);
    using (cache.Activate())
    {
        var elements = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
        var inspected = elements.Cast<AutomationElement>().ToArray();
        var sample = inspected.Where(element => element.Cached.ControlType == ControlType.ListItem)
            .Select(element => element.Cached.Name).Where(name => !string.IsNullOrEmpty(name)).Take(3).ToArray();
        bool expectedVisible = inspected.Any(element =>
            element.Cached.AutomationId == args[1] && !element.Cached.IsOffscreen);
        File.WriteAllText(args[2], JsonSerializer.Serialize(new
        {
            ElapsedMs = elapsed.Elapsed.TotalMilliseconds,
            ElementCount = inspected.Length,
            ExpectedVisible = expectedVisible,
            SampleNames = sample
        }));
        return expectedVisible ? 0 : 3;
    }
}
catch (Exception error)
{
    Console.Error.WriteLine($"{error.GetType().Name}: {error.Message}");
    return 1;
}
