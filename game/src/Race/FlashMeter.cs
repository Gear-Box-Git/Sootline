using Godot;
namespace Sootline.Game;

/// <summary>
/// Counts flashes the way broadcast and web guidelines do. A tile flashes when its relative luminance goes up and down again by a tenth or more
/// while the darker end is below .8. It is a large flash when a quarter of the tiles do it together. Three in a second is the limit.
/// </summary>
sealed class FlashMeter(float fps)
{
    const int W = 40, H = 22; const float Step = .1f, Share = .25f;
    readonly float[] _ext = new float[W * H]; readonly int[] _dir = new int[W * H]; readonly int[] _up = new int[W * H], _down = new int[W * H]; readonly List<int> _large = []; readonly List<float> _mean = []; int _n, _last; float _peakShare;
    public void Add(Image img)
    {
        img.Convert(Image.Format.Rgb8); while (img.GetWidth() >= W * 4) img.ShrinkX2(); img.Resize(W, H, Image.Interpolation.Bilinear); var d = img.GetData(); float sum = 0; int up = 0, down = 0, win = Math.Max(2, (int)(fps * .1f));
        for (int i = 0; i < W * H; i++)
        {
            static float L(byte b) { float c = b / 255f; return c <= .04045f ? c / 12.92f : MathF.Pow((c + .055f) / 1.055f, 2.4f); }
            float l = .2126f * L(d[i * 3]) + .7152f * L(d[i * 3 + 1]) + .0722f * L(d[i * 3 + 2]); sum += l; if (_n == 0) { _ext[i] = l; _up[i] = _down[i] = -999; continue; }
            // Follow the running extreme, and turn round once the way back is long enough.
            if (_dir[i] >= 0 && l > _ext[i] || _dir[i] <= 0 && l < _ext[i] && _dir[i] != 0) _ext[i] = l;
            if (_dir[i] <= 0 && l - _ext[i] >= Step && _ext[i] < .8f) { _dir[i] = 1; _ext[i] = l; _up[i] = _n; } else if (_dir[i] >= 0 && _ext[i] - l >= Step && l < .8f) { _dir[i] = -1; _ext[i] = l; _down[i] = _n; }
            if (_n - _up[i] < win) up++; if (_n - _down[i] < win) down++;
        }
        float u = up / (float)(W * H), v = down / (float)(W * H); _peakShare = MathF.Max(_peakShare, MathF.Max(u, v)); if (u >= Share && _last != 1) { _last = 1; _large.Add(_n); } else if (v >= Share && u < Share && _last == 1) _last = -1;
        _mean.Add(sum / (W * H)); _n++;
    }
    public string Report()
    {
        int worst = 0; for (int i = 0; i < _large.Count; i++) { int c = 0; for (int k = i; k < _large.Count && _large[k] - _large[i] < fps; k++) c++; worst = Math.Max(worst, c); }
        float jump = 0; int f = Math.Max(1, (int)(fps * .1f)); for (int i = f; i < _mean.Count; i++) jump = MathF.Max(jump, _mean[i] - _mean[i - f]);
        return $"{_n} frames, large flashes {_large.Count} at {string.Join(" ", _large.Select(i => $"{i / fps:0.00}"))} s, most in one second {worst}, widest at once {_peakShare:P0} of the picture, mean luminance {_mean.Min():0.000} to {_mean.Max():0.000}, fastest rise in 0.1 s {jump:0.000}";
    }
}
