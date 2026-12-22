using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using Sts2Loc;

namespace Sts2MapStamps;

/// <summary>
/// The saved stamps and groups, persisted as JSON in the Godot user dir (never under mods/, because
/// the loader parses every .json there as a candidate mod manifest).
///
/// A stamp can belong to MANY groups, which is why <see cref="Stamp.Groups"/> is a list. v0.5 had a
/// single `group` string; <see cref="Load"/> migrates it so nobody loses their filing.
///
/// Groups are also stored in their own list rather than being derived from stamp membership. That
/// is deliberate: an empty group has to survive being created before anything is put in it, and a
/// group carries its own <see cref="StampGroup.Randomize"/> setting.
/// </summary>
public static class StampLibrary
{
    public sealed class Stamp
    {
        [JsonPropertyName("name")] public string Name { get; set; } = "";

        /// <summary>
        /// v0.5 and earlier: a single group name. Kept only so <see cref="Load"/> can migrate it,
        /// and written as null afterwards.
        /// </summary>
        [JsonPropertyName("group")] public string? LegacyGroup { get; set; }

        /// <summary>Names of every group this stamp belongs to. Empty means "Ungrouped".</summary>
        [JsonPropertyName("groups")] public List<string> Groups { get; set; } = new();

        /// <summary>
        /// One entry per stroke; each stroke is a flat [x,y,x,y,...] list, stored RELATIVE to the
        /// stamp's own top-left corner so it can be pasted at any position.
        /// </summary>
        [JsonPropertyName("strokes")] public List<List<float>> Strokes { get; set; } = new();

        [JsonIgnore] public int PointCount => Strokes.Sum(s => s.Count / 2);
    }

    public sealed class StampGroup
    {
        [JsonPropertyName("name")] public string Name { get; set; } = "";

        /// <summary>
        /// When true a paste picks a random member; when false it walks the members in order and
        /// loops back to the first.
        /// </summary>
        [JsonPropertyName("randomize")] public bool Randomize { get; set; }
    }

    private sealed class LibraryFile
    {
        [JsonPropertyName("_readme")] public string[] Readme { get; set; } = Array.Empty<string>();
        [JsonPropertyName("stamps")] public List<Stamp> Stamps { get; set; } = new();
        [JsonPropertyName("groups")] public List<StampGroup> Groups { get; set; } = new();
        [JsonPropertyName("emoji_recent")] public List<string> EmojiRecent { get; set; } = new();
    }

    private static readonly JsonSerializerOptions _json = new() { WriteIndented = true };

    private static List<Stamp> _stamps = new();
    private static List<StampGroup> _groups = new();
    private static List<string> _emojiRecent = new();

    public static IReadOnlyList<Stamp> Stamps => _stamps;
    public static IReadOnlyList<StampGroup> Groups => _groups;
    public static int Count => _stamps.Count;

    public static string Directory_ => Path.Combine(OS.GetUserDataDir(), "Sts2MapStamps");
    public static string FilePath => Path.Combine(Directory_, "stamps.json");

    // ----------------------------------------------------------------- load / save

    public static void Load()
    {
        try
        {
            System.IO.Directory.CreateDirectory(Directory_);
            if (!File.Exists(FilePath)) { _stamps = new(); _groups = new(); return; }

            var parsed = JsonSerializer.Deserialize<LibraryFile>(File.ReadAllText(FilePath), _json);
            _stamps = parsed?.Stamps ?? new List<Stamp>();
            _groups = parsed?.Groups ?? new List<StampGroup>();
            _emojiRecent = parsed?.EmojiRecent ?? new List<string>();

            int migrated = Migrate();
            RegisterMissingGroups();

            Main.Logger.Info($"Loaded {_stamps.Count} stamp(s) and {_groups.Count} group(s) from " +
                             FilePath + (migrated > 0 ? $" (migrated {migrated} single-group stamp(s))" : ""));

            if (migrated > 0) Save();
        }
        catch (Exception ex)
        {
            // Fail open: a broken library must not stop the game or the rest of the mod. The file is copied aside
            // first, since the next change (an emoji click is one) saves over it.
            _stamps = new();
            _groups = new();
            _emojiRecent = new();
            string kept = "";
            try
            {
                kept = $"{FilePath}.unreadable-{DateTime.Now:yyyyMMdd-HHmmss}";
                File.Copy(FilePath, kept, overwrite: true);
            }
            catch (Exception copy) { kept = $"(not kept: {copy.Message})"; }
            Main.Logger.Error($"Could not read {FilePath}, starting empty; the file was kept as {kept}: {ex.Message}");
        }
    }

    /// <summary>Fold the old single `group` field into the new list. Returns how many moved.</summary>
    private static int Migrate()
    {
        int moved = 0;
        foreach (var stamp in _stamps)
        {
            if (string.IsNullOrWhiteSpace(stamp.LegacyGroup)) continue;

            string name = stamp.LegacyGroup!.Trim();
            if (!stamp.Groups.Contains(name, StringComparer.CurrentCultureIgnoreCase))
                stamp.Groups.Add(name);

            stamp.LegacyGroup = null;
            moved++;
        }
        return moved;
    }

    /// <summary>Make sure every group a stamp references actually exists in the registry.</summary>
    private static void RegisterMissingGroups()
    {
        foreach (var name in _stamps.SelectMany(s => s.Groups).Distinct().ToList())
            if (FindGroup(name) is null)
                _groups.Add(new StampGroup { Name = name });
    }

    public static void Save()
    {
        try
        {
            System.IO.Directory.CreateDirectory(Directory_);
            var file = new LibraryFile
            {
                Readme = new[]
                {
                    "Slay the Spire 2 - Map Stamps. Saved map drawings you can paste repeatedly.",
                    "Points are relative to each stamp's top-left corner, in the map's drawing space.",
                    "A stamp may appear in several groups; a group can paste in order or at random.",
                    "Safe to hand-edit or delete; the mod rewrites this file when you change anything.",
                },
                Stamps = _stamps,
                Groups = _groups,
                EmojiRecent = _emojiRecent,
            };
            File.WriteAllText(FilePath, JsonSerializer.Serialize(file, _json));
        }
        catch (Exception ex)
        {
            Main.Logger.Error($"Could not save {FilePath}: {ex.Message}");
        }
    }

    // ----------------------------------------------------------------- stamps

    /// <summary>
    /// Store a set of strokes as a stamp, normalising them to their own bounding-box origin.
    /// </summary>
    /// <returns>The stamp, or null when there was nothing worth saving.</returns>
    public static Stamp? Add(List<List<Vector2>> strokes, string? name = null)
    {
        var stamp = Make(strokes, name ?? L.F("Stamp {0}", _stamps.Count + 1));
        if (stamp is null) return null;
        _stamps.Add(stamp);
        Save();
        return stamp;
    }

    /// <summary>A stamp from strokes, not added to the library.</summary>
    private static Stamp? Make(List<List<Vector2>> strokes, string name)
    {
        // 0.6.1: a single click is a dot, not nothing. Give it a second point so it saves and
        // pastes like the game's own dots (which start as two points half a pixel apart).
        var usable = strokes.Where(s => s.Count >= 1)
                            .Select(s => s.Count == 1 ? new List<Vector2> { s[0], s[0] + new Vector2(0f, 1f) } : s)
                            .ToList();
        if (usable.Count == 0) return null;

        float minX = usable.Min(s => s.Min(p => p.X));
        float minY = usable.Min(s => s.Min(p => p.Y));
        var origin = new Vector2(minX, minY);

        // Default names are in the player's language; saved as typed data from then on.
        var stamp = new Stamp { Name = name };
        foreach (var stroke in usable)
        {
            var flat = new List<float>(stroke.Count * 2);
            foreach (var p in stroke)
            {
                var r = p - origin;
                flat.Add(r.X);
                flat.Add(r.Y);
            }
            stamp.Strokes.Add(flat);
        }
        return stamp;
    }

    // ----------------------------------------------------------------- emoji

    /// <summary>Emoji keys, the most recent first. Kept in stamps.json, so a backup has them too.</summary>
    public static IReadOnlyList<string> EmojiRecent => _emojiRecent;

    private const int RecentKept = 24;

    public static void NoteEmoji(string key)
    {
        _emojiRecent.Remove(key);
        _emojiRecent.Insert(0, key);
        if (_emojiRecent.Count > RecentKept) _emojiRecent.RemoveRange(RecentKept, _emojiRecent.Count - RecentKept);
        Save();
    }

    /// <summary>Load an emoji for pasting without saving it as a stamp.</summary>
    internal static void UseEmoji(EmojiLibrary.Emoji emoji)
    {
        _transient = Make(EmojiLibrary.ToStrokes(emoji), $":{emoji.Name}:");
        _selectedGroup = null;
        NoteEmoji(emoji.Key);
    }

    /// <summary>Save an emoji as an ordinary stamp, named after it, so it can go in groups.</summary>
    internal static Stamp? AddEmoji(EmojiLibrary.Emoji emoji)
    {
        NoteEmoji(emoji.Key);
        return Add(EmojiLibrary.ToStrokes(emoji), $":{emoji.Name}:");
    }

    /// <summary>Rehydrate a stamp's strokes as points scaled, then offset to <paramref name="anchor"/>.</summary>
    public static List<List<Vector2>> StrokesAt(Stamp stamp, Vector2 anchor, float scale = 1f)
    {
        var result = new List<List<Vector2>>(stamp.Strokes.Count);
        foreach (var flat in stamp.Strokes)
        {
            var points = new List<Vector2>(flat.Count / 2);
            for (int i = 0; i + 1 < flat.Count; i += 2)
                points.Add(new Vector2(flat[i], flat[i + 1]) * scale + anchor);
            result.Add(points);
        }
        return result;
    }

    public static Stamp? Newest => _stamps.Count > 0 ? _stamps[^1] : null;

    public static void Rename(Stamp stamp, string name)
    {
        stamp.Name = string.IsNullOrWhiteSpace(name) ? stamp.Name : name.Trim();
        Save();
    }

    public static void Delete(Stamp stamp)
    {
        if (!_stamps.Remove(stamp)) return;
        if (ReferenceEquals(_selectedStamp, stamp)) _selectedStamp = null;
        Save();
    }

    /// <summary>Stamps by group, ungrouped last. A stamp in several groups appears in each.</summary>
    public static IEnumerable<(string Group, List<Stamp> Stamps)> ByGroup()
    {
        foreach (var group in _groups.OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase))
            yield return (group.Name, MembersOf(group));

        var loose = _stamps.Where(s => s.Groups.Count == 0).ToList();
        if (loose.Count > 0) yield return (L.T("Ungrouped"), loose);      // display only
    }

    // ----------------------------------------------------------------- groups

    public static StampGroup? FindGroup(string name) =>
        _groups.FirstOrDefault(g => string.Equals(g.Name, name, StringComparison.CurrentCultureIgnoreCase));

    public static List<Stamp> MembersOf(StampGroup group) =>
        _stamps.Where(s => s.Groups.Contains(group.Name, StringComparer.CurrentCultureIgnoreCase)).ToList();

    public static bool IsInGroup(Stamp stamp, StampGroup group) =>
        stamp.Groups.Contains(group.Name, StringComparer.CurrentCultureIgnoreCase);

    /// <summary>Create a group with a name that is not taken yet.</summary>
    public static StampGroup CreateGroup()
    {
        string name;
        int n = _groups.Count + 1;
        do { name = L.F("Group {0}", n++); } while (FindGroup(name) is not null);

        var group = new StampGroup { Name = name };
        _groups.Add(group);
        Save();
        return group;
    }

    /// <summary>Rename a group, carrying every member's membership across with it.</summary>
    public static bool RenameGroup(StampGroup group, string name)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0) return false;

        // Allow changing only the casing of the group's own name, but not colliding with another.
        var clash = FindGroup(name);
        if (clash is not null && !ReferenceEquals(clash, group)) return false;

        string old = group.Name;
        group.Name = name;

        foreach (var stamp in _stamps)
            for (int i = 0; i < stamp.Groups.Count; i++)
                if (string.Equals(stamp.Groups[i], old, StringComparison.CurrentCultureIgnoreCase))
                    stamp.Groups[i] = name;

        Save();
        return true;
    }

    public static void DeleteGroup(StampGroup group)
    {
        _groups.Remove(group);

        foreach (var stamp in _stamps)
            stamp.Groups.RemoveAll(g => string.Equals(g, group.Name, StringComparison.CurrentCultureIgnoreCase));

        if (ReferenceEquals(_selectedGroup, group)) _selectedGroup = null;
        _sequence.Remove(group.Name);
        Save();
    }

    public static void ToggleMembership(Stamp stamp, StampGroup group)
    {
        if (IsInGroup(stamp, group))
            stamp.Groups.RemoveAll(g => string.Equals(g, group.Name, StringComparison.CurrentCultureIgnoreCase));
        else
            stamp.Groups.Add(group.Name);

        Save();
    }

    public static void SetRandomize(StampGroup group, bool randomize)
    {
        group.Randomize = randomize;
        _sequence.Remove(group.Name);       // start the walk again under the new rule
        Save();
    }

    // ----------------------------------------------------------------- paste material

    private static Stamp? _selectedStamp;

    /// <summary>An emoji loaded for pasting that isn't in the library. Picking a stamp or a group replaces it.</summary>
    private static Stamp? _transient;
    private static StampGroup? _selectedGroup;

    /// <summary>Per-group position in the sequential walk. In memory only, by design.</summary>
    private static readonly Dictionary<string, int> _sequence = new();

    /// <summary>The group being pasted from, or null when a single stamp is the material.</summary>
    public static StampGroup? SelectedGroup =>
        _selectedGroup is not null && _groups.Contains(_selectedGroup) ? _selectedGroup : null;

    /// <summary>
    /// The single stamp being pasted. Falls back to the newest so the paster is usable the moment a
    /// stamp exists, and never returns one that has since been deleted.
    /// </summary>
    public static Stamp? Selected
    {
        get
        {
            if (_transient is not null) return _transient;
            if (_selectedStamp is not null && _stamps.Contains(_selectedStamp)) return _selectedStamp;
            _selectedStamp = Newest;
            return _selectedStamp;
        }
        set
        {
            _selectedStamp = value;
            _transient = null;
            _selectedGroup = null;          // choosing a stamp replaces a group as the material
        }
    }

    public static void UseGroup(StampGroup group)
    {
        _selectedGroup = group;
        _transient = null;
        _sequence.Remove(group.Name);       // "the first time" means the first member
    }

    /// <summary>What the paster is currently loaded with, for captions.</summary>
    public static string PasteTargetName
    {
        get
        {
            if (SelectedGroup is { } group)
            {
                int n = MembersOf(group).Count;
                return (n == 1, group.Randomize) switch
                {
                    (true, true)   => L.F("{0} ({1} stamp, random)", group.Name, n),
                    (true, false)  => L.F("{0} ({1} stamp, in order)", group.Name, n),
                    (false, true)  => L.F("{0} ({1} stamps, random)", group.Name, n),
                    (false, false) => L.F("{0} ({1} stamps, in order)", group.Name, n),
                };
            }
            return Selected?.Name ?? L.T("nothing");
        }
    }

    /// <summary>
    /// The stamp to put down for this paste, advancing the group walk if a group is loaded.
    ///
    /// Sequential is the default: paste 1 lays the first member, paste 2 the second, and it loops
    /// once it runs out. Randomize picks a member at random each time instead.
    /// </summary>
    public static Stamp? NextPaste()
    {
        var group = SelectedGroup;
        if (group is null) return Selected;

        var members = MembersOf(group);
        if (members.Count == 0) return null;

        if (group.Randomize)
            return members[System.Random.Shared.Next(members.Count)];

        int index = _sequence.TryGetValue(group.Name, out int stored) ? stored : 0;
        if (index >= members.Count) index = 0;

        _sequence[group.Name] = index + 1 >= members.Count ? 0 : index + 1;
        return members[index];
    }

    /// <summary>True when there is anything at all to paste.</summary>
    public static bool HasPasteMaterial =>
        SelectedGroup is { } group ? MembersOf(group).Count > 0 : Selected is not null;

    // ----------------------------------------------------------------- geometry

    /// <summary>Bounding size of a stamp, for scaling a preview.</summary>
    public static Vector2 SizeOf(Stamp stamp)
    {
        float maxX = 0f, maxY = 0f;
        foreach (var flat in stamp.Strokes)
            for (int i = 0; i + 1 < flat.Count; i += 2)
            {
                if (flat[i] > maxX) maxX = flat[i];
                if (flat[i + 1] > maxY) maxY = flat[i + 1];
            }
        return new Vector2(Math.Max(maxX, 1f), Math.Max(maxY, 1f));
    }

    /// <summary>Strokes in the stamp's own space (origin at 0,0), for previews.</summary>
    public static List<List<Vector2>> RawStrokes(Stamp stamp) => StrokesAt(stamp, Vector2.Zero);
}
