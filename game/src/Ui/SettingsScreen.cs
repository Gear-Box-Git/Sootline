using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Setting rows used on more than one page.</summary>
public static class SettingRows
{
    static T Tell<T>(T r, string help) where T : Item { r.Help = help; return r; }
    static string Percent(float v) => $"{v * 100:0}%";
    public static ChoiceRow Flag(string label, string help, Func<bool> get, Action<bool> set) => Tell(ChoiceRow.Toggle(label, get(), set), help);
    static ChoiceRow Pick(string label, string help, string[] all, int at, Action<int> set) => Tell(new ChoiceRow(label, all, at, set) { Wrap = false }, help);
    static SliderRow Slide(string label, string help, float v, float lo, float hi, float step, Action<float> set) => Tell(new SliderRow(label, v, lo, hi, step, Percent, set), help);
    static readonly float[] Sizes = [1, 1.15f, 1.3f, 1.5f];
    public static Item[] Comfort(Screen s) =>
    [
        Pick("Text size", "Menus, labels and warnings. Numbers that are already large grow less.", ["Normal", "Larger", "Large", "Largest"], Math.Max(0, Array.FindIndex(Sizes, x => x >= Settings.TextScale - .01f)), i => { Settings.TextScale = Sizes[i]; s.H.Restyle(); }),
        Flag("Radio subtitles", "Shows what rivals say on the radio during a race.", () => Settings.Subtitles, v => Settings.Subtitles = v),
        Flag("Reduce flashes", "Lightning, welding and hits glow instead of flicker.", () => Settings.ReducedFlash, v => Settings.ReducedFlash = v),
        Flag("Reduce shake", "Keeps the camera calm and takes most of the speed blur away.", () => Settings.ReducedShake, v => Settings.ReducedShake = v),
        Flag("Colour-safe signs", "Orange and blue instead of red and green. Shapes also differ.", () => Settings.ColourSafe, v => { Settings.ColourSafe = v; s.H.Restyle(); }),
        Slide("Brightness", "Set it so the dark shed behind this page still shows some detail.", Settings.Brightness, .7f, 1.4f, .05f, v => Settings.Brightness = v),
    ];
    public static Item[] Assist() =>
    [
        Flag("Steering help", "Holds the road when you let go. It gives way when you steer.", () => Settings.AssistSteer, v => Settings.AssistSteer = v),
        Flag("Braking help", "Slows down for bends that are too tight for your speed.", () => Settings.AssistBrake, v => Settings.AssistBrake = v),
        Flag("Automatic throttle", "Always on the gas, unless you brake. Also a relief for two people on one keyboard, because many keyboards lose keys when too many are held.", () => Settings.AutoAccelerate, v => Settings.AutoAccelerate = v),
    ];
    public static ChoiceRow Level() => Tell(new ChoiceRow("Rivals", [.. Enum.GetValues<Difficulty>().Select(Words.Level)], Settings.Difficulty, i => Settings.Difficulty = i) { Wrap = false }, "How well they drive. Their craft never get extra speed.");
    public static Item[] Picture(Node n)
    {
        void Do(bool window) => SettingsFile.Apply(n.GetWindow(), window); static void Tune() => Front.Current?.Stage.Tune();
        return
        [
            Pick("Window", "Full screen or a window.", ["Window", "Full screen"], Settings.Fullscreen ? 1 : 0, i => { Settings.Fullscreen = i == 1; Do(true); }),
            Pick("Quality", "Reflections, shadows and the depth of the city. Races use a change from the next start.", ["Low", "Medium", "High"], Settings.Quality, i => { Settings.Quality = i; Settings.Measured = true; Tune(); }),
            Slide("Resolution", "Lower is faster. 100% is as sharp as your screen, up to the limit of Quality. Text always stays sharp.", Settings.RenderScale, .5f, 1, .05f, v => { Settings.RenderScale = v; Settings.Measured = true; Tune(); }),
            Flag("Hold the speed", "Softens the picture for a while when it would slow down, and sharpens it again when there is room.", () => Settings.AutoQuality, v => Settings.AutoQuality = v),
            Flag("Wait for the screen", "No torn frames. Turn it off for the quickest response.", () => Settings.VSync, v => { Settings.VSync = v; Do(false); }),
            Pick("Frame limit", "The most pictures a second when the game does not wait for the screen. A limit keeps the card cool and quiet.", ["None", "60", "120", "144", "240"], Math.Max(0, Array.IndexOf(Settings.FrameLimits, Settings.FrameLimit)), i => { Settings.FrameLimit = Settings.FrameLimits[i]; Do(false); }),
            Flag("Speed blur", "Smears the edges of the view at speed. The middle stays sharp.", () => Settings.MotionBlur, v => Settings.MotionBlur = v),
            Flag("Film grain", "A little dirt on the lens.", () => Settings.FilmGrain, v => { Settings.FilmGrain = v; Tune(); }),
            Slide("Brightness", "Set it so the dark parts still show some detail.", Settings.Brightness, .7f, 1.4f, .05f, v => Settings.Brightness = v),
        ];
    }
    public static Item[] Volume() =>
    [
        Slide("Everything", "All sound together.", Settings.Master, 0, 1, .05f, v => Settings.Master = v), Slide("Music", "Songs and stings.", Settings.Music, 0, 1, .05f, v => Settings.Music = v),
        Slide("Craft and city", "Engines, rockets, weather and menu sounds.", Settings.Sfx, 0, 1, .05f, v => { Settings.Sfx = v; Sound.Ui("confirm"); }), Slide("Radio voices", "The garbled voices of rivals and Marl.", Settings.Voice, 0, 1, .05f, v => { Settings.Voice = v; Sound.Radio(Speech.Marl, 0, 1.2f); }),
    ];
}

/// <summary>All settings in five tabs. Everything works at once and is saved when the page closes.</summary>
public partial class SettingsScreen : Screen
{
    static readonly string[] Tabs = ["Picture", "Sound", "Controls", "Comfort", "Driving"];
    int _tab; int _player; BindSet _set; Label? _help; TabBar9 _bar = null!;
    public SettingsScreen() : this(0) { } public SettingsScreen(int tab, int player = 0) { _tab = tab; _player = player; _set = InputHub.LastWasPad || InputHub.PadCount > 0 ? BindSet.Pad : BindSet.KeyLeft; }
    public override Shade Shade => Shade.Full;
    public override IEnumerable<(Act, string)> Hints => _tab == 2 && Focus is BindRow ? [(Act.Extra, "Set a second button")] : [];
    protected override void Build()
    {
        Title("Settings"); _bar = new TabBar9(Tabs, _tab, Turn); float y = 40 + Ui.PxBig(Ui.Title) * 1.12f; AddChild(At(_bar, 0, 0, 0, 0, Edge, y, Edge + _bar.GetCombinedMinimumSize().X, y + Ui.Px(Ui.Body) * 1.7f)); y += Ui.Px(Ui.Body) * 1.7f + 18;
        var v = Col(0); foreach (var r in Rows()) v.AddChild(r); var s = new ScrollBox(v); AddChild(At(s, 0, 0, .64f, 1, Edge, y, 0, -Foot - 10)); _help = Para("", Ui.Body - 2); var card = Panel(_help, 30, 24); AddChild(At(card, .64f, 0, 1, 0, 34, y, -Edge, y + 60));
    }
    void Turn(int n) { _tab = n; Focus = null; Rebuild(); }
    IEnumerable<Item> Rows()
    {
        switch (_tab)
        {
            case 0: return SettingRows.Picture(H); case 1: return SettingRows.Volume(); case 2: return Controls(); case 3: return SettingRows.Comfort(this);
            default: return SettingRows.Assist().Prepend(SettingRows.Level());
        }
    }
    static readonly (Act a, string name, string help)[] Acts =
    [
        (Act.Accelerate, "Throttle", "Full gas is right more often than not."), (Act.Brake, "Brake", "For the bends the plate warns about."), (Act.SteerLeft, "Steer left", ""), (Act.SteerRight, "Steer right", ""), (Act.AirLeft, "Left air brake", "Bites into a tight left bend. Both together stop you hard."), (Act.AirRight, "Right air brake", "Bites into a tight right bend."), (Act.Turbo, "Turbo", "Hold to burn the tank. It refills every lap."),
        (Act.Fire, "Fire", "Fires the oldest rocket. While charged, passes the charge."), (Act.Shield, "Shield", "Hold to block. Raise it late to throw a rocket back."), (Act.Slam, "Slam", "Shoves everyone beside you."), (Act.LookBack, "Look back", "See who is coming."), (Act.Pause, "Pause", ""),
    ];
    IEnumerable<Item> Controls()
    {
        var p = PlayerInput.Profile(_player); yield return new ChoiceRow("Player", [.. Enumerable.Range(0, 4).Select(Ui.PlayerName)], _player, i => { _player = i; Rebuild(); }) { Help = "Each player keeps their own buttons." };
        if (_set == BindSet.Pad) yield return new ChoiceRow("Hands", ["Both", "Left only", "Right only"], p.Hands, i => { if (i == 0) p.Reset(BindSet.Pad); else p.OneHand(i == 1); PlayerInput.Save(); Rebuild(); }) { Help = "Puts every button under one hand. Best with the driving help on, so the throttle takes care of itself." };
        yield return new ChoiceRow("Device", ["Pad", "Keyboard, left half", "Keyboard, right half"], (int)_set, i => { _set = (BindSet)i; Rebuild(); }) { Help = "The two halves let two people share one keyboard. Alone, you can use both." };
        foreach (var (a, n, h) in Acts) yield return new BindRow(n, _player, _set, a, this) { Help = h };
        if (_set == BindSet.Pad)
        {
            yield return new SliderRow("Stick dead zone", p.DeadZone, 0, .4f, .02f, v => $"{v * 100:0}%", v => { p.DeadZone = v; PlayerInput.Save(); }) { Help = "Raise it if the craft drifts with your thumb off the stick." }; yield return new SliderRow("Stick curve", p.SteerCurve, 1, 2.6f, .1f, v => $"{v:0.0}", v => { p.SteerCurve = v; PlayerInput.Save(); }) { Help = "Higher is gentler near the middle." };
            yield return new SliderRow("Stick reach", p.SteerGain, 1, 2, .1f, v => $"{v:0.0}", v => { p.SteerGain = v; PlayerInput.Save(); }) { Help = "Higher reaches full lock with less travel." }; yield return new SliderRow("Vibration", Settings.Vibration, 0, 1, .1f, v => $"{v * 100:0}%", v => { Settings.Vibration = v; Rumble.Play(_player, .5f, .5f, .15f); }) { Help = "For all pads." };
        }
        yield return ChoiceRow.Toggle("Reverse steering", p.InvertSteer, v => { p.InvertSteer = v; PlayerInput.Save(); }); yield return new PanelRow("Put this device back to normal", "", () => { p.Reset(_set); PlayerInput.Save(); Rebuild(); H.Toast("Buttons are back to normal."); }) { Hint = "Reset" };
    }
    public override bool Pressed(Act a) => a switch { Act.PageLeft => _bar.Turn(-1), Act.PageRight => _bar.Turn(1), Act.Extra when Focus is BindRow b => b.Listen(1), _ => false };
    public override void FocusMoved() { if (_help != null) _help.Text = Focus?.Help ?? ""; if (_help?.GetParent() is Control c) c.Visible = !string.IsNullOrEmpty(_help.Text); }
    public override void Closed() { SettingsFile.Save(); if (InputHub.Capturing) InputHub.CancelCapture(); }
}

/// <summary>One action with its two buttons.</summary>
public partial class BindRow : PanelRow
{
    readonly int _p; readonly BindSet _set; readonly Act _a; readonly Screen _s = null!; int _listen = -1;
    public BindRow() { } public BindRow(string name, int player, BindSet set, Act a, Screen s) : base(name) { _p = player; _set = set; _a = a; _s = s; Hint = "Change"; MinWide = 560; }
    public override void Click() => Listen(0);
    public bool Listen(int slot)
    {
        _listen = slot; Sound.Ui("confirm"); QueueRedraw();
        InputHub.BeginCapture(_p, _set, _a, slot, r => { if (!IsInstanceValid(this)) return; _listen = -1; string b = Glyphs.Name(r.Binding, InputHub.LastPad); switch (r.Outcome) { case CaptureOutcome.Swapped: Sound.Ui("confirm"); _s.H.Toast($"{b} was in use, so the two have changed places."); break; case CaptureOutcome.TakenByPlayer: Sound.Ui("error"); _s.H.Toast($"{b} belongs to {Ui.PlayerName(r.OtherPlayer)}.", true); break; case CaptureOutcome.Bound: Sound.Ui("confirm"); break; default: Sound.Ui("back"); break; } foreach (var i in _s.Items()) i.QueueRedraw(); });
        return true;
    }
    public override void _Draw()
    {
        Base(); int px = Ui.Px(Ui.Body - 4); var p = PlayerInput.Profile(_p); float h = px * 1.35f, x = Size.X - 14;
        for (int s = 1; s >= 0; s--)
        {
            var b = p.Get(_set, _a, s); if (s == 1 && b.Empty && _listen != 1) continue; string t = _listen == s ? _set == BindSet.Pad ? "Press a button" : "Press a key" : b.Empty ? "Not set" : Glyphs.Name(b, InputHub.LastPad); float w = Math.Max(h * 1.2f, Ui.Width(Ui.TextBold, t, px) + px * .9f); var r = new Rect2(x - w, (Size.Y - h) * .5f, w, h); DrawRect(r, _listen == s ? Ui.Lamp : new(Ui.Ink, .92f)); if (_listen != s) DrawRect(r, new(Ui.Bone, .7f), false, 2); Ui.WriteMid(this, Ui.TextBold, t, r.GetCenter(), px, _listen == s ? Ui.Ink : Ui.Bone, 0); x -= w + 10;
        }
    }
}

/// <summary>
/// Pause menu for a race. It needs only a parent node. done gets null to go on, Restart or Quit. The caller stops the race before and starts it after.
/// </summary>
public static class PauseMenu
{
    public static ScreenHost Open(Node parent, Action<RaceExit?> done, int player = -1, string? title = null)
    {
        var h = new ScreenHost { Layer = 90, Name = "PauseMenu", Player = -1 }; parent.AddChild(h); bool told = false; Sound.Ui("pause"); Input.MouseMode = Input.MouseModeEnum.Visible;
        h.Go(new PauseScreen(title ?? (player >= 0 && PlayerInput.Device(1).Kind != DeviceKind.None ? $"{Ui.PlayerName(player)} paused" : "Paused"), r => { if (told) return; told = true; Input.MouseMode = Input.MouseModeEnum.Hidden; h.QueueFree(); done(r); })); return h;
    }
    /// <summary>The same in a race with others, which does not stop. The computer drives our craft while the menu is open.</summary>
    public static ScreenHost OpenShared(Node parent, NetRace net, Action<RaceExit?> done)
    {
        var h = new ScreenHost { Layer = 90, Name = "PauseMenu", Player = -1 }; parent.AddChild(h); bool told = false; Input.MouseMode = Input.MouseModeEnum.Visible;
        h.Go(new SharedPauseScreen(net, r => { if (told) return; told = true; Input.MouseMode = Input.MouseModeEnum.Hidden; h.QueueFree(); done(r); })); return h;
    }
}
/// <summary>Who holds which device. For pads that came back in the wrong hands, and for changing over in the middle of a night.</summary>
public partial class SeatsScreen : Screen
{
    int _ask = -1; public static bool Many { get { for (int i = 1; i < PlayerInput.MaxPlayers; i++) if (PlayerInput.Device(i).Kind != DeviceKind.None || PlayerInput.IsLost(i)) return true; return false; } }
    public override Shade Shade => Shade.Full;
    protected override void Build()
    {
        Title("Controllers", "Pick a player, then press any button on the device they should have."); var v = Col(0);
        for (int i = 0; i < PlayerInput.MaxPlayers; i++) { int k = i; var d = PlayerInput.Device(i); if (d.Kind == DeviceKind.None && !PlayerInput.IsLost(i)) continue; v.AddChild(new PanelRow(Ui.PlayerName(i), _ask == i ? "Press a button on it" : PlayerInput.IsLost(i) ? "Gone" : d.Label, () => Ask(k)) { MinWide = 900, Hint = "Change", ValueColour = _ask == i ? Ui.Lamp : PlayerInput.IsLost(i) ? Ui.RedText : Ui.PlayerColour(i).Lerp(Ui.White, .35f) }); }
        AddChild(At(Panel(v, 10, 8), 0, 0, 0, 0, Edge, Top + 20, Edge + 920, 0));
    }
    void Ask(int p) { _ask = p; Rebuild(); InputHub.BeginGrab(d => Got(p, d)); }
    void Got(int p, InputDevice d)
    {
        _ask = -1; if (d.Kind == DeviceKind.None) { Sound.Ui("back"); Rebuild(); return; }
        bool same = PlayerInput.Device(p) == d && !PlayerInput.IsLost(p); int other = same ? -1 : PlayerInput.Take(p, d); Sound.Ui("confirm"); Rebuild(); if (other >= 0) H.Toast($"{Ui.PlayerName(p)} and {Ui.PlayerName(other)} have changed over.");
    }
    public override void Shown(bool again) { PlayerInput.DevicesChanged -= Again; PlayerInput.DevicesChanged += Again; }
    void Again() { if (_ask < 0 && IsInsideTree()) Rebuild(); }
    public override void Closed() { PlayerInput.DevicesChanged -= Again; InputHub.CancelGrab(); }
    public override void _ExitTree() { PlayerInput.DevicesChanged -= Again; }
}
public partial class SharedPauseScreen(NetRace net, Action<RaceExit?> done) : Screen
{
    public override Shade Shade => Shade.Left; public override string? BackText => "Back to the race";
    protected override void Build()
    {
        bool host = net.Host != null; Title("The race goes on", net.Seat >= 0 ? "The computer drives for you until you are back." : "You are watching. You drive in the next race."); var v = Col(4); void Add(string s, Action a) => v.AddChild(new MenuRow(s, a, 62) { CustomMinimumSize = new(560, 0) });
        Add("Back to the race", () => done(null)); Add("Settings", () => H.Go(new SettingsScreen())); if (host) Add("Stop this race", () => H.Ask("Stop the race for everybody?", "Nobody gets points for it. You all go back to the lobby.", ("Race on", null), ("Stop it", () => Quit(true)))); Add(host ? "Close the game" : "Leave the game", () => H.Ask(host ? "Close the game?" : "Leave the game?", host ? "Everybody goes home. Points and debts of tonight are gone." : "The computer takes over your craft. You can come back with the same name while the game is open.", ("Race on", null), (host ? "Close it" : "Leave", () => Quit(false))));
        v.GrowVertical = GrowDirection.Both; AddChild(At(v, 0, .5f, 0, .5f, 120, 0, 700, 0));
    }
    void Quit(bool stop) { net.StopOnly = stop; done(RaceExit.Quit); }
    public override void Back() { Sound.Ui("back"); done(null); }
    public override void Tick(float dt) { if (PlayerInput.Pressed(Act.Pause) && !PlayerInput.Pressed(Act.Back) && !PlayerInput.Pressed(Act.Accept)) Back(); }
}
public partial class PauseScreen(string title, Action<RaceExit?> done) : Screen
{
    public override Shade Shade => Shade.Full; public override string? BackText => "Resume";
    protected override void Build()
    {
        var v = Col(4, Big.Head(title, 110), Gap(20)); void Add(string s, Action a) => v.AddChild(new MenuRow(s, a, 62) { CustomMinimumSize = new(560, 0) });
        Add("Resume", () => done(null)); Add("Restart", () => H.Ask("Start this race again?", "Nothing from this run will be kept.", ("Go on racing", null), ("Restart", () => done(RaceExit.Restart)))); Add("Settings", () => H.Go(new SettingsScreen())); if (SeatsScreen.Many) Add("Controllers", () => H.Go(new SeatsScreen())); Add("Quit race", () => H.Ask("Leave this race?", "Nothing from this run will be kept.", ("Go on racing", null), ("Quit race", () => done(RaceExit.Quit))));
        v.GrowVertical = GrowDirection.Both; AddChild(At(v, 0, .5f, 0, .5f, 120, 0, 700, 0));
    }
    public override void Back() { Sound.Ui("back"); done(null); }
    public override bool Pressed(Act a) => false;
    // The button that paused the race also resumes it.
    public override void Tick(float dt) { if (PlayerInput.Pressed(Act.Pause) && !PlayerInput.Pressed(Act.Back) && !PlayerInput.Pressed(Act.Accept)) Back(); }
}
