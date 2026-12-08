using System.ComponentModel;
using Godot;
using Sts2Loc;

namespace Sts2MapStamps;

/// <summary>
/// Map Stamps in SSMM.
/// SSMM (Slay the Spire Mod Menu) finds this class by its name, so nothing here needs it: public
/// properties are settings, and methods with a DisplayName are buttons in its Control Panel.
/// Without SSMM, the settings keep the values below.
/// </summary>
internal static class ModMenuPage
{
    [DisplayName("Back up my stamps")]
    [Description("Saves a copy of all your stamps and groups in the stamps folder.")]
    public static string BackUp()
    {
        if (!File.Exists(StampLibrary.FilePath)) return L.T("You have no stamps yet.");
        string name = $"stamps-backup-{DateTime.Now:yyyyMMdd-HHmmss}.json";
        File.Copy(StampLibrary.FilePath, Path.Combine(StampLibrary.Directory_, name));
        return L.F("Saved as {0}.", name);
    }

    [DisplayName("Open the stamps folder")]
    public static void OpenFolder() => OS.ShellOpen(StampLibrary.Directory_);

    internal static string Translate(string english) => L.T(english);
}
