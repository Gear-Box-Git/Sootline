using Godot;
using Sootline.Core;
namespace Sootline.Game;

public enum RoadPick : byte { InTurn, Vote, Hand }
/// <summary>What the pages of one party night share. The rules and the debts are in the Core session.</summary>
public sealed class PartyNight(PartySession s, Crew? crew, IReadOnlyList<JoinSeat> seats)
{
    public PartySession S => s; public Crew? Crew => crew; public IReadOnlyList<JoinSeat> Seats => seats; public int Races;
    public string Course = "stacks1"; public SpeedClass Class = SpeedClass.Rated; public RaceMode Mode = RaceMode.Race; public int Laps; public RoadPick Pick = RoadPick.Vote; public bool Weapons = true;
    public int Seat(string id) { for (int i = 0; i < s.Seats.Count; i++) if (s.Seats[i].Id == id) return i; return -1; }
    public Color Tint(string id) => Seat(id) is >= 0 and var i ? Ui.PlayerColour(i) : new Color(Pilots.Get(id).Paint);
    public CraftLook Look(string id) => Seat(id) is >= 0 and var i ? Dressed(seats[i].Look(), id) : CraftLook.Default(id);
    /// <summary>A borrowed engine shows on the craft, in the colours of its owner.</summary>
    CraftLook Dressed(CraftLook l, string id) => Outfit.Fit(l, s.Loadout(id), s.PilotOf(id));
    /// <summary>The road after this one, in the order of the season.</summary>
    public string After(string c) { int i = Array.IndexOf(SeasonPlan.CourseIds, c); return SeasonPlan.CourseIds[(i + 1) % SeasonPlan.CourseIds.Length]; }
}

/// <summary>Guests for one night, or a crew that remembers.</summary>
public partial class PartyScreen(Front f) : Screen
{
    string? _id; public override IEnumerable<(Act, string)> Hints => _id != null ? [(Act.Extra, "Wipe or delete")] : [];
    protected override void Build()
    {
        Title("Party", "Two to four on one screen. Hits are owed, and owed hits are collected."); var v = Col(10); float w = 860;
        v.AddChild(new PlateButton("Guests tonight", () => H.Go(new JoinScreen(f, 2, 4, null, s => Begin(PartySession.Guests([.. s.Select(x => x.Pilot)], Seed()), null, s)))) { Note = "Sit down and race. Debts are forgotten when you stop.", Wide = true, First = f.Crews.Crews.Count == 0, OnFocus = () => _id = null, CustomMinimumSize = new(w, 0) });
        foreach (var c in f.Crews.Crews) v.AddChild(new PlateButton(c.Name, () => H.Go(new JoinScreen(f, 2, c.Members.Count, c, s => Begin(PartySession.ForCrew(c, Seed(), [.. s.Select(x => x.Member)]), c, s)))) { Key = c.Id, Note = About(c), Wide = true, First = c == f.Crews.Crews[^1], OnFocus = () => _id = c.Id, CustomMinimumSize = new(w, 0), Hint = "Play" });
        v.AddChild(new PlateButton("New crew", () => H.Go(new JoinScreen(f, 2, 4, null, s => H.Swap(new CrewNamesScreen(f, s))))) { Note = "A named group. Its debts wait for the next night.", Wide = true, OnFocus = () => _id = null, CustomMinimumSize = new(w, 0) });
        AddChild(At(new ScrollBox(v), 0, 0, 0, 1, Edge, Top + 16, Edge + w + 14, -Foot));
    }
    internal static ulong Seed() => Time.GetTicksUsec() ^ (ulong)(Time.GetUnixTimeFromSystem() * 1000);
    static string About(Crew c)
    {
        string who = string.Join(", ", c.Members.Select(m => m.Name)); string N(string id) => c.Members.Find(m => m.Id == id)?.Name ?? Speech.Short(id); var top = c.Book.Debts.Where(d => c.Members.Exists(m => m.Id == d.From) || c.Members.Exists(m => m.Id == d.To)).OrderByDescending(d => d.Marks).FirstOrDefault(); return $"{who}. {(c.Nights == 1 ? "1 night" : $"{c.Nights} nights")}. " + (top == null ? "Nobody owes anything" : $"{N(top.From)} owes {top.Marks} to {N(top.To)}");
    }
    void Begin(PartySession s, Crew? c, IReadOnlyList<JoinSeat> seats) => Open(f, s, c, seats);
    internal static void Open(Front f, PartySession s, Crew? c, IReadOnlyList<JoinSeat> seats) { f.Night = new PartyNight(s, c, seats); if (c != null) f.SaveCrews(); f.Host.Reset(new TitleScreen(f), new PartyScreen(f), new NightScreen(f)); }
    public override bool Pressed(Act a)
    {
        if (a != Act.Extra || f.Crews.Crews.Find(c => c.Id == _id) is not { } c) return false; Sound.Ui("confirm");
        H.Ask(c.Name, "Wiping forgets every debt but keeps the names and wins. Deleting removes the crew for good.", ("Leave it", null), ("Wipe grudges", () => { c.Book.Wipe(); bool kept = f.SaveCrews(); Rebuild(); if (kept) H.Toast("All square. Every debt is gone."); }), ("Delete crew", () => H.Ask($"Delete {c.Name}?", "Names, wins and debts will be gone for good.", ("Keep it", null), ("Delete", () => { f.Crews.Remove(c.Id); f.SaveCrews(); _id = null; Rebuild(); H.Toast($"{c.Name} is gone."); })))); return true;
    }
    public override void Shown(bool again) { f.Night = null; PlayerInput.AssignDefaults(1); f.ShowYard(YardShot.Crew); f.Yard.ClearGuests(); f.Mood("menu"); }
}

public sealed record JoinSeat(string Pilot, string Paint, bool Own, string Member = "", string Name = "")
{
    public CraftLook Look() { if (!Own) return CraftLook.Default(Pilot); return CraftLook.Default(Pilot).In(Paints.Get(Paint)); }
}

/// <summary>Everyone takes a device and a craft. A place belongs to whoever pressed first; all of them choose at the same time.</summary>
public partial class JoinScreen(Front f, int min, int max, Crew? crew, Action<IReadOnlyList<JoinSeat>> go) : Screen
{
    sealed class Place { public InputDevice Dev = InputDevice.None; public int Pick, Paint; public bool In, Ready; public float T, Gone; }
    readonly Place[] _p = [new(), new(), new(), new()]; readonly List<SeatCard> _cards = []; string[] _paints = []; float _all; bool _went; int _count = -1; bool _warned;
    public override bool OwnInput => true; public override Shade Shade => Shade.None; public override string? AcceptText => null; public override string? BackText => "Back";
    int Count => _p.Count(p => p.In);
    bool Taken(int pick, int but) { for (int i = 0; i < 4; i++) if (i != but && _p[i].In && _p[i].Pick == pick) return true; return false; }
    int Choices => crew?.Members.Count ?? Pilots.All.Length; string PilotAt(int pick) => crew != null ? crew.Members[pick].Pilot : Pilots.All[pick].Id;
    protected override void Build()
    {
        _cards.Clear(); Title("Who is driving?", crew != null ? $"{crew.Name}. Everyone finds their own name. Whoever is away keeps their debts." : min == max ? $"{min} players. Each needs a pad or half a keyboard." : "Two to four players. Each needs a pad or half a keyboard."); _paints = ["", .. f.Career?.Garage.Paints ?? ["yard"]]; var row = Row(18); for (int i = 0; i < max; i++) { var c = new SeatCard(i); _cards.Add(c); row.AddChild(Grow(c)); }
        float h = 210 + Ui.Px(Ui.Body) * 5.4f + Ui.Px(Ui.Small) * 1.15f; AddChild(At(row, 0, 1, 1, 1, Edge, -Foot - 14 - h, -Edge, -Foot - 14)); foreach (var c in _cards) c.CustomMinimumSize = new(0, h); Cards();
    }
    public override void Shown(bool again) { f.ShowYard(YardShot.Join); f.Yard.ClearGuests(); _warned = false; foreach (var p in _p) { p.In = p.Ready = false; p.Gone = 0; p.Dev = InputDevice.None; } for (int i = 0; i < 4; i++) PlayerInput.Unassign(i); _went = false; PlayerInput.JoinPressed -= Join; PlayerInput.JoinPressed += Join; Cards(); }
    public override void Closed() => PlayerInput.JoinPressed -= Join; public override void _ExitTree() => PlayerInput.JoinPressed -= Join;
    void Join(InputDevice d)
    {
        if (H.Top != this || H.Frozen || _went) return; int i = Array.FindIndex(_p, 0, max, p => !p.In); if (i < 0) { Sound.Ui("error"); return; } var s = _p[i]; s.In = true; s.Ready = false; s.T = 0; s.Dev = d; if (Taken(s.Pick, i) || s.Pick == 0 && i > 0) { s.Pick = 0; while (Taken(s.Pick, i)) s.Pick++; } PlayerInput.Assign(i, d); Sound.Ui("confirm"); Cards(true); Clash();
    }
    /// <summary>Two people on one keyboard whose own layouts use the same key would fire each other's rockets.</summary>
    void Clash()
    {
        if (_warned) return; int a = Array.FindIndex(_p, p => p.In && p.Dev.Kind == DeviceKind.KeyLeft), b = Array.FindIndex(_p, p => p.In && p.Dev.Kind == DeviceKind.KeyRight); if (a < 0 || b < 0) return;
        for (var x = Act.SteerLeft; x < Act.MenuUp; x++) for (int s = 0; s < InputProfile.Slots; s++) { var k = PlayerInput.Profile(a).Get(BindSet.KeyLeft, x, s); if (k.Empty || PlayerInput.Profile(b).Find(BindSet.KeyRight, k, x, -1) == null) continue; _warned = true; H.Toast($"{Ui.PlayerName(a)} and {Ui.PlayerName(b)} both use {Glyphs.Name(k)}. Change one under Settings, Controls.", true); return; }
    }
    /// <summary>Someone without a place wants out.</summary>
    public override void _Input(InputEvent e) { if (H.Top != this || H.Frozen) return; bool back = e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape } || e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.B } b && PlayerInput.IsFree(InputDevice.ForPad(b.Device)); if (back && (e is not InputEventKey || Count == 0)) { GetViewport().SetInputAsHandled(); if (Count == 0) Back(); } }
    public override void Back() { if (Count > 0) { Leave(Array.FindLastIndex(_p, p => p.In)); return; } Closed(); PlayerInput.AssignDefaults(1); Sound.Ui("back"); H.Close(); }
    void Leave(int i)
    {
        Sound.Ui("back"); if (_p[i].Ready) { _p[i].Ready = false; Cards(); return; }
        // Places close up, so player numbers never have a hole.
        for (int k = i; k < 3; k++) { (_p[k].In, _p[k].Dev, _p[k].Pick, _p[k].Paint, _p[k].Ready, _p[k].T, _p[k].Gone) = (_p[k + 1].In, _p[k + 1].Dev, _p[k + 1].Pick, _p[k + 1].Paint, _p[k + 1].Ready, _p[k + 1].T, _p[k + 1].Gone); if (k < 3) PlayerInput.SetHelp(k, PlayerInput.HelpOf(k + 1)); } PlayerInput.SetHelp(3, null); _p[3].In = _p[3].Ready = false; _p[3].Dev = InputDevice.None; for (int k = 0; k < 4; k++) PlayerInput.Unassign(k); for (int k = 0; k < 4; k++) if (_p[k].In) PlayerInput.Assign(k, _p[k].Dev); Cards(true);
    }
    public override void Tick(float dt)
    {
        for (int i = 0; i < max; i++)
        {
            var s = _p[i]; if (!s.In) continue; s.T += dt;
            // A dead pad holds its place for a while. Another device may take it over, and then the place closes up.
            if (PlayerInput.IsLost(i)) { if (s.Ready || s.Gone == 0) { s.Ready = false; s.Gone = .001f; Cards(); } if ((s.Gone += dt) > 12) { s.Gone = 0; Leave(i); return; } continue; }
            if (s.Gone > 0 || s.Dev != PlayerInput.Device(i)) { s.Gone = 0; s.T = 0; s.Dev = PlayerInput.Device(i); Cards(); } if (s.T < .25f) continue; bool P(Act a) => PlayerInput.Pressed(a, i);
            if (P(Act.Back)) { Leave(i); return; } if (s.Ready) continue; int d = P(Act.MenuRight) ? 1 : P(Act.MenuLeft) ? -1 : 0; if (d != 0) { int n = s.Pick; for (int k = 0; k < Choices; k++) { n = (n + d + Choices) % Choices; if (!Taken(n, i)) break; } s.Pick = n; Sound.Ui("move"); Cards(true); }
            int u = P(Act.MenuDown) ? 1 : P(Act.MenuUp) ? -1 : 0; if (u != 0 && _paints.Length > 1) { s.Paint = (s.Paint + u + _paints.Length) % _paints.Length; Sound.Ui("move"); Cards(true); } if (P(Act.Extra)) { var h = PlayerInput.HelpOf(i); PlayerInput.SetHelp(i, h switch { null => Settings.AssistSteer || Settings.AssistBrake || Settings.AutoAccelerate ? DrivingHelp.None : DrivingHelp.Steering, DrivingHelp.None => DrivingHelp.Steering, DrivingHelp.Steering => DrivingHelp.Full, _ => DrivingHelp.None }); Sound.Ui("move"); Cards(); } if (P(Act.Accept)) { s.Ready = true; Sound.Ui("confirm"); Cards(); }
        }
        // With a place still free, wait a moment longer, so that two quick players do not leave without the third.
        bool go1 = Count >= min && _p.All(p => !p.In || p.Ready); _all = go1 ? _all + dt : 0; float need = Count < max ? 4 : .7f; int c9 = go1 && Count < max ? (int)Math.Ceiling(need - _all) : -1; if (c9 != _count) { _count = c9; Cards(); } if (_all > need && !_went) { _went = true; Closed(); go([.. _p.Where(p => p.In).Select(Seat)]); }
    }
    JoinSeat Seat(Place p) => new(PilotAt(p.Pick), _paints[p.Paint] == "" ? "yard" : _paints[p.Paint], _paints[p.Paint] != "", crew?.Members[p.Pick].Id ?? "", crew?.Members[p.Pick].Name ?? "");
    static string HelpText(int i) => PlayerInput.HelpOf(i) switch { DrivingHelp.None => "No driving help", DrivingHelp.Steering => "Steering help", DrivingHelp.Full => "Full driving help", _ => Settings.AssistSteer || Settings.AssistBrake || Settings.AutoAccelerate ? "Help as in Settings" : "No driving help" };
    void Cards(bool craft = false)
    {
        for (int i = 0; i < _cards.Count; i++) { var s = _p[i]; _cards[i].Set(s.In, s.Ready, s.In ? PilotAt(s.Pick) : "", s.In && crew != null ? crew.Members[s.Pick].Name : "", s.In ? _paints[s.Paint] == "" ? "Own paint" : Paints.Get(_paints[s.Paint]).Name : "", PlayerInput.IsLost(i) ? "" : s.Dev.Label, _paints.Length > 1, i < min || Count >= min && i <= Count, _count, HelpText(i)); } if (craft) f.Yard.Park([.. _p.Take(max).Select(p => p.In ? PilotAt(p.Pick) : null)], id => Seat(_p.First(p => p.In && PilotAt(p.Pick) == id)).Look());
    }
}
/// <summary>One place on the join page.</summary>
public partial class SeatCard : Control
{
    readonly int _i; bool _in, _ready, _paints, _call; int _in9 = -1; string _help = ""; string _pilot = "", _name = "", _paint = "", _dev = ""; int _ver;
    public SeatCard() { } public SeatCard(int i) { _i = i; MouseFilter = MouseFilterEnum.Ignore; }
    public void Set(bool on, bool ready, string pilot, string name, string paint, string dev, bool paints, bool call, int count, string help) { _in9 = count; _help = help; _in = on; _ready = ready; _pilot = pilot; _name = name; _paint = paint; _dev = dev; _paints = paints; _call = call; QueueRedraw(); }
    public override void _Process(double d) { if (_ver != PlayerInput.Version) { _ver = PlayerInput.Version; QueueRedraw(); } }
    public override void _Draw()
    {
        var tint = Ui.PlayerColour(_i); int b = Ui.Px(Ui.Body), t = Ui.Px(Ui.Small), n = Ui.Px(Ui.Large + 4); DrawRect(new(default, Size), Ui.PanelColor with { A = _in ? .95f : .72f }); DrawRect(new(0, 0, Size.X, 10), _in ? tint : tint with { A = .45f }); float mid = Size.X * .5f; void Line(string s, float y, int px, Color c) { while (Ui.Width(Ui.Text, s, px) > Size.X - 24 && px > 16) px--; Ui.WriteMid(this, Ui.Text, s, new(mid, y), px, c, 0); }
        if (!_in) { Ui.WriteMid(this, Ui.Stencil, Ui.PlayerName(_i), new(mid, Size.Y * .36f), n, Ui.Bone with { A = .8f }, 0); if (_call) { Line(_in9 >= 0 ? $"Off in {_in9}. Press to join" : "Press to join", Size.Y * .36f + n * 1.3f, b, Ui.Lamp); var l = new List<string>(); if (InputHub.PadCount > 0) l.Add("A on a pad"); Line(string.Join(", ", l.Append($"{KeyName(BindSet.KeyLeft)} or {KeyName(BindSet.KeyRight)} on the keyboard")), Size.Y * .36f + n * 1.3f + b * 1.2f, t, Ui.Ash); } else Line("Free place", Size.Y * .36f + n * 1.3f, b, Ui.Ash); return; }
        DrawRect(new(0, 10, Size.X, 200), Ui.Ink); Faces.Draw(this, _pilot, new(mid - 100, 10, 200, 200), 1, 1.0f); float y = 210 + n * .75f; string name = _name != "" ? _name : Pilots.Get(_pilot).Name; int fit = n; while (Ui.Width(Ui.Stencil, name, fit) > Size.X - 90 && fit > 20) fit--; Ui.WriteMid(this, Ui.Stencil, name, new(mid, y), fit, Ui.Bone, 0); if (!_ready) { float a = n * .28f; Ui.Tri(this, new(16, y), new(16 + a * 1.5f, y - a), new(16 + a * 1.5f, y + a), Ui.Lamp); Ui.Tri(this, new(Size.X - 16, y), new(Size.X - 16 - a * 1.5f, y + a), new(Size.X - 16 - a * 1.5f, y - a), Ui.Lamp); }
        y += n * .95f; Line(_name != "" ? Pilots.Get(_pilot).Name : _paint, y, t, Ui.Ash); y += t * 1.15f; Line(_dev == "" ? "" : _paints && !_ready ? _name != "" ? $"{_paint}. Up or down for paint" : "Up or down for paint" : _dev, y, t, Ui.Ash); y += t * 1.15f; if (_dev != "") Line(_ready ? _help : $"{PlayerInput.Glyph(_i, Act.Extra)}: {char.ToLowerInvariant(_help[0]) + _help[1..]}", y, t, Ui.Ash); y += b * 1.3f; if (_dev == "") Line("Controller gone", y, b, Ui.RedText); else if (_ready) { DrawRect(new(20, y - b * .8f, Size.X - 40, b * 1.6f), tint); Ui.WriteMid(this, Ui.Text, "Ready", new(mid, y), b, Ui.On(tint), 0); } else Line($"{PlayerInput.Glyph(_i, Act.Accept)} when ready", y, b, Ui.Lamp);
    }
    static string KeyName(BindSet s) => Glyphs.Name(PlayerInput.Profile(0).Get(s, Act.Accept));
}

/// <summary>Names for a new crew. The suggestions are good enough to start at once.</summary>
public partial class CrewNamesScreen(Front f, IReadOnlyList<JoinSeat> seats) : Screen
{
    static readonly string[] Ideas = ["Second shift", "The kettle club", "Low tide", "Last tram", "The spare fuses", "Night freight", "Loose bolts", "The long bench"]; string _crew = ""; readonly string[] _n = [.. seats.Select((_, i) => Ui.PlayerName(i))];
    protected override void Build()
    {
        if (_crew == "") _crew = Ideas.FirstOrDefault(s => !f.Crews.Crews.Exists(c => c.Name == s)) ?? $"Crew {f.Crews.NextId}"; Title("New crew", "Names stay with the crew. Debts do too."); var v = Col(0, new PanelRow("Crew", _crew, () => H.Go(new NameScreen("Name the crew", _crew, 18, s => _crew = s))) { MinWide = 760, Hint = "Change" }); for (int i = 0; i < _n.Length; i++) { int k = i; v.AddChild(new PanelRow($"{Ui.PlayerName(i)}, {Speech.Short(seats[i].Pilot)}", _n[i], () => H.Go(new NameScreen($"Who is {Ui.PlayerName(k).ToLowerInvariant()}?", _n[k], 12, s => _n[k] = s))) { MinWide = 760, Hint = "Change", ValueColour = Ui.PlayerColour(i).Lerp(Ui.White, .35f) }); }
        AddChild(At(Col(18, Panel(v, 10, 8), new PlateButton("Start the night", Go, 48) { First = true, SizeFlagsHorizontal = SizeFlags.ShrinkBegin }), 0, 0, 0, 0, Edge, Top + 20, Edge + 780, 0));
    }
    void Go() { var c = f.Crews.Add(_crew, _n.Select((n, i) => (n, seats[i].Pilot))); PartyScreen.Open(f, PartySession.ForCrew(c, PartyScreen.Seed()), c, seats); }
}
/// <summary>Letters for pads, and plain typing for keyboards.</summary>
public partial class NameScreen(string title, string start, int longest, Action<string> done, bool code = false) : Screen
{
    const string Keys = "ABCDEFGHIJKLMNOPQRSTUVWXYZ 0123456789'-"; string _s = start; int _at; bool _fresh = true; int _quiet; Control _pad = null!; const int Wide = 10; readonly List<Rect2> _hit = [];
    public override bool OwnInput => true; public override bool Overlay => true; public override Shade Shade => Shade.Full; public override string? AcceptText => !InputHub.LastWasPad ? null : _at < Keys.Length ? "Letter" : _at == Keys.Length ? "Rub out" : "Done"; public override string? BackText => "Cancel"; public override IEnumerable<(Act, string)> Hints => !InputHub.LastWasPad ? [] : [(Act.Extra, "Rub out"), (Act.PageRight, "Done")];
    protected override void Build() { _pad = new NamePad(this) { CustomMinimumSize = new(1000, 640) }; _at = Keys.Length + 1; AddChild(At(_pad, .5f, .5f, .5f, .5f, -500, -340, 500, 300)); }
    void Put(char c) { if (_fresh) { _s = ""; _fresh = false; } if (_s.Length >= longest) { Sound.Ui("error"); return; } _s += code || _s.Length == 0 || _s[^1] == ' ' ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c); Sound.Ui("move"); _pad.QueueRedraw(); }
    void Rub() { _fresh = false; if (_s.Length > 0) { _s = _s[..^1]; Sound.Ui("back"); } _pad.QueueRedraw(); }
    void Done() { string s = _s.Trim(); if (s == "" && code) { Back(); return; } if (s == "") { Sound.Ui("error"); H.Toast("A name needs at least one letter.", true); return; } Sound.Ui("confirm"); done(s); H.Close(); }
    public override void Back() { Sound.Ui("back"); H.Close(); }
    public override void _Input(InputEvent e)
    {
        if (H.Top != this || e is not InputEventKey { Pressed: true } k) return; if (code && k.Keycode == Key.V && k.IsCommandOrControlPressed()) { _quiet = 3; _fresh = true; foreach (char c in DisplayServer.ClipboardGet().Trim()) if (_fresh || _s.Length < longest) { if (char.IsAsciiLetterOrDigit(c) || c is '-' or '.' or ':') Put(c); } } else if (k.Keycode == Key.Enter || k.Keycode == Key.KpEnter) { _quiet = 3; if (!k.Echo && Ready01) Done(); } else if (k.Keycode == Key.Backspace) { _quiet = 3; Rub(); } else if (k.Unicode >= 32 && (char.IsLetterOrDigit((char)k.Unicode) || k.Unicode is ' ' or '\'' or '-' or '.' || code && k.Unicode == ':')) { _quiet = 3; Put((char)k.Unicode); } else return; GetViewport().SetInputAsHandled();
    }
    float _open; bool Ready01 => _open > .15f;
    public override void Tick(float dt)
    {
        _open += dt; if (Input.IsAnythingPressed() && _quiet > 0) return; if (_quiet > 0) { _quiet--; return; } static bool P(Act a) => PlayerInput.Pressed(a); int n = Keys.Length + 2, was = _at;
        if (P(Act.MenuRight)) _at = (_at + 1) % n; else if (P(Act.MenuLeft)) _at = (_at + n - 1) % n; else if (P(Act.MenuDown)) _at = _at >= Keys.Length ? _at % Wide : Math.Min(n - 1, _at + Wide); else if (P(Act.MenuUp)) _at = _at < Wide ? n - 1 : _at - Wide; if (was != _at) { Sound.Ui("move"); _pad.QueueRedraw(); }
        if (P(Act.Extra)) Rub(); else if (P(Act.PageRight) && Ready01) Done(); else if (P(Act.Accept) && Ready01) Press(_at); else if (P(Act.Back)) Back();
    }
    public override bool Pressed(Act a) { if (a == Act.Extra) Rub(); else if (a == Act.PageRight) Done(); else if (a == Act.Accept) Press(_at); return true; }
    void Press(int i) { _at = i; if (i < Keys.Length) Put(Keys[i]); else if (i == Keys.Length) Rub(); else Done(); _pad.QueueRedraw(); }
    partial class NamePad : Control
    {
        readonly NameScreen _n = null!; public NamePad() { } public NamePad(NameScreen n) { _n = n; MouseFilter = MouseFilterEnum.Stop; }
        public override void _GuiInput(InputEvent e) { if (e is InputEventMouse m) for (int i = 0; i < _n._hit.Count; i++) if (_n._hit[i].HasPoint(m.Position)) { if (_n._at != i) { _n._at = i; QueueRedraw(); } if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) _n.Press(i); return; } }
        public override void _Draw()
        {
            _n._hit.Clear(); DrawRect(new(default, Size), Ui.PanelColor with { A = .97f }); int h = Ui.PxBig(56), b = Ui.PxBig(40); Ui.Write(this, Ui.Text, InputHub.LastWasPad ? _n.Heading : $"{_n.Heading}. Type{(_n.Code ? " or paste" : "")}, then press Enter".Replace("?.", "?"), new(50, 62), Ui.PxBig(34), Ui.Ash, 0); Ui.Write(this, Ui.Stencil, _n._s, new(50, 140), h + 14, _n._fresh ? Ui.Amber with { A = .75f } : Ui.Amber, 0); float w = Ui.Width(Ui.Stencil, _n._s, h + 14); DrawRect(new(56 + w, 88, 5, 56), Ui.Lamp); DrawRect(new(50, 160, Size.X - 100, 2), Ui.Rule); float cw = (Size.X - 100) / Wide, ch = 82, y0 = 186;
            for (int i = 0; i < Keys.Length + 2; i++)
            {
                bool big = i >= Keys.Length; var r = big ? new Rect2(50 + (i - Keys.Length) * (cw * 5), y0 + 4 * (ch + 6) + 6, cw * 5 - 8, ch) : new Rect2(50 + i % Wide * cw, y0 + i / Wide * (ch + 6), cw - 6, ch); _n._hit.Add(r); bool on = i == _n._at; DrawRect(r, on ? Ui.Red : new Color(Ui.Bone, .08f)); string s = i == Keys.Length ? "Rub out" : big ? "Done" : Keys[i] == ' ' ? "space" : Keys[i].ToString(); Ui.WriteMid(this, Ui.Text, s, r.GetCenter(), s == "space" ? 24 : b, on ? Ui.White : Ui.Bone, 0);
            }
        }
    }
    string Heading => title; bool Code => code;
}

/// <summary>Between two races of a night: who leads, who owes whom, and the next road.</summary>
public partial class NightScreen(Front f) : Screen
{
    public override IEnumerable<(Act, string)> Hints => [(Act.Extra, "Controllers")]; public override bool Pressed(Act a) { if (a != Act.Extra) return false; Sound.Ui("confirm"); H.Go(new SeatsScreen()); return true; }
    PartyNight N { get; } = f.Night!; public override string? BackText => "End the night"; public override Shade Shade => Shade.Full;
    protected override void Build()
    {
        var n = N; string[] ids = SeasonPlan.CourseIds; Title(n.Crew?.Name ?? "Tonight", n.Races == 0 ? "First race. Places are drawn by lot." : $"{(n.Races == 1 ? "1 race" : $"{n.Races} races")} run. The leader starts last."); float w = 700; var v = Col(0);
        void Add(ChoiceRow r) { r.MinWide = w; v.AddChild(r); }
        Add(new ChoiceRow("Next road", ["In turn", "Vote", "You pick"], (int)n.Pick, i => { n.Pick = (RoadPick)i; Rebuild(); })); if (n.Pick != RoadPick.Vote) Add(new ChoiceRow("Course", [.. ids.Select(id => CourseLibrary.Get(id).Name)], Array.IndexOf(ids, n.Course), i => { n.Course = ids[i]; Rebuild(); }));
        Add(new ChoiceRow("Class", [.. Enum.GetValues<SpeedClass>().Select(Words.Class)], (int)n.Class, i => n.Class = (SpeedClass)i)); RaceMode[] kinds = [RaceMode.Race, RaceMode.Elimination, RaceMode.Teams]; Add(new ChoiceRow("Rules", [.. kinds.Select(Words.Mode)], Array.IndexOf(kinds, n.Mode), i => n.Mode = kinds[i])); Add(new ChoiceRow("Laps", ["Usual", "1", "2", "3", "4", "5"], n.Laps, i => n.Laps = i)); Add(SettingRows.Level());
        var go = new PlateButton(n.Pick == RoadPick.Vote ? "Vote for the road" : "Start the race", () => { SettingsFile.Save(); if (n.Pick == RoadPick.Vote) H.Go(new VoteScreen(f)); else Party.Race(f); }, 48) { First = true, SizeFlagsHorizontal = SizeFlags.ShrinkBegin }; AddChild(At(Col(18, Panel(v, 10, 8), go), 0, 0, 0, 0, Edge, Top + 20, Edge + w + 20, 0));
        var right = Col(14); if (n.Races > 0) right.AddChild(Table(n)); right.AddChild(new DebtWeb(n, 440)); if (n.Races == 0 && n.Pick != RoadPick.Vote && Settings.TextScale < 1.2f) right.AddChild(Panel(new CourseMap(n.Course, 260), 14, 14)); AddChild(At(right, 0, 0, 1, 0, Edge + w + 70, 44, -Edge, 50));
    }
    internal static Control Table(PartyNight n) { var v = Col(0); foreach (var r in n.S.Table.Table().Where(r => n.Seat(r.Id) >= 0 || r.Place <= 2).OrderBy(r => r.Place)) v.AddChild(new TableLine(r.Place, n.S.PilotOf(r.Id), n.S.NameOf(r.Id), r.Wins == 0 ? "" : r.Wins == 1 ? "1 win" : $"{r.Wins} wins", r.Points.ToString(), false, n.Seat(r.Id) >= 0 ? n.Tint(r.Id) : null)); return v; }
    public override void Shown(bool again) { f.ShowYard(YardShot.Crew); f.Mood("yard"); f.Yard.Park([.. N.S.Seats.Select(s => s.Pilot)], id => N.Look(N.S.Seats.First(s => s.Pilot == id).Id)); }
    public override void Back() => H.Ask("End the night?", N.Crew != null ? "Debts stay in the crew's book for next time." : "Guests take no debts home.", ("Play on", null), ("End the night", () => { if (N.Races == 0) H.Reset(new TitleScreen(f), new PartyScreen(f)); else H.Swap(new NightEndScreen(f)); }));
}
/// <summary>The steps between party pages that need no page of their own.</summary>
public static class Party
{
    public static void Race(Front f)
    {
        var n = f.Night!; var course = CourseLibrary.Get(n.Course); var tip = n.Mode == RaceMode.Elimination ? Words.ModeNote(n.Mode, n.S.Seats.Count) + " Debts still count." : n.S.Book.Debts.Where(d => n.Seat(d.From) >= 0 && n.Seat(d.To) >= 0).OrderByDescending(d => d.Marks).FirstOrDefault() is { } d ? $"{n.S.NameOf(d.From)} owes {d.Marks} to {n.S.NameOf(d.To)}. Hitting back pays." : "Hit somebody and you owe them. They are paid double for hitting back.";
        f.Run(course.Name, Front.Describe(n.Mode, n.Class, course, n.Laps > 0 ? n.Laps : n.Mode == RaceMode.Elimination ? 5 : 0), course, tip, () => { var cfg = n.S.BuildRace(course, n.Class, n.Mode, course.Main.Closed ? n.Laps : 0); return new RaceRequest { Config = cfg, Difficulty = Front.Level, Party = n.S, Look = i => n.Look(n.S.IdOf(i)) }; },
            (req, o) => { var live = n.S.Live!; var duel = n.S.FinishRace(o.Rows!); n.Races++; f.SaveCrews(); if (n.Pick == RoadPick.InTurn) n.Course = n.After(n.Course); f.ShowYard(YardShot.Crew, true); Sound.PlayMusic("results"); f.Host.Swap(new PartyResultsScreen(f, o, live.AllBonusPoints(), [.. live.Changes])); _ = duel; }, () => { if (f.Host.Top is VoteScreen) f.Host.Close(); });
    }
    /// <summary>On to the duel if one is owed, else to the next race.</summary>
    public static void Next(Front f) { if (f.Night!.S.Duel != null) f.Host.Swap(new BackingScreen(f)); else f.Host.Reset(new TitleScreen(f), new PartyScreen(f), new NightScreen(f)); }
    public static void Duel(Front f)
    {
        var n = f.Night!; var d = n.S.Duel!; string raced = n.Pick == RoadPick.InTurn ? DuelRoad ?? n.Course : n.Course; var course = CourseLibrary.Get(Modes.DuelCourse(raced)); string a = n.S.NameOf(d.Owed), b = n.S.NameOf(d.Debtor); string[] who = [d.Owed, d.Debtor];
        f.Run($"{a} against {b}", $"One lap of {course.Name}. A minute at most", course, "The loser lends a part for the rest of the night. Whoever backed the winner starts the next race on full turbo.", () => { var cfg = n.S.BuildDuel(course, n.Class); return new RaceRequest { Config = cfg, Difficulty = Front.Level, Party = n.S, PartyDuel = true, Look = i => n.Look(who[i]) }; },
            (req, o) => { int w = PartySession.DuelWinner(o.Sim); Sound.PlayMusic("victory"); f.ShowYard(YardShot.Crew, true); f.Host.Swap(new SpoilsScreen(f, w < 0 ? null : who[w], d)); }, () => { if (f.Host.Top is BackingScreen b) b.Again(); });
    }
    /// <summary>The road just raced, for a duel on the same tarmac.</summary>
    public static string? DuelRoad;
}

/// <summary>Three roads, one vote each, on everyone's own device.</summary>
public partial class VoteScreen(Front f) : Screen
{
    string[] _o = []; readonly int[] _v = [-1, -1, -1, -1]; float _left = 10; string? _won; float _wait; Control? _draw; PartyNight N { get; } = f.Night!; readonly ulong _seed = PartyScreen.Seed();
    public override bool OwnInput => true; public override Shade Shade => Shade.Full; public override string? AcceptText => null;
    protected override void Build()
    {
        if (_o.Length == 0) { var r = new Rng(_seed); var l = SeasonPlan.CourseIds.Where(c => c != N.Course).ToList(); _o = new string[3]; for (int i = 0; i < 3; i++) { int k = r.Int(l.Count); _o[i] = l[k]; l.RemoveAt(k); } } Title("Which road?", "Left, up or right. The timer counts for everyone."); var row = Row(24);
        for (int i = 0; i < 3; i++) { var c = CourseLibrary.Get(_o[i]); var v = Col(10, Ui.Label(i switch { 0 => "Left", 1 => "Up", _ => "Right" }, Ui.Body, Ui.Lamp), Big.Head(c.Name, 52, _won == _o[i] ? Ui.Lamp : Ui.Bone), new CourseMap(_o[i], 280), Para($"{Words.Place(c.Place)}. {c.Blurb}", Ui.Small, null, 300), new Votes(this, i) { CustomMinimumSize = new(0, 60) }); var p = Grow(Panel(v, 24, 18, _won == null || _won == _o[i] ? .95f : .5f)); int k = i; p.MouseFilter = MouseFilterEnum.Stop; p.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Point(k); }; row.AddChild(p); } AddChild(At(row, 0, 0, 1, 0, Edge, Top + 40, -Edge, Top + 60)); _draw = new Clock9(() => _left / 10) { MouseFilter = MouseFilterEnum.Ignore }; AddChild(At(_draw, 0, 1, 1, 1, Edge, -Foot - 30, -Edge, -Foot - 16));
    }
    /// <summary>The mouse belongs to nobody, so it speaks for whoever has not voted yet.</summary>
    internal int Voted => _v.Count(v => v >= 0);
    void Point(int road) { if (_won != null || H.Top != this || H.Frozen) return; for (int i = 0; i < N.S.Seats.Count; i++) if (_v[i] < 0) _v[i] = road; Sound.Ui("confirm"); }
    partial class Votes : Control { readonly VoteScreen _s = null!; readonly int _i; public Votes() { } public Votes(VoteScreen s, int i) { _s = s; _i = i; MouseFilter = MouseFilterEnum.Ignore; } public override void _Process(double d) => QueueRedraw(); public override void _Draw() { float x = 0; for (int p = 0; p < _s.N.S.Seats.Count; p++) if (_s._v[p] == _i) { var c = Ui.PlayerColour(p); string s = _s.N.S.Seats[p].Name; int px = Ui.Px(Ui.Small); float w = Ui.Width(Ui.Text, s, px) + 24; if (x + w > Size.X && x > 0) break; DrawRect(new(x, 6, w, px * 1.5f), c); Ui.WriteMid(this, Ui.Text, s, new(x + w * .5f, 6 + px * .75f), px, Ui.On(c), 0); x += w + 8; } } }
    public override void Tick(float dt)
    {
        if (_won != null) { if ((_wait -= dt) <= 0 && _wait > -50) { _wait = -100; N.Course = _won; Party.Race(f); } return; } _left -= dt; int n = N.S.Seats.Count; bool all = true; for (int i = 0; i < n; i++) { int k = PlayerInput.Pressed(Act.MenuLeft, i) ? 0 : PlayerInput.Pressed(Act.MenuUp, i) ? 1 : PlayerInput.Pressed(Act.MenuRight, i) ? 2 : -1; if (k >= 0 && _v[i] != k) { _v[i] = k; Sound.Ui("confirm"); } if (_v[i] < 0) all = false; if (PlayerInput.Pressed(Act.Back, i)) { Back(); return; } }
        if (all) _left = Math.Min(_left, 1.2f); if (_left > 0) return; var c = new int[3]; for (int i = 0; i < n; i++) if (_v[i] >= 0) c[_v[i]]++; var best = Enumerable.Range(0, 3).Where(i => c[i] == c.Max()).ToArray(); _won = _o[best[new Rng(_seed + 5).Int(best.Length)]]; _wait = .9f; Sound.Ui("weld"); Rebuild();
    }
    public override void Back() { if (_won != null) return; Sound.Ui("back"); H.Close(); }
    public override void Shown(bool again) { if (again) { _won = null; _left = 10; Array.Fill(_v, -1); } }
}
/// <summary>A line that burns down.</summary>
public partial class Clock9 : Control { readonly Func<float>? _f; public Clock9() { } public Clock9(Func<float> f) => _f = f; public override void _Process(double d) => QueueRedraw(); public override void _Draw() { float k = Mathf.Clamp(_f?.Invoke() ?? 0, 0, 1); DrawRect(new(default, Size), Ui.Track); DrawRect(new(0, 0, Size.X * k, Size.Y), k < .3f ? Ui.Red : Ui.Lamp); } }

/// <summary>Points for places, points for settled scores, and then who owes whom now.</summary>
public partial class PartyResultsScreen(Front f, RaceOutcome o, int[] bonus, List<PartyChange> changes) : Screen
{
    bool _built; PartyNight N { get; } = f.Night!; public override string? BackText => null; public override Shade Shade => Shade.Full;
    internal ResultRow[] Table => o.Rows!;
    protected override void Build()
    {
        var n = N; var rows = o.Rows!; Party.DuelRoad = o.Sim.Course.Id; string win = n.S.NameOf(n.S.IdOf(rows[0].Craft)); Title($"{win} won", $"Race {n.Races}. {o.Sim.Course.Name}. Points for the place, then for scores settled on the road"); var v = Col(0); float w = 960;
        for (int i = 0; i < rows.Length; i++) { var x = rows[i]; string id = n.S.IdOf(x.Craft); bool me = n.Seat(id) >= 0; int b = bonus[x.Craft]; v.AddChild(new TableLine(x.Place, x.PilotId, n.S.NameOf(id), Big.Loud && b > 0 ? "" : Words.Fate(x, o.Sim.Config.Mode), (x.Points + b).ToString(), false, me ? n.Tint(id) : null, _built ? -1 : (rows.Length - 1 - i) * .1f + .1f, b > 0 ? $"{x.Points} and {b} for grudges" : x.DoubledByCharge ? "Charged, double" : "")); }
        AddChild(At(v, 0, 0, 0, 0, Edge, Top + 20, Edge + w, 0)); var right = Col(12, new DebtWeb(n, 470, _built ? 1 : 0)); foreach (var c in changes.Where(c => c.What is PartyEvent.Payback or PartyEvent.Reflected or PartyEvent.Covered).Where(c => n.Seat(n.S.IdOf(c.By)) >= 0).TakeLast(Settings.TextScale > 1.2f ? 1 : 3)) right.AddChild(Panel(Para(c.Text, Ui.Small + 2), 20, 8)); AddChild(At(right, 0, 0, 1, 0, Edge + w + 40, Top + 20, -Edge, Top + 30)); _built = true;
        string next = n.S.Duel is { } d ? $"{n.S.NameOf(d.Owed)} calls out {n.S.NameOf(d.Debtor)}" : "Next race"; var go = new PlateButton(next, () => Party.Next(f), 46) { First = true }; go.GrowVertical = GrowDirection.Begin; AddChild(At(go, 0, 1, 0, 1, Edge, -Foot, Edge, -Foot));
    }
    public override void Shown(bool again) { if (again) return; if (N.S.Duel != null) Sound.Sting("duel_sting"); }
}
/// <summary>Players in a ring with every debt drawn as an arrow from who owes to who is owed. Thicker means more.</summary>
public partial class DebtWeb : Control
{
    readonly PartyNight _n = null!; float _t;
    public DebtWeb() { } public DebtWeb(PartyNight n, float h, float t = 0) { _n = n; _t = t; CustomMinimumSize = new(420, h); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Process(double d) { if (_t < 1) { _t = Math.Min(1, _t + (float)d * .7f); QueueRedraw(); } }
    public override void _Draw()
    {
        DrawRect(new(default, Size), Ui.PanelColor); int px = Ui.Px(Ui.Small), k = _n.S.Seats.Count; float face = k > 4 ? 62 : 84; int notes = Settings.TextScale > 1.2f ? 1 : 2; var debts = _n.S.Book.Debts.Where(x => _n.Seat(x.From) >= 0 || _n.Seat(x.To) >= 0).OrderByDescending(x => x.Marks).ToList(); var top = debts.Take(notes).ToList(); float foot = Math.Max(1, top.Count) * px * 1.25f + 20; var mid = new Vector2(Size.X * .5f, (Size.Y - foot - px) * .5f + 6); var rad = new Vector2(Size.X * .5f - 110, (Size.Y - foot - px) * .5f - face * .5f - 12);
        Vector2 At(int i) => k > 4 ? mid + new Vector2(Mathf.Sin(i * Mathf.Tau / k) * rad.X, -Mathf.Cos(i * Mathf.Tau / k) * rad.Y) : k == 2 ? mid + new Vector2(i == 0 ? -rad.X : rad.X, 0) : k == 3 ? mid + new Vector2(i == 0 ? 0 : i == 1 ? rad.X : -rad.X, i == 0 ? -rad.Y : rad.Y) : mid + new Vector2(i is 0 or 3 ? -rad.X : rad.X, i < 2 ? -rad.Y : rad.Y);
        foreach (var d in debts)
        {
            int a = _n.Seat(d.From), b = _n.Seat(d.To); if (a < 0 || b < 0) continue; Vector2 p = At(a), q = At(b), dir = (q - p).Normalized(), side = dir.Orthogonal(); float down = Math.Abs(dir.Y) > .5f ? px * 1.1f : 0; p += dir * (face * .74f + (dir.Y > 0 ? down : 0)) + side * 15; q -= dir * (face * .74f + (dir.Y < 0 ? down : 0)) - side * 15; q = p.Lerp(q, Mathf.SmoothStep(0, 1, _t)); var c = Ui.PlayerColour(a).Lerp(Ui.White, .12f); float w = 3 + d.Marks * 3.5f; DrawLine(p, q - dir * 16, c, w, true); Ui.Tri(this, q, q - dir * 24 + side * (10 + w * .6f), q - dir * 24 - side * (10 + w * .6f), c);
            if (_t < .8f) continue; var m = (p + q) * .5f + side * (18 + w * .5f); DrawCircle(m, px * .72f, Ui.Ink); Ui.WriteMid(this, Ui.Stencil, d.Marks.ToString(), m, px + 4, Ui.Bone, 0);
        }
        for (int i = 0; i < k; i++) { var p = At(i); var s = _n.S.Seats[i]; var c = Ui.PlayerColour(i); DrawRect(new(p - new Vector2(face, face) * .5f - new Vector2(4, 4), new(face + 8, face + 8)), c); Faces.Draw(this, s.Pilot, new(p - new Vector2(face, face) * .5f, new(face, face)), 1, 1.35f); Ui.WriteMid(this, Ui.Text, s.Name, p + new Vector2(0, face * .5f + px * .78f), px, Ui.Bone, 0); }
        float y = Size.Y - foot + px; if (top.Count == 0) Ui.WriteMid(this, Ui.Text, "Nobody owes anything", new(mid.X, y), px, Ui.Ash, 0); foreach (var d in top) { string t = $"{_n.S.NameOf(d.From)} owes {d.Marks} to {_n.S.NameOf(d.To)}" + (d.Reason != "" ? $". {d.Reason}" : ""); int f = px; while (Ui.Width(Ui.Text, t, f) > Size.X - 30 && f > 18) f--; Ui.WriteMid(this, Ui.Text, t, new(mid.X, y), f, Ui.Bone, 0); y += px * 1.25f; }
    }
}

/// <summary>The biggest score of the night. Those who do not drive back a side on their own device, in ten seconds at most.</summary>
public partial class BackingScreen(Front f) : Screen
{
    const float Time9 = 10; float _left = Time9; bool _go; readonly bool[] _ready = new bool[4]; PartyNight N { get; } = f.Night!; PendingPartyDuel D => N.S.Duel!; Label? _under;
    public override bool OwnInput => true; public override Shade Shade => Shade.Sides; public override string? AcceptText => "Ready"; public override string? BackText => "Skip the duel";
    protected override void Build()
    {
        var n = N; var d = D; string a = n.S.NameOf(d.Owed), b = n.S.NameOf(d.Debtor); var head = Col(0, Big.Head("Settle it", 150), Ui.Label($"{b} owes {d.Marks} to {a}. {d.Reason}", Ui.Body)); foreach (var l in head.GetChildren()) ((Label)l).HorizontalAlignment = HorizontalAlignment.Center; AddChild(At(head, 0, 0, 1, 0, 0, 24, 0, 30));
        AddChild(At(Side(d.Owed, "Is owed", 0), 0, 1, 0, 1, Edge, -Foot - (Big.Loud ? 410 : 350), Edge + 540, -Foot - 60)); AddChild(At(Side(d.Debtor, "Owes", 1), 1, 1, 1, 1, -Edge - 540, -Foot - (Big.Loud ? 410 : 350), -Edge, -Foot - 60)); _under = Ui.Label(Watchers.Any() ? "Everyone else: left or right to back a side. A right guess starts the next race on full turbo." : "One lap. The loser lends a part for the rest of the night.", Ui.Body - 4); _under.HorizontalAlignment = HorizontalAlignment.Center; _under.AutowrapMode = TextServer.AutowrapMode.WordSmart; _under.CustomMinimumSize = new(660, 0); var note = Panel(_under, 24, 14); note.GrowVertical = GrowDirection.Begin; note.GrowHorizontal = GrowDirection.Both; AddChild(At(note, .5f, 1, .5f, 1, 0, -Foot - 60, 0, -Foot - 60)); AddChild(At(new Clock9(() => _left / Time9) { MouseFilter = MouseFilterEnum.Ignore }, 0, 1, 1, 1, Edge, -Foot - 34, -Edge, -Foot - 20));
    }
    IEnumerable<int> Watchers => Enumerable.Range(0, N.S.Seats.Count).Where(i => N.S.CanBet(N.S.Seats[i].Id));
    Control Side(string id, string role, int k)
    {
        var n = N; var part = n.S.Spoils(id).FirstOrDefault(); bool human = n.Seat(id) >= 0; var v = Col(2, Row(20, new Bust(n.S.PilotOf(id), 150, 170, n.Tint(id)), Col(0, Ui.Label(role, Ui.Small, Ui.Ash), Big.Head(n.S.NameOf(id), 58), Ui.Label(human ? _ready[n.Seat(id)] ? "Ready" : $"{PlayerInput.Glyph(n.Seat(id), Act.Accept)} when ready" : "Always ready", Ui.Small + 4, human && _ready[n.Seat(id)] ? Ui.Ally : Ui.Lamp))), Gap(4), Para(part != null ? $"Stakes {part.Name}" : "Has nothing left to lose", Ui.Small + 4)); var back = Watchers.Where(i => n.S.BetOf(n.S.Seats[i].Id) == id).ToList(); if (Watchers.Any()) { var row = Row(8); row.SizeFlagsVertical = SizeFlags.ShrinkBegin; foreach (int i in back) row.AddChild(new Chip9(n.S.Seats[i].Name, Ui.PlayerColour(i))); if (back.Count == 0) row.AddChild(Ui.Label("No backers yet", Ui.Small + 4, Ui.Ash)); v.AddChild(row); } var side = Panel(v, 22, 18); side.MouseFilter = MouseFilterEnum.Stop; side.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Point(id); }; return side;
    }
    /// <summary>A click backs this side for whoever has not chosen, or says the driver is ready.</summary>
    void Point(string id)
    {
        if (_go || H.Top != this || H.Frozen) return; var open = Watchers.Where(i => n9(i)).ToList(); foreach (int i in open) N.S.Bet(N.S.Seats[i].Id, id); if (open.Count == 0 && N.Seat(id) is >= 0 and var me) _ready[me] = true; Sound.Ui("confirm"); Callable.From(() => { if (IsInstanceValid(this) && H.Top == this) Rebuild(); }).CallDeferred();
        bool n9(int i) => N.S.BetOf(N.S.Seats[i].Id) == null;
    }
    /// <summary>The duel was left before it was over, so the question stands again: drive it or skip it.</summary>
    public void Again() { _go = false; _left = Time9; Array.Clear(_ready); Sound.PlayMusic("duel"); Rebuild(); }
    public override void Tick(float dt)
    {
        if (_go) return; _left -= dt; bool all = true, change = false; for (int i = 0; i < N.S.Seats.Count; i++)
        {
            string id = N.S.Seats[i].Id; if (PlayerInput.Pressed(Act.Back, i)) { Back(); return; }
            if (N.S.CanBet(id)) { string? to = PlayerInput.Pressed(Act.MenuLeft, i) ? D.Owed : PlayerInput.Pressed(Act.MenuRight, i) ? D.Debtor : null; if (to != null && to != N.S.BetOf(id)) { N.S.Bet(id, to); Sound.Ui("confirm"); change = true; } if (N.S.BetOf(id) == null) all = false; }
            else { if (PlayerInput.Pressed(Act.Accept, i) && !_ready[i] && _left < Time9 - .4f) { _ready[i] = true; Sound.Ui("confirm"); change = true; } if (!_ready[i]) all = false; }
        }
        if (change) Rebuild(); if (all) _left = Math.Min(_left, .8f); if (_left <= 0) { _go = true; Party.Duel(f); }
    }
    public override void Back() => H.Ask("Skip this duel?", "The marks stay in the book, so it may come up again.", ("Settle it", null), ("Skip", () => { N.S.SkipDuel(); f.SaveCrews(); Party.Next(f); }));
    public override void Shown(bool again) { _go = false; if (again) { _left = Math.Max(_left, 4); if (N.S.Duel == null) return; } f.ShowPlace(Modes.DuelCourse(Party.DuelRoad ?? N.Course), PlaceShot.Grid, [(N.S.PilotOf(D.Owed), N.Look(D.Owed)), (N.S.PilotOf(D.Debtor), N.Look(D.Debtor))]); Sound.PlayMusic("duel"); }
}
public partial class Chip9 : Control { readonly string _s = ""; readonly Color _c; public Chip9() { } public Chip9(string s, Color c) { _s = s; _c = c; int px = Ui.Px(Ui.Small); CustomMinimumSize = new(Ui.Width(Ui.Text, s, px) + 24, px * 1.5f); MouseFilter = MouseFilterEnum.Ignore; } public override void _Draw() { DrawRect(new(default, Size), _c); Ui.WriteMid(this, Ui.Text, _s, Size * .5f, Ui.Px(Ui.Small), Ui.On(_c), 0); } }

/// <summary>The winner takes a part of their choice for the rest of the night. Only the winner's device works here.</summary>
public partial class SpoilsScreen(Front f, string? winner, PendingPartyDuel d) : Screen
{
    PartyNight N { get; } = f.Night!; bool _done; Part? _got; string[] _right = []; float _left = 20; public override string? BackText => null; public override Shade Shade => Shade.Left; string Loser => winner == d.Owed ? d.Debtor : d.Owed;
    protected override void Build()
    {
        var n = N; string who = winner == null ? "" : n.S.NameOf(winner); Title(winner == null ? "Dead heat" : $"{who} won it", winner == null ? "Nothing changes hands. One mark stays in the book." : _done ? _got != null ? $"{who} runs {_got.Name} for the rest of the night. The debt is settled." : "The debt is settled." : $"{who}, take a part from {n.S.NameOf(Loser)}. You give it back when the night ends."); var v = Col(12);
        if (!_done && winner != null) { bool first = true; foreach (var p in n.S.Spoils(Loser)) { v.AddChild(new PlateButton(p.Name, () => Take(p)) { Note = PartList.Effects(p), Wide = true, First = first, CustomMinimumSize = new(820, 0), Hint = "Take it" }); first = false; } v.AddChild(new Clock9(() => _left / 20) { CustomMinimumSize = new(820, 12), MouseFilter = MouseFilterEnum.Ignore }); }
        else { if (_right.Length > 0) v.AddChild(Panel(Para($"{And(_right)} backed the winner and {(_right.Length == 1 ? "starts" : "start")} the next race on full turbo.", Ui.Body, Ui.Lamp, 760))); v.AddChild(new DebtWeb(n, 400) { CustomMinimumSize = new(820, 400) }); v.AddChild(new PlateButton("Next race", () => Party.Next(f), 46) { First = true, SizeFlagsHorizontal = SizeFlags.ShrinkBegin }); } AddChild(At(v, 0, 0, 0, 0, Edge, Top + 30, Edge + 820, 0));
    }
    static string And(string[] s) => s.Length == 1 ? s[0] : string.Join(", ", s[..^1]) + " and " + s[^1];
    public override void Shown(bool again) { if (again) return; f.Yard.Park([.. N.S.Seats.Select(s => s.Pilot)], id => N.Look(N.S.Seats.First(s => s.Pilot == id).Id)); if (winner != null && N.Seat(winner) is >= 0 and var i && N.S.Spoils(Loser).Length > 0) H.Player = i; else Take(null); }
    void Take(Part? p)
    {
        var bets = N.S.Seats.Where(s => N.S.BetOf(s.Id) == winner && winner != null && N.S.CanBet(s.Id)).Select(s => s.Name).ToArray(); _got = N.S.FinishDuel(winner, p?.Id); _right = bets; _done = true; H.Player = -1; f.SaveCrews(); if (_got != null) Sound.Ui("fit"); f.Yard.Park([.. N.S.Seats.Select(s => s.Pilot)], id => N.Look(N.S.Seats.First(s => s.Pilot == id).Id)); Rebuild();
    }
    public override void Tick(float dt) { if (!_done && (_left -= dt) <= 0) Take(null); }
    public override void Closed() => H.Player = -1;
}

public partial class NightEndScreen(Front f) : Screen
{
    PartyNight N { get; } = f.Night!; public override string? BackText => null; public override Shade Shade => Shade.Full;
    protected override void Build()
    {
        var n = N; var t = n.S.Table.Table().Where(r => n.Seat(r.Id) >= 0).ToArray(); Title($"{n.S.NameOf(t[0].Id)} takes the night", $"{(n.Races == 1 ? "1 race" : $"{n.Races} races")}. {(n.Crew != null ? "The book keeps what is still owed." : "Guests leave their debts here.")}"); var v = Col(0); int p = 1; foreach (var r in t) v.AddChild(new TableLine(p++, n.S.PilotOf(r.Id), n.S.NameOf(r.Id), r.Wins == 1 ? "1 win" : $"{r.Wins} wins", r.Points.ToString(), false, n.Tint(r.Id), (t.Length - p + 1) * .3f + .2f)); AddChild(At(Col(24, v, new PlateButton("Good night", () => f.Host.Reset(new TitleScreen(f), new PartyScreen(f)), 46) { First = true, SizeFlagsHorizontal = SizeFlags.ShrinkBegin }), 0, 0, 0, 0, Edge, Top + 30, Edge + 900, 0)); AddChild(At(new DebtWeb(n, 520), 0, 0, 1, 0, Edge + 960, Top + 30, -Edge, Top + 550));
    }
    public override void Shown(bool again) { if (!again) Sound.PlayMusic("victory"); f.SaveCrews(); }
}
