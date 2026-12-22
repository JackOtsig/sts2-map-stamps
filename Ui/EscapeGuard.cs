using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace Sts2MapStamps.Ui;

/// <summary>
/// Escape closes one of our things (paste mode, the picker, a stamp page) and nothing under it, through the game's
/// own hotkeys, where the newest binding gets the key. Each open thing has its own guard, so they stack: the picker
/// opened over an armed paste closes first, and the paste keeps its guard.
///
/// One Escape reaches the hotkeys as several actions (cancel and pause-and-back) on press and on release, and the
/// map's Back button takes all of them. So after Escape closes our thing, its guard keeps taking those for a moment;
/// otherwise the map closes too.
///
/// The guard's bindings belong to a plain node under the screen the thing is on. On game 0.115 the hotkeys skip
/// bindings of a screen that another screen covers (the deck view over the map), so a covered paste doesn't take
/// that screen's Escape. Game 0.111 has no owners: there the newest binding always wins.
/// </summary>
internal sealed class EscapeGuard
{
    /// <summary>The same inputs as the map's Back button (NBackButton.Hotkeys, on both game versions).</summary>
    private static readonly string[] BackKeys = [MegaInput.cancel, MegaInput.pauseAndBack, MegaInput.back];

    private readonly Node _owner;
    private Action? _onEscape;
    private bool _escaping, _dropped;

    private EscapeGuard(Node owner, Action onEscape)
    {
        _owner = owner;
        _onEscape = onEscape;
    }

    /// <summary>From now on Escape calls <paramref name="onEscape"/>, once. Null when the game has no hotkeys yet.</summary>
    internal static EscapeGuard? Take(Node under, Action onEscape)
    {
        if (NHotkeyManager.Instance is null || !GodotObject.IsInstanceValid(under) || !under.IsInsideTree()) return null;
        var owner = new Node { Name = "Sts2EscapeGuard" };
        under.AddChild(owner);
        var guard = new EscapeGuard(owner, onEscape);
        owner.TreeExiting += guard.Drop;      // the screen went away
        guard.Bind(true);
        return guard;
    }

    /// <summary>Closed some other way: give Escape back, unless an Escape is still being taken.</summary>
    internal void Release()
    {
        _onEscape = null;
        if (!_escaping) Drop();
    }

    /// <summary>Escape was handled before the hotkeys saw it (a shortcut, a text box): close, and take what follows.</summary>
    internal void Escaped() => Pressed();

    private void Pressed()
    {
        if (_escaping || _dropped) return;
        _escaping = true;
        var then = _onEscape;
        _onEscape = null;
        then?.Invoke();
        DropAfter(0.6);     // in case no release comes through the hotkeys
    }

    private void Released()
    {
        if (_escaping) DropAfter(0.25);
    }

    private void DropAfter(double seconds)
    {
        if (_dropped || !GodotObject.IsInstanceValid(_owner) || !_owner.IsInsideTree()) { Drop(); return; }
        _owner.GetTree().CreateTimer(seconds).Timeout += Drop;
    }

    private void Drop()
    {
        if (_dropped) return;
        _dropped = true;
        _onEscape = null;
        Bind(false);
        if (GodotObject.IsInstanceValid(_owner) && !_owner.IsQueuedForDeletion()) _owner.QueueFree();
    }

    private void Bind(bool on)
    {
        if (NHotkeyManager.Instance is not { } hotkeys) return;
        foreach (var key in BackKeys)
        {
#if STS2_BETA
            if (on) { hotkeys.PushHotkeyPressedBinding(key, _owner, Pressed); hotkeys.PushHotkeyReleasedBinding(key, _owner, Released); }
            else { hotkeys.RemoveHotkeyPressedBinding(key, _owner, Pressed); hotkeys.RemoveHotkeyReleasedBinding(key, _owner, Released); }
#else
            if (on) { hotkeys.PushHotkeyPressedBinding(key, Pressed); hotkeys.PushHotkeyReleasedBinding(key, Released); }
            else { hotkeys.RemoveHotkeyPressedBinding(key, Pressed); hotkeys.RemoveHotkeyReleasedBinding(key, Released); }
#endif
        }
    }
}
