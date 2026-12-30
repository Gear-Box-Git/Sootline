using Godot;
using Sootline.Core;
namespace Sootline.Game;

public enum CaptureOutcome : byte
{
    Bound,
    /// <summary>Another action had this control; it received the old one, so nothing is left unbound.</summary>
    Swapped,
    /// <summary>A second player on the same keyboard uses this key. Nothing changed.</summary>
    TakenByPlayer,
    Cancelled,
}
public readonly record struct CaptureResult(CaptureOutcome Outcome, Binding Binding, Act Other = default, int OtherPlayer = -1);

/// <summary>Listens to raw events for what polling cannot see: left and right modifier keys, quick taps, joining, lost pads and rebinding.</summary>
public partial class InputHub : Node
{
    static InputHub? _i;
    static readonly HashSet<(int key, int side)> Sided = [];
    static readonly List<int> Pads = []; static readonly Dictionary<int, string> Guids = [], PadNames = [];
    static readonly ulong[] TapAt = new ulong[PlayerInput.MaxPlayers * 32];
    static readonly bool[] Was = new bool[PlayerInput.MaxPlayers * 32], Now = new bool[PlayerInput.MaxPlayers * 32]; static readonly float[] Repeat = new float[PlayerInput.MaxPlayers * 32];
    public static int LastPad { get; private set; } = -1;
    public static bool LastWasPad { get; private set; }
    public static BindSet LastKeySet { get; private set; } = BindSet.KeyLeft;
    public static IEnumerable<int> AllPads => Pads.Order();
    public static int PadCount => Pads.Count;
    public static int PadAt(int i) => Pads[i];
    public static string GuidOf(int pad) => Guids.GetValueOrDefault(pad, "");
    public static string NameOf(int pad) => PadNames.GetValueOrDefault(pad, "");

    internal static void Ensure()
    {
        if (_i != null || Engine.GetMainLoop() is not SceneTree t) return;
        _i = new InputHub { Name = "InputHub", ProcessMode = ProcessModeEnum.Always, ProcessPriority = -100 };
        t.Root.CallDeferred(Node.MethodName.AddChild, _i);
        foreach (int p in Godot.Input.GetConnectedJoypads()) Add(p);
    }
    static void Add(int p) { if (!Pads.Contains(p)) Pads.Add(p); bool real = Godot.Input.GetConnectedJoypads().Contains(p); Guids[p] = real ? Godot.Input.GetJoyGuid(p) : ""; PadNames[p] = real ? Godot.Input.GetJoyName(p) : ""; } // a walk plugs in pads that are not there
    public override void _Ready() => Godot.Input.JoyConnectionChanged += OnJoy;
    public override void _ExitTree() { Godot.Input.JoyConnectionChanged -= OnJoy; if (_i == this) _i = null; }
    static void OnJoy(long pad, bool on) { if (on) Add((int)pad); else Pads.Remove((int)pad); PlayerInput.OnPad((int)pad, on); }
    public override void _Notification(int what) { if (what == NotificationApplicationFocusOut) Sided.Clear(); }

    // ---------------------------------------------------------------- polling
    internal static float Value(Binding b, int pad)
    {
        switch (b.Kind)
        {
            case BindKind.Key: return b.Side != 0 ? Sided.Contains((b.Code, b.Side)) ? 1 : 0 : Godot.Input.IsPhysicalKeyPressed((Key)b.Code) ? 1 : 0;
            case BindKind.Button: return pad >= 0 && Godot.Input.IsJoyButtonPressed(pad, (JoyButton)b.Code) ? 1 : 0;
            case BindKind.Axis: return pad < 0 ? 0 : Mathf.Max(0, Godot.Input.GetJoyAxis(pad, (JoyAxis)b.Code) * (b.Side < 0 ? -1 : 1));
            default: return 0;
        }
    }
    static int Slot(int player, Act a) => player * 32 + (int)a;
    /// <summary>A press from the last tenth of a second that polling may have missed. Consumed when read.</summary>
    internal static bool TakeTap(int player, Act a)
    {
        ref ulong t = ref TapAt[Slot(player, a)]; if (t == 0) return false;
        bool fresh = Time.GetTicksMsec() - t < 100; t = 0; return fresh;
    }
    static readonly InputDevice[] Seen = new InputDevice[PlayerInput.MaxPlayers];
    public override void _Process(double delta)
    {
        for (int p = 0; p < PlayerInput.MaxPlayers; p++)
        {
            // A button still down when a device changes hands is not a new press, or one press would go through two pages.
            bool handed = Seen[p] != PlayerInput.Device(p); Seen[p] = PlayerInput.Device(p);
            if (PlayerInput.Device(p).Kind == DeviceKind.None) { for (int i = 0; i < 32; i++) Was[p * 32 + i] = Now[p * 32 + i] = false; continue; }
            for (var a = Act.Pause; (int)a < InputProfile.Actions; a++)
            {
                // A tap can begin and end between two slow frames. The event remembers it.
                int i = Slot(p, a); bool tap = TakeTap(p, a), h = PlayerInput.Held(p, a) || tap; Now[i] = h && !Was[i] && !handed; if (handed) Repeat[i] = .38f;
                bool dir = a is >= Act.MenuUp and <= Act.MenuRight;
                if (Now[i]) Repeat[i] = .38f; else if (h && dir && (Repeat[i] -= (float)delta) <= 0) { Repeat[i] = .11f; Now[i] = true; }
                Was[i] = h;
            }
        }
    }
    internal static bool Pressed(Act a, int player)
    {
        if (Capturing) return false;
        if (player >= 0) return Now[Slot(player, a)];
        for (int p = 0; p < PlayerInput.MaxPlayers; p++) if (Now[Slot(p, a)]) return true;
        return false;
    }

    // ---------------------------------------------------------------- events
    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey k)
        {
            int side = SideOf(k); int code = (int)Code(k);
            if (side != 0) { if (k.Pressed) Sided.Add((code, side)); else Sided.Remove((code, side)); }
            if (!k.Pressed || k.Echo) return;
            if (_done != null) { Capture(k.PhysicalKeycode == Key.Escape && _act != Act.Pause ? default : Binding.K((Key)code, side), true); GetViewport().SetInputAsHandled(); return; }
            var set = Owns(BindSet.KeyRight, code, side) && !Owns(BindSet.KeyLeft, code, side) ? BindSet.KeyRight : BindSet.KeyLeft;
            if (Grab(set == BindSet.KeyLeft ? InputDevice.KeyLeft : InputDevice.KeyRight, k.PhysicalKeycode == Key.Escape, Owns(set, code, side))) return;
            Used(false, set, -1); Tap(Binding.K((Key)code, side), -1);
            // Someone whose pad died may press anything but Pause.
            if (Is(set, code, side, Act.Accept) || PlayerInput.AnyLost && Owns(set, code, side) && !Is(set, code, side, Act.Pause)) PlayerInput.OnFreePress(set == BindSet.KeyLeft ? InputDevice.KeyLeft : InputDevice.KeyRight);
        }
        else if (e is InputEventJoypadButton b && b.Pressed)
        {
            if (_done != null) { Capture(b.ButtonIndex == JoyButton.Start && _act != Act.Pause ? default : Binding.B(b.ButtonIndex), false); GetViewport().SetInputAsHandled(); return; }
            if (Grab(InputDevice.ForPad(b.Device), false, true)) return;
            Used(true, LastKeySet, b.Device); Tap(Binding.B(b.ButtonIndex), b.Device);
            if (b.ButtonIndex is not (JoyButton.B or JoyButton.Back) || PlayerInput.AnyLost) PlayerInput.OnFreePress(InputDevice.ForPad(b.Device));
        }
        else if (e is InputEventJoypadMotion m)
        {
            if (_done != null) { if (Mathf.Abs(m.AxisValue) > .65f) Capture(Binding.X(m.Axis, m.AxisValue < 0 ? -1 : 1), false); return; }
            if (_grab != null || Mathf.Abs(m.AxisValue) < .35f) return;
            Used(true, LastKeySet, m.Device);
        }
        else if (e is InputEventMouseButton { Pressed: true } && Capturing && Time.GetTicksMsec() >= _from) { if (_grab != null) { var g = _grab; _grab = null; g(InputDevice.None); } else CancelCapture(); GetViewport().SetInputAsHandled(); }
    }
    static Key Code(InputEventKey k) => k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode;
    /// <summary>Shift, Ctrl and Alt exist twice. Two players on one keyboard need them told apart.</summary>
    static int SideOf(InputEventKey k) => Code(k) is not (Key.Shift or Key.Ctrl or Key.Alt) ? 0 : k.Location == KeyLocation.Right ? 2 : 1;
    static bool Owns(BindSet s, int code, int side) { for (var a = Act.SteerLeft; (int)a < InputProfile.Actions; a++) if (Is(s, code, side, a)) return true; return false; }
    static bool Is(BindSet s, int code, int side, Act a) { var p = PlayerInput.Profile(0); var b = Binding.K((Key)code, side); return p.Get(s, a) == b || p.Get(s, a, 1) == b; }
    static void Used(bool pad, BindSet set, int index)
    {
        if (LastWasPad == pad && LastKeySet == set && (!pad || LastPad == index)) return;
        LastWasPad = pad; LastKeySet = set; if (pad) LastPad = index;
        // With everyone on a device of their own no prompt depends on who pressed last. Two players would otherwise redraw every prompt all race long.
        if (PlayerInput.Device(0).Kind is not (DeviceKind.Pad or DeviceKind.KeyLeft or DeviceKind.KeyRight)) PlayerInput.Touch();
    }
    static void Tap(Binding b, int pad)
    {
        ulong now = Time.GetTicksMsec();
        for (int p = 0; p < PlayerInput.MaxPlayers; p++)
        {
            var d = PlayerInput.Device(p); var pr = PlayerInput.Profile(p);
            for (var a = Act.Turbo; (int)a < InputProfile.Actions; a++)
                for (int s = 0; s < InputProfile.Sets; s++)
                {
                    var set = (BindSet)s;
                    bool mine = d.Kind == DeviceKind.Any || (set == BindSet.Pad ? d.Kind == DeviceKind.Pad && d.Pad == pad : d.Kind == DeviceKind.Keyboard || d.Kind == (set == BindSet.KeyLeft ? DeviceKind.KeyLeft : DeviceKind.KeyRight));
                    if (mine && (pr.Get(set, a) == b || pr.Get(set, a, 1) == b)) TapAt[Slot(p, a)] = now;
                }
        }
    }

    // ---------------------------------------------------------------- rebinding
    static Action<CaptureResult>? _done; static int _player, _slot; static BindSet _set; static Act _act; static ulong _from;
    public static bool Capturing => _done != null || _grab != null;
    static Action<InputDevice>? _grab;
    /// <summary>Waits for a press on any device and says which device it was. None if cancelled.</summary>
    public static void BeginGrab(Action<InputDevice> done) { Ensure(); _from = Time.GetTicksMsec() + 120; _grab = done; }
    public static void CancelGrab() => _grab = null;
    bool Grab(InputDevice d, bool cancel, bool known)
    {
        if (_grab == null) return false; GetViewport().SetInputAsHandled(); if (Time.GetTicksMsec() < _from || !cancel && !known) return true;
        var g = _grab; _grab = null; g(cancel ? InputDevice.None : d); return true;
    }
    /// <summary>
    /// Waits for the next control on the right kind of device and binds it. Esc or Menu cancels.
    /// If another action in the same group uses it, the two swap. Saves on success.
    /// </summary>
    public static void BeginCapture(int player, BindSet set, Act act, int slot, Action<CaptureResult> done)
    { Ensure(); _player = player; _set = set; _act = act; _slot = slot; _from = Time.GetTicksMsec() + 120; _done = done; }
    public static void CancelCapture() => Finish(new(CaptureOutcome.Cancelled, default));
    static void Finish(CaptureResult r) { var d = _done; _done = null; d?.Invoke(r); }
    static void Capture(Binding b, bool key)
    {
        // Ignore the press that opened the prompt, and presses on the wrong kind of device. Cancel works from either.
        if (Time.GetTicksMsec() < _from) return;
        if (b.Empty) { CancelCapture(); return; }
        if (key == (_set == BindSet.Pad)) return;
        var p = PlayerInput.Profile(_player);
        if (key)
        {
            var other = _set == BindSet.KeyLeft ? BindSet.KeyRight : BindSet.KeyLeft; var kind = other == BindSet.KeyLeft ? DeviceKind.KeyLeft : DeviceKind.KeyRight;
            for (int o = 0; o < PlayerInput.MaxPlayers; o++)
                if (o != _player && PlayerInput.Device(o).Kind == kind && PlayerInput.Profile(o).Find(other, b, _act, -1) is { } used) { Finish(new(CaptureOutcome.TakenByPlayer, b, used.act, o)); return; }
        }
        var old = p.Get(_set, _act, _slot); var clash = p.Find(_set, b, _act, _slot);
        // Alone, both keyboard halves drive one craft. A key in the other half would do two things at once, so that one gets the freed key.
        Act? across = null; var half = _set == BindSet.KeyLeft ? BindSet.KeyRight : BindSet.KeyLeft;
        if (key && p.Find(half, b, _act, -1) is { } far) { p.Set(half, far.act, far.slot, old); if (p.Get(half, far.act).Empty) { p.Set(half, far.act, 0, p.Get(half, far.act, 1)); p.Set(half, far.act, 1, default); } if (far.act != _act) across = far.act; }
        p.Set(_set, _act, _slot, b);
        if (clash is { } c)
        {
            // A second slot may go empty; a main one takes the freed control, or its own spare.
            p.Set(_set, c.act, c.slot, old);
            if (p.Get(_set, c.act).Empty) { p.Set(_set, c.act, 0, p.Get(_set, c.act, 1)); p.Set(_set, c.act, 1, default); }
            if (p.Get(_set, c.act).Empty) { p.Set(_set, c.act, 0, b); p.Set(_set, _act, _slot, old); Finish(new(CaptureOutcome.Cancelled, b, c.act)); return; }
            PlayerInput.Save(); Finish(new(CaptureOutcome.Swapped, b, c.act)); return;
        }
        PlayerInput.Save(); Finish(across is { } x ? new(CaptureOutcome.Swapped, b, x) : new(CaptureOutcome.Bound, b));
    }
}

/// <summary>Vibration by race event. Strength follows Settings.Vibration; 0 turns it off.</summary>
public static class Rumble
{
    public static void Play(int player, float weak, float strong, float seconds)
    {
        if (player < 0 || Settings.Vibration <= 0) return;
        var d = PlayerInput.Device(player); int pad = d.Kind == DeviceKind.Pad ? d.Pad : d.Kind == DeviceKind.Any && InputHub.LastWasPad ? InputHub.LastPad : -1;
        if (pad >= 0) Godot.Input.StartJoyVibration(pad, Mathf.Min(1, weak * Settings.Vibration), Mathf.Min(1, strong * Settings.Vibration), seconds);
    }
    public static void On(in RaceEvent e, Craft me)
    {
        int p = me.Player, i = me.Index; if (p < 0) return;
        bool byMe = e.A == i, toMe = e.B == i;
        switch (e.Kind)
        {
            case Ev.RocketHit or Ev.WaterWallHit or Ev.SlamHit or Ev.ChargeBurst or Ev.Wrecked when toMe: Play(p, .6f, 1, e.Kind == Ev.Wrecked ? .7f : .4f); break;
            case Ev.VentHit when toMe: Play(p, .7f, .8f, .3f); break;
            case Ev.Surge when byMe: Play(p, .4f, .2f, .2f); break;
            case Ev.Strike when toMe: Play(p, 1, .7f, .5f); break;
            case Ev.ChargePassed when toMe || byMe: Play(p, .9f, .3f, .25f); break;
            case Ev.StrikeWarn when toMe: Play(p, .35f, 0, .5f); break;
            case Ev.ChargeTick when byMe: Play(p, e.Value < 3.1f ? .7f : .3f, e.Value < 3.1f ? .4f : 0, .1f); break;
            case Ev.RocketReflected when byMe: Play(p, .9f, .5f, .16f); break;
            case Ev.RocketBlocked when byMe: Play(p, .5f, .5f, .14f); break;
            case Ev.Slammed when byMe: Play(p, .3f, .8f, .2f); break;
            case Ev.WallHit when byMe && e.Value > .12f: Play(p, e.Value * .7f, e.Value, .1f + e.Value * .15f); break;
            case Ev.Bump when byMe || toMe: Play(p, e.Value * .6f, e.Value * .5f, .1f); break;
            case Ev.Fired when byMe: Play(p, .3f, .35f, .1f); break;
            case Ev.TurboOn when byMe: Play(p, .3f, .1f, .18f); break;
            case Ev.Landed when byMe: Play(p, .2f, Mathf.Min(.8f, e.Value * .5f), .15f); break;
            case Ev.Go: Play(p, .3f, .3f, .2f); break;
        }
    }
}
