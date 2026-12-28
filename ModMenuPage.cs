using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Godot;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using ModMenu;
using Sts2Loc;
using Sts2MapStamps.Ui;

namespace Sts2MapStamps;

/// <summary>
/// Map Stamps in SSMM: its settings, and the way to its stamp pages.
/// SSMM (Slay the Spire Mod Menu) finds this class by its name, so nothing here needs it: public
/// properties are settings, and methods with a DisplayName are buttons in its Control Panel.
/// Without SSMM, the settings keep the values below and the stamp pages are in the compendium.
/// Everything here only changes what this player does, so players can have different values in co-op.
/// </summary>
internal static class ModMenuPage
{
    /// <summary>Set by SSMM from 0.2.0, after every mod has loaded. 0 without it.</summary>
    internal static int MenuApi { get; private set; }

    /// <summary>The stamp pages open from SSMM, so the compendium doesn't get a button for them.</summary>
    internal static bool PagesInMenu => MenuApi >= 2;

    // ------------------------------------------------------------------ settings

    [Category("On the map")]
    [DisplayName("Show the stamp buttons"), Setting(Applies = Applies.NextRun)]
    [Description("The two stamp buttons next to the map's drawing tools.")]
    public static bool ShowButtons { get; set; } = true;

    [Category("On the map")]
    [DisplayName("Undo instead of erase all"), Setting(Applies = Applies.NextRun)]
    [Description("The map's erase-all button takes back your last stroke or stamp. Turn this off to get erase all back.")]
    public static bool UndoButton { get; set; } = true;

    [Category("On the map")]
    [DisplayName("Stamp size (%)"), Range(25, 300), Setting(Step = 5)]
    [Description("How big stamps are pasted. 100 is the size they were drawn at.")]
    public static int StampSize { get; set; } = 100;

    [Category("On the map")]
    [DisplayName("Start pasting when I pick a stamp")]
    [Description("If off, picking a stamp only loads it, and the paste button starts pasting.")]
    public static bool PasteOnPick { get; set; } = true;

    [Category("On the map")]
    [DisplayName("Keep pasting until I stop")]
    [Description("If off, the stamp is put away after one paste.")]
    public static bool KeepPasting { get; set; } = true;

    [Category("On the map")]
    [DisplayName("Stamp cursor")]
    [Description("The cursor turns into a stamp while you're pasting.")]
    public static bool StampCursor { get; set; } = true;

    [Category("On the map")]
    [DisplayName("Show the pasting hint")]
    [Description("The line at the top of the map that says what you're pasting and how to stop.")]
    public static bool ShowHint { get; set; } = true;

    [Category("Stamp picker")]
    [DisplayName("Preview size"), Range(80, 200), Setting(Step = 8)]
    [Description("Smaller previews fit more stamps in a row.")]
    public static int PreviewSize { get; set; } = 128;

    [Category("Saving a drawing")]
    [DisplayName("Smoothing"), Range(0.0, 3.0), Setting(Step = 0.25)]
    [Description("How many pixels a saved line may differ from what you drew. " +
                 "0 is the most exact. Higher values make smaller stamps, which are lighter to send in co-op.")]
    public static double Smoothing { get; set; } = 0.75;

    internal enum EmojiDetail
    {
        [Description("Low")] Low,
        [Description("Normal")] Normal,
        [Description("High")] High,
    }

    [Category("Emoji")]
    [DisplayName("Emoji size"), Range(48, 320), Setting(Step = 8)]
    [Description("How wide emoji are, in the map's pixels. Stamp size (%) applies on top when you paste.")]
    public static int EmojiSize { get; set; } = 120;

    [Category("Emoji")]
    [DisplayName("Emoji detail")]
    [Description("Less detail sends less to the other players in co-op. Saved emoji keep the detail they were saved with.")]
    public static EmojiDetail Detail { get; set; } = EmojiDetail.Normal;

    /// <summary>Kept with the groups in stamps.json, so SSMM doesn't save it.</summary>
    [Category("Groups")]
    [DisplayName("Groups pasted in random order"), JsonIgnore]
    [Description("The other groups paste their stamps in order.")]
    [Setting(Choices = nameof(GroupChoices), BlockedBy = nameof(WhyNoGroups))]
    public static HashSet<string> RandomGroups
    {
        get => [.. StampLibrary.Groups.Where(g => g.Randomize).Select(g => g.Name)];
        set
        {
            foreach (var group in StampLibrary.Groups)
                if (group.Randomize != value.Contains(group.Name))
                    StampLibrary.SetRandomize(group, !group.Randomize);
        }
    }

    private static IEnumerable<(string Value, string Label, string Group)> GroupChoices() =>
        StampLibrary.Groups.Select(g => (g.Name, g.Name, ""));

    private static string? WhyNoGroups() =>
        StampLibrary.Groups.Count == 0 ? L.T("You have no groups yet.") : null;

    // ------------------------------------------------------------------ stamp pages

    [DisplayName("Draw a new stamp"), Action(BlockedBy = nameof(WhyNoPages))]
    [Description("Opens a blank pad, so you don't need a map.")]
    public static string NewStamp() => Open(StampScreen.Tab.NewStamp);

    [DisplayName("My stamps"), Action(BlockedBy = nameof(WhyNoPages))]
    [Description("Choose which stamp to paste, and rename or delete stamps.")]
    public static string Stamps() => Open(StampScreen.Tab.Stamps);

    [DisplayName("My groups"), Action(BlockedBy = nameof(WhyNoPages))]
    [Description("Sort stamps into groups that paste as a set.")]
    public static string Groups() => Open(StampScreen.Tab.Groups);

    [DisplayName("Emoji"), Action(BlockedBy = nameof(WhyNoPages))]
    [Description("Every Discord emoji. Save the ones you like to your stamps.")]
    public static string Emoji() => Open(StampScreen.Tab.Emoji);

    /// <summary>The empty text keeps SSMM from showing "Done." under the button.</summary>
    private static string Open(StampScreen.Tab tab)
    {
        if (WhyNoPages() is { } why) return why;
        StampScreen.OpenOnTop(tab);
        return "";
    }

    /// <summary>The pages are drawn on and clicked: a controller could open them but not close them.</summary>
    private static string? WhyNoPages() =>
        NControllerManager.Instance is { IsUsingDirectionalNavigation: true }
            ? L.T("This page needs a mouse. Move the mouse, then open this menu again.") : null;

    // ------------------------------------------------------------------ files

    [DisplayName("Back up my stamps"), Action(BlockedBy = nameof(WhyNoBackup))]
    [Description("Saves a copy of all your stamps and groups in the stamps folder.")]
    public static string BackUp()
    {
        if (WhyNoBackup() is { } why) return why;
        string name = $"stamps-backup-{DateTime.Now:yyyyMMdd-HHmmss}.json";
        File.Copy(StampLibrary.FilePath, Path.Combine(StampLibrary.Directory_, name));
        return L.F("Saved as {0}.", name);
    }

    /// <summary>Asks for the file, not the count: a file that couldn't be read is worth a copy too.</summary>
    private static string? WhyNoBackup() =>
        File.Exists(StampLibrary.FilePath) ? null : L.T("You have no stamps yet.");

    /// <summary>Copies the path: Workshop mods may not open folders or start other programs.</summary>
    [DisplayName("Copy the stamps folder's path")]
    [Description("Paste it into File Explorer's address bar to find your stamps and backups.")]
    public static string CopyFolderPath()
    {
        DisplayServer.ClipboardSet(StampLibrary.Directory_);
        return L.F("Copied: {0}", StampLibrary.Directory_);
    }

    internal static string Translate(string english) => L.T(english);
}
