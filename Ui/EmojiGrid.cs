using Godot;
using Sts2Loc;
using Sts2Ui;
using SharedUi = Sts2Ui.Ui;

namespace Sts2MapStamps.Ui;

/// <summary>
/// The emoji menu: a search box, Discord's categories, and a grid of every emoji as the lines it will paste.
/// Shared by the map's stamp picker and the stamp pages.
///
/// The grid is one control that draws only the rows in view, from its Draw signal: about 2,000 emoji as separate
/// preview nodes would take seconds to build. The mouse position picks the cell by arithmetic.
/// </summary>
internal static class EmojiGrid
{
    private const float Cell = 76f;

    /// <summary>The map's drawing line, in its own pixels: previews scale it with the emoji, so dense emoji look as they'll paste.</summary>
    private const float MapLineWidth = 8f;
    private const string Recent = "recent";

    /// <summary>Survive reopening, like the stamp screen's tab.</summary>
    private static string _category = "people";
    private static string _query = "";

    private static readonly Dictionary<string, string> CategoryNames = new()
    {
        [Recent] = "Recent", ["people"] = "People", ["nature"] = "Nature", ["food"] = "Food", ["activity"] = "Activities",
        ["travel"] = "Travel", ["objects"] = "Objects", ["symbols"] = "Symbols", ["flags"] = "Flags",
    };

    /// <param name="onPick">The emoji, and true for a right click.</param>
    /// <param name="onEscape">Escape while typing in the search box: the box keeps Escape from the game's hotkeys.</param>
    internal static Control Build(Action<EmojiLibrary.Emoji, bool> onPick, string hint, Action onEscape)
    {
        var root = new VBoxContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        root.AddThemeConstantOverride("separation", 6);

        var search = Styling.TextBox(_query, L.T("Search, like skull or :fire:"));
        root.AddChild(search);

        var categories = new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center };
        root.AddChild(categories);

        var status = Styling.Body("");
        root.AddChild(status);

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        root.AddChild(scroll);

        var canvas = new Control
        {
            Name = "EmojiCanvas",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        scroll.AddChild(canvas);

        root.AddChild(Styling.Body(hint));
        root.AddChild(SharedUi.Text(L.T(EmojiLibrary.Credit), small: true));

        var shown = new List<EmojiLibrary.Emoji>();
        int hover = -1;
        int Columns() => Math.Max(1, (int)(canvas.Size.X / Cell));

        void Refresh()
        {
            shown.Clear();
            if (_query.Trim().Length > 0) shown.AddRange(EmojiLibrary.Search(_query));
            else if (_category == Recent)
                shown.AddRange(StampLibrary.EmojiRecent.Select(EmojiLibrary.Find).OfType<EmojiLibrary.Emoji>());
            else shown.AddRange(EmojiLibrary.InCategory(_category));

            status.Text = shown.Count switch
            {
                0 when _query.Trim().Length > 0 => L.T("No emoji match that."),
                0 => L.T("Emoji you paste or save show up here."),
                1 => L.T("1 emoji"),
                _ => L.F("{0} emoji", shown.Count),
            };
            foreach (var b in categories.GetChildren().OfType<Button>())
                b.ThemeTypeVariation = SharedUi.Variation(_query.Trim().Length == 0 && (string)b.GetMeta("category") == _category
                    ? Kind.Primary : Kind.Normal, compact: true);
            hover = -1;
            Resize();
            scroll.ScrollVertical = 0;
        }

        void Resize()
        {
            int rows = (shown.Count + Columns() - 1) / Columns();
            canvas.CustomMinimumSize = new Vector2(0f, rows * Cell);
            canvas.QueueRedraw();
        }

        foreach (var (key, name) in CategoryNames)
        {
            var button = SharedUi.Button(L.T(name), () =>
            {
                _category = key;
                _query = "";
                search.Text = "";
                Refresh();
            }, compact: true);
            button.SetMeta("category", key);
            categories.AddChild(button);
        }

        search.TextChanged += text => { _query = text; Refresh(); };
        // A text box being typed in keeps Escape from the game's hotkeys, so it closes the menu itself, as Discord's does.
        search.GuiInput += e =>
        {
            if (e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) return;
            search.AcceptEvent();
            onEscape();
        };

        canvas.Resized += Resize;
        scroll.GetVScrollBar().ValueChanged += _ => canvas.QueueRedraw();

        var ink = SharedUi.Cream;
        canvas.Draw += () =>
        {
            int columns = Columns();
            float top = scroll.ScrollVertical, bottom = top + scroll.Size.Y;
            int first = Math.Max(0, (int)(top / Cell)) * columns;
            int last = Math.Min(shown.Count, ((int)(bottom / Cell) + 1) * columns);
            float scale = (Cell - 18f) / 255f;
            float width = Math.Max(1.2f, MapLineWidth * (Cell - 18f) / ModMenuPage.EmojiSize);
            for (int i = first; i < last; i++)
            {
                var corner = new Vector2(i % columns * Cell, i / columns * Cell);
                canvas.DrawRect(new Rect2(corner + new Vector2(2f, 2f), new Vector2(Cell - 4f, Cell - 4f)),
                                i == hover ? new Color(1f, 1f, 1f, 0.18f) : new Color(1f, 1f, 1f, 0.05f));
                var at = corner + new Vector2(9f, 9f);
                foreach (var stroke in shown[i].Strokes)
                    canvas.DrawPolyline(stroke.Select(p => at + p * scale).ToArray(), ink, width, antialiased: true);
            }
        };

        canvas.GuiInput += e =>
        {
            int Index(Vector2 at)
            {
                int column = (int)(at.X / Cell), row = (int)(at.Y / Cell);
                int i = row * Columns() + column;
                return column < Columns() && i >= 0 && i < shown.Count ? i : -1;
            }

            switch (e)
            {
                case InputEventMouseMotion motion:
                    int now = Index(motion.Position);
                    if (now != hover)
                    {
                        hover = now;
                        canvas.TooltipText = now >= 0 ? shown[now].Label : "";
                        canvas.QueueRedraw();
                    }
                    break;
                case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } click:
                    int index = Index(click.Position);
                    if (index >= 0)
                    {
                        canvas.AcceptEvent();
                        onPick(shown[index], click.ButtonIndex == MouseButton.Right);
                    }
                    break;
            }
        };
        canvas.MouseExited += () => { hover = -1; canvas.QueueRedraw(); };

        Refresh();
        root.Ready += () => search.GrabFocus();
        return root;
    }
}
