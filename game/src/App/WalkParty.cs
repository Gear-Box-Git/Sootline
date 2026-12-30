using System.Security.Cryptography;
using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>
/// Whole party nights with made-up pads. Button and stick events carry their own device numbers and go in where the engine puts real ones,
/// so joining, voting, driving and unplugging all run through the code a real pad would meet. --party 3 plays one night with three people; --party all plays every kind.
/// </summary>
public partial class Walk
{
    /// <summary>One person: a pad, or half of the keyboard.</summary>
    sealed record Hand(int Pad, BindSet Set) { public InputDevice Device => Pad >= 0 ? InputDevice.ForPad(Pad) : Set == BindSet.KeyLeft ? InputDevice.KeyLeft : InputDevice.KeyRight; }
    static readonly Hand Left = new(-1, BindSet.KeyLeft), Right = new(-1, BindSet.KeyRight); static Hand PadHand(int i) => new(i, BindSet.Pad);
    void Send(Hand h, Act a, bool down)
    {
        var b = PlayerInput.Profile(0).Get(h.Set, a); var k = (Key)b.Code;
        if (b.Kind == BindKind.Button) Input.ParseInputEvent(new InputEventJoypadButton { Device = h.Pad, ButtonIndex = (JoyButton)b.Code, Pressed = down });
        else if (b.Kind == BindKind.Axis) Input.ParseInputEvent(new InputEventJoypadMotion { Device = h.Pad, Axis = (JoyAxis)b.Code, AxisValue = down ? b.Side < 0 ? -1 : 1 : 0 });
        else Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = down, Location = b.Side == 2 ? KeyLocation.Right : b.Side == 1 ? KeyLocation.Left : KeyLocation.Unspecified });
    }
    async Task Tap(Hand h, Act a) { Send(h, a, true); await Frames(3); Send(h, a, false); await Frames(3); }
    static void Plug(int pad, bool on) => Input.Singleton.EmitSignal(Input.SignalName.JoyConnectionChanged, pad, on);
    void Check(string what, bool ok) { if (ok) { Say("ok   " + what); return; } Say("FAIL " + what); if (_fail == "") _fail = what; }
    async Task Click(Control c, float x = .5f, float y = .5f) => await ClickAt(c.GetGlobalRect().Position + c.GetGlobalRect().Size * new Vector2(x, y));
    async Task ClickAt(Vector2 at)
    {
        var v = GetViewport(); v.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at, Relative = new(3, 3) }, true); await Frames(2);
        foreach (bool down in new[] { true, false }) { v.PushInput(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = down, ButtonMask = down ? MouseButtonMask.Left : 0 }, true); await Frames(2); }
    }
    string Prints()
    {
        var all = Directory.GetFiles(ProjectSettings.GlobalizePath(f.SaveFolder), "*", SearchOption.AllDirectories).Where(p => !Path.GetFileName(p).Contains("crew", StringComparison.OrdinalIgnoreCase)).Order(); return string.Join('\n', all.Select(p => $"{Path.GetFileName(p)} {Convert.ToHexString(SHA256.HashData(System.IO.File.ReadAllBytes(p)))}"));
    }
    static IEnumerable<T> Under<T>(Node n) where T : Node { foreach (var c in n.GetChildren()) { if (c is T t) yield return t; foreach (var d in Under<T>(c)) yield return d; } }
    async Task<bool> PadTo(Hand h, string key) { for (int i = 0; i < 30; i++) { if (f.Host.Top?.Focus?.Key == key) return true; await Tap(h, Act.MenuDown); } _fail = $"cannot reach {key} on {At} with {h.Device.Label}"; return false; }

    async Task Nights()
    {
        f.EnsureSave(); f.Save(); string solo = Prints(); Say("solo files:\n" + solo); string kind = args.Get("party", "all"); bool all = kind is "all" or "1";
        if (all || kind == "2") await Night("two pads", [PadHand(0), PadHand(1)], false);
        if (_fail == "" && (all || kind == "3")) await Night("two pads and half a keyboard", [PadHand(1), Left, PadHand(0)], false);
        if (_fail == "" && (all || kind == "4")) await Night("two pads and two halves", [Right, PadHand(0), Left, PadHand(1)], true);
        if (_fail == "" && (all || kind == "controls")) await Controls(); if (_fail == "" && (all || kind == "controls")) await Mouse(); if (_fail == "") { string now = Prints(); if (now != solo) Say("solo files now:\n" + now); Check("the solo save is untouched, byte for byte", now == solo); }
    }

    /// <summary>What a night must keep true, whoever plays it.</summary>
    float _longest;
    async Task Night(string name, Hand[] who, bool crew)
    {
        Say($"--- {name}, {(crew ? "a crew" : "guests")}"); foreach (var h in who) if (h.Pad >= 0) Plug(h.Pad, true); await Frames(4); var one = who.First(h => h.Pad >= 0); int n = who.Length;
        if (!await PadTo(one, "Party")) return; await Tap(one, Act.Accept); await Settle(); if (!await PadTo(one, crew ? "New crew" : "Guests tonight")) return; await Tap(one, Act.Accept); await Settle(); Check("a pad opens the join page", f.Host.Top is JoinScreen); if (_fail != "") return;

        // Joining. Each press takes the next place, and nobody else moves.
        for (int i = 0; i < n; i++) { await Tap(who[i], Act.Accept); await Frames(3); Check($"{who[i].Device.Label} is player {i + 1}", PlayerInput.Device(i) == who[i].Device); } await Pause(.4f);
        int p = Array.FindIndex(who, h => h.Pad >= 0); Plug(who[p].Pad, false); await Frames(4); Check("a dead pad is noticed on the join page", PlayerInput.IsLost(p)); Plug(who[p].Pad, true); await Frames(4); Check("and gets its place back", !PlayerInput.IsLost(p) && PlayerInput.Device(p) == who[p].Device); await Pause(.4f);
        await Tap(who[^1], Act.Extra); Check("one player asks for help, the others do not", PlayerInput.HelpOf(n - 1) == DrivingHelp.Steering && PlayerInput.HelpOf(0) == null);
        await Tap(who[0], Act.MenuRight); foreach (var h in who) await Tap(h, Act.Accept); if (!await Until(() => f.Host.Top is CrewNamesScreen or NightScreen, "the night", 12)) return; await Settle(); if (crew) { if (!await PadTo(one, "Start the night")) return; await Tap(one, Act.Accept); await Settle(); }
        var night = f.Night!; var s = night.S; Check($"{n} different craft", s.Seats.Count == n && s.Seats.Select(x => x.Pilot).Distinct().Count() == n);

        // First race: a pad dies on the road, two pads change hands, and a debt of three is on the book.
        s.Book.Set(s.Seats[1].Id, s.Seats[0].Id, MetaRules.MaxMarks, "An old debt."); if (n > 2) s.Book.Set(s.Seats[2].Id, s.Seats[1].Id, 2, "A smaller one.");
        await Race(who, h => Unplug(h, who)); if (_fail != "") return; Check($"results after race 1, not {At}", f.Host.Top is PartyResultsScreen); await Tap(who[0], Act.Accept); await Settle();

        if (f.Night!.S.Duel is { } d)
        {
            bool Both(Debt x) => night.Seat(x.From) >= 0 && night.Seat(x.To) >= 0; var owing = s.Book.Debts.Where(x => night.Seat(x.From) >= 0 || night.Seat(x.To) >= 0).ToList(); if (owing.Any(x => Both(x) && x.Marks >= 2)) { owing.RemoveAll(x => !Both(x)); Check("two players duel when one owes the other enough", night.Seat(d.Owed) >= 0 && night.Seat(d.Debtor) >= 0); } int most = owing.Max(x => x.Marks); Check($"the biggest debt duels ({d.Marks} of {most}): {s.NameOf(d.Debtor)} against {s.NameOf(d.Owed)}", d.Marks == most && f.Host.Top is BackingScreen); if (_fail != "") return; await Frames(30);
            var back = new List<string>(); for (int i = 0; i < n; i++) if (s.CanBet(s.Seats[i].Id)) { bool left = i % 2 == 0; await Tap(who[i], left ? Act.MenuLeft : Act.MenuRight); back.Add(s.Seats[i].Id); Check($"{s.Seats[i].Name} backs a side", s.BetOf(s.Seats[i].Id) == (left ? d.Owed : d.Debtor)); } else await Tap(who[i], Act.Accept);
            var bets = back.ToDictionary(b => b, b => s.BetOf(b)); float clock = 0; if (n == 2)
            {
                // Leaving the duel asks the same question again, and it still answers to everyone.
                _hold = true; if (!await Until(() => f.Race?.View is { } v && v.Sim.Clock > 1, "a duel to leave", 60)) return; await Tap(one, Act.Pause); await Frames(6); await Tap(one, Act.MenuUp); await Tap(one, Act.Accept); await Frames(6); await Tap(one, Act.MenuRight); await Tap(one, Act.Accept); await Settle(); _hold = false;
                Check($"leaving a duel leads back to its page, not {At}", f.Host.Top is BackingScreen && s.Duel != null); if (_fail != "") return; await Tap(one, Act.Back); await Frames(6); Check($"and Back asks about skipping it there, not {At}", f.Host.Top is AskScreen); await Tap(one, Act.Accept); await Settle(); if (_fail != "" || !await Until(() => f.Race != null, "the duel to be asked for again", 20)) return;
            }
            if (!await Until(() => f.Race?.View != null, "the duel", 60)) return; var h = f.Race!; var duelSim = h.View.Sim; while (IsInstanceValid(h) && f.Race == h) { clock = h.View.Sim.Clock; await Frames(1); } await Settle(); Check($"the duel is over inside a minute ({clock:0.0} s)", clock <= MetaRules.PartyDuelLimit + 1.7f);
            if (f.Host.Top is not SpoilsScreen) { Check($"spoils, not {At}", false); return; } int won = PartySession.DuelWinner(duelSim); int stake = won < 0 ? 0 : s.Spoils(won == 0 ? d.Debtor : d.Owed).Length; string[] before = [.. s.Seats.Select(x => string.Join(",", s.Loadout(x.Id).Select(q => q.Id)))]; await Frames(8); for (int i = 0; i < n && f.Host.Top is SpoilsScreen && s.Duel != null; i++) await Tap(who[i], Act.Accept); await Until(() => s.Duel == null, "a part to be chosen", 25); await Settle();
            string[] after = [.. s.Seats.Select(x => string.Join(",", s.Loadout(x.Id).Select(q => q.Id)))]; if (stake > 0) Check("a part changed hands for the night", !before.SequenceEqual(after)); else Say("nothing to win: a dead heat, or the loser had no part to lose"); var full = back.Where(s.StartsFull).ToArray(); Check($"right guesses start full: {full.Length} of {back.Count}", back.Count == 0 || full.Select(x => bets[x]).Distinct().Count() <= 1);
            for (int g = 0; g < 6 && f.Host.Top is SpoilsScreen; g++) { if (f.Host.Top is SpoilsScreen) await Tap(one, Act.Accept); await Settle(); } _lent = after; _full = full;
        }
        else Say("no duel this time: the debt was paid on the road");
        if (f.Host.Top is not NightScreen) { Check($"back at the night page, not {At}", false); return; }
        if (n > 2) night.Mode = RaceMode.Elimination; // Those knocked out must have something to do.
        await Race(who, h => { if (_lent != null) { var sim = h.View.Sim; for (int i = 0; i < n; i++) if (_full!.Contains(s.Seats[i].Id)) { var c = sim.Craft.First(x => x.Player == i); Check($"{s.Seats[i].Name} starts on full turbo", sim.Config.Entrants[c.Index].FullTurboStart); } Check("the borrowed part is still fitted", s.Seats.Select(x => string.Join(",", s.Loadout(x.Id).Select(q => q.Id))).SequenceEqual(_lent)); } return Task.CompletedTask; }); if (_fail != "") return; _lent = null;

        // A dead heat leaves one mark and moves nothing.
        if (s.Duel is null) { s.Book.Set(s.Seats[0].Id, s.Seats[1].Id, 3, "Staged."); s.BuildRace(CourseLibrary.Get("stacks1"), SpeedClass.Rated); s.FinishRace([]); } if (s.Duel is { } tie) { f.Host.Swap(new SpoilsScreen(f, null, tie)); await Settle(); Check("a tied duel leaves one mark", s.Book.Owes(tie.Debtor, tie.Owed) == 1 && s.Duel == null); await Tap(one, Act.Accept); await Settle(); }
        for (int g = 0; g < 6 && f.Host.Top is not NightScreen; g++) { await Tap(one, Act.Accept); await Settle(); }

        // Changing over from the controllers page.
        if (n > 1) { await Tap(one, Act.Extra); await Settle(); Check("the controllers page opens", f.Host.Top is SeatsScreen); var a = PlayerInput.Device(0); var b = PlayerInput.Device(1); await Tap(one, Act.Accept); await RealPause(.2f); await Tap(who[1], Act.Accept); Check("two players change over", PlayerInput.Device(0) == b && PlayerInput.Device(1) == a); await Frames(4); await Tap(one, Act.Accept); await RealPause(.2f); await Tap(who[0], Act.Accept); Check("and back again", PlayerInput.Device(0) == a && PlayerInput.Device(1) == b); await Frames(4); await Tap(one, Act.Back); await Settle(); }
        await Tap(one, Act.Back); await Settle(); await Tap(one, Act.MenuRight); await Tap(one, Act.Accept); await Settle(); Check($"the night ends, not {At}", f.Host.Top is NightEndScreen); string owed = string.Join(";", s.Book.Debts.Select(x => $"{x.From}>{x.To}:{x.Marks}").Order()); await Tap(one, Act.Accept); await Settle(); if (_fail != "") return;

        if (crew)
        {
            string saved = string.Join(";", f.Store.LoadCrews().crews.Crews[^1].Book.Debts.Select(x => $"{x.From}>{x.To}:{x.Marks}").Order()); Check($"the crew's debts are on disk ({saved})", saved == owed && f.Store.LoadCrews().crews.Crews[^1].Members.Count == n); var c = f.Crews.Crews[^1];
            // One stays at home tonight.
            if (!await PadTo(one, c.Id)) return; await Tap(one, Act.Accept); await Settle(); for (int i = 0; i < n - 1; i++) { await Tap(who[i], Act.Accept); await Frames(3); } await Pause(.4f); for (int i = 0; i < n - 1; i++) await Tap(who[i], Act.Accept); await Pause(1.2f); Check("the crew waits a moment for the missing one", f.Host.Top is JoinScreen); if (!await Until(() => f.Host.Top is NightScreen, "a night with one missing", 12)) return; await Settle();
            Check($"{n - 1} of {n} may play, and the crew keeps all its members", f.Night!.S.Seats.Count == n - 1 && c.Members.Count == n && f.Night.S.Book == c.Book); await Tap(one, Act.Back); await Settle(); await Tap(one, Act.MenuRight); await Tap(one, Act.Accept); await Settle(); for (int g = 0; g < 4 && f.Host.Top is not PartyScreen; g++) { await Tap(one, Act.Accept); await Settle(); }
            if (!await PadTo(one, c.Id)) return; await Tap(one, Act.Extra); await Settle(); await Tap(one, Act.MenuRight); await Tap(one, Act.Accept); await Settle(); Check("wiping clears the debts and keeps the crew", f.Store.LoadCrews().crews.Crews[^1] is { Book.Debts.Count: 0 } w && w.Members.Count == n);
            if (!await PadTo(one, c.Id)) return; await Tap(one, Act.Extra); await Settle(); await Tap(one, Act.MenuRight); await Tap(one, Act.MenuRight); await Tap(one, Act.Accept); await Settle(); await Tap(one, Act.MenuRight); await Tap(one, Act.Accept); await Settle(); Check("deleting removes it", f.Store.LoadCrews().crews.Crews.All(x => x.Id != c.Id));
        }
        for (int g = 0; g < 4 && f.Host.Top is not TitleScreen; g++) { await Tap(one, Act.Back); await Settle(); } Check("a pad leads home", f.Host.Top is TitleScreen); foreach (var h in who) if (h.Pad >= 0) Plug(h.Pad, false); await Frames(3);
    }
    string[]? _lent, _full;
    async Task Pause(float s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
    /// <summary>By the wall clock. With a fixed clock the game runs ahead of it, and key capture counts real time.</summary>
    async Task RealPause(float s) { double t = _w.Elapsed.TotalSeconds; while (_w.Elapsed.TotalSeconds - t < s) await Frames(1); }

    /// <summary>Votes, lets the computer drive, and checks the points and the waiting time at the end.</summary>
    async Task Race(Hand[] who, Func<RaceHost, Task> during)
    {
        var s = f.Night!.S; int races = f.Night.Races; var had = s.Table.Table().ToDictionary(r => r.Id, r => r.Points); if (!await PadTo(who.First(h => h.Pad >= 0), "Vote for the road")) return; await Tap(who.First(h => h.Pad >= 0), Act.Accept); await Settle(); if (f.Host.Top is not VoteScreen) { _fail = $"no vote, but {At}"; return; }
        _hold = true; bool cable = races == 0 && who.Length == 2; for (int i = 0; i < who.Length; i++) await Tap(who[i], i % 3 == 0 ? Act.MenuLeft : i % 3 == 1 ? Act.MenuUp : Act.MenuRight); if (cable)
        {
            // A pad that dies while the road is being shown: straight to the grid, where the message is.
            if (!await Until(() => f.Race?.View != null && WorldEnv.FreeLook, "the fly-by", 90)) return; int k = Array.FindIndex(who, x => x.Pad >= 0); Plug(who[k].Pad, false); await Frames(6); Check("a pad lost in the fly-by is told about on the grid", f.Race!.Racing && f.Race.View.Holds.HasFlag(PauseWhy.Pad) && f.Race.View.Panes[0].Hud.Visible); Plug(who[k].Pad, true); await Frames(4);
        }
        if (!await Until(() => f.Race?.View != null && f.Race.Racing || SkipFly(who), "the race", 90)) return; var h = f.Race!; _ids = [.. Enumerable.Range(0, h.View.Sim.Craft.Length).Select(s.IdOf)]; await during(h); var live = s.Live!; _hold = false; if (_fail != "") return;
        bool knock = h.View.Sim.Config.Mode == RaceMode.Elimination; int outs = 0; float idle = 0, worst = 0; if (knock) h.View.Ticked += sim => { if (sim.Over) return; outs = Math.Max(outs, sim.Craft.Count(c => c.Player >= 0 && c.Out)); idle = sim.Craft.Any(c => c.Player >= 0 && c.State == CraftState.Eliminated) ? idle + Tuning.Dt : 0; worst = Math.Max(worst, idle); }; float home = -1; ResultRow[]? rows = null; while (IsInstanceValid(h) && f.Race == h) { var sim = h.View.Sim; if (home < 0 && sim.Craft.Any(c => c.Player >= 0 && c.Finished)) home = sim.Clock; if (sim.Over && rows == null) { rows = sim.Results(); if (knock) { Check($"a knockout has a winner: {rows[0].PilotId}, {sim.Clock:0} s", rows[0].Finished && sim.Clock < (sim.Course.Main.Closed ? 230 : 400)); Check($"{outs} went out and none sat longer than {worst:0.0} s", outs > 0 && worst < 5); continue; } float wait = sim.Clock - home; _longest = Math.Max(_longest, wait); Check($"nobody waits a minute ({wait:0.0} s after the first one home)", wait <= 60); } await Frames(1); }
        await Settle(); if (rows == null) { _fail = "the race never ended"; return; } if (f.Host.Top is not PartyResultsScreen page) { _fail = $"no table, but {At}"; return; } rows = page.Table; bool places = rows.Length == _ids.Length && rows.All(r => r.Points == RaceSim.PlacePoints[r.Place - 1] * (r.DoubledByCharge ? 2 : 1)); var now = s.Table.Table().ToDictionary(r => r.Id, r => r.Points); bool right = places && rows.All(r => now[Id(r)] - had.GetValueOrDefault(Id(r)) == r.Points + live.BonusPoints(r.Craft)); string Id(ResultRow r) => _ids[r.Craft];
        var ch = live.Changes; Check($"place and grudge points add up. Marks {ch.Count(c => c.What == PartyEvent.NewMark)}, paid back {ch.Count(c => c.What == PartyEvent.Payback)}, thrown back {ch.Count(c => c.What == PartyEvent.Reflected)}, covers {ch.Count(c => c.What is PartyEvent.Covered or PartyEvent.CoveredOnly)}, at the cap {ch.Count(c => c.What == PartyEvent.AtCap)}", right && f.Night.Races == races + 1);
        Check("no debt is above the cap, and every pair owes one way", s.Book.Debts.All(d => d.Marks is >= 1 and <= MetaRules.MaxMarks && s.Book.Owes(d.To, d.From) == 0));
    }
    string[] _ids = []; bool _hold;
    bool SkipFly(Hand[] who) { if (f.Race?.View == null || f.Race.Racing) return false; if (WorldEnv.FreeLook && Engine.GetProcessFrames() % 12 == 0) Send(who[0], Act.Accept, true); else if (Engine.GetProcessFrames() % 12 == 6) Send(who[0], Act.Accept, false); return false; }

    /// <summary>Everything that can happen to a cable in the middle of a race.</summary>
    async Task Unplug(RaceHost h, Hand[] who)
    {
        var v = h.View; foreach (var x in who) Send(x, Act.Accept, false); if (!await Until(() => v.Sim.Clock > .6f, "the start", 60)) return; int p = Array.FindIndex(who, x => x.Pad >= 0); float c;
        // Real input reaches the craft it belongs to, and only that one.
        for (int i = 0; i < who.Length; i++)
        {
            Send(who[i], Act.SteerRight, true); await Frames(3); float[] st = [.. Enumerable.Range(0, who.Length).Select(k => PlayerInput.Read(k).Steer)]; Send(who[i], Act.SteerRight, false); await Frames(2); Check($"{who[i].Device.Label} steers player {i + 1} alone", st[i] > .5f && st.Where((_, k) => k != i).All(x => x == 0));
        }
        if (who.Length > 1 && who.Any(x => x.Pad < 0)) { int k = Array.FindIndex(who, x => x.Pad < 0); Send(who[p], Act.SteerRight, true); await Frames(3); float alone = PlayerInput.Read(p).Steer; Send(who[k], Act.SteerRight, true); await Frames(2); float both = PlayerInput.Read(p).Steer; Send(who[k], Act.SteerRight, false); Send(who[p], Act.SteerRight, false); await Frames(2); Check($"keys do not disturb another player's stick ({alone:0.00}, {both:0.00})", Math.Abs(alone - both) < .01f); }
        Plug(who[p].Pad, false); await Frames(3); c = v.Sim.Clock; await Frames(20); Check("a lost pad stops the race for everyone", v.Holds.HasFlag(PauseWhy.Pad) && v.Sim.Clock == c); Plug(who[p].Pad, true); await Frames(3); Check("plugging it in goes on", !v.Holds.HasFlag(PauseWhy.Pad)); if (!await Until(() => v.Sim.Clock > c, "the count-in", 6)) return;
        int q = Array.FindLastIndex(who, x => x.Pad >= 0); if (q != p)
        {
            Plug(who[p].Pad, false); Plug(who[q].Pad, false); await Frames(3); Plug(who[q].Pad, true); await Frames(2); Check("one of two lost pads is not enough", v.Holds.HasFlag(PauseWhy.Pad)); Plug(who[p].Pad, true); await Frames(3); Check("two pads of one model return to their own players", PlayerInput.Device(p) == who[p].Device && PlayerInput.Device(q) == who[q].Device && !v.Holds.HasFlag(PauseWhy.Pad)); await Until(() => (v.Holds & PauseWhy.Resume) == 0, "the count-in", 6);
        }
        // A fresh pad takes over, by any button at all.
        Plug(who[p].Pad, false); await Frames(3); Plug(7, true); await Frames(3); bool auto = PlayerInput.Device(p) == InputDevice.ForPad(7); if (!auto) await Tap(PadHand(7), Act.Fire); Check("another pad takes over", PlayerInput.Device(p) == InputDevice.ForPad(7) && !PlayerInput.IsLost(p)); PlayerInput.Assign(p, who[p].Device); Plug(7, false); Plug(who[p].Pad, true); await Until(() => v.Holds == 0, "the race to go on", 6);
        // Lost while the menu is open, then restarted from the menu: the race must still wait.
        await Tap(who[p], Act.Pause); Check("a pad pauses", v.Holds.HasFlag(PauseWhy.Menu)); Plug(who[p].Pad, false); await Frames(3); h.Notification((int)NotificationApplicationFocusOut); await Frames(2); var other = who.FirstOrDefault(x => x != who[p]) ?? who[p]; await Tap(other, Act.MenuDown); await Tap(other, Act.Accept); await Frames(12); await Tap(other, Act.MenuRight); await Tap(other, Act.Accept); await Frames(6); c = v.Sim.Clock; await Frames(10);
        Check("a restart with a pad missing waits on the grid", c < 0 && v.Sim.Clock == c && v.Holds.HasFlag(PauseWhy.Pad)); Plug(who[p].Pad, true); await Until(() => v.Sim.Clock > .3f, "the second start", 12); h.Notification((int)NotificationApplicationFocusOut); await Frames(3); Check("losing the window pauses", v.Holds.HasFlag(PauseWhy.Menu)); h.Notification((int)NotificationApplicationFocusIn); await Tap(other, Act.Back); await Until(() => v.Holds == 0, "the race to go on", 6);
    }

    /// <summary>The menus with nothing but a mouse, as far as a mouse can go: racing needs keys or a pad.</summary>
    async Task Mouse()
    {
        Say("--- mouse"); async Task<bool> On(string key) { var i = f.Host.Top?.Items().Find(x => x.Key == key); if (i == null) { _fail = $"no {key} on {At}"; return false; } await Click(i, .3f); await Settle(); await Pause(.2f); return true; }
        var hints = Under<HintBar>(f.Host).First(); async Task Back() { await ClickAt(hints.GetGlobalRect().Position + new Vector2(hints.Size.X - Screen.Edge - 20, hints.Size.Y - 45)); await Settle(); await Pause(.2f); }
        foreach (var key in new[] { "Quick race", "Party", "Time trial", "Duel", "Practice", "Settings", "Credits" }) { if (!await On(key)) return; Check($"a click opens {key}", f.Host.Top is not TitleScreen); if (key == "Settings") { bool was = Settings.Subtitles; if (Under<TabBar9>(f.Host.Top!).First() is { } bar) { var r = bar.GetGlobalRect(); for (int x = 20; x < r.Size.X && f.Host.Top!.Items().Find(i => i.Key == "Radio subtitles") == null; x += 40) await ClickAt(r.Position + new Vector2(x, r.Size.Y * .5f)); } if (!await On("Radio subtitles")) return; Check("a click changes a setting", Settings.Subtitles != was); if (!await On("Radio subtitles")) return; } await Back(); Check($"and Back leads home from {key}", f.Host.Top is TitleScreen); if (_fail != "") return; }
        f.Night = new PartyNight(PartySession.Guests(["seven", "vex"], 5), null, [new("seven", "yard", false), new("vex", "yard", false)]); PlayerInput.Assign(0, InputDevice.KeyLeft); PlayerInput.Assign(1, InputDevice.KeyRight); f.Host.Reset(new TitleScreen(f), new PartyScreen(f), new NightScreen(f), new VoteScreen(f)); await Settle(); await ClickAt(f.Host.Top!.GetGlobalRect().Size * new Vector2(.5f, .45f)); Check("a click votes for whoever has not", Under<VoteScreen>(f.Host).First().Voted == 2); f.Host.Reset(new TitleScreen(f)); PlayerInput.AssignDefaults(1); f.Night = null; await Settle();
    }

    /// <summary>Changed keys, layouts for one hand and each kind of driving help.</summary>
    async Task Controls()
    {
        Say("--- controls"); f.Host.Go(new CreditsScreen()); await Settle(); f.Host.Player = 3; var p = PlayerInput.Profile(0); await Frames(2); CaptureResult? got = null; Binding Get(Act a) => p.Get(BindSet.KeyLeft, a);
        async Task Bind(Act a, Key k) { got = null; InputHub.BeginCapture(0, BindSet.KeyLeft, a, 0, r => got = r); await RealPause(.2f); foreach (bool down in new[] { true, false }) { Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = down }); await Frames(3); } }
        Binding fire = Get(Act.Fire), shield = Get(Act.Shield); await Bind(Act.Fire, (Key)shield.Code); Check("a key already in use changes places", got?.Outcome == CaptureOutcome.Swapped && Get(Act.Fire) == shield && Get(Act.Shield) == fire);
        await Bind(Act.Fire, Key.Escape); Check("Escape cancels", got?.Outcome == CaptureOutcome.Cancelled && Get(Act.Fire) == shield); await Bind(Act.Fire, Key.G); Check("a free key is taken", got?.Outcome == CaptureOutcome.Bound && Get(Act.Fire) == Binding.K(Key.G));
        PlayerInput.Assign(0, InputDevice.KeyLeft); PlayerInput.Assign(1, InputDevice.KeyRight); await Bind(Act.Fire, Key.L); Check("a key the other player holds is refused", got?.Outcome == CaptureOutcome.TakenByPlayer && Get(Act.Fire) == Binding.K(Key.G)); PlayerInput.AssignDefaults(1); p.Reset(BindSet.KeyLeft);

        foreach (bool left in new[] { true, false })
        {
            p.OneHand(left); var used = new HashSet<Binding>(); bool twice = false, far = false;
            for (var a = Act.SteerLeft; a < Act.Pause; a++) { var b = p.Get(BindSet.Pad, a); twice |= !used.Add(b); far |= b.Empty || left == (b.Kind == BindKind.Axis ? (JoyAxis)b.Code is JoyAxis.RightX or JoyAxis.RightY or JoyAxis.TriggerRight : (JoyButton)b.Code is JoyButton.A or JoyButton.B or JoyButton.X or JoyButton.Y or JoyButton.RightShoulder or JoyButton.RightStick); }
            Plug(0, true); await Frames(2); PlayerInput.Assign(0, InputDevice.ForPad(0)); int lit = 0; var hand = PadHand(0);
            for (var a = Act.SteerLeft; a < Act.Pause; a++) { Send(hand, a, true); await Frames(2); if (PlayerInput.Held(0, a)) lit++; Send(hand, a, false); await Frames(2); }
            Check($"every race control is under the {(left ? "left" : "right")} hand and answers ({lit} of {(int)Act.Pause})", !twice && !far && lit == (int)Act.Pause); Plug(0, false); PlayerInput.AssignDefaults(1);
        }
        p.Reset(BindSet.Pad); PlayerInput.Save();

        foreach (string id in new[] { "stacks1", "sump1", "works1" })
        {
            // Nobody touches anything. Full help has to bring the craft home alone.
            var cfg = Modes.Quick(CourseLibrary.Get(id), SpeedClass.Rated, RaceMode.Race, ["seven"], 4); var sim = new RaceSim(cfg); PlayerInput.SetHelp(0, DrivingHelp.Full); var me = sim.Craft.First(c => c.Player == 0); var inp = new CraftInput[sim.Craft.Length];
            for (int t = 0; t < 60 * 400 && !me.Finished && !sim.Over; t++) { inp[me.Index] = PlayerInput.Read(sim, me); sim.Tick(inp); if (t % 3000 == 0) await Frames(1); }
            Check($"full help drives {id} home with no hands ({me.FinishTime:0} s)", me.Finished); PlayerInput.SetHelp(0, null);
        }
        f.Host.Player = -1; Check("the menus stayed put", f.Host.Top is CreditsScreen); await Home(); await Pause(.3f);
    }
}
