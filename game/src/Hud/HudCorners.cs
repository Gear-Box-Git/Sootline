using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Place, lap, bars, load and speed. Each block redraws only when its own values change.</summary>
public partial class HudCorners : Control
{
    /// <summary>A layer with its own draw list and a key that says when it is stale.</summary>
    sealed partial class Block(Action<Block> paint) : Control
    {
        readonly Action<Block> _paint = paint; long _key = long.MinValue;
        public void Key(long k) { if (k == _key) return; _key = k; QueueRedraw(); }
        public override void _Draw() => _paint(this);
    }
    readonly Hud _h; readonly Block _place, _lap, _bars, _load, _speed, _tab;
    int _lastPlace; float _pulse, _t, _loadedAge = 9; bool _rose;
    static readonly string[] Of = [.. Enumerable.Range(0, 17).Select(i => "/" + i)], Num = [.. Enumerable.Range(0, 17).Select(i => i.ToString())];
    static readonly string[] OutIn = [.. Enumerable.Range(0, 17).Select(i => "Out in " + Ui.Ordinal(i))];
    static readonly string[] Swell = ["Swell: calm", "Swell: building", "Swell: heavy"];
    string _lapText = ""; int _lapKey = -1;

    public HudCorners(Hud h)
    {
        _h = h; SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; _lastPlace = h.Me.Place;
        Block Add(Action<Block> p) { var b = new Block(p) { MouseFilter = MouseFilterEnum.Ignore }; b.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(b); return b; }
        Add(DrawShade); _tab = Add(DrawTab); _place = Add(DrawPlace); _lap = Add(DrawLap); _bars = Add(DrawBars); _load = Add(DrawLoad); _speed = Add(DrawSpeed);
    }
    public void Refresh() { _lapKey = -1; foreach (var b in (Block[])[GetChild<Block>(0), _tab, _place, _lap, _bars, _load, _speed]) b.QueueRedraw(); }
    /// <summary>Forgets the last place and shot, so a jump in time shows no change.</summary>
    public void Settle() { _lastPlace = _h.Me.Place; _pulse = 0; _loadedAge = 9; }
    public void Loaded() => _loadedAge = 0;

    /// <summary>Swell shown by the developer demo; -1 reads the water.</summary>
    internal int DemoSwell = -1;
    int SwellLevel => DemoSwell >= 0 ? DemoSwell : _h.Sim.Water is { } w && WetSoon ? w.SwellLevel : -1;
    /// <summary>Water under the craft or a few seconds ahead. Inland the state of the sea is noise.</summary>
    bool WetSoon { get { var me = _h.Me; var r = _h.Sim.Course.Routes[me.RouteId]; for (float d = 0; d <= 480; d += 80) if (r.At(me.S + d).Kind == SurfaceKind.Water) return true; return false; } }
    /// <summary>Craft still in the running, so that the place in a knockout race is told against those who are left.</summary>
    int Left { get { int n = 0; foreach (var c in _h.Sim.Craft) if (!c.Out) n++; return n; } }
    float TankOf(float v, float cap) => Mathf.Round(Mathf.Clamp(v / cap, 0, 1) * 48) / 4;
    bool HullLow => !_h.Me.Salvage && _h.Me.Hull <= Tuning.HitDamage + .01f && _h.Me.Active;
    bool Blink(float rate) => Settings.ReducedFlash || _t * rate % 1 < .62f;

    public void Present(float dt)
    {
        var me = _h.Me; _t += dt;
        if (me.Place != _lastPlace) { _rose = me.Place < _lastPlace; _lastPlace = me.Place; if (_h.Sim.Started) _pulse = 1; }
        _pulse = Mathf.MoveToward(_pulse, 0, dt / 1.3f); _loadedAge += dt;
        _place.Key(me.Place * 1000 + (int)(_pulse * 90) + (_rose ? 500 : 0) + Left * 100000 + (me.Salvage ? 10000000 : 0));
        bool over = me.Finished || me.State == CraftState.Eliminated;
        float clock = me.Finished ? me.FinishTime : _h.Sim.Clock;
        _lap.Key(Math.Max(0, (long)(clock * 10)) * 100 + LapNumber());
        _bars.Key(((long)(TankOf(me.ShieldTank, me.ShieldCapacity) * 4) << 40) + ((long)(TankOf(me.TurboTank, me.TurboCapacity) * 4) << 32) + ((long)(me.Hull * 4) << 12) + ((SwellLevel + 1) << 6) + (me.ShieldLocked ? 1 : 0) + (me.TurboOn ? 2 : 0) + (HullLow && Blink(2.2f) ? 4 : 0) + (me.ShieldUp ? 8 : 0) + (me.Salvage ? 16 : 0));
        long shots = 0; for (int i = 0; i < me.ShotCount; i++) shots = shots * 4 + (int)me.Shot(i) + 1;
        _load.Key((me.Salvage ? 1L << 40 : 0) + shots * 100000 + (long)(SlamFill * 24) * 1000 + (int)(Mathf.Min(_loadedAge, 1.6f) * 30));
        _speed.Key((int)(Math.Abs(me.ForwardSpeed) * Tuning.DialKmh));
        _bars.Visible = _load.Visible = _speed.Visible = !over; _place.Visible = _lap.Visible = !me.Finished;
    }
    int LapNumber() => _h.Sim.Course.Main.Closed ? Math.Clamp(_h.Me.Salvage ? _h.Sim.LeaderLap : _h.Me.Lap, 1, _h.Sim.Laps) : Math.Clamp(_h.Me.Quarter + 1, 1, 4);
    float SlamFill => 1 - Mathf.Clamp(_h.Me.SlamCd / ((_h.Me.Salvage ? Tuning.SalvageSlam : Tuning.SlamCooldown) / _h.Me.Stats.Slam), 0, 1);

    // ---------------------------------------------------------------- blocks
    static GradientTexture2D? _soft;
    /// <summary>Smoke in the corners. Bone figures stay readable on pale sky, white spray and lamp light. Drawn once.</summary>
    void DrawShade(Block b)
    {
        _soft ??= new GradientTexture2D { Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(.5f, .5f), FillTo = new(1, .5f), Gradient = new Gradient { Offsets = [0, .35f, .7f, 1], Colors = [new(.05f, .043f, .036f, .62f), new(.05f, .043f, .036f, .46f), new(.05f, .043f, .036f, .13f), new(.05f, .043f, .036f, 0)] } };
        var m = _h.M; var z = _h.Size; float k = 1 + (Settings.TextScale - 1) * .5f; void At(float x, float y, float w, float h) => b.DrawTextureRect(_soft, new(x - w * k, y - h * k, w * k * 2, h * k * 2), false);
        if (!_h.Compact) At(0, 0, m.Place * 3.2f, m.Place * 2.3f); At(z.X, 0, m.Lap * 11, m.Lap * 5); At(0, z.Y, m.Pitch * 25, m.Row * 6.5f + (_h.Compact ? m.Place : 0)); At(z.X, z.Y, m.Speed * 5, m.Speed * 2.7f);
    }
    float TabH => _h.Tab ? Ui.Px(_h.M.Tag) * 1.6f : 0;
    void DrawTab(Block b)
    {
        if (!_h.Tab || _h.Me.Player < 0 && !_h.Watching) return;
        // Flush to the corner of the pane, so it reads as part of the frame.
        int size = Ui.Px(_h.M.Tag); var c = Ui.PlayerColour(_h.Me.Player); string s = _h.Watching ? $"Watching {_h.Names[_h.Me.Index]}" : _h.Names[_h.Me.Index];
        var r = new Rect2(0, 0, Ui.Width(Ui.Text, s, size) + size * 1.2f, TabH);
        b.DrawRect(r, c); Ui.WriteMid(b, Ui.Text, s, r.GetCenter(), size, Ui.On(c), 0);
    }
    void DrawPlace(Block b)
    {
        int n = _h.Sim.Craft.Length; if (n < 2) return;
        var m = _h.M; var s = _h.Safe; int size = Ui.PxBig(m.Place), small = Ui.PxBig(m.Of);
        float cap = Ui.Cap(Ui.Stencil, size), y = _h.Compact ? s.End.Y : (_h.Tab && !_h.Compact ? TabH + m.Margin * .7f : s.Position.Y - 6) + cap;
        if (_h.Me.Salvage)
        {
            // No place to fight for any more: say what you are, and where you ended.
            int text = Ui.Px(m.Label); float up = _h.Compact ? y - text * 1.25f : s.Position.Y + (_h.Tab && !_h.Compact ? TabH + m.Margin * .2f : 0) + Ui.Cap(Ui.Stencil, small) * 1.1f;
            Ui.Write(b, Ui.Stencil, "Salvage", new(s.Position.X, up), small, Ui.Amber); Ui.Write(b, Ui.Text, OutIn[_h.Me.Place], new(s.Position.X, up + text * 1.2f), text, Ui.Bone); return;
        }
        string p = Num[_h.Me.Place]; float w = Ui.Width(Ui.Stencil, p, size), e = _pulse > .7f ? (_pulse - .7f) / .3f : 0;
        // The figure kicks once on a change and an arrow says which way; the arrow lingers after the kick.
        var pivot = new Vector2(s.Position.X, y);
        if (e > 0 && !Settings.ReducedFlash) b.DrawSetTransform(pivot, 0, Vector2.One * (1 + .22f * e * e));
        else b.DrawSetTransform(pivot);
        var c = _pulse > .25f ? _rose ? Ui.Ally : Ui.RedText : Ui.Bone;
        Ui.Write(b, Ui.Stencil, p, new(-size * .04f, 0), size, c.Lerp(Ui.Bone, _pulse > 0 ? 1 - Mathf.Clamp(_pulse * 1.6f - .3f, 0, 1) : 1));
        b.DrawSetTransform(Vector2.Zero);
        Ui.Write(b, Ui.Stencil, Of[Math.Max(_h.Me.Place, Left)], pivot + new Vector2(w - size * .03f, 0), small, Ui.Bone);
        if (_pulse > 0) Ui.Icon(b, _rose ? UiIcon.Up : UiIcon.Down, pivot + new Vector2(w + small * .55f, -cap + small * .34f - (_rose ? 1 : -1) * _pulse * 5), small * .55f, (_rose ? Ui.Ally : Ui.RedText) with { A = Mathf.Min(1, _pulse * 3) });
    }
    void DrawLap(Block b)
    {
        var s = _h.Safe; int size = Ui.Px(_h.M.Lap); float y = s.Position.Y + Ui.Cap(Ui.Text, size) * (_h.Compact ? .8f : 1); int lap = LapNumber();
        if (_lapKey != lap) { _lapKey = lap; bool closed = _h.Sim.Course.Main.Closed; int of = closed ? _h.Sim.Laps : 4; _lapText = _h.Sim.Config.Mode == RaceMode.Practice ? $"Lap {lap}" : _h.Compact ? $"{(closed ? "Lap" : "Leg")} {lap}/{of}" : $"{(closed ? "Lap" : "Leg")} {lap} of {of}"; }
        Ui.Write(b, Ui.Text, _lapText, new(s.End.X - Ui.Width(Ui.Text, _lapText, size), y), size, Ui.Bone);
        Span<char> buf = stackalloc char[16]; var me = _h.Me;
        Ui.Figures(b, Ui.Text, Ui.Clock(buf, me.Finished ? me.FinishTime : _h.Sim.Clock), new(s.End.X, y + size * 1.32f), 1, size, Ui.Bone);
        if (_h.ShowsBest)
        {
            int sm = Ui.Px(_h.M.Lap * .8f); float w = Ui.Figures(b, Ui.Text, Ui.Clock(buf, me.BestLap, 2), new(s.End.X, y + size * 2.55f), 1, sm, Ui.Lamp);
            Ui.Write(b, Ui.Text, "Best", new(s.End.X - w - sm * .4f - Ui.Width(Ui.Text, "Best", sm), y + size * 2.55f), sm, Ui.Ash);
        }
    }
    void DrawBars(Block b)
    {
        var m = _h.M; var s = _h.Safe; var me = _h.Me; int size = Ui.Px(m.Label);
        bool icons = _h.Compact; float row = Mathf.Max(m.Row, icons ? 0 : size * 1.3f), cap = Ui.Cap(Ui.Text, size);
        float lx = s.Position.X, px = lx + (icons ? m.PipH * 1.9f : Ui.Width(Ui.Text, "Shield", size) + size * .95f);
        // Compact panes stand the bars on top of the place figure.
        float yT = s.End.Y - m.PipH - (icons ? Ui.Cap(Ui.Stencil, Ui.PxBig(m.Place)) + 18 : 0), yS = yT - row, yH = yS - row * .92f;
        float shield = TankOf(me.ShieldTank, me.ShieldCapacity), turbo = TankOf(me.TurboTank, me.TurboCapacity);
        void Name(string t, UiIcon i, float y, Color c)
        {
            if (icons) { var at = new Vector2(lx + m.PipH * .75f, y + m.PipH * .5f); b.DrawCircle(at, m.PipH * .95f, new Color(.05f, .04f, .03f, .42f), true, -1, true); Ui.Icon(b, i, at, m.PipH * 1.25f, c); }
            else Ui.Write(b, Ui.Text, t, new(lx, y + m.PipH * .5f + cap * .5f), size, c);
        }
        bool locked = me.ShieldLocked || shield < Tuning.ShieldMinRaise / Tuning.ShieldTank * 12;
        Name("Shield", UiIcon.Shield, yS, locked ? Ui.RedText : Ui.Bone); Ui.Pips(b, new(px, yS), 12, shield, m.Pitch, m.PipH, locked ? Ui.Ash : me.ShieldUp ? Ui.White : Ui.Bone);
        Name("Turbo", UiIcon.Turbo, yT, turbo <= 0 ? Ui.RedText : Ui.Bone); Ui.Pips(b, new(px, yT), 12, turbo, m.Pitch, m.PipH, me.TurboOn ? Ui.RedText : Ui.Red, Settings.ColourSafe);

        // Hull: one segment per hit left, thinner than the tanks because it is not something you spend.
        int hits = Math.Max(1, Mathf.RoundToInt(me.HullCapacity / Tuning.HitDamage)); float pitch = m.Pitch * 12 / hits, hh = Mathf.Max(6, m.PipH * .36f), left = Mathf.Max(0, me.Hull / Tuning.HitDamage); bool low = HullLow, lit = !low || Blink(2.2f);
        float hy = yH + (m.PipH - hh) * .5f, sl = hh * .32f, gap = m.Pitch * .16f;
        if (me.Salvage) hits = 0; else Ui.Slant(b, px - 3, hy - 3, pitch * hits - gap + 5, hh + 6, sl, new Color(.05f, .04f, .03f, .3f)); // nothing can wreck it
        for (int i = 0; i < hits; i++)
        {
            Ui.Slant(b, px + i * pitch, hy, pitch - gap, hh, sl, Ui.Track);
            float v = Mathf.Clamp(left - i, 0, 1); if (v > 0) Ui.Slant(b, px + i * pitch, hy, (pitch - gap) * v, hh, sl, low ? Ui.RedText with { A = lit ? 1 : .35f } : Ui.Bone with { A = .82f });
        }
        if (me.Salvage) { }
        else if (low) { float ih = m.PipH * (icons ? 1.3f : 1.25f); Ui.Icon(b, UiIcon.Alert, new(lx + ih * .55f, yH + m.PipH * .5f), ih, Ui.RedText); if (!icons) Ui.Write(b, Ui.Text, "Hull", new(lx + ih * 1.35f, yH + m.PipH * .5f + cap * .45f), (int)(size * .9f), Ui.RedText); }
        else Name("Hull", UiIcon.Hull, yH, Ui.Bone with { A = .82f });

        if (SwellLevel >= 0)
        {
            int lvl = SwellLevel; float y = yH - row;
            Ui.Write(b, Ui.Text, Swell[lvl], new(lx, y + m.PipH * .5f + cap * .5f), size, lvl == 2 ? Ui.Lamp : Ui.Bone);
        }
    }
    void DrawLoad(Block b)
    {
        if (!_h.Sim.Config.Weapons) return;
        var m = _h.M; var s = _h.Safe; var me = _h.Me; float w = m.Slot, h = w * .66f, sl = h * .32f, gap = w * .13f;
        float y = s.End.Y - Ui.Cap(Ui.Stencil, Ui.PxBig(m.Speed)) - h - (_h.Compact ? 14 : 22), x = s.End.X - sl - w;
        void Slot(float at, UiIcon? icon, Color? fill, Color ink, float part = 1)
        {
            Ui.Slant(b, at, y, w, h, sl, Ui.Track);
            if (fill is { } f && part > 0) Ui.Slant(b, at, y, w * part, h, sl, f);
            if (icon is { } i) Ui.Icon(b, i, new(at + (w + sl) * .5f, y + h * .5f), h * .62f, ink);
        }
        // Slam sits apart, against the edge: it is always yours, shots come and go.
        bool ready = SlamFill >= 1; Slot(x, UiIcon.Slam, ready ? Ui.Amber : Ui.Ash with { A = .45f }, ready ? Ui.Ink : Ui.Bone with { A = .8f }, SlamFill); x -= w + gap * 2.6f;
        if (me.Salvage) return; // no rockets for those who are out
        for (int i = Tuning.MaxShots - 1; i >= 0; i--, x -= w + gap)
        {
            if (i >= me.ShotCount) { Slot(x, null, null, default); continue; }
            var k = me.Shot(i) == PadKind.Hound ? UiIcon.Hound : UiIcon.Slug;
            // The next shot is a solid plate; the rest wait as outlines on dark.
            if (i == 0) Slot(x, k, Ui.Bone, Ui.Ink); else Slot(x, k, null, Ui.Bone);
        }
        if (_loadedAge < 1.6f && me.ShotCount > 0)
        {
            string n = me.Shot(me.ShotCount - 1) == PadKind.Hound ? "Hound" : "Slug"; int size = Ui.Px(m.Label); float a = Mathf.Clamp((1.6f - _loadedAge) * 4, 0, 1);
            Ui.Write(b, Ui.Text, n, new(x + w - Ui.Width(Ui.Text, n, size) - gap, y + h * .5f + Ui.Cap(Ui.Text, size) * .5f), size, Ui.Bone with { A = a });
        }
    }
    void DrawSpeed(Block b)
    {
        var m = _h.M; var s = _h.Safe; int size = Ui.PxBig(m.Speed), sm = Ui.PxBig(m.Kmh); int v = (int)(Math.Abs(_h.Me.ForwardSpeed) * Tuning.DialKmh);
        float w = Ui.Width(Ui.Stencil, "km/h", sm); Ui.Write(b, Ui.Stencil, "km/h", new(s.End.X - w, s.End.Y), sm, Ui.Bone);
        Span<char> buf = stackalloc char[8]; int n = 0;
        if (v >= 1000) { (v / 1000).TryFormat(buf, out n); buf[n++] = ','; buf[n++] = (char)('0' + v / 100 % 10); buf[n++] = (char)('0' + v / 10 % 10); buf[n++] = (char)('0' + v % 10); } else v.TryFormat(buf, out n);
        Ui.Figures(b, Ui.Stencil, buf[..n], new(s.End.X - w - sm * .28f, s.End.Y), 1, size, Ui.Bone);
    }
}
