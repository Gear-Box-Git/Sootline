using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// One player's HUD. panes is the number of players on screen and picks one of three layouts.
/// Corners show what always matters; <see cref="HudCentre"/> shows what matters now; <see cref="HudWorld"/> hangs labels on things in the scene.
/// </summary>
public partial class Hud : Control
{
    /// <summary>Sizes for one layout, in canvas units.</summary>
    public sealed record Metrics(float Margin, int Place, int Of, int Lap, int Speed, int Kmh, int Label, float Pitch, float PipH, float Row, int Tag, int Name, int Splash, float Dial, float RadioW, float RadioH, int RadioName, int RadioLine, int Prompt, float Slot);
    static readonly Metrics Full = new(42, 138, 55, 37, 142, 40, 32, 27.5f, 23, 46, 34, 27, 92, 90, 940, 184, 46, 37, 38, 66);
    static readonly Metrics Tall = new(30, 112, 46, 33, 112, 33, 28, 21, 19, 38, 30, 25, 68, 74, 640, 136, 36, 29, 32, 54);
    static readonly Metrics Quarter = new(20, 82, 36, 28, 78, 27, 25, 15, 14, 24, 27, 23, 50, 50, 560, 92, 28, 24, 27, 42);

    internal readonly RaceView Race; internal readonly Craft Me; internal readonly int Panes; public readonly Metrics M;
    internal RaceSim Sim => Race.Sim;
    internal bool Compact => Panes > 2;
    /// <summary>Area that stays clear of screen edges and, on very wide screens, close enough to read.</summary>
    internal Rect2 Safe { get; private set; }
    internal readonly string[] Names;
    readonly HudWorld _world; readonly HudCentre _centre; readonly HudCorners _corners; readonly HudBoard _board; readonly HudDemo? _demo;
    float _wrongFor, _seen; float _scale = -1; bool _safeColours, _pausedByPad;

    public Hud(RaceView race, Craft me, int panes)
    {
        Race = race; Me = me; Panes = panes; M = panes <= 1 ? Full : panes == 2 ? Tall : Quarter;
        Names = [.. race.Sim.Craft.Select(c => race.NameOf?.Invoke(c.Index) ?? (c.Player >= 0 && (panes > 1 || c == me) ? Ui.PlayerName(c.Player) : Pilots.Get(c.PilotId).Short))];
        SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; ClipContents = true;
        AddChild(_world = new HudWorld(this)); AddChild(_corners = new HudCorners(this)); AddChild(_board = new HudBoard(this)); AddChild(_centre = new HudCentre(this));
        var args = new LaunchArgs(OS.GetCmdlineUserArgs());
        if (args.Has("huddemo")) _demo = new HudDemo(this, args);
        Resized += Fit;
    }
    public override void _Ready()
    {
        // Pips, icons and tag pointers are plain polygons; smooth their edges. The 3D views have their own viewports.
        if (GetViewport() is { } v && Settings.Quality > 0) v.Msaa2D = Viewport.Msaa.Msaa4X;
        PlayerInput.PadLost += OnPadLost; PlayerInput.PadRestored += OnPadBack; Fit();
    }
    public override void _ExitTree() { PlayerInput.PadLost -= OnPadLost; PlayerInput.PadRestored -= OnPadBack; }
    void Fit()
    {
        float w = Mathf.Min(Size.X, Size.Y * (Panes == 1 ? 2f : 3f));
        Safe = new Rect2((Size.X - w) * .5f, 0, w, Size.Y).Grow(-M.Margin); _corners.Refresh();
    }

    // ---------------------------------------------------------------- for the race, the grudge book and the tutorial
    /// <summary>Queues a radio card. hostile picks the red, toothed edge; otherwise green and smooth.</summary>
    public void ShowRadio(string pilotId, string line, bool hostile, bool cut = false) => _centre.Radio(pilotId, line, hostile, cut);
    /// <summary>Teaching prompt. Actions in braces become the player's own button: "Hold {accelerate} to go". An empty text clears it.</summary>
    public void ShowPrompt(string text, float seconds = 6) => _centre.Prompt(text, seconds);
    /// <summary>Hangs a tag over a craft for this player only. An empty text removes it.</summary>
    public void SetTag(int craftIndex, string text, Color c) => _world.SetTag(craftIndex, text, c);
    /// <summary>Short notice under the top of the screen, such as "Player 1 is coming for you".</summary>
    public void Warn(string text) => _centre.Warn(text);
    /// <summary>Who changed their mind about you, by how much, and why. Positive delta is a new grudge, negative is goodwill.</summary>
    public void ShowMark(string pilotId, string why, int delta) => _centre.Toast(Pilots.Get(pilotId).Short, why, delta > 0, delta);
    /// <summary>Same card without a score.</summary>
    public void ShowNote(string who, string why, bool hostile) => _centre.Toast(who, why, hostile, 0);
    /// <summary>Large centred words for a moment that everyone should notice.</summary>
    public void Splash(string big, string small = "", float seconds = 2.2f) => _centre.Splash(big, small, seconds);

    /// <summary>One of three short rows under the lap clock. An empty label removes it.</summary>
    public void SetRow(int row, string label, string value, Color tint) => _board.Set(row, label, value, tint);
    /// <summary>Goal card at the left for a few seconds. Empty strings leave a line out.</summary>
    public void ShowGoals(string goal, string bonus, string progress = "", bool met = false, bool lost = false, float seconds = 6) => _board.Goals(goal, bonus, progress, met, lost, seconds);
    /// <summary>Points earned just now, and for what.</summary>
    public void ShowPoints(int points, string why) => _centre.Toast($"+{points}", why, false, 0);
    /// <summary>Set when the grudge book announces hits itself, so nobody reads the same hit twice.</summary>
    public bool HitsAnnounced;
    internal float BoardHeight => _board.Height;
    internal bool ShowsBest => Sim.Config.Mode is Core.RaceMode.TimeAttack or Core.RaceMode.Practice && float.IsFinite(Me.BestLap);

    // ---------------------------------------------------------------- events
    public void On(in RaceEvent e)
    {
        Rumble.On(e, Me);
        int me = Me.Index; bool byMe = e.A == me, toMe = e.B == me;
        if (HitsAnnounced && (byMe || toMe) && e.Kind is Ev.SlamHit or Ev.WaterWallHit or Ev.RocketCovered || HitsAnnounced && e.Kind == Ev.RocketHit && e.Value <= 0 || HitsAnnounced && e.Kind == Ev.ChargeBurst && e.A >= 0) return;
        switch (e.Kind)
        {
            case Ev.LapDone when byMe && !Me.Finished && !(Sim.Course.Main.Closed && Me.Lap >= Sim.Laps && Sim.Laps > 1): LapSplash(e.Value); break;
            case Ev.FinalLap when byMe: _centre.Splash("Final lap", SplitText(Me.LastLap), 2.8f); break;
            case Ev.PadTaken when byMe && (PadKind)(int)e.Value != PadKind.Turbo: _corners.Loaded(); break;
            case Ev.RocketHit when toMe: Note(e.A, e.Value > 0 ? "threw your rocket back" : "hit you", true); break;
            case Ev.RocketHit when byMe: Note(e.B, "took your rocket", false); break;
            case Ev.RocketReflected when byMe: _world.Perfect(); Note(e.B, "gets that one back", false); break;
            case Ev.RocketReflected when toMe: Note(e.A, "threw it back at you", true); break;
            case Ev.RocketBlocked when byMe && e.Value < 1: _world.Blocked(); break;
            case Ev.RocketCovered when toMe: Note(e.A, "shielded you", false); break;
            case Ev.RocketCovered when byMe: Note(e.B, "was saved by your shield", false); break;
            case Ev.SlamHit when toMe: Note(e.A, "slammed you", true); break;
            case Ev.WallSlam when toMe: Note(e.A, "put you in the wall", true); break;
            case Ev.WallSlam when byMe: Note(e.B, "went into the wall. That hurt more", false); break;
            case Ev.WaterWallHit when toMe: Note(e.A, "threw that wall", true); break;
            case Ev.ChargePassed when byMe: _centre.Passed(e.B); break;
            case Ev.ChargePassed when toMe: Note(e.A, "passed you a live charge", true); break;
            case Ev.ChargeBurst when toMe && e.A >= 0: Note(e.A, "left that charge on you", true); break;
            case Ev.ChargeBurst when byMe: Note(e.B, "could not lose your charge", false); break;
            case Ev.Wrecked when toMe: _centre.WreckedBy = e.A; break;
            case Ev.Wrecked when byMe: Note(e.B, "is wrecked", false); break;
            case Ev.Reset when byMe: Warn("Back on course"); break;
            case Ev.GateMissed when byMe: Warn("Gate missed. You are slowed"); break;
            case Ev.Finished when byMe: _centre.Finish(); break;
            case Ev.Eliminated when !byMe: Warn(_goneOut[e.A] ??= $"{Names[e.A]} is out"); break;
        }
    }
    readonly string?[] _goneOut = new string?[16];
    void Note(int who, string why, bool hostile) { if (who >= 0) _centre.Toast(Names[who], why, hostile, 0); }
    float _bestSeen = float.PositiveInfinity;
    void LapSplash(float t)
    {
        if (!Sim.Course.Main.Closed) { _centre.Splash(Ui.Clock(t, 1), $"Leg {Me.Quarter} of 4", 2.2f); return; }
        _centre.Splash(Ui.Clock(t), SplitText(t), 2.4f);
    }
    string SplitText(float t)
    {
        bool first = float.IsPositiveInfinity(_bestSeen); float d = t - _bestSeen; _bestSeen = Mathf.Min(_bestSeen, t);
        int hundredths = Mathf.RoundToInt(Mathf.Abs(d) * 100);
        return first ? "Lap " + Ui.Clock(t) : d < 0 ? $"Best lap, {hundredths / 100}.{hundredths % 100:00} faster" : $"{hundredths / 100}.{hundredths % 100:00} off your best";
    }

    // ---------------------------------------------------------------- frame
    public void Present(float dt)
    {
        if (Sim.Time - _seen > 1) { _centre.Clear(); _world.Clear(); _corners.Settle(); }
        _seen = Sim.Time;
        if (_demo != null) dt = _demo.Stage(dt);
        if (_scale != Settings.TextScale || _safeColours != Settings.ColourSafe) { _scale = Settings.TextScale; _safeColours = Settings.ColourSafe; _corners.Refresh(); _centre.Reflow(); }
        var f = Sim.Course.Routes[Me.RouteId].At(Me.S);
        bool wrong = Me.State == CraftState.Racing && Sim.Started && Me.Speed > 3 && System.Numerics.Vector3.Dot(Me.Fwd, f.Fwd) < -.3f;
        _wrongFor = wrong ? _wrongFor + dt : 0; _centre.WrongWay = _wrongFor > .5f;
        _corners.Present(dt); _board.Present(dt); _centre.Present(dt); _world.Present(dt);
    }
    /// <summary>True when this craft goes out if the leader crosses the line now.</summary>
    internal bool InDanger()
    {
        if (Sim.Config.Mode != RaceMode.Elimination || !Me.Active || Me.Finished || !Sim.Started) return false;
        for (int i = Sim.Order.Length - 1; i > 0; i--) { var c = Sim.Craft[Sim.Order[i]]; if (c.State == CraftState.Eliminated || c.Finished) continue; return c == Me; }
        return false;
    }

    // A race cannot go on for someone whose pad died. Every pane shows the reason; the race resumes when all pads are back.
    void OnPadLost(int player) { if (Sim.Craft.Any(c => c.Player == player) && !Sim.Over) { Race.Hold(PauseWhy.Pad, true); _pausedByPad = true; } }
    void OnPadBack(int player) { if (_pausedByPad && !PlayerInput.AnyLost) { _pausedByPad = false; Race.Hold(PauseWhy.Pad, false); } }
}
