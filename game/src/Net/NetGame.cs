using System.Net;
using Godot;
using Sootline.Core;
using Sootline.Net;
namespace Sootline.Game;

/// <summary>
/// Keeps the network going while menus and races come and go: looks for games, holds the room, and turns the page when the host does. Rules and
/// messages are in Sootline.Net. Nothing here runs, and no socket is open, until somebody opens the page for playing with others.
/// </summary>
public partial class NetGame : Node
{
    readonly Front _f = null!; int _seen = -1; bool _tried; double _renew; UpnpDevice? _gate; int _gatePort; RoomPhase? _shown; int _racing = -1;
    static readonly System.Diagnostics.Stopwatch Watch = System.Diagnostics.Stopwatch.StartNew();
    /// <summary>Seconds on a clock that never jumps.</summary>
    public static double Now => Watch.Elapsed.TotalSeconds;
    /// <summary>Stands for this run of the game, so a host knows us again if the line breaks. It says nothing about the player.</summary>
    static readonly ulong Who = Room.Secret();
    /// <summary>Both sides must run the same rules. The shipped game compares version numbers.</summary>
    public static string Game => CrashLog.Version;
    public Room? Room { get; private set; } public LanFinder? Finder { get; private set; } public HostRoom? Host => Room as HostRoom; public GuestRoom? Guest => Room as GuestRoom;
    /// <summary>What the calling page says it is knocking at.</summary>
    public string Calling { get; private set; } = "";
    public NetGame() { } public NetGame(Front f) { _f = f; Name = "Net"; ProcessMode = ProcessModeEnum.Always; ProcessPriority = -50; }
    static Profile Me => new(SettingsFile.NetName, SettingsFile.NetPilot, SettingsFile.NetPaint);

    // ---------------------------------------------------------------- finding, hosting, joining
    /// <summary>Starts or stops calling out on the local network.</summary>
    public void Look(bool on)
    {
        if (!on) { Finder?.Dispose(); Finder = null; return; } if (Finder != null) return;
        try { Finder = new LanFinder(new UdpDatagrams(), Game); } catch (System.Net.Sockets.SocketException e) { GD.PushWarning($"No search on this network: {e.Message}"); }
    }
    public void Open()
    {
        Leave(); try { Room = new HostRoom(UdpDatagrams.ForHost(), Game, Me, Now, SettingsFile.NetRules()); } catch (System.Net.Sockets.SocketException e) { Fail("The game could not be opened", $"The system did not let Sootline use the network: {e.Message}"); return; }
        Host!.Changed += s => { if (_f.Race == null) _f.Host.Toast(s); else _f.Race.Say(s); }; Look(false); _seen = -1; Sound.Ui("confirm");
    }
    public void Join(FoundGame g) => Call(g.At, g.Key, $"{g.Host}’s game");
    /// <summary>A code from a friend, or a plain address. False if it is neither.</summary>
    public bool Join(string text)
    {
        if (JoinCode.TryParse(text, out var c))
        {
            // The same game may be next door, and many routers do not let us in from outside when we are already inside.
            if (Finder?.Games.FirstOrDefault(g => g.Key == c.Key && g.Same) is { } near) { Join(near); return true; }
            if (c.Key == 0) return false; Call(c.EndPoint, c.Key, "your friend’s game"); return true;
        }
        if (!JoinCode.TryAddress(text, out var at)) return false; Call(at, 0, at.ToString()); return true;
    }
    void Call(IPEndPoint at, ushort key, string what)
    {
        Leave(); Calling = what; try { Room = new GuestRoom(new UdpDatagrams(), Game, at, key, Me, Now, Who); } catch (System.Net.Sockets.SocketException e) { Fail("The network cannot be used", $"The system did not let Sootline use the network: {e.Message}"); return; }
        _seen = Room.Version; _f.Host.Go(new CallingScreen(_f));
    }
    public void Leave() { Room?.Dispose(); Room = null; _f.Night = null; _seen = _racing = -1; _shown = null; CloseGate(); }
    /// <summary>Back to the page where games are found.</summary>
    public void Home(string? title = null, string? why = null) { Leave(); _f.ShowYard(YardShot.Title); _f.Mood("menu"); _f.Host.Reset(new TitleScreen(_f), new NetScreen(_f)); if (title != null) _f.Host.Ask(title, why ?? "", ("Continue", null)); }
    void Fail(string title, string why) { Leave(); _f.Host.Ask(title, why, ("Continue", null)); }
    public override void _ExitTree() { Room?.Dispose(); Finder?.Dispose(); CloseGate(wait: true); }

    // ---------------------------------------------------------------- the door to the internet
    /// <summary>Asks the router to let friends in, and a public server how the internet sees us.</summary>
    public void OpenDoor() { if (Host is not { } h) return; int port = h.Port; _tried = true; h.OpenDoor(Task.Run(() => Gate(port))); _renew = Now + 3000; }
    IPEndPoint? Gate(int port)
    {
        try
        {
            using var u = new Upnp(); if (u.Discover(2500, 2, "InternetGatewayDevice") != (int)Upnp.UpnpResult.Success || u.GetGateway() is not { } g || !g.IsValidGateway()) return null;
            // Two hours at a time: if the game should crash, the router closes the port by itself. Some routers only know for ever.
            // Another machine in the house may have taken the port already, so a second one is tried.
            foreach (int door in (int[])[port, port + 100]) foreach (int life in (int[])[7200, 0])
                if (g.AddPortMapping(door, port, "Sootline", "UDP", life) == (int)Upnp.UpnpResult.Success) { _gatePort = door; _gate = g; return IPAddress.TryParse(g.QueryExternalAddress(), out var ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? new(ip, door) : null; }
            return null;
        }
        catch (Exception e) { GD.PushWarning($"The router could not be asked: {e.Message}"); return null; }
    }
    void CloseGate(bool wait = false) { _tried = false; if (_gate is not { } g) return; _gate = null; int p = _gatePort; var t = Task.Run(() => g.DeletePortMapping(p, "UDP")); if (wait) try { t.Wait(1500); } catch (AggregateException) { } }

    // ---------------------------------------------------------------- every frame
    public override void _Process(double delta)
    {
        double now = Now; Finder?.Update(now); if (Room == null) return; Room.Update(now); if (_tried && _gate is { } g && now > _renew) { _renew = now + 3000; int p = _gatePort, own = Host?.Port ?? p; Task.Run(() => g.AddPortMapping(p, own, "Sootline", "UDP", 7200)); }
        if (_seen == Room.Version || _f.Busy) return; Turn();
    }
    /// <summary>Shows the page the room is on.</summary>
    void Turn(bool mayRace = true)
    {
        if (Room is not { } r) return; _seen = r.Version;
        if (Guest is { Standing: Standing.Out } g) { var (title, why) = Reason(g); Home(title, why); return; } if (Guest is { Standing: Standing.Calling }) return;
        var s = r.State; _f.Night = r.Night == null ? null : NightOf(r); bool fresh = _shown != s.Phase; if (s.Phase is not (RoomPhase.Race or RoomPhase.Duel)) _shown = s.Phase; var h = _f.Host;
        switch (s.Phase)
        {
            case RoomPhase.Lobby: if (fresh) { if (Host != null) SettingsFile.Keep(s.Rules); h.Reset(new TitleScreen(_f), new LobbyScreen(_f)); } break;
            case RoomPhase.Results: if (fresh) { Sound.PlayMusic("results"); h.Reset(new TitleScreen(_f), new NetResultsScreen(_f)); } break;
            case RoomPhase.Backing: if (fresh) h.Reset(new TitleScreen(_f), new NetBackingScreen(_f)); break;
            case RoomPhase.Spoils: if (fresh) { Sound.PlayMusic("victory"); h.Reset(new TitleScreen(_f), new NetSpoilsScreen(_f)); } break;
            default: if (mayRace) { if (_racing != r.RaceId) { _racing = r.RaceId; Race(); } } else _seen = -1; return;
        }
        if (!fresh && h.Top is NetPage p) p.Rebuild();
    }
    static PartyNight NightOf(Room r)
    {
        var n = r.Night!; return new(n, null, [.. n.Seats.Select(s => r.State.People.Find(p => p.Key == s.Id) is { } m ? new JoinSeat(s.Pilot, m.Paint == "" ? "yard" : m.Paint, m.Paint != "", s.Id, s.Name) : new JoinSeat(s.Pilot, "yard", false, s.Id, s.Name))]) { Races = r.State.Races, Course = r.State.Last?.Course ?? r.State.Rules.Course };
    }
    void Race()
    {
        var r = Room!; var net = new NetRace(r); var cfg = r.Config!; var n = _f.Night!; bool duel = cfg.Mode == RaceMode.Duel; var d = n.S.Duel; string[]? two = duel && d != null ? [d.Owed, d.Debtor] : null; _shown = null;
        string tip = net.Seat < 0 && !duel ? "This race is already on. You watch it, and drive in the next one." : duel ? "The loser lends a part for the rest of the night. Whoever backed the winner starts the next race on full turbo." : cfg.Mode == RaceMode.Elimination ? Words.ModeNote(cfg.Mode, n.S.Seats.Count) + " Debts still count." : "Hit somebody and you owe them. They are paid double for hitting back.";
        _f.Run(two != null ? $"{n.S.NameOf(two[0])} against {n.S.NameOf(two[1])}" : cfg.Course.Name, duel ? $"One lap of {cfg.Course.Name}. A minute at most" : Front.Describe(cfg.Mode, cfg.Class, cfg.Course, cfg.Laps), cfg.Course, tip,
            () => new RaceRequest { Config = cfg, Net = net, Difficulty = r.State.Rules.Level, Party = n.S, PartyDuel = duel, Intro = false, Look = i => n.Look(two != null ? two[i] : n.S.IdOf(i)) },
            (_, o) => { if (Host is { } h && h == r) { if (duel) h.FinishDuel(PartySession.DuelWinner(o.Sim)); else h.Finish(o.Rows!); } Back(); },
            () => { if (Room != r || net.Ended) { Back(); return; } if (Host is { } h && net.StopOnly) { h.GiveUp(); Back(); } else Home(); });
    }
    /// <summary>From a race to whatever page the room is on now. The next race, if one has begun, waits until the cover has gone.</summary>
    void Back() { _f.ShowYard(YardShot.Crew, true); Turn(false); }
    static (string, string) Reason(GuestRoom g) => g.Why switch
    {
        Refusal.Version => ("Another version", $"Their game is version {g.HostVersion}, yours is {Game}. Everyone needs the same one."), Refusal.Key => ("The code does not fit", "The game behind this code is open, but the code is from an earlier evening or was misread. Ask for the code on their screen now."),
        Refusal.Full => ("The game is full", "Eight people are in it already."), Refusal.Removed => ("You were sent away", "The host does not want you in this game."), Refusal.Closed when g.State.People.Count > 0 => ("The game is closed", "The host has ended it."), Refusal.Closed => ("Not this time", "The host is not letting anyone in just now."),
        _ => g.State.People.Count > 0 ? ("The line is dead", "Nothing has come from the host for a while. If their game is still open, join again with the same name and you get your points and debts back.") : ("Nobody answers", "No game answered at this address. Check that it is still open, that you are on the same network or have the right code, and that the firewall on both computers lets Sootline through."),
    };
}
