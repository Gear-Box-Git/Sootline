using System.Net;
using System.Security.Cryptography;
using Sootline.Core;
namespace Sootline.Net;

public enum Refusal : byte { None, Version, Key, Full, Removed, Closed }
/// <summary>Who someone wants to be. The host may have to give them another craft, because each one races only once.</summary>
public sealed record Profile(string Name, string Pilot, string Paint);

/// <summary>What the pages and the race need to know, the same on the host's machine and on a guest's. Call Update once per frame with a clock that never jumps.</summary>
public abstract class Room : IDisposable
{
    /// <summary>Seconds of silence after which a line counts as dead. Building the world takes a slow machine a while, and it says nothing meanwhile.</summary>
    protected const double Silence = 15, SilenceLoading = 90;
    protected readonly IDatagrams Net; protected readonly string Game; protected readonly byte[] Buf = new byte[Wire.Most]; protected readonly StateIo W = new(), R = new();
    protected Room(IDatagrams net, string game) { Net = net; Game = game; }
    public RoomState State { get; protected set; } = new();
    /// <summary>Goes up whenever State has changed.</summary>
    public int Version { get; protected set; }
    /// <summary>Points, debts and lent parts of this evening. Null until the first race.</summary>
    public PartySession? Night { get; protected set; }
    /// <summary>The race that is on, for the picture of it.</summary>
    public RaceConfig? Config { get; protected set; }
    public int Me { get; protected set; } = -1; public abstract bool Hosting { get; }
    public Member? Mine => State.People.Find(p => p.Id == Me);
    public int RaceId => State.Ticket?.Id ?? -1;
    public int SeatOf(Member? m) => m == null || Night == null ? -1 : Find(Night.Seats, m.Key);
    protected static int Find(IReadOnlyList<Seat> seats, string key) { for (int i = 0; i < seats.Count; i++) if (seats[i].Id == key) return i; return -1; }
    /// <summary>Our player number in this race, or -1 if we only watch.</summary>
    public int Seat => SeatOf(Mine);
    /// <summary>Seconds until this page goes on by itself, or 0.</summary>
    public double Left(double now) => _until <= 0 ? 0 : Math.Max(0, _until - now); protected double _until;
    public abstract void Update(double now);
    /// <summary>Asks the host for something. On the host it happens at once.</summary>
    public abstract void Ask(string what, string text = "", bool on = false);
    public abstract void Dispose();
    public static ulong Secret() { Span<byte> b = stackalloc byte[8]; RandomNumberGenerator.Fill(b); return BitConverter.ToUInt64(b) | 1; }
    protected const int KnockSize = 400;
}

/// <summary>The machine that hosts. It is also one of the drivers.</summary>
public sealed class HostRoom : Room
{
    sealed class Line { public required Link Link; public required ulong Who, Try; public Member? Member; public required Profile Wants; }
    readonly Dictionary<ulong, Line> _lines = []; readonly HashSet<ulong> _out = []; readonly Dictionary<IPAddress, (int n, double at)> _wrong = []; readonly List<(IPEndPoint to, double until)> _friends = []; readonly ulong _id = Secret(); readonly Doorway _door;
    int _nextId = 1; byte _raceId; bool _dirty = true; double _pinged, _punched, _loadBy, _now, _sent = -1; ulong _seed = Secret();
    public override bool Hosting => true; public ushort Key { get; } public Doorway Doorway => _door; public int Port => Net.Port;
    public HostRace? Race { get; private set; }
    /// <summary>Everybody has built the world, or has had long enough. The race may start.</summary>
    public bool Go { get; private set; }

    public HostRoom(IDatagrams net, string game, Profile me, double now, RoomRules? rules = null) : base(net, game)
    {
        Key = (ushort)RandomNumberGenerator.GetInt32(1, 65536); _door = new(net, Key); _now = now; State.Rules = rules?.Checked() ?? new(); Me = 0; State.People.Add(Welcome(0, me)); Version++;
    }
    Member Welcome(int id, Profile p)
    {
        string name = Names.Clean(p.Name), had = name; for (int n = 2; State.People.Exists(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)); n++) name = $"{had[..Math.Min(had.Length, Names.Longest - 2)]} {n}";
        var m = new Member { Id = id, Name = name, Key = "net." + name.ToLowerInvariant(), Paint = Paint(p.Paint) }; m.Pilot = Free(p.Pilot, m); return m;
    }
    static string Paint(string s) => s != "" && Paints.All.Any(p => p.Id == s) ? s : "";
    bool Taken(string pilot, Member but) => State.People.Exists(x => x != but && x.Pilot == pilot);
    string Free(string want, Member m) => Pilots.All.Any(p => p.Id == want) && !Taken(want, m) ? want : Pilots.All.First(p => !Taken(p.Id, m)).Id;

    // ---------------------------------------------------------------- every frame
    public override void Update(double now)
    {
        _now = now; for (int n; (n = Net.Receive(Buf, out var from)) >= 0;) Take(Buf.AsSpan(0, n), from); _door.Update(now);
        foreach (var l in _lines.Values.ToArray())
        {
            while (l.Link.Flashes.TryDequeue(out var f)) Race?.Take(l, f); while (l.Link.Letters.TryDequeue(out var t)) if (l.Member != null && Wish.Unpack(t) is { } w && w.Page == State.Phase) Do(l.Member, w.Do, w.Text, w.On);
            bool loading = State.Phase is RoomPhase.Race or RoomPhase.Duel && l.Member is { Loaded: false }; if (l.Link.Broken || now - l.Link.Heard > (l.Member == null ? 5 : loading ? SilenceLoading : Silence)) Drop(l, l.Member == null ? null : Refusal.Closed);
        }
        if (now - _punched > .25) { _punched = now; _friends.RemoveAll(f => now > f.until); foreach (var f in _friends) { Wire.Start(W, Packet.Punch); Net.Send(W.Bytes, f.to); } }
        if (now - _pinged > 2) { _pinged = now; if (State.Phase == RoomPhase.Lobby) foreach (var l in _lines.Values) if (l.Member is { } m && (int)(l.Link.Trip * 1000) is var ms && Math.Abs(ms - m.Ping) > 3 + m.Ping / 8) { m.Ping = ms; _dirty = true; } }
        Flow(); if (_dirty) Tell(); foreach (var l in _lines.Values) l.Link.Pump(now);
    }
    void Tell()
    {
        _dirty = false; Version++; State.Night = Night?.Save(); State.Left = Left(_now); var letter = State.Pack(); foreach (var l in _lines.Values) if (l.Member != null) l.Link.Post(letter);
    }
    /// <summary>Call once per frame after the race has moved on. Sends each guest what they are missing, sixty times a second at most.</summary>
    public void SendRace(double now)
    {
        if (Race == null || now - _sent < .0155) return; _sent = now; foreach (var l in _lines.Values) if (l.Member != null) { var d = Race.For(l); if (d.Length > 0) l.Link.Flash(d, now); } Race.Served();
    }

    void Take(ReadOnlySpan<byte> d, IPEndPoint from)
    {
        if (_door.Take(d) || !Wire.Open(R, d, out var kind)) return;
        switch (kind)
        {
            case Packet.Find: if (d.Length >= LanFinder.AskSize && UdpDatagrams.Near(from.Address)) { LanFinder.Answer(W, Key, _id, State.People[0].Name, Game, State.People.Count, PartySession.OverNetwork, State.Phase != RoomPhase.Lobby); Net.Send(W.Bytes, from); } break;
            case Packet.Knock: if (d.Length >= KnockSize) Knock(from); break;
            case Packet.Data: { ulong t = 0; R.L(ref t); if (!R.Bad && _lines.TryGetValue(t, out var l)) { l.Link.Take(d, from, _now); if (l.Member == null) Admit(l); } break; }
            case Packet.Bye: { ulong t = 0; R.L(ref t); if (!R.Bad && _lines.TryGetValue(t, out var l)) Drop(l, null); break; }
        }
    }
    void Knock(IPEndPoint from)
    {
        string game = "", name = "", pilot = "", paint = ""; ushort key = 0; ulong who = 0, attempt = 0; Wire.Text(R, ref game); R.H(ref key); R.L(ref who); R.L(ref attempt); Wire.Text(R, ref name); Wire.Text(R, ref pilot); Wire.Text(R, ref paint); if (R.Bad) return; bool near = UdpDatagrams.Near(from.Address);
        // The key is short, so a stranger who guesses is not answered for a minute after ten tries.
        var (n, at) = _wrong.GetValueOrDefault(from.Address); if (n >= 10 && _now - at < 60) return;
        if (key != Key && !(key == 0 && near)) { if (_wrong.Count > 1000) _wrong.Clear(); _wrong[from.Address] = (_now - at > 60 ? 1 : n + 1, _now); Refuse(from, who, Refusal.Key); return; }
        if (game != Game) { Refuse(from, who, Refusal.Version); return; } if (_out.Contains(who)) { Refuse(from, who, Refusal.Removed); return; }
        // Whoever was cut off and knocks again takes over their old place.
        var l = _lines.Values.FirstOrDefault(x => x.Who == who); if (l != null && l.Try != attempt) { Drop(l, null); l = null; } if (l == null) { if (_lines.Count >= PartySession.OverNetwork - 1) { Refuse(from, who, Refusal.Full); return; } ulong token = Secret(); _lines[token] = l = new() { Link = new(Net, from, token, _now), Who = who, Try = attempt, Wants = new(name, pilot, paint) }; }
        Wire.Start(W, Packet.Welcome); ulong t = l.Link.Token; W.L(ref attempt); W.L(ref t); Net.Send(W.Bytes, from);
    }
    void Refuse(IPEndPoint to, ulong who, Refusal why) { Wire.Start(W, Packet.Refuse); byte b = (byte)why; string g = Game; W.L(ref who); W.Y(ref b); Wire.Text(W, ref g); Net.Send(W.Bytes, to); }
    /// <summary>They have answered with the secret, so the address is theirs. Now they are in the room.</summary>
    void Admit(Line l)
    {
        l.Member = Welcome(_nextId++, l.Wants); State.People.Add(l.Member); byte id = (byte)l.Member.Id; W.Write(); W.Y(ref id); l.Link.Post(W.Bytes); _dirty = true; if (Race != null) { l.Member.Loaded = false; Race.Seat(l, SeatOf(l.Member)); } Changed?.Invoke($"{l.Member.Name} is here");
    }
    void Drop(Line l, Refusal? tell)
    {
        if (tell is { } why) Refuse(l.Link.To, l.Who, why); l.Link.Hang(); _lines.Remove(l.Link.Token); Race?.Leave(l); if (l.Member is { } m) { State.People.Remove(m); _dirty = true; Changed?.Invoke($"{m.Name} has left"); }
    }
    /// <summary>Someone came or went, in words.</summary>
    public event Action<string>? Changed;
    /// <summary>Sends somebody away. They cannot come back while this room is open.</summary>
    public void Remove(int member) { if (_lines.Values.FirstOrDefault(l => l.Member?.Id == member) is not { } l) return; _out.Add(l.Who); Drop(l, Refusal.Removed); }

    // ---------------------------------------------------------------- the internet
    public void OpenDoor(Task<IPEndPoint?> router, IEnumerable<IPEndPoint>? servers = null) => _door.Open(_now, router, servers);
    /// <summary>Writes to a friend whose own router has to see us first. text is the code on the friend's screen. False if it is no such code.</summary>
    public bool LetIn(string text)
    {
        if (!JoinCode.TryParse(text, out var c) || c.Key != 0 || UdpDatagrams.Near(c.Address)) return false; _friends.RemoveAll(f => f.to.Equals(c.EndPoint)); if (_friends.Count >= 8) _friends.RemoveAt(0); _friends.Add((c.EndPoint, _now + 60)); _punched = 0; return true;
    }

    // ---------------------------------------------------------------- the evening
    /// <summary>Changes to the rules reach everyone with the next update.</summary>
    public void Rule(Action<RoomRules> change) { change(State.Rules); State.Rules.Checked(); _dirty = true; }
    public override void Ask(string what, string text = "", bool on = false) => Do(State.People[0], what, text, on);
    void Do(Member m, string what, string text, bool on)
    {
        switch (what)
        {
            case "ready": if (m.Ready != on) { m.Ready = on; _dirty = true; } break;
            case "loaded": if (!m.Loaded && int.TryParse(text, out int race) && race == RaceId) { m.Loaded = true; _dirty = true; } break;
            case "pilot": if (State.Phase == RoomPhase.Lobby && m.Pilot != text && Pilots.All.Any(p => p.Id == text) && !Taken(text, m)) { m.Pilot = text; _dirty = true; } break;
            case "paint": if (State.Phase == RoomPhase.Lobby && m.Paint != Paint(text)) { m.Paint = Paint(text); _dirty = true; } break;
            case "bet": if (State.Phase == RoomPhase.Backing && Night!.Bet(m.Key, text)) { m.Ready = true; _dirty = true; } break;
            case "part": if (State.Phase == RoomPhase.Spoils && State.Duel is { Settled: false } d && d.Winner == m.Key) Settle(text); break;
        }
    }
    void Enter(RoomPhase p, double seconds) { State.Phase = p; foreach (var m in State.People) m.Ready = m.Loaded = false; _until = seconds > 0 ? _now + seconds : 0; _dirty = true; }
    bool All(Func<Member, bool> what) => State.People.TrueForAll(m => what(m));
    /// <summary>Moves on when everybody is ready or the time is up.</summary>
    void Flow()
    {
        switch (State.Phase)
        {
            case RoomPhase.Race or RoomPhase.Duel: if (!Go && State.People[0].Loaded && (All(m => m.Loaded || SeatOf(m) < 0) || _now > _loadBy)) { Go = true; _dirty = true; } break;
            case RoomPhase.Results: if (All(m => m.Ready) || Late) Next(); break;
            case RoomPhase.Backing: if (All(m => m.Ready) && _until - _now > .8) _until = _now + .8; if (!DuelStands) { Night!.SkipDuel(); Enter(RoomPhase.Lobby, 0); } else if (Late) StartDuel(); break;
            case RoomPhase.Spoils: if (State.Duel is { Settled: false }) { if (Late || !Here(State.Duel.Winner)) Settle(null); } else if (All(m => m.Ready) || Late) Enter(RoomPhase.Lobby, 0); break;
        }
    }
    bool Late => _until > 0 && _now >= _until;
    bool Here(string? key) => State.People.Exists(p => p.Key == key);
    /// <summary>A duel is worth driving while no driver of it has gone home.</summary>
    bool DuelStands => Night?.Duel is { } d && new[] { d.Owed, d.Debtor }.All(id => Find(Night.Seats, id) < 0 || Here(id));
    void Next() { if (Night?.Duel != null) { if (DuelStands) Enter(RoomPhase.Backing, 15); else { Night.SkipDuel(); Enter(RoomPhase.Lobby, 0); } } else Enter(RoomPhase.Lobby, 0); }

    public bool CanStart => State.Phase == RoomPhase.Lobby && State.People.Count >= 2;
    /// <summary>Draws the grid from whoever is here now and starts the race. False with fewer than two people.</summary>
    public bool Start()
    {
        if (!CanStart) return false; Seat[] seats = [.. State.People.Select(p => new Seat(p.Key, p.Name, p.Pilot))]; Night = Night == null ? new PartySession(seats, _seed, null, PartySession.OverNetwork) : PartySession.Load(Night.Save(), seats);
        var r = State.Rules; var course = CourseLibrary.Get(r.Course); if (Night.Duel != null) Night.SkipDuel(); Open(Night.BuildRace(course, r.Class, r.Mode, course.Main.Closed ? r.Laps : 0), RoomPhase.Race); return true;
    }
    void StartDuel() { var d = Night!; Open(d.BuildDuel(CourseLibrary.Get(Modes.DuelCourse(State.Last?.Course ?? State.Rules.Course)), State.Rules.Class), RoomPhase.Duel); }
    void Open(RaceConfig cfg, RoomPhase phase)
    {
        State.Ticket = RaceTicket.Of(cfg, ++_raceId); Config = State.Ticket.Open(); Enter(phase, 0); Go = false; _loadBy = _now + 45; Race = new(new RaceSim(Config), _raceId); foreach (var l in _lines.Values) if (l.Member != null) Race.Seat(l, SeatOf(l.Member));
    }
    void Close() { Race = null; Config = null; State.Ticket = null; Go = false; }
    /// <summary>The race is over. Works out points and debts and shows everybody the table.</summary>
    public void Finish(ResultRow[] rows)
    {
        if (State.Phase != RoomPhase.Race || Race == null) return; var live = Night!.Live!; string course = Config!.Course.Id; var mode = Config.Mode; Night.FinishRace(rows); State.Races++;
        var notes = live.Changes.Where(c => c.What is PartyEvent.Payback or PartyEvent.Reflected or PartyEvent.Covered && Find(Night.Seats, Night.IdOf(c.By)) >= 0).TakeLast(3).Select(c => c.Text.Length > 200 ? c.Text[..200] : c.Text);
        State.Last = new() { Course = course, Mode = mode, Rows = rows, Bonus = live.AllBonusPoints(), Notes = [.. notes] }; State.Duel = null; Close(); if (State.Rules.InTurn) State.Rules.Course = SeasonPlan.CourseIds[(Array.IndexOf(SeasonPlan.CourseIds, course) + 1) % SeasonPlan.CourseIds.Length]; Enter(RoomPhase.Results, 45);
    }
    /// <summary>winner is a craft of the duel, 0 or 1, or -1 for a dead heat.</summary>
    public void FinishDuel(int winner)
    {
        if (State.Phase != RoomPhase.Duel || Night?.Duel is not { } d) return; string? w = winner < 0 ? null : winner == 0 ? d.Owed : d.Debtor; State.Duel = new() { Winner = w, Loser = w == null ? null : w == d.Owed ? d.Debtor : d.Owed }; Close(); Enter(RoomPhase.Spoils, 20); if (w == null || !Here(w)) Settle(null);
    }
    void Settle(string? part)
    {
        var r = State.Duel!; r.Right = [.. Night!.Seats.Where(s => r.Winner != null && Night.CanBet(s.Id) && Night.BetOf(s.Id) == r.Winner).Select(s => s.Name)]; r.Part = Night.FinishDuel(r.Winner, part)?.Id; r.Settled = true; Enter(RoomPhase.Spoils, 20);
    }
    /// <summary>Gives the race up for everybody. Its marks and points are forgotten.</summary>
    public void GiveUp() { if (Race == null) return; if (State.Phase == RoomPhase.Duel) Night!.SkipDuel(); else Night!.RestartRace(); Close(); Enter(RoomPhase.Lobby, 0); }

    public override void Dispose() { foreach (var l in _lines.Values) { Refuse(l.Link.To, l.Who, Refusal.Closed); l.Link.Hang(); } _lines.Clear(); _door.Shut(); Net.Dispose(); }
}

public enum Standing : byte { Calling, In, Out }

/// <summary>A machine that has joined somebody else's room.</summary>
public sealed class GuestRoom : Room
{
    readonly IPEndPoint _at; readonly ushort _key; readonly Profile _me; readonly ulong _who, _try = Secret(); readonly double _began; readonly Stun? _stun; Link? _link; double _knocked = -9, _sent = -1, _now; bool _started; readonly double _patience;
    public override bool Hosting => false; public Standing Standing { get; private set; } public Refusal Why { get; private set; } public string HostVersion { get; private set; } = "";
    public GuestRace? Race { get; private set; }
    public double Trip => _link?.Trip ?? .1;
    /// <summary>Seconds since the host was last heard.</summary>
    public double Quiet => _link == null ? 0 : _now - _link.Heard;
    /// <summary>What to read out to the host if their router does not let us in. Null while it is not needed or not known.</summary>
    public string? MyCode => Standing == Standing.Calling && _now - _began > 4 && _stun is { Shifting: false, Outside: { } o } ? new JoinCode(o.Address, o.Port, 0).ToString() : null;
    /// <summary>Our own router uses a new port for everyone, so reading out a code would not help.</summary>
    public bool Hopeless => Standing == Standing.Calling && _now - _began > 7 && _stun is { } s && (s.Shifting || s.Failed);

    /// <summary>who stands for this machine for as long as the game runs, so that the host knows it again when it comes back.</summary>
    public GuestRoom(IDatagrams net, string game, IPEndPoint host, ushort key, Profile me, double now, ulong who = 0, IEnumerable<IPEndPoint>? servers = null) : base(net, game)
    {
        _who = who != 0 ? who : Secret(); _at = host; _key = key; _me = me; _began = _now = now; bool near = UdpDatagrams.Near(host.Address); _patience = near ? 10 : 120; if (!near) { _stun = new(net); _stun.Begin(now, servers); }
    }
    public override void Update(double now)
    {
        _now = now; for (int n; (n = Net.Receive(Buf, out var from)) >= 0;) Take(Buf.AsSpan(0, n), from); if (Standing == Standing.Out) return;
        if (_link == null)
        {
            _stun?.Update(now); if (now - _began > _patience) { Standing = Standing.Out; Version++; return; }
            if (now - _knocked > .4) { _knocked = now; Wire.Start(W, Packet.Knock); string g = Game, name = _me.Name, pilot = _me.Pilot, paint = _me.Paint; ushort k = _key; ulong who = _who, attempt = _try; Wire.Text(W, ref g); W.H(ref k); W.L(ref who); W.L(ref attempt); Wire.Text(W, ref name); Wire.Text(W, ref pilot); Wire.Text(W, ref paint); if (W.Length < KnockSize) W.Put(new byte[KnockSize - W.Length]); Net.Send(W.Bytes, _at); }
            return;
        }
        while (_link.Letters.TryDequeue(out var l)) Read(l); while (_link.Flashes.TryDequeue(out var f)) { _started = true; Race?.Take(f); }
        // While the host builds the world it says nothing.
        bool loading = State.Phase is RoomPhase.Race or RoomPhase.Duel && !_started; if (_link.Broken || now - _link.Heard > (loading ? SilenceLoading : Silence)) { Standing = Standing.Out; Version++; return; } _link.Pump(now);
    }
    void Take(ReadOnlySpan<byte> d, IPEndPoint from)
    {
        if (_stun?.Take(d) == true || !Wire.Open(R, d, out var kind)) return; ulong id = 0;
        switch (kind)
        {
            case Packet.Welcome: { ulong t = 0; R.L(ref id); R.L(ref t); if (R.Bad || id != _try || _link != null) return; _link = new(Net, from, t, _now); _link.Pump(_now); break; }
            case Packet.Refuse: { byte b = 0; string g = ""; R.L(ref id); R.Y(ref b); Wire.Text(R, ref g); if (R.Bad || id != _who || Standing == Standing.Out) return; Why = Enum.IsDefined((Refusal)b) ? (Refusal)b : Refusal.Closed; HostVersion = g; Standing = Standing.Out; Version++; break; }
            case Packet.Data: _link?.Take(d, from, _now); break;
            case Packet.Bye: R.L(ref id); if (!R.Bad && _link != null && id == _link.Token && Standing != Standing.Out) { if (Why == Refusal.None) Why = Refusal.Closed; Standing = Standing.Out; Version++; } break;
        }
    }
    void Read(byte[] letter)
    {
        if (Me < 0) { if (letter.Length == 1) Me = letter[0]; return; } var s = RoomState.Unpack(letter, out var night, out var race); if (s == null || s.People.TrueForAll(p => p.Id != Me)) return;
        State = s; Night = night; Standing = Standing.In; _until = s.Left > 0 ? _now + s.Left : 0; Version++;
        if (s.Ticket == null || race == null) { Race = null; Config = null; } else if (_race != s.Ticket.Id || Race == null) { _race = s.Ticket.Id; Config = race; _started = false; Race = new(race, s.Ticket.Id, Seat); }
        // Live grudges belong to one night object. The running race keeps the one it started with.
        if (Race != null && s.Phase == RoomPhase.Race) { if (_racing == null || _racingId != _race) { night!.OpenRace(race!); _racing = night; _racingId = _race; } Night = _racing; } else _racing = null;
    }
    int _race = -1, _racingId = -1; PartySession? _racing;
    /// <summary>Call once per frame after the race has moved on.</summary>
    public void SendRace(double now) { if (Race == null || _link == null || Standing != Standing.In || now - _sent < .0155) return; _sent = now; _link.Flash(Race.ForHost(), now); }
    public override void Ask(string what, string text = "", bool on = false) => _link?.Post(new Wish { Page = State.Phase, Do = what, Text = text, On = on }.Pack());
    public void Leave() { _link?.Hang(); Standing = Standing.Out; }
    public override void Dispose() { if (Standing == Standing.In) Leave(); Net.Dispose(); }
}
