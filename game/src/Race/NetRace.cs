using Sootline.Core;
using Sootline.Net;
namespace Sootline.Game;

/// <summary>What a race on screen has to know about the network. Null in RaceView means nobody else is involved.</summary>
public sealed class NetRace
{
    readonly int _id; bool _told;
    public Room Room { get; } public HostRace? Host { get; } public GuestRace? Guest { get; }
    /// <summary>Our player number, or -1 if we only watch.</summary>
    public int Seat { get; }
    public RaceSim Sim => Host?.Sim ?? Guest!.Shown;
    /// <summary>The menu is open or the window is in the background. The computer drives our craft meanwhile, because the others race on.</summary>
    public bool Menu, Away; public bool HandsOff => Menu || Away;
    /// <summary>What the player chose in the menu: true ends the race for everybody and keeps the room, false leaves the game.</summary>
    public bool StopOnly;
    public NetRace(Room room) { Room = room; _id = room.RaceId; Host = (room as HostRoom)?.Race; Guest = (room as GuestRoom)?.Race; if (Host == null && Guest == null) throw new InvalidOperationException("No race is waiting in this room."); Seat = Array.Exists(Sim.Craft, c => c.Player >= 0 && c.Player == room.Seat) ? room.Seat : -1; }
    /// <summary>The host has moved on to another page, or the line is dead.</summary>
    public bool Ended => Room.RaceId != _id || Room is GuestRoom { Standing: Standing.Out };
    /// <summary>Everyone is here and the lights may go on.</summary>
    public bool Go => Room is HostRoom h ? h.Go : Guest!.Started;
    public void Loaded() { if (_told) return; _told = true; Room.Ask("loaded", _id.ToString()); }
    /// <summary>Whom we are waiting for, in words.</summary>
    public string Missing()
    {
        var l = Room.State.People.Where(p => !p.Loaded && p.Id != Room.Me && Room.SeatOf(p) >= 0).Select(p => p.Name).ToList(); return l.Count switch { 0 => "Waiting for the others", 1 => $"Waiting for {l[0]}", 2 => $"Waiting for {l[0]} and {l[1]}", _ => $"Waiting for {l.Count} drivers" };
    }
    public void Send(double now) { if (Ended) return; if (Room is HostRoom h) h.SendRace(now); else ((GuestRoom)Room).SendRace(now); }
    public double Trip => (Room as GuestRoom)?.Trip ?? 0;
}
