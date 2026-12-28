using System.Reflection;
using Godot;

namespace Sts2MapStamps.Ui;

/// <summary>
/// Map Stamps' icons and cursor, drawn in the game's own styles by tools/make-stamp-icons.py and embedded in this DLL
/// (Art/*.png), since a mod can't add to the game's .pck.
///
/// - The toolbar buttons get white line art like the map's quill, eraser and broom (drawing_quill.png), and the paste
///   button a glow version for while it's armed, as the draw button does (drawing_quill_glow.png).
/// - The paste-mode cursor is a coloured stamp like cursor_quill and cursor_eraser. The game's own drawing tools swap
///   their cursor the same way (NMapDrawings.UpdateLocalCursor), with a second image while a mouse button is held,
///   and keep the hotspot at the business end of the tool: here, the stamp's pressing face.
/// </summary>
internal static class Icons
{
    /// <summary>Where the stamp presses: the middle of its face, near the bottom.</summary>
    internal static readonly Vector2 CursorHotspot = new(32f, 58f);

    private static readonly Dictionary<string, Image?> _images = new();
    private static readonly Dictionary<string, ImageTexture?> _textures = new();

    /// <summary>A stamped heart in the game's corner brackets: "choose a stamp".</summary>
    internal static ImageTexture? Select => Texture("select");

    /// <summary>A rubber stamp and its print.</summary>
    internal static ImageTexture? Paste => Texture("paste");

    /// <summary>The same with the draw button's glow, while paste mode is on.</summary>
    internal static ImageTexture? PasteGlow => Texture("paste_glow");

    /// <summary>A curved arrow back, in place of the broom on the map's erase-all button.</summary>
    internal static ImageTexture? Undo => Texture("undo");

    /// <summary>The coloured stamp, for the Compendium's Stamps button.</summary>
    internal static ImageTexture? Compendium => Texture("compendium");

    /// <summary>
    /// Paste-mode cursor, lifted. Images are cached on purpose: NCursorManager.UpdateCursor compares the image it's
    /// given with the last one by reference, so the same instance stops it re-uploading the cursor on every press.
    /// </summary>
    internal static Image? Cursor => Picture("cursor");

    /// <summary>Paste-mode cursor while a mouse button is held: the stamp pressed onto the page.</summary>
    internal static Image? CursorTilted => Picture("cursor_pressed");

    private static Image? Picture(string name)
    {
        if (_images.TryGetValue(name, out var hit) && (hit is null || GodotObject.IsInstanceValid(hit))) return hit;
        Image? image = null;
        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"Sts2MapStamps.Art.{name}.png");
            if (stream is null) Main.Logger.Warn($"Icon '{name}' is missing from the DLL.");
            else
            {
                using var bytes = new MemoryStream();
                stream.CopyTo(bytes);
                image = new Image();
                if (image.LoadPngFromBuffer(bytes.ToArray()) != Error.Ok) image = null;
            }
        }
        catch (Exception ex) { Main.Logger.Warn($"Could not load icon '{name}': {ex.Message}"); image = null; }
        return _images[name] = image;
    }

    private static ImageTexture? Texture(string name)
    {
        if (_textures.TryGetValue(name, out var hit) && (hit is null || GodotObject.IsInstanceValid(hit))) return hit;
        ImageTexture? texture = null;
        try { if (Picture(name) is { } image) texture = ImageTexture.CreateFromImage(image); }
        catch (Exception ex) { Main.Logger.Warn($"Could not build icon '{name}': {ex.Message}"); }
        return _textures[name] = texture;
    }

    internal static void Apply(Node button, Texture2D? texture)
    {
        if (texture is null) return;

        if (Styling.FindDescendant<TextureRect>(button) is { } rect)
        {
            rect.Texture = texture;
            rect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            rect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            rect.Visible = true;
            return;
        }

        if (Styling.FindDescendant<Sprite2D>(button) is { } sprite)
        {
            sprite.Texture = texture;
            sprite.Visible = true;
            return;
        }

        Main.Logger.Warn($"No icon node on '{button.Name}'; it will keep the template's artwork.");
    }
}
