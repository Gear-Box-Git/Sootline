using Godot;
using Sootline.Core;
using Sootline.Net;
namespace Sootline.Game;

/// <summary>Games on this network turn up by themselves. Everything else about playing with others starts here too.</summary>
public partial class NetScreen(Front f) : Screen
{
    int _ver = -1; public override Shade Shade => Shade.Left;
    protected override void Build()
    {
        Title("LAN and internet", "Everyone on their own screen, up to eight. Games on this network show up here by themselves."); float w = 900; var games = f.Net.Finder?.Games ?? []; var found = Col(10);
        foreach (var g in games)
        {
            string note = !g.Same ? $"Runs version {g.Version}, yours is {NetGame.Game}" : g.Players >= g.Most ? $"Full, {g.Players} drivers" : $"{(g.Players == 1 ? "1 driver" : $"{g.Players} drivers")}. " + (g.Racing ? "Out on the road. You can watch, and drive in the next race" : "In the lobby");
            found.AddChild(new PlateButton($"{g.Host}’s game", () => f.Net.Join(g)) { Key = "g" + g.Id, Note = note, Wide = true, First = g == games[0], Hint = "Join", CustomMinimumSize = new(w, 0), Locked = !g.Same ? "Everyone needs the same version of Sootline." : g.Players >= g.Most ? "Eight people are in it already." : null });
        }
        if (games.Count == 0) found.AddChild(Panel(Para(f.Net.Finder == null ? "The network cannot be searched just now. A code or an address still works." : "Looking for games on this network. Nothing yet. If a friend has one open, check that both of you are on the same network and that the firewall lets Sootline through.", Ui.Small + 2, null, w - 56)));
        var v = Col(16, found, new PlateButton("Host a game", f.Net.Open) { Note = "Others on this network see it at once. For friends elsewhere you get a code.", Wide = true, First = games.Count == 0, Hint = "Open", CustomMinimumSize = new(w, 0) },
            new PlateButton("Join with a code", () => H.Go(new NameScreen("Code or address", "", 24, Dial, true))) { Note = "For friends elsewhere. A public server is then asked how the internet sees you.", Wide = true, CustomMinimumSize = new(w, 0) },
            Panel(new PanelRow("Your name", SettingsFile.NetName, () => H.Go(new NameScreen("What do they call you?", SettingsFile.NetName, Names.Longest, s => { SettingsFile.NetName = Names.Clean(s); SettingsFile.Save(); }))) { MinWide = w - 20, Hint = "Change" }, 10, 8));
        AddChild(At(new ScrollBox(v), 0, 0, 0, 1, Edge, Top + 16, Edge + w + 14, -Foot));
    }
    // The page with the letters closes itself first, then the answer goes on top of this one.
    void Dial(string s) => Callable.From(() => { if (s != "" && !f.Net.Join(s)) H.Ask("That is not a code", "A code has fourteen letters and numbers, like 7Q2M-K4TD-9XW3RA. One of them may have been misread. An address looks like 192.168.1.20.", ("Continue", null)); }).CallDeferred();
    public override void Shown(bool again) { f.Night = null; f.Net.Look(true); if (f.Yard.Shot != YardShot.Crew) f.ShowYard(YardShot.Crew); f.Yard.ClearGuests(); PlayerInput.AssignDefaults(1); }
    public override void Tick(float dt) { if (f.Net.Finder is { } l && l.Version != _ver) { _ver = l.Version; Rebuild(); } }
    public override void Closed() { if (f.Net.Room == null) f.Net.Look(false); }
}

/// <summary>Knocking at somebody's game. If their router keeps us out, this page says what to do about it.</summary>
public partial class CallingScreen(Front f) : Screen
{
    float _t; Label _text = null!; string _was = ""; public override string? BackText => "Stop"; public override Shade Shade => Shade.Full;
    protected override void Build() { Title("Knocking", f.Net.Calling); _text = Para("", Ui.Body, null, 1000); AddChild(At(Panel(_text, 34, 28), 0, 0, 0, 0, Edge, Top + 30, Edge + 1070, 0)); _was = ""; Tick(0); }
    public override void Tick(float dt)
    {
        _t += dt; if (f.Net.Guest is not { } g) return;
        string s = g.MyCode is { } c ? $"Their router keeps us out so far. Read this code to your friend:\n\n{c}\n\nThey pick “Let a friend in” in the lobby and type it. This page goes on by itself." : g.Hopeless ? "Their router keeps us out, and from this network there is no way to ask for more. Let somebody else host, or play over a virtual network such as Tailscale or ZeroTier, where Sootline finds games as if you were next door." : "Waiting for an answer" + new string('.', 1 + (int)(_t * 2) % 3); if (s != _was) _text.Text = _was = s;
    }
    public override void Back() { Sound.Ui("back"); f.Net.Leave(); H.Close(); }
}

/// <summary>A page that shows what the host last said, and is drawn again whenever that changes.</summary>
public abstract partial class NetPage(Front front) : Screen
{
    protected Front F => front; protected Room R => front.Net.Room!; protected RoomState S => R.State; protected bool Hosting => R.Hosting;
    public override string? BackText => Hosting ? "Close the game" : "Leave the game";
    public override void Back() => H.Ask(Hosting ? "Close the game?" : "Leave the game?", Hosting ? "Everybody goes home. Points and debts of tonight are gone." : "You can come back with the same name while the game is open.", ("Stay", null), (Hosting ? "Close it" : "Leave", () => front.Net.Home()));
    protected void Flip() { Sound.Ui("confirm"); R.Ask("ready", on: !(R.Mine?.Ready ?? false)); }
    protected bool Am => R.Mine?.Ready ?? false;
    /// <summary>Who the others are waiting for, or who we are.</summary>
    protected string Slow() { var l = S.People.Where(p => !p.Ready).Select(p => p.Id == R.Me ? "you" : p.Name).ToList(); return l.Count == 0 ? "" : l.Count > 3 ? $"Waiting for {l.Count} drivers" : $"Waiting for {string.Join(", ", l)}"; }
    protected Control Go(string text) { var v = Col(8, new PlateButton(Am ? "Ready" : text, Flip, 46) { Key = "go", First = true, Hint = Am ? "Not yet" : "Ready", SizeFlagsHorizontal = SizeFlags.ShrinkBegin }, Am ? Ui.Label(Slow(), Ui.Small, Ui.Ash) : null); v.GrowVertical = GrowDirection.Begin; return v; }
    protected Clock9 Clock(float of) => new(() => (float)(R.Left(NetGame.Now) / of)) { MouseFilter = MouseFilterEnum.Ignore };
    public override void Shown(bool again) { if (again) return; PlayerInput.AssignDefaults(1); if (F.Stage.Scene != F.Yard) F.ShowYard(YardShot.Crew); }
}

/// <summary>Everybody who is here, the rules of the next race, and the way in for those who are not here yet.</summary>
public partial class LobbyScreen(Front f) : NetPage(f)
{
    string _parked = ""; public override Shade Shade => Shade.Full; Label? _door; string _said = "";
    protected override void Build()
    {
        var s = S; var r = s.Rules; var me = R.Mine!; float w = 720; string host = s.People[0].Name; Title(Hosting ? "Your game" : $"{host}’s game", s.Races == 0 ? "Hits are owed, and owed hits are collected." : $"{(s.Races == 1 ? "1 race" : $"{s.Races} races")} run. The leader starts last."); var v = Col(0); void Add(PanelRow x) { x.MinWide = w; v.AddChild(x); }
        var free = Pilots.All.Where(p => p.Id == me.Pilot || !s.People.Exists(o => o.Pilot == p.Id)).ToArray(); Add(new ChoiceRow("Your craft", [.. free.Select(p => p.Short)], Array.FindIndex(free, p => p.Id == me.Pilot), i => { SettingsFile.NetPilot = free[i].Id; SettingsFile.Save(); R.Ask("pilot", free[i].Id); }));
        string[] paints = ["", .. F.Career?.Garage.Paints ?? ["yard"]]; Add(new ChoiceRow("Your paint", [.. paints.Select(p => p == "" ? "Its own" : Paints.Get(p).Name)], Math.Max(0, Array.IndexOf(paints, me.Paint)), i => { SettingsFile.NetPaint = paints[i]; SettingsFile.Save(); R.Ask("paint", paints[i]); }));
        string[] ids = SeasonPlan.CourseIds; SpeedClass[] classes = Enum.GetValues<SpeedClass>(); string[] laps = ["Usual", "1", "2", "3", "4", "5"]; Difficulty[] levels = Enum.GetValues<Difficulty>();
        if (F.Net.Host is { } h)
        {
            Add(new ChoiceRow("Next road", ["In turn", "Always this one"], r.InTurn ? 0 : 1, i => h.Rule(x => x.InTurn = i == 0))); Add(new ChoiceRow("Course", [.. ids.Select(id => CourseLibrary.Get(id).Name)], Array.IndexOf(ids, r.Course), i => h.Rule(x => x.Course = ids[i]))); Add(new ChoiceRow("Class", [.. classes.Select(Words.Class)], Array.IndexOf(classes, r.Class), i => h.Rule(x => x.Class = classes[i])));
            Add(new ChoiceRow("Rules", [.. RoomRules.Modes.Select(Words.Mode)], Array.IndexOf(RoomRules.Modes, r.Mode), i => h.Rule(x => x.Mode = RoomRules.Modes[i]))); Add(new ChoiceRow("Laps", laps, r.Laps, i => h.Rule(x => x.Laps = i))); Add(new ChoiceRow("Rivals", [.. levels.Select(Words.Level)], Array.IndexOf(levels, r.Level), i => h.Rule(x => x.Level = levels[i])) { Wrap = false });
        }
        var left = Col(16, Panel(v, 10, 8)); if (!Hosting) left.AddChild(Panel(Col(4, Ui.Label(CourseLibrary.Get(r.Course).Name, Ui.Body + 4, Ui.Lamp), Ui.Label(Front.Describe(r.Mode, r.Class, CourseLibrary.Get(r.Course), r.Laps > 0 ? r.Laps : r.Mode == RaceMode.Elimination ? 5 : 0), Ui.Small), Ui.Label($"{host} picks the road and starts the race.", Ui.Small, Ui.Ash)), 24, 16));
        if (Hosting) { var late = s.People.Where(p => p.Id != R.Me && !p.Ready).Select(p => p.Name).ToList(); left.AddChild(new PlateButton("Start the race", Start, 46) { Key = "go", First = true, Wide = false, SizeFlagsHorizontal = SizeFlags.ShrinkBegin, Locked = s.People.Count < 2 ? "Somebody else has to be here first." : null }); left.AddChild(Ui.Label(s.People.Count < 2 ? "Waiting for somebody to join" : late.Count > 0 ? $"Not ready yet: {string.Join(", ", late)}" : "Everybody is ready", Ui.Small, Ui.Ash)); }
        else left.AddChild(new PlateButton(Am ? "Ready" : "Ready?", Flip, 46) { Key = "go", First = true, Hint = Am ? "Not yet" : "Ready", SizeFlagsHorizontal = SizeFlags.ShrinkBegin });
        AddChild(At(new ScrollBox(left), 0, 0, 0, 1, Edge, Top + 16, Edge + w + 34, -Foot));
        var right = Col(14); var list = Col(4); for (int i = 0; i < s.People.Count; i++) { var p = s.People[i]; list.AddChild(new PersonRow(p, i, p.Id == R.Me, i == 0, Hosting && i > 0 ? () => Away(p) : null)); } right.AddChild(list);
        if (F.Net.Host is { } door) right.AddChild(DoorPanel(door)); if (F.Night != null && s.Races > 0 && s.People.Count < 6) right.AddChild(new DebtWeb(F.Night, 340)); AddChild(At(new ScrollBox(right), 0, 0, 1, 1, Edge + w + 80, Top + 16, -Edge, -Foot)); Park();
    }
    void Start() { if (F.Net.Host!.Start()) return; Sound.Ui("error"); }
    void Away(Member p) => H.Ask($"Send {p.Name} away?", "They cannot come back while this game is open.", ("Keep them", null), ("Send away", () => F.Net.Host?.Remove(p.Id)));
    Control DoorPanel(HostRoom h)
    {
        var d = h.Doorway; var v = Col(10); _door = null; _said = ""; if (d.Door == Door.Shut) v.AddChild(new PlateButton("Invite friends from elsewhere", Invite) { Key = "door", Note = "Opens this game to the internet and gives you a code.", Wide = true });
        else
        {
            if (d.Code is { } c) { v.AddChild(Big.Head(c.ToString(), 62, Ui.Lamp)); v.AddChild(Row(12, new PlateButton("Copy the code", () => { DisplayServer.ClipboardSet(c.ToString()); H.Toast("Copied."); }) { Key = "copy" }, new PlateButton("Let a friend in", () => H.Go(new NameScreen("The code on their screen", "", 24, LetIn, true))) { Key = "let", Locked = null })); }
            v.AddChild(_door = Para("", Ui.Small + 2)); Door9(d);
        }
        return Panel(v, 24, 18);
    }
    void Door9(Doorway d)
    {
        string s = d.Door switch { Door.Looking => "Asking your router and the internet how friends can reach you" + new string('.', 1 + (int)(NetGame.Now * 2) % 3), Door.Open => "Your router lets friends in. Give them this code.", Door.Ajar => "Give friends this code. Your router did not open a way in by itself. If somebody cannot get in, their screen shows a code of its own: pick “Let a friend in” and type it.", Door.Failed when d.Shifting => "Your router gives every friend another way in, so no code can name it. Let somebody else host, switch on UPnP in the router, or play over a virtual network such as Tailscale or ZeroTier. People on this network can still join.", Door.Failed => "The internet could not be reached this way. People on this network can still join.", _ => "" }; if (s != _said && _door != null) _door.Text = _said = s;
    }
    /// <summary>The game says plainly what others learn before it opens anything.</summary>
    void Invite() => H.Ask("Open this game to the internet?", "Your router is asked to let friends in, and a public server run by Cloudflare or Google is asked how the internet sees you. It learns your internet address and nothing else. The code contains that address, so give it only to people you know.", ("Only this network", null), ("Open it", () => { F.Net.OpenDoor(); Callable.From(Rebuild).CallDeferred(); }));
    void LetIn(string s) => Callable.From(() => { if (s == "") return; if (F.Net.Host?.LetIn(s) == true) H.Toast("Your router now lets this friend in. They should be here in a moment."); else H.Ask("That is not their code", "It is the code on your friend’s screen, not the one on yours. It shows a few seconds after they have typed yours.", ("Continue", null)); }).CallDeferred();
    Door _was; public override void Tick(float dt) { if (F.Net.Host is { } h) { if (h.Doorway.Door != _was) { _was = h.Doorway.Door; Rebuild(); } else if (_door != null && IsInstanceValid(_door)) Door9(h.Doorway); } }
    void Park() { string key = string.Join('|', S.People.Select(p => p.Pilot + p.Paint)); if (key == _parked) return; _parked = key; F.Yard.Park([.. S.People.Take(4).Select(p => p.Pilot)], id => { var p = S.People.First(x => x.Pilot == id); return p.Paint == "" ? CraftLook.Default(id) : CraftLook.Default(id).In(Paints.Get(p.Paint)); }); }
    public override void Shown(bool again) { if (again) return; PlayerInput.AssignDefaults(1); F.ShowYard(YardShot.Crew); F.Mood("yard"); _parked = ""; Park(); }
}
/// <summary>One person in the lobby. The host may send them away.</summary>
public partial class PersonRow : Item
{
    readonly Member _p = null!; readonly int _i; readonly bool _me, _host;
    public PersonRow() { } public PersonRow(Member p, int i, bool me, bool host, Action? away) { _p = p; _i = i; _me = me; _host = host; Act = away; Hint = away != null ? "Send away" : null; Key = "p" + p.Id; }
    public override Vector2 _GetMinimumSize() => new(600, Ui.PxBig(Ui.Body) * 1.9f);
    public override void _Draw()
    {
        var c = Ui.PlayerColour(_i); float h = Size.Y - 3, y = h * .5f; int px = Ui.Px(Ui.Body), s = Ui.Px(Ui.Small); DrawRect(new(0, 0, Size.X, h), Ui.PanelColor); Glow(new(0, 0, Size.X, h)); DrawRect(new(0, 0, 10, h), c); Faces.Draw(this, _p.Pilot, new(10, 0, h, h), 1, 1.4f); float x = h + 26; Ui.Write(this, Ui.Text, _p.Name, new(x, y + px * .35f), px, Ui.Bone, 0);
        x += Ui.Width(Ui.Text, _p.Name, px) + 16; string who = _me ? _host ? "you, host" : "you" : _host ? "host" : $"{_p.Ping} ms"; Ui.Write(this, Ui.Text, $"{Pilots.Get(_p.Pilot).Short}, {who}", new(x, y + s * .35f), s, Ui.Ash, 0); if (_host) return; string t = _p.Ready ? "Ready" : "Not ready"; Ui.Write(this, Ui.Text, t, new(Size.X - 18 - Ui.Width(Ui.Text, t, s), y + s * .35f), s, _p.Ready ? Ui.Ally : Ui.Lamp, 0);
    }
}

/// <summary>The table after a race, the same on every screen.</summary>
public partial class NetResultsScreen(Front f) : NetPage(f)
{
    bool _built; public override Shade Shade => Shade.Full;
    protected override void Build()
    {
        if (S.Last is not { } o || F.Night is not { } n) return; var rows = o.Rows; string win = n.S.NameOf(n.S.IdOf(rows[0].Craft)); Title($"{win} won", $"Race {S.Races}. {CourseLibrary.Get(o.Course).Name}. Points for the place, then for scores settled on the road"); var v = Col(0); float w = 960;
        for (int i = 0; i < rows.Length; i++) { var x = rows[i]; string id = n.S.IdOf(x.Craft); int b = o.Bonus[x.Craft]; v.AddChild(new TableLine(x.Place, x.PilotId, n.S.NameOf(id), Big.Loud && b > 0 ? "" : Words.Fate(x, o.Mode), (x.Points + b).ToString(), id == R.Mine?.Key, n.Seat(id) >= 0 ? n.Tint(id) : null, _built ? -1 : (rows.Length - 1 - i) * .1f + .1f, b > 0 ? $"{x.Points} and {b} for grudges" : x.DoubledByCharge ? "Charged, double" : "")); }
        AddChild(At(v, 0, 0, 0, 0, Edge, Top + 20, Edge + w, 0)); var right = Col(12, new DebtWeb(n, 470, _built ? 1 : 0)); foreach (var c in o.Notes.Distinct().TakeLast(Big.Loud ? 1 : 3)) right.AddChild(Panel(Para(c, Ui.Small + 2), 20, 8)); AddChild(At(right, 0, 0, 1, 0, Edge + w + 40, Top + 20, -Edge, Top + 30)); _built = true;
        AddChild(At(Go(n.S.Duel is { } d ? $"{n.S.NameOf(d.Owed)} calls out {n.S.NameOf(d.Debtor)}" : "Next race"), 0, 1, 0, 1, Edge, -Foot, Edge, -Foot)); AddChild(At(Clock(45), 0, 1, 1, 1, Edge, -Foot + 6, -Edge, -Foot + 14));
    }
    public override void Shown(bool again) { base.Shown(again); if (!again && F.Night?.S.Duel != null) Sound.Sting("duel_sting"); }
}

/// <summary>Before a duel: the two who drive get ready, the others back a side.</summary>
public partial class NetBackingScreen(Front f) : NetPage(f)
{
    public override Shade Shade => Shade.Sides;
    protected override void Build()
    {
        if (F.Night is not { } n || n.S.Duel is not { } d) return; string a = n.S.NameOf(d.Owed), b = n.S.NameOf(d.Debtor); var head = Col(0, Big.Head("Settle it", 150), Ui.Label($"{b} owes {d.Marks} to {a}. {d.Reason}", Ui.Body)); foreach (var l in head.GetChildren()) ((Label)l).HorizontalAlignment = HorizontalAlignment.Center; AddChild(At(head, 0, 0, 1, 0, 0, 24, 0, 30));
        float h = Big.Loud ? 430 : 370; Up(Side(n, d.Owed, "Is owed"), 0, Edge); Up(Side(n, d.Debtor, "Owes"), 1, -Edge - 540); void Up(Control c, float at, float x) { c.GrowVertical = GrowDirection.Begin; AddChild(At(c, at, 1, at, 1, x, -Foot - h, x + 540, -Foot - 60)); } string? me = R.Mine?.Key; bool bets = me != null && n.S.CanBet(me);
        var t = Ui.Label(bets ? "Back a side. A right guess starts the next race on full turbo." : "One lap. The loser lends a part for the rest of the night.", Ui.Body - 4); t.HorizontalAlignment = HorizontalAlignment.Center; t.AutowrapMode = TextServer.AutowrapMode.WordSmart; t.CustomMinimumSize = new(600, 0); var note = Panel(t, 24, 14); note.GrowVertical = GrowDirection.Begin; note.GrowHorizontal = GrowDirection.Both; AddChild(At(note, .5f, 1, .5f, 1, 0, -Foot - 60, 0, -Foot - 60)); AddChild(At(Clock(15), 0, 1, 1, 1, Edge, -Foot - 34, -Edge, -Foot - 20));
    }
    Control Side(PartyNight n, string id, string role)
    {
        string? me = R.Mine?.Key; bool human = n.Seat(id) >= 0, bets = me != null && n.S.CanBet(me); var who = S.People.Find(p => p.Key == id); var part = n.S.Spoils(id).FirstOrDefault(); var v = Col(6, Row(20, new Bust(n.S.PilotOf(id), 150, 170, n.Tint(id)), Col(0, Ui.Label(role, Ui.Small, Ui.Ash), Big.Head(n.S.NameOf(id), 58), Ui.Label(!human || who is { Ready: true } ? "Ready" : "Not ready yet", Ui.Small + 4, !human || who is { Ready: true } ? Ui.Ally : Ui.Lamp))), Para(part != null ? $"Stakes {part.Name}" : "Has nothing left to lose", Ui.Small + 4));
        var row = Row(8); foreach (var s in n.S.Seats.Where(s => n.S.BetOf(s.Id) == id)) row.AddChild(new Chip9(s.Name, Ui.PlayerColour(n.Seat(s.Id)))); if (row.GetChildCount() == 0) row.AddChild(Ui.Label("No backers yet", Ui.Small + 4, Ui.Ash)); v.AddChild(row);
        if (bets) v.AddChild(new PlateButton(n.S.BetOf(me!) == id ? "Backed" : $"Back {n.S.NameOf(id)}", () => R.Ask("bet", id)) { Key = "bet" + id }); else if (me == id) v.AddChild(new PlateButton(Am ? "Ready" : "Ready?", Flip) { Key = "go", First = true }); return Panel(v, 22, 18);
    }
    public override void Shown(bool again) { if (again || F.Night is not { } n || n.S.Duel is not { } d) return; F.ShowPlace(Modes.DuelCourse(S.Last?.Course ?? S.Rules.Course), PlaceShot.Grid, [(n.S.PilotOf(d.Owed), n.Look(d.Owed)), (n.S.PilotOf(d.Debtor), n.Look(d.Debtor))]); Sound.PlayMusic("duel"); }
}

/// <summary>After a duel: the winner takes a part, everybody sees which.</summary>
public partial class NetSpoilsScreen(Front f) : NetPage(f)
{
    public override Shade Shade => Shade.Left;
    protected override void Build()
    {
        if (F.Night is not { } n || S.Duel is not { } d) return; string who = d.Winner == null ? "" : n.S.NameOf(d.Winner); bool mine = !d.Settled && d.Winner == R.Mine?.Key; var got = PartList.Find(d.Part); string lost = d.Loser == null ? "" : n.S.NameOf(d.Loser);
        Title(d.Winner == null ? "Dead heat" : $"{who} won it", d.Winner == null ? "Nothing changes hands. One mark stays in the book." : d.Settled ? got != null ? $"{who} runs {got.Name} for the rest of the night. The debt is settled." : "The debt is settled." : mine ? $"Take a part from {lost}. You give it back when the night ends." : $"{who} is choosing a part from {lost}."); var v = Col(12);
        if (mine) { bool first = true; foreach (var p in n.S.Spoils(d.Loser!)) { v.AddChild(new PlateButton(p.Name, () => { Sound.Ui("fit"); R.Ask("part", p.Id); }) { Note = PartList.Effects(p), Wide = true, First = first, CustomMinimumSize = new(820, 0), Hint = "Take it" }); first = false; } }
        else { if (d.Settled && d.Right.Length > 0) v.AddChild(Panel(Para($"{string.Join(", ", d.Right)} backed the winner: full turbo at the next start.", Ui.Body, Ui.Lamp, 760))); v.AddChild(new DebtWeb(n, 400) { CustomMinimumSize = new(820, 400) }); if (d.Settled) v.AddChild(Go("Next race")); }
        v.AddChild(Clock(20)); v.GetChild<Control>(-1).CustomMinimumSize = new(820, 12); AddChild(At(v, 0, 0, 0, 0, Edge, Top + 30, Edge + 820, 0));
    }
    public override void Shown(bool again) { if (again) return; base.Shown(false); if (F.Night is { } n) F.Yard.Park([.. n.S.Seats.Take(4).Select(s => s.Pilot)], id => n.Look(n.S.Seats.First(s => s.Pilot == id).Id)); }
}
