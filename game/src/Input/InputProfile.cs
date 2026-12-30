using Godot;
namespace Sootline.Game;

/// <summary>Everything a player can press. Race actions first, then menu actions; the two groups may share a button.</summary>
public enum Act : byte
{
    SteerLeft, SteerRight, Accelerate, Brake, AirLeft, AirRight, Turbo, Fire, Shield, Slam, LookBack, Pause,
    MenuUp, MenuDown, MenuLeft, MenuRight, Accept, Back, Extra, PageLeft, PageRight,
}
/// <summary>Which layout a binding belongs to. One keyboard seats two players.</summary>
public enum BindSet : byte { Pad, KeyLeft, KeyRight }
public enum BindKind : byte { None, Key, Button, Axis }

/// <summary>One physical control. Code is a Key, JoyButton or JoyAxis. Side is 1 left or 2 right for a doubled key, and the sign for an axis.</summary>
public readonly record struct Binding(BindKind Kind, int Code, int Side = 0)
{
    public static Binding K(Key k, int side = 0) => new(BindKind.Key, (int)k, side);
    public static Binding B(JoyButton b) => new(BindKind.Button, (int)b);
    public static Binding X(JoyAxis a, int sign = 1) => new(BindKind.Axis, (int)a, sign);
    public bool Empty => Kind == BindKind.None;
    public override string ToString() => Kind switch
    {
        BindKind.Key => $"key:{(Key)Code}" + (Side == 0 ? "" : Side == 1 ? ":left" : ":right"),
        BindKind.Button => $"button:{(JoyButton)Code}", BindKind.Axis => $"axis:{(JoyAxis)Code}:{(Side < 0 ? "-" : "+")}", _ => "",
    };
    public static Binding Parse(string s)
    {
        var p = s.Split(':');
        if (p.Length < 2) return default;
        if (p[0] == "key" && Enum.TryParse<Key>(p[1], out var k) && k > Key.None) return K(k, p.Length < 3 ? 0 : p[2] == "left" ? 1 : 2);
        if (p[0] == "button" && Enum.TryParse<JoyButton>(p[1], out var b) && b is >= 0 and < JoyButton.Max) return B(b);
        if (p[0] == "axis" && Enum.TryParse<JoyAxis>(p[1], out var a) && a is >= 0 and < JoyAxis.Max) return X(a, p.Length > 2 && p[2] == "-" ? -1 : 1);
        return default;
    }
}

/// <summary>One player's controls and feel. Two bindings per action and layout.</summary>
public sealed class InputProfile
{
    public const int Slots = 2, Sets = 3;
    public static readonly int Actions = Enum.GetValues<Act>().Length;
    readonly Binding[] _b = new Binding[Sets * Actions * Slots];
    /// <summary>Stick travel ignored around the centre.</summary>
    public float DeadZone = .12f;
    /// <summary>1 is linear. Higher is gentler near the centre.</summary>
    public float SteerCurve = 1.55f;
    /// <summary>Multiplies stick travel, for players with limited reach.</summary>
    public float SteerGain = 1f;
    public bool InvertSteer;

    public InputProfile() { foreach (var s in Enum.GetValues<BindSet>()) Reset(s); }
    static int At(BindSet s, Act a, int slot) => ((int)s * Actions + (int)a) * Slots + slot;
    public Binding Get(BindSet s, Act a, int slot = 0) => _b[At(s, a, slot)];
    public void Set(BindSet s, Act a, int slot, Binding b) { _b[At(s, a, slot)] = b; PlayerInput.Touch(); }
    public static bool IsMenu(Act a) => a >= Act.MenuUp;
    /// <summary>Another action in the same group already using this control.</summary>
    public (Act act, int slot)? Find(BindSet s, Binding b, Act besides, int slot)
    {
        foreach (var a in Enum.GetValues<Act>())
            for (int i = 0; i < Slots; i++)
                if (IsMenu(a) == IsMenu(besides) && !(a == besides && i == slot) && Get(s, a, i) == b) return (a, i);
        return null;
    }

    public void Reset(BindSet s)
    {
        for (int i = 0; i < Actions * Slots; i++) _b[(int)s * Actions * Slots + i] = default;
        void D(Act a, Binding b, Binding c = default) { _b[At(s, a, 0)] = b; _b[At(s, a, 1)] = c; }
        switch (s)
        {
            case BindSet.Pad:
                D(Act.SteerLeft, Binding.X(JoyAxis.LeftX, -1), Binding.B(JoyButton.DpadLeft)); D(Act.SteerRight, Binding.X(JoyAxis.LeftX), Binding.B(JoyButton.DpadRight));
                D(Act.Accelerate, Binding.X(JoyAxis.TriggerRight)); D(Act.Brake, Binding.X(JoyAxis.TriggerLeft)); D(Act.AirLeft, Binding.B(JoyButton.LeftShoulder)); D(Act.AirRight, Binding.B(JoyButton.RightShoulder));
                D(Act.Turbo, Binding.B(JoyButton.A)); D(Act.Shield, Binding.B(JoyButton.B)); D(Act.Fire, Binding.B(JoyButton.X)); D(Act.Slam, Binding.B(JoyButton.Y)); D(Act.LookBack, Binding.B(JoyButton.RightStick), Binding.X(JoyAxis.RightY)); D(Act.Pause, Binding.B(JoyButton.Start));
                D(Act.MenuUp, Binding.B(JoyButton.DpadUp), Binding.X(JoyAxis.LeftY, -1)); D(Act.MenuDown, Binding.B(JoyButton.DpadDown), Binding.X(JoyAxis.LeftY)); D(Act.MenuLeft, Binding.B(JoyButton.DpadLeft), Binding.X(JoyAxis.LeftX, -1)); D(Act.MenuRight, Binding.B(JoyButton.DpadRight), Binding.X(JoyAxis.LeftX));
                D(Act.Accept, Binding.B(JoyButton.A), Binding.B(JoyButton.Start)); D(Act.Back, Binding.B(JoyButton.B)); D(Act.Extra, Binding.B(JoyButton.X)); D(Act.PageLeft, Binding.B(JoyButton.LeftShoulder)); D(Act.PageRight, Binding.B(JoyButton.RightShoulder));
                break;
            case BindSet.KeyLeft: // Fingers on WASD, thumb on Space, little finger on Ctrl. Ctrl and Shift have their own wires on most keyboards, so they are never lost among other held keys. Shift comes second because Windows interrupts with a question after five taps or a long hold.
                D(Act.SteerLeft, Binding.K(Key.A)); D(Act.SteerRight, Binding.K(Key.D)); D(Act.Accelerate, Binding.K(Key.W)); D(Act.Brake, Binding.K(Key.S)); D(Act.AirLeft, Binding.K(Key.Q)); D(Act.AirRight, Binding.K(Key.E));
                D(Act.Turbo, Binding.K(Key.Ctrl, 1), Binding.K(Key.Shift, 1)); D(Act.Fire, Binding.K(Key.Space)); D(Act.Shield, Binding.K(Key.F)); D(Act.Slam, Binding.K(Key.C)); D(Act.LookBack, Binding.K(Key.Tab)); D(Act.Pause, Binding.K(Key.Escape));
                D(Act.MenuUp, Binding.K(Key.W)); D(Act.MenuDown, Binding.K(Key.S)); D(Act.MenuLeft, Binding.K(Key.A)); D(Act.MenuRight, Binding.K(Key.D)); D(Act.Accept, Binding.K(Key.Space)); D(Act.Back, Binding.K(Key.Escape)); D(Act.Extra, Binding.K(Key.F)); D(Act.PageLeft, Binding.K(Key.Q)); D(Act.PageRight, Binding.K(Key.E));
                break;
            case BindSet.KeyRight: // Right hand on the arrows, left hand along the right end of the letter rows.
                D(Act.SteerLeft, Binding.K(Key.Left)); D(Act.SteerRight, Binding.K(Key.Right)); D(Act.Accelerate, Binding.K(Key.Up)); D(Act.Brake, Binding.K(Key.Down)); D(Act.AirLeft, Binding.K(Key.Comma)); D(Act.AirRight, Binding.K(Key.Period));
                D(Act.Turbo, Binding.K(Key.Ctrl, 2), Binding.K(Key.Shift, 2)); D(Act.Fire, Binding.K(Key.Enter)); D(Act.Shield, Binding.K(Key.L)); D(Act.Slam, Binding.K(Key.K)); D(Act.LookBack, Binding.K(Key.Slash)); D(Act.Pause, Binding.K(Key.Backspace));
                D(Act.MenuUp, Binding.K(Key.Up)); D(Act.MenuDown, Binding.K(Key.Down)); D(Act.MenuLeft, Binding.K(Key.Left)); D(Act.MenuRight, Binding.K(Key.Right)); D(Act.Accept, Binding.K(Key.Enter)); D(Act.Back, Binding.K(Key.Backspace)); D(Act.Extra, Binding.K(Key.L)); D(Act.PageLeft, Binding.K(Key.Comma)); D(Act.PageRight, Binding.K(Key.Period));
                break;
        }
        PlayerInput.Touch();
    }

    /// <summary>Pad layouts for one hand. They lean on the driving help for throttle and brakes, but everything stays in reach without it.</summary>
    public void OneHand(bool left)
    {
        Reset(BindSet.Pad); void D(Act a, Binding b, Binding c = default) { _b[At(BindSet.Pad, a, 0)] = b; _b[At(BindSet.Pad, a, 1)] = c; }
        if (left)
        {
            D(Act.SteerLeft, Binding.X(JoyAxis.LeftX, -1)); D(Act.SteerRight, Binding.X(JoyAxis.LeftX)); D(Act.Accelerate, Binding.X(JoyAxis.LeftY, -1)); D(Act.Brake, Binding.X(JoyAxis.LeftY)); D(Act.AirLeft, Binding.B(JoyButton.DpadLeft)); D(Act.AirRight, Binding.B(JoyButton.DpadRight));
            D(Act.Turbo, Binding.X(JoyAxis.TriggerLeft)); D(Act.Shield, Binding.B(JoyButton.LeftShoulder)); D(Act.Fire, Binding.B(JoyButton.DpadUp)); D(Act.Slam, Binding.B(JoyButton.DpadDown)); D(Act.LookBack, Binding.B(JoyButton.LeftStick)); D(Act.Pause, Binding.B(JoyButton.Back), Binding.B(JoyButton.Start));
            D(Act.Accept, Binding.B(JoyButton.A), Binding.X(JoyAxis.TriggerLeft)); D(Act.Back, Binding.B(JoyButton.B), Binding.B(JoyButton.Back)); D(Act.Extra, Binding.B(JoyButton.X), Binding.B(JoyButton.LeftStick));
        }
        else
        {
            D(Act.SteerLeft, Binding.X(JoyAxis.RightX, -1)); D(Act.SteerRight, Binding.X(JoyAxis.RightX)); D(Act.Accelerate, Binding.X(JoyAxis.RightY, -1)); D(Act.Brake, Binding.X(JoyAxis.RightY)); D(Act.AirLeft, Binding.B(JoyButton.X)); D(Act.AirRight, Binding.B(JoyButton.B));
            D(Act.Turbo, Binding.X(JoyAxis.TriggerRight)); D(Act.Shield, Binding.B(JoyButton.RightShoulder)); D(Act.Fire, Binding.B(JoyButton.A)); D(Act.Slam, Binding.B(JoyButton.Y)); D(Act.LookBack, Binding.B(JoyButton.RightStick));
            D(Act.MenuUp, Binding.B(JoyButton.DpadUp), Binding.X(JoyAxis.RightY, -1)); D(Act.MenuDown, Binding.B(JoyButton.DpadDown), Binding.X(JoyAxis.RightY)); D(Act.MenuLeft, Binding.B(JoyButton.DpadLeft), Binding.X(JoyAxis.RightX, -1)); D(Act.MenuRight, Binding.B(JoyButton.DpadRight), Binding.X(JoyAxis.RightX));
        }
        PlayerInput.Touch();
    }
    /// <summary>0 both hands or the player's own, 1 left, 2 right.</summary>
    public int Hands => Get(BindSet.Pad, Act.Turbo).Kind != BindKind.Axis ? 0 : Get(BindSet.Pad, Act.SteerLeft) == Binding.X(JoyAxis.RightX, -1) ? 2 : Get(BindSet.Pad, Act.Turbo) == Binding.X(JoyAxis.TriggerLeft) ? 1 : 0;

    /// <summary>Removes the dead zone, rescales, then bends the response. Keeps full lock reachable on worn sticks.</summary>
    public float ShapeSteer(float raw)
    {
        float m = Mathf.Abs(raw), dz = Mathf.Clamp(DeadZone, 0, .6f);
        if (m <= dz) return 0;
        m = Mathf.Min(1, (m - dz) / (.96f - dz) * SteerGain);
        return Mathf.Sign(raw) * Mathf.Pow(m, Mathf.Clamp(SteerCurve, .5f, 3));
    }

    // Saved as names, so files stay readable and survive new actions.
    public sealed class Dto { public float DeadZone { get; set; } = .12f; public float SteerCurve { get; set; } = 1.55f; public float SteerGain { get; set; } = 1; public bool InvertSteer { get; set; } public Dictionary<string, Dictionary<string, string[]>> Bindings { get; set; } = []; }
    public Dto Save()
    {
        var d = new Dto { DeadZone = DeadZone, SteerCurve = SteerCurve, SteerGain = SteerGain, InvertSteer = InvertSteer };
        foreach (var s in Enum.GetValues<BindSet>()) d.Bindings[s.ToString()] = Enum.GetValues<Act>().ToDictionary(a => a.ToString(), a => new[] { Get(s, a).ToString(), Get(s, a, 1).ToString() });
        return d;
    }
    public static InputProfile Load(Dto d)
    {
        var p = new InputProfile { DeadZone = Mathf.Clamp(d.DeadZone, 0, .6f), SteerCurve = Mathf.Clamp(d.SteerCurve, .5f, 3), SteerGain = Mathf.Clamp(d.SteerGain, .5f, 3), InvertSteer = d.InvertSteer };
        foreach (var (sn, acts) in d.Bindings ?? [])
            if (Enum.TryParse<BindSet>(sn, out var s))
                foreach (var (an, list) in acts ?? [])
                    if (Enum.TryParse<Act>(an, out var a) && list is { Length: > 0 })
                    {
                        // An unreadable entry keeps the default instead of leaving the action dead.
                        var first = Binding.Parse(list[0] ?? "");
                        if (first.Empty) continue;
                        p.Set(s, a, 0, first); p.Set(s, a, 1, list.Length > 1 ? Binding.Parse(list[1] ?? "") : default);
                    }
        return p;
    }
}
