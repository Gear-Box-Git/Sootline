using System.Net;
namespace Sootline.Net;

/// <summary>Shut: nobody outside can come in. Open: the router lets everyone in. Ajar: it may, or the host has to let friends in by their own code.</summary>
public enum Door : byte { Shut, Looking, Open, Ajar, Failed }

/// <summary>
/// Makes a hosted game reachable from the internet and works out the code for it. First it asks the router to open the port. If the router will not, it asks
/// a public server which address the internet sees; many routers let a friend in once both sides have written to each other.
/// </summary>
public sealed class Doorway(IDatagrams net, ushort key)
{
    Task<IPEndPoint?>? _router; readonly Stun _stun = new(net); double _seen = -1; bool _done;
    public Door Door { get; private set; } public JoinCode? Code { get; private set; }
    /// <summary>This router gives every partner another port, so friends can only come in if it opens one by itself.</summary>
    public bool Shifting => _stun.Shifting;
    /// <summary>router ends with the outside address once the router has opened our port, or with null if it will not.</summary>
    public void Open(double now, Task<IPEndPoint?> router, IEnumerable<IPEndPoint>? servers = null) { if (Door is Door.Looking or Door.Open or Door.Ajar) return; Door = Door.Looking; _done = false; _seen = -1; _router = router; _stun.Begin(now, servers); }
    public void Update(double now)
    {
        if (Door == Door.Ajar || Door == Door.Looking) _stun.Update(now); if (_done || Door != Door.Looking) return; if (_stun.Outside != null && _seen < 0) _seen = now;
        // The second server gets a moment to answer too: only two answers can show a shifting router.
        if (!_router!.IsCompleted || !_stun.Failed && (_seen < 0 || now - _seen < .8)) return; _done = true; var at = _router.IsCompletedSuccessfully ? _router.Result : null; var seen = _stun.Outside;
        // Behind a second router, the first one opens its port to nowhere. Then the two addresses differ.
        if (at != null && !UdpDatagrams.Near(at.Address) && (seen == null || seen.Address.Equals(at.Address))) { Code = new(at.Address, at.Port, key); Door = Door.Open; }
        else if (seen != null && !_stun.Shifting) { Code = new(seen.Address, seen.Port, key); Door = Door.Ajar; } else Door = Door.Failed;
    }
    internal bool Take(ReadOnlySpan<byte> d) => _stun.Take(d);
    public void Shut() { Door = Door.Shut; Code = null; }
}
