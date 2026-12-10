using Godot;
using Sts2Loc;
using Sts2Ui;

namespace Sts2MapStamps.Ui;

/// <summary>
/// The STAMPS tab: every saved stamp as a panelled row with a preview, an editable name, the groups
/// it belongs to, and per-row actions.
///
/// Changes from v0.5:
///   * Each row sits on a panel instead of floating in the dark, and the name field takes the shared
///     style's text-box look.
///   * The group text box is GONE. Group membership is set on the GROUPS tab; here the groups are
///     only reported, because a stamp can now be in several of them and one text field cannot
///     express that.
///   * The USE button is hidden on whichever stamp is already loaded, which instead says so.
/// </summary>
internal static class StampsTab
{
    private const float PreviewSize = 96f;
    private const float RowHeight = 116f;

    internal static Control Build(Control parent)
    {
        var root = new VBoxContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };

        root.AddChild(Styling.Body(StampLibrary.Count == 1
            ? L.F("{0} stamp. Loaded for pasting: {1}. " +
                  "Rename a stamp by typing and pressing Enter. Use the Groups tab to file stamps.",
                  StampLibrary.Count, StampLibrary.PasteTargetName)
            : L.F("{0} stamps. Loaded for pasting: {1}. " +
                  "Rename a stamp by typing and pressing Enter. Use the Groups tab to file stamps.",
                  StampLibrary.Count, StampLibrary.PasteTargetName)));

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        root.AddChild(scroll);

        var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(list);

        if (StampLibrary.Count == 0)
        {
            list.AddChild(Styling.Body(L.T("No stamps yet. Use the New Stamp tab to draw one, or draw " +
                                           "on the map and press Save Drawing in the stamp selector.")));
            return root;
        }

        // Flat list, ordered as saved. Grouping lives on the GROUPS tab now that a stamp can be in
        // more than one group -- showing it here would list the same stamp several times.
        foreach (var stamp in StampLibrary.Stamps.ToList())
            list.AddChild(BuildRow(stamp, parent));

        return root;
    }

    private static Control BuildRow(StampLibrary.Stamp stamp, Control parent)
    {
        var row = new Control { CustomMinimumSize = new Vector2(0f, RowHeight) };
        row.AddChild(Styling.EntryBackground());

        var layout = new HBoxContainer
        {
            AnchorRight = 1f, AnchorBottom = 1f,
            OffsetLeft = 10f, OffsetTop = 8f, OffsetRight = -10f, OffsetBottom = -8f,
        };
        row.AddChild(layout);

        layout.AddChild(Tiles.Preview(stamp, PreviewSize, Vector2.Zero));

        var fields = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        layout.AddChild(fields);

        var name = Styling.TextBox(stamp.Name, L.T("name"));
        name.TextSubmitted += text =>
        {
            StampLibrary.Rename(stamp, text);
            Main.Logger.Info($"Renamed a stamp to '{stamp.Name}'.");
        };
        fields.AddChild(name);

        // Read-only: a stamp can be in several groups, and these are set on the GROUPS tab.
        string groups = stamp.Groups.Count == 0
            ? L.T("Ungrouped")
            : L.F("Groups: {0}", string.Join(L.T(", "), stamp.Groups));

        int strokeCount = stamp.Strokes.Count, pointCount = stamp.PointCount;
        string strokes = strokeCount == 1 ? L.F("{0} stroke", strokeCount) : L.F("{0} strokes", strokeCount);
        string points = pointCount == 1 ? L.F("{0} point", pointCount) : L.F("{0} points", pointCount);

        var details = Styling.Body(L.F("{0}   |   {1}, {2}", groups, strokes, points));
        details.HorizontalAlignment = HorizontalAlignment.Left;      // under the name, not centred
        fields.AddChild(details);

        bool loaded = StampLibrary.SelectedGroup is null &&
                      ReferenceEquals(StampLibrary.Selected, stamp);

        if (loaded)
        {
            // No USE button on the stamp that is already loaded -- it would do nothing.
            layout.AddChild(Styling.Body(L.T("Loaded")));
        }
        else
        {
            layout.AddChild(Styling.Button(L.T("Use"), () =>
            {
                StampLibrary.Selected = stamp;
                Main.Logger.Info($"Loaded '{stamp.Name}' for pasting.");
                StampScreen.Rebuild(parent);
            }, Kind.Primary));
        }

        layout.AddChild(Styling.Button(L.T("Delete"), () =>
        {
            StampLibrary.Delete(stamp);
            Main.Logger.Info($"Deleted '{stamp.Name}'. {StampLibrary.Count} stamp(s) left.");
            StampScreen.Rebuild(parent);
        }));

        return row;
    }
}
