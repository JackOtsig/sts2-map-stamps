using Godot;
using Sts2Loc;
using Sts2Ui;

namespace Sts2MapStamps.Ui;

/// <summary>
/// The drawing pad: create a stamp without using the map.
///
/// It deliberately does NOT touch NMapDrawings. A stamp is just a list of stroke point-lists, so
/// the pad only has to produce point lists -- which keeps it plain Godot UI, completely decoupled
/// from the game's drawing system, and usable from the main menu where no run and no map exist.
///
/// v0.6 embeds it as a tab body rather than opening its own overlay, so the stamp screen's header
/// stays visible while you draw.
/// </summary>
internal static class StampPad
{
    private const float MinPointDistance = 2f;      // matches the map recorder (0.6.1: was 4)
    private const float StrokeWidth = 3f;

    private static readonly List<List<Vector2>> _strokes = new();
    private static List<Vector2>? _current;
    private static Control? _canvas;

    /// <summary>Build the pad as the body of the NEW STAMP tab.</summary>
    internal static Control BuildEmbedded(Control parent)
    {
        _strokes.Clear();
        _current = null;

        var root = new VBoxContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };

        root.AddChild(Styling.Body(L.T(
            "Hold the left mouse button inside the box to draw. Each drag is one stroke. " +
            "Save Stamp adds it to your library.")));

        // The canvas sits on a field box so it reads as a drawing surface.
        var frame = new Control
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0f, 340f),
        };
        root.AddChild(frame);
        frame.AddChild(Styling.EntryBackground());

        _canvas = new Control
        {
            AnchorRight = 1f, AnchorBottom = 1f,
            OffsetLeft = 6f, OffsetTop = 6f, OffsetRight = -6f, OffsetBottom = -6f,
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        frame.AddChild(_canvas);
        _canvas.GuiInput += OnCanvasInput;

        var buttons = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 56f), Alignment = BoxContainer.AlignmentMode.Center };
        root.AddChild(buttons);

        buttons.AddChild(Styling.Button(L.T("Save Stamp"), () => Save(parent), Kind.Primary));
        buttons.AddChild(Styling.Button(L.T("Clear"), ClearCanvas));

        return root;
    }

    private static void OnCanvasInput(InputEvent e)
    {
        if (_canvas is null || !GodotObject.IsInstanceValid(_canvas)) return;

        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } click:
                if (click.Pressed) StartStroke(click.Position);
                else _current = null;
                break;

            case InputEventMouseMotion motion when _current is not null:
                ExtendStroke(motion.Position);
                break;
        }
    }

    private static void StartStroke(Vector2 at)
    {
        _current = new List<Vector2> { at };
        _strokes.Add(_current);

        _canvas!.AddChild(new Line2D
        {
            Width = StrokeWidth,
            DefaultColor = new Color(0.95f, 0.95f, 0.9f),
            Points = new[] { at },
        });
    }

    private static void ExtendStroke(Vector2 at)
    {
        if (_current is null || _canvas is null) return;
        if (_current.Count > 0 && _current[^1].DistanceTo(at) < MinPointDistance) return;

        _current.Add(at);

        // The Line2D for the stroke in progress is always the last child we added.
        if (_canvas.GetChildCount() > 0 &&
            _canvas.GetChild(_canvas.GetChildCount() - 1) is Line2D line)
        {
            line.Points = _current.ToArray();
        }
    }

    private static void ClearCanvas()
    {
        _strokes.Clear();
        _current = null;
        if (_canvas is null || !GodotObject.IsInstanceValid(_canvas)) return;
        foreach (var child in _canvas.GetChildren().ToList()) child.QueueFree();
    }

    private static void Save(Control parent)
    {
        var stamp = StampLibrary.Add(_strokes.Select(s => new List<Vector2>(s)).ToList());
        if (stamp is null)
        {
            Main.Logger.Info("Nothing to save: draw at least one stroke first.");
            return;
        }

        StampLibrary.Selected = stamp;
        Main.Logger.Info($"Saved '{stamp.Name}' from the pad: {stamp.Strokes.Count} stroke(s), " +
                         $"{stamp.PointCount} point(s).");

        ClearCanvas();
        StampScreen.Show(parent, StampScreen.Tab.Stamps);   // land on the list, where it now appears
    }
}
