using System.Text.Json;
using Godot;
using Sootline.Core;
namespace Sootline.Game;

public enum DeviceKind : byte
{
    None, Pad, KeyLeft, KeyRight,
    /// <summary>Both keyboard halves for one player.</summary>
    Keyboard,
    /// <summary>Solo play: every pad and the whole keyboard. Prompts follow whichever was touched last.</summary>
    Any,
}
/// <summary>Help one player asks for on the join page, so an expert and a beginner can share a screen.</summary>
public enum DrivingHelp : byte { None, Steering, Full }
public readonly record struct InputDevice(DeviceKind Kind, int Pad = -1)
{
    public static readonly InputDevice None = new(DeviceKind.None), KeyLeft = new(DeviceKind.KeyLeft), KeyRight = new(DeviceKind.KeyRight), Keyboard = new(DeviceKind.Keyboard), Any = new(DeviceKind.Any);
    public static InputDevice ForPad(int i) => new(DeviceKind.Pad, i);
    public string Label => Kind switch { DeviceKind.Pad => $"Pad {Pad + 1}", DeviceKind.KeyLeft => "Keyboard, left half", DeviceKind.KeyRight => "Keyboard, right half", DeviceKind.Keyboard => "Keyboard", DeviceKind.Any => "Any device", _ => "No device" };
}

/// <summary>
/// Local players' controls: who holds which device, what each button does, and the CraftInput it makes.
/// Read is called once per tick per player. Everything else is for menus and prompts.
/// </summary>
public static class PlayerInput
{
    public const int MaxPlayers = 4;
    const string File = "user://input.json";
    static readonly InputProfile[] Profiles = [new(), new(), new(), new()];
    static readonly InputDevice[] Devices = [InputDevice.Any, InputDevice.None, InputDevice.None, InputDevice.None];
    static readonly bool[] LostPad = new bool[MaxPlayers];
    static readonly string[] LostGuid = ["", "", "", ""];
    static readonly int[] LostIndex = [-1, -1, -1, -1];
    static readonly float[] KeyRamp = new float[MaxPlayers];
    static readonly DrivingHelp?[] OwnHelp = new DrivingHelp?[MaxPlayers];
    static readonly Assists[] Help = [new(), new(), new(), new()];

    /// <summary>A player's pad went away. The race must pause until PadRestored.</summary>
    public static event Action<int>? PadLost;
    public static event Action<int>? PadRestored;
    /// <summary>A free device pressed Accept. Join screens assign it to the next player.</summary>
    public static event Action<InputDevice>? JoinPressed;
    public static event Action? DevicesChanged;
    /// <summary>Goes up when bindings, devices or the last-used device change. Prompts redraw on it.</summary>
    public static int Version { get; private set; }
    internal static void Touch() => Version++;

    static PlayerInput() { Load(); InputHub.Ensure(); }

    // ---------------------------------------------------------------- devices
    public static InputProfile Profile(int player) => Profiles[player];
    public static InputDevice Device(int player) => Devices[player];
    /// <summary>Gives a device to a player. Anyone else holding it, or part of it, loses it.</summary>
    public static void Assign(int player, InputDevice d)
    {
        for (int i = 0; i < MaxPlayers; i++) if (i != player && Overlap(Devices[i], d)) Devices[i] = InputDevice.None;
        Devices[player] = d; Touch(); DevicesChanged?.Invoke();
        if (LostPad[player] && d.Kind != DeviceKind.None) { LostPad[player] = false; PadRestored?.Invoke(player); }
    }
    /// <summary>Gives a player the device they just pressed. If somebody else holds it the two change places, so nobody ends up with nothing. Returns that other player, or -1.</summary>
    public static int Take(int player, InputDevice d)
    {
        int other = -1; for (int i = 0; i < MaxPlayers; i++) if (i != player && Devices[i] == d) other = i;
        if (other < 0) { Assign(player, d); return -1; }
        Devices[other] = Devices[player]; Devices[player] = d;
        (LostPad[player], LostPad[other]) = (LostPad[other], LostPad[player]); (LostGuid[player], LostGuid[other]) = (LostGuid[other], LostGuid[player]); (LostIndex[player], LostIndex[other]) = (LostIndex[other], LostIndex[player]);
        Touch(); DevicesChanged?.Invoke(); if (LostPad[other]) { PadLost?.Invoke(other); PadRestored?.Invoke(player); } return other;
    }
    public static void Unassign(int player) { Devices[player] = InputDevice.None; LostPad[player] = false; Touch(); DevicesChanged?.Invoke(); }
    /// <summary>Hands out devices without a join screen: one player gets everything; more get pads first, then keyboard halves.</summary>
    public static void AssignDefaults(int players)
    {
        for (int i = 0; i < MaxPlayers; i++) { Devices[i] = InputDevice.None; LostPad[i] = false; if (players <= 1) OwnHelp[i] = null; }
        if (players <= 1) Devices[0] = InputDevice.Any;
        else
        {
            var free = new Queue<InputDevice>(InputHub.AllPads.Take(MaxPlayers).Select(InputDevice.ForPad));
            free.Enqueue(InputDevice.KeyLeft); free.Enqueue(InputDevice.KeyRight);
            for (int i = 0; i < Math.Min(players, MaxPlayers) && free.Count > 0; i++) Devices[i] = free.Dequeue();
        }
        Touch(); DevicesChanged?.Invoke();
    }
    /// <summary>Safety net for races started without a join screen: hands out devices only if someone has none.</summary>
    public static void EnsureAssigned(int players)
    {
        for (int i = 0; i < Math.Min(players, MaxPlayers); i++) if (Devices[i].Kind == DeviceKind.None) { AssignDefaults(players); return; }
    }
    static bool Overlap(InputDevice a, InputDevice b)
    {
        if (a.Kind == DeviceKind.None || b.Kind == DeviceKind.None) return false;
        if (a.Kind == DeviceKind.Any || b.Kind == DeviceKind.Any) return true;
        if (a.Kind == DeviceKind.Pad || b.Kind == DeviceKind.Pad) return a == b;
        return a.Kind == b.Kind || a.Kind == DeviceKind.Keyboard || b.Kind == DeviceKind.Keyboard;
    }
    public static bool IsFree(InputDevice d) { foreach (var o in Devices) if (Overlap(o, d)) return false; return true; }
    public static bool IsLost(int player) => LostPad[player];
    public static bool AnyLost => LostPad[0] || LostPad[1] || LostPad[2] || LostPad[3];

    /// <summary>Developer demo: shows the lost-pad screen without a pad.</summary>
    internal static void OnPadDemo() { LostPad[0] = true; PadLost?.Invoke(0); }
    internal static void OnPad(int pad, bool on)
    {
        Touch();
        if (!on)
        {
            for (int i = 0; i < MaxPlayers; i++)
                if (Devices[i] == InputDevice.ForPad(pad) || (Devices[i].Kind == DeviceKind.Any && InputHub.LastWasPad && InputHub.LastPad == pad))
                { LostPad[i] = true; LostGuid[i] = InputHub.GuidOf(pad); LostIndex[i] = pad; PadLost?.Invoke(i); }
        }
        else
        {
            // The same pad goes back to its owner. Two pads of one model share a GUID, so the old slot decides between them. Any pad will do if nobody's matches.
            if (HeldPad(pad)) { DevicesChanged?.Invoke(); return; }
            string g = InputHub.GuidOf(pad); int to = -1, best = -1;
            for (int i = 0; i < MaxPlayers; i++) if (LostPad[i]) { int fit = (LostGuid[i] == g ? 2 : 0) + (LostIndex[i] == pad ? 1 : 0); if (fit > best) { best = fit; to = i; } }
            if (to >= 0) { if (Devices[to].Kind != DeviceKind.Any) Devices[to] = InputDevice.ForPad(pad); LostPad[to] = false; PadRestored?.Invoke(to); }
        }
        DevicesChanged?.Invoke();
    }
    static bool HeldPad(int pad) { for (int i = 0; i < MaxPlayers; i++) if (Devices[i] == InputDevice.ForPad(pad) && !LostPad[i]) return true; return false; }
    /// <summary>A button on a device nobody holds: gives it to a player whose pad is lost, or offers it to the join screen.</summary>
    internal static void OnFreePress(InputDevice d)
    {
        for (int i = 0; i < MaxPlayers; i++)
            if (LostPad[i] && (Devices[i].Kind == DeviceKind.Any || IsFree(d))) { if (Devices[i].Kind == DeviceKind.Any) { LostPad[i] = false; PadRestored?.Invoke(i); } else Assign(i, d); return; }
        if (IsFree(d)) JoinPressed?.Invoke(d);
    }

    // ---------------------------------------------------------------- reading
    /// <summary>Raw position of an action, 0 to 1, over every device the player holds.</summary>
    public static float Value(int player, Act a) => Value(player, a, out _);
    /// <summary>stick is true when the reading is the travel of a stick or trigger, false for a key or button.</summary>
    static float Value(int player, Act a, out bool stick)
    {
        var d = Devices[player]; var p = Profiles[player]; float v = 0; stick = false;
        if (d.Kind is DeviceKind.KeyLeft or DeviceKind.Keyboard or DeviceKind.Any) Take(p, BindSet.KeyLeft, a, -1, ref v, ref stick);
        if (d.Kind is DeviceKind.KeyRight or DeviceKind.Keyboard or DeviceKind.Any) Take(p, BindSet.KeyRight, a, -1, ref v, ref stick);
        if (d.Kind == DeviceKind.Pad) Take(p, BindSet.Pad, a, d.Pad, ref v, ref stick);
        else if (d.Kind == DeviceKind.Any) for (int i = 0; i < InputHub.PadCount; i++) Take(p, BindSet.Pad, a, InputHub.PadAt(i), ref v, ref stick);
        return v;
    }
    static void Take(InputProfile p, BindSet s, Act a, int pad, ref float v, ref bool stick)
    {
        for (int k = 0; k < InputProfile.Slots; k++) { var b = p.Get(s, a, k); float x = InputHub.Value(b, pad); if (x > v) { v = x; stick = b.Kind == BindKind.Axis; } }
    }
    public static bool Held(int player, Act a) => Value(player, a) > .5f;
    /// <summary>Held now, or tapped and released since the last frame, so quick taps count at any frame rate.</summary>
    static bool Tapped(int player, Act a) => Held(player, a) || InputHub.TakeTap(player, a);

    /// <summary>The player's own intent, with no help applied.</summary>
    public static CraftInput Read(int player)
    {
        if (player is < 0 or >= MaxPlayers || LostPad[player]) return default;
        var p = Profiles[player];
        float right = Value(player, Act.SteerRight, out bool rs), left = Value(player, Act.SteerLeft, out bool ls), raw = right - left, steer;
        // Keys and the d-pad are all or nothing: start at a little over half lock and reach full in about 0.15 s.
        if (raw != 0 && !(raw > 0 ? rs : ls))
        {
            KeyRamp[player] = Mathf.Sign(KeyRamp[player]) == Mathf.Sign(raw) ? KeyRamp[player] + raw * Tuning.Dt * 3f : raw * .55f;
            KeyRamp[player] = Mathf.Clamp(KeyRamp[player], -1, 1); steer = KeyRamp[player];
        }
        else { KeyRamp[player] = 0; steer = p.ShapeSteer(raw); }
        if (p.InvertSteer) steer = -steer;
        return new CraftInput
        {
            Steer = steer, Accel = Pull(Value(player, Act.Accelerate)), Brake = Pull(Value(player, Act.Brake)), AirLeft = Pull(Value(player, Act.AirLeft)), AirRight = Pull(Value(player, Act.AirRight)),
            Turbo = Held(player, Act.Turbo), Shield = Tapped(player, Act.Shield), Fire = Tapped(player, Act.Fire), Slam = Tapped(player, Act.Slam), LookBack = Held(player, Act.LookBack),
        };
    }
    static float Pull(float v) => v < .06f ? 0 : Mathf.Min(1, (v - .06f) / .88f);
    /// <summary>The player's intent with their chosen driving help blended in. Use this for races.</summary>
    public static CraftInput Read(RaceSim sim, Craft me) => Read(sim, me, me.Player);
    /// <summary>player is whose device to read. In a network race it is not the craft's player number.</summary>
    public static CraftInput Read(RaceSim sim, Craft me, int player) => Helped(sim, me, Read(player), player);
    internal static CraftInput Helped(RaceSim sim, Craft me, CraftInput i, int player = -1)
    {
        if (player < 0) player = me.Player; var (steer, brake, auto) = HelpOf(player) switch { DrivingHelp.Full => (true, true, true), DrivingHelp.Steering => (true, false, false), DrivingHelp.None => (false, false, false), _ => (Settings.AssistSteer, Settings.AssistBrake, Settings.AutoAccelerate) };
        return steer || brake || auto ? Help[player].Apply(sim, me, i, steer, brake, auto) : i;
    }
    /// <summary>Driving help one player chose on the join page. Null follows the settings.</summary>
    public static DrivingHelp? HelpOf(int player) => OwnHelp[player];
    public static void SetHelp(int player, DrivingHelp? h) => OwnHelp[player] = h;

    // ---------------------------------------------------------------- menus
    /// <summary>True on the frame the action goes down, and repeating for held directions. player -1 means anyone.</summary>
    public static bool Pressed(Act a, int player = -1) => InputHub.Pressed(a, player);

    // ---------------------------------------------------------------- names for prompts
    /// <summary>What to print for an action on this player's current device: "RT", "Space", "Left".</summary>
    public static string Glyph(int player, Act a)
    {
        var d = Devices[player]; var p = Profiles[player];
        // Nobody has joined yet: name buttons on whatever was touched last.
        bool free = d.Kind is DeviceKind.Any or DeviceKind.None, pad = d.Kind == DeviceKind.Pad || free && InputHub.LastWasPad;
        var set = pad ? BindSet.Pad : d.Kind == DeviceKind.KeyRight || ((d.Kind == DeviceKind.Keyboard || free) && InputHub.LastKeySet == BindSet.KeyRight) ? BindSet.KeyRight : BindSet.KeyLeft;
        return Glyphs.Name(p.Get(set, a), d.Kind == DeviceKind.Pad ? d.Pad : InputHub.LastPad);
    }

    // ---------------------------------------------------------------- saving
    sealed class FileDto { public int Version { get; set; } = 1; public List<InputProfile.Dto?>? Players { get; set; } = []; }
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    public static void Save()
    {
        if (SettingsFile.ReadOnly) return; // a walk or a staged page must not touch the player's own keys
        UserFile.Save(File, JsonSerializer.Serialize(new FileDto { Players = [.. Profiles.Select(p => p.Save())] }, Json), t => Parse(t) != null);
    }
    /// <summary>All four players' controls, or null if the file as a whole makes no sense. A missing player or a single odd entry gets the default.</summary>
    static InputProfile[]? Parse(string text)
    {
        var list = JsonSerializer.Deserialize<FileDto>(text)?.Players; if (list is not { Count: > 0 } || list.All(p => p == null)) return null;
        return [.. Enumerable.Range(0, MaxPlayers).Select(i => i < list.Count && list[i] is { } d ? InputProfile.Load(d) : new InputProfile())];
    }
    /// <summary>What to tell the player about the controls file, or null when all is well.</summary>
    public static string? Trouble { get; private set; }
    public static void Load()
    {
        bool any = false; Trouble = null;
        // Nothing in here may throw: it runs in the static constructor, and the game would have no input at all for the whole run.
        try
        {
            if (!UserFile.Load(File, t => { if (Parse(t) is not { } all) return false; all.CopyTo(Profiles, 0); return any = true; }))
                Trouble = UserFile.Held(File) ? "Another program is holding the controls file, so " + (any ? "an older copy is" : "the normal buttons are") + " used for now. Your own file is left alone. Close the other program and start the game again." : any ? "The controls file was damaged. The last good one is back." : "The controls file was damaged. Buttons and keys are back to normal.";
        }
        catch (Exception e) { GD.PushWarning($"Controls file unreadable, using defaults: {e.Message}"); }
        Touch();
    }
    public static void ResetProfile(int player) { Profiles[player] = new InputProfile(); Touch(); }
}

/// <summary>Short names for physical controls, following the pad family in use.</summary>
public static class Glyphs
{
    enum Family { Xbox, PlayStation, Nintendo }
    static readonly Dictionary<(Binding, Family), string> Names = [];
    static Family Of(int pad)
    {
        if (pad < 0) return Family.Xbox;
        string n = InputHub.NameOf(pad);
        return n.Contains("PS", StringComparison.Ordinal) || n.Contains("Sony", StringComparison.OrdinalIgnoreCase) || n.Contains("DualS", StringComparison.OrdinalIgnoreCase) ? Family.PlayStation
            : n.Contains("Nintendo", StringComparison.OrdinalIgnoreCase) || n.Contains("Switch", StringComparison.OrdinalIgnoreCase) || n.Contains("Joy-Con", StringComparison.OrdinalIgnoreCase) ? Family.Nintendo : Family.Xbox;
    }
    public static string Name(Binding b, int pad = -1)
    {
        var f = b.Kind == BindKind.Key ? Family.Xbox : Of(pad);
        return Names.TryGetValue((b, f), out var s) ? s : Names[(b, f)] = Make(b, f);
    }
    static string Make(Binding b, Family f)
    {
        string P(string x, string p, string n) => f switch { Family.PlayStation => p, Family.Nintendo => n, _ => x };
        if (b.Kind == BindKind.Axis) return (JoyAxis)b.Code switch
        {
            JoyAxis.TriggerLeft => P("LT", "L2", "ZL"), JoyAxis.TriggerRight => P("RT", "R2", "ZR"), JoyAxis.LeftX => b.Side < 0 ? "Left stick left" : "Left stick right", JoyAxis.LeftY => b.Side < 0 ? "Left stick up" : "Left stick down",
            JoyAxis.RightX => b.Side < 0 ? "Right stick left" : "Right stick right", JoyAxis.RightY => b.Side < 0 ? "Right stick up" : "Right stick down", _ => $"Axis {b.Code}",
        };
        if (b.Kind == BindKind.Button) return (JoyButton)b.Code switch
        {
            // Pads report face buttons by position: A is always the bottom one.
            JoyButton.A => P("A", "Cross", "B"), JoyButton.B => P("B", "Circle", "A"), JoyButton.X => P("X", "Square", "Y"), JoyButton.Y => P("Y", "Triangle", "X"), JoyButton.LeftShoulder => P("LB", "L1", "L"), JoyButton.RightShoulder => P("RB", "R1", "R"),
            JoyButton.LeftStick => P("LS", "L3", "LS"), JoyButton.RightStick => P("RS", "R3", "RS"), JoyButton.Start => P("Menu", "Options", "+"), JoyButton.Back => P("View", "Create", "-"),
            JoyButton.DpadUp => "D-pad up", JoyButton.DpadDown => "D-pad down", JoyButton.DpadLeft => "D-pad left", JoyButton.DpadRight => "D-pad right", _ => $"Button {b.Code}",
        };
        if (b.Kind != BindKind.Key) return "Not set";
        var k = (Key)b.Code;
        string? fixedName = k switch { Key.Escape => "Esc", Key.Space => "Space", Key.Enter => "Enter", Key.Comma => "Comma", Key.Period => "Full stop", Key.Slash => "Slash", Key.Semicolon => "Semicolon", Key.Apostrophe => "Quote", Key.Up => "Up", Key.Down => "Down", Key.Left => "Left", Key.Right => "Right", Key.Backspace => "Backspace", Key.Tab => "Tab", _ => null };
        if (fixedName == null && b.Side == 0 && DisplayServer.GetName() != "headless") { var local = DisplayServer.KeyboardGetKeycodeFromPhysical(k); fixedName = OS.GetKeycodeString(local == Key.None ? k : local); }
        fixedName ??= OS.GetKeycodeString(k);
        return b.Side == 0 ? fixedName : (b.Side == 1 ? "Left " : "Right ") + fixedName;
    }
}
