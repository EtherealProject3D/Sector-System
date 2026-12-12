using System.Runtime.InteropServices;
using System.Text.Json;
using SectorSystem.Services;

if (args is not [var planFile]) return 2;

UpdatePlan? plan = null;
try
{
    plan = JsonSerializer.Deserialize(File.ReadAllText(planFile), UpdateJson.Default.UpdatePlan)
        ?? throw new IOException("The update plan is missing.");
    UpdateTransaction.Run(plan);
    return 0;
}
catch (Exception error)
{
    if (plan is not null)
    {
        try { UpdateTransaction.SaveText(UpdateTransaction.ResultPath(plan.Store, plan.From.Installed), error.Message); }
        catch (Exception) { }
    }
    if (plan?.VerifyWindow != false) MessageBoxW(0, error.Message, "Sector System Update Manager", 0x10);
    return 1;
}

[DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
static extern int MessageBoxW(nint window, string message, string caption, uint type);
