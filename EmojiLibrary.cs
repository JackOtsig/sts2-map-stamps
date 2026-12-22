using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;
using Godot;
using Sts2Loc;

namespace Sts2MapStamps;

/// <summary>
/// Discord's emoji as line stamps. The shapes are traced offline from Twemoji (the artwork Discord uses) by
/// tools/emoji-stamps/build.py and embedded in this DLL as Emoji/emoji.tsv, which is plain text: one emoji per line,
/// <c>codepoints TAB category TAB names TAB zh TAB zh-Hant TAB strokes</c>. A stroke is a run of four hex digits per
/// point, x then y, 0..255 across the emoji's box; "~" marks a hatching stroke.
///
/// Map drawings are one colour, so skin tones would all look the same: only the untoned emoji are in the file, and
/// searching for a toned name (":thumbsup_tone3:") finds the untoned one.
/// </summary>
internal static class EmojiLibrary
{
    internal const string Credit = "Emoji shapes traced from Twemoji (© Twitter, Inc and other contributors, CC-BY 4.0), " +
                                   "redrawn as single-colour lines.";

    /// <summary>Discord's emoji picker categories, in its order.</summary>
    internal static readonly string[] Categories = ["people", "nature", "food", "activity", "travel", "objects", "symbols", "flags"];

    private const float Grid = 255f;

    internal sealed class Emoji
    {
        public required string Key { get; init; }
        public required string Category { get; init; }
        public required string[] Names { get; init; }
        public required string Zh { get; init; }
        public required string Zht { get; init; }
        public required string Data { get; init; }

        private List<Vector2[]>? _strokes;

        /// <summary>The strokes in the 0..255 box, decoded the first time they're needed.</summary>
        public List<Vector2[]> Strokes => _strokes ??= Decode(Data);

        public string Name => Names[0];

        /// <summary>":name:", with the Chinese name after it when the game is in Chinese.</summary>
        public string Label => L.Lang switch
        {
            "zhs" when Zh.Length > 0 => $":{Name}: {Zh}",
            "zht" when Zht.Length > 0 => $":{Name}: {Zht}",
            _ => $":{Name}:",
        };
    }

    private static List<Emoji>? _all;

    internal static IReadOnlyList<Emoji> All => _all ??= Load();

    private static List<Emoji> Load()
    {
        var list = new List<Emoji>();
        var clock = Stopwatch.StartNew();
        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Sts2MapStamps.Emoji.emoji.tsv");
            if (stream is null) { Main.Logger.Error("The emoji data is missing from the DLL."); return list; }
            using var reader = new StreamReader(stream);
            while (reader.ReadLine() is { } line)
            {
                if (line.Length == 0 || line[0] == '#') continue;
                var f = line.Split('\t');
                if (f.Length < 6) continue;
                list.Add(new Emoji { Key = f[0], Category = f[1], Names = f[2].Split(' '), Zh = f[3], Zht = f[4], Data = f[5] });
            }
            Main.Logger.Info($"Loaded {list.Count} emoji in {clock.ElapsedMilliseconds} ms.");
        }
        catch (Exception ex)
        {
            Main.Logger.Error($"Could not read the emoji data: {ex.Message}");
        }
        return list;
    }

    private static List<Vector2[]> Decode(string data)
    {
        var strokes = new List<Vector2[]>();
        foreach (var part in data.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var s = part.TrimStart('~');
            var points = new Vector2[s.Length / 4];
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector2(Convert.ToInt32(s.Substring(i * 4, 2), 16), Convert.ToInt32(s.Substring(i * 4 + 2, 2), 16));
            if (points.Length >= 2) strokes.Add(points);
        }
        return strokes;
    }

    internal static IEnumerable<Emoji> InCategory(string category) => All.Where(e => e.Category == category);

    /// <summary>Skin tone endings Discord adds to names, one or two ("_tone1_tone2" on two-person emoji): "_tone3", "_medium_dark_skin_tone".</summary>
    private static readonly Regex ToneSuffix = new(@"(?:_(?:tone[1-5]|(?:(?:medium_)?(?:light|dark)|medium)_skin_tone))+$", RegexOptions.Compiled);

    /// <summary>
    /// Emoji named exactly the query, then those whose name starts with it, then those whose name contains it, then those whose Chinese name
    /// contains it. Colons and skin tones are ignored.
    /// </summary>
    internal static List<Emoji> Search(string query)
    {
        string raw = query.Trim();
        string q = ToneSuffix.Replace(raw.Trim(':').ToLowerInvariant().Replace(' ', '_'), "");
        if (q.Length == 0) return [];
        var exact = new List<Emoji>();
        var starts = new List<Emoji>();
        var contains = new List<Emoji>();
        var chinese = new List<Emoji>();
        foreach (var e in All)
        {
            if (e.Names.Contains(q)) exact.Add(e);
            else if (e.Names.Any(n => n.StartsWith(q, StringComparison.Ordinal))) starts.Add(e);
            else if (e.Names.Any(n => n.Contains(q, StringComparison.Ordinal))) contains.Add(e);
            else if (e.Zh.Contains(raw, StringComparison.Ordinal) || e.Zht.Contains(raw, StringComparison.Ordinal)) chinese.Add(e);
        }
        return [.. exact, .. starts, .. contains, .. chinese];
    }

    internal static Emoji? Find(string key) => All.FirstOrDefault(e => e.Key == key);

    /// <summary>The emoji as strokes in the map's drawing space, <see cref="ModMenuPage.EmojiSize"/> wide.</summary>
    internal static List<List<Vector2>> ToStrokes(Emoji emoji)
    {
        float scale = ModMenuPage.EmojiSize / Grid;
        double tolerance = ModMenuPage.Detail switch
        {
            ModMenuPage.EmojiDetail.Low => 1.5,
            ModMenuPage.EmojiDetail.High => 0.0,
            _ => 0.6,
        };
        return emoji.Strokes
            .Select(s => MapLineReader.Simplify(s.Select(p => p * scale).ToList(), tolerance))
            .Where(s => s.Count >= 2)
            .ToList();
    }
}
