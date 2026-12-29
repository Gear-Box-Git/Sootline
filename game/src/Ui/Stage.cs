using Godot;
namespace Sootline.Game;

/// <summary>A 3D scene that can stand behind the menus.</summary>
public interface IStageScene { Camera3D Camera { get; } void Tune(); }

/// <summary>
/// Draws one 3D scene behind the menus through the game's own lens (grade, vignette, grain), at the resolution the player chose.
/// Swapping scenes dips through black.
/// </summary>
public partial class Stage : CanvasLayer
{
    readonly SubViewport _v = new() { RenderTargetUpdateMode = SubViewport.UpdateMode.Always, OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa2X, ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa, HandleInputLocally = false };
    readonly TextureRect _r = new() { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = Control.MouseFilterEnum.Ignore }; readonly ColorRect _black = new() { Color = new("0d0c0a"), MouseFilter = Control.MouseFilterEnum.Ignore }; ShaderMaterial _lens = null!;
    Node3D? _scene; float _dip; Action? _swap;
    /// <summary>What is on stage, or about to be: a swap still fading is finished first, so nobody acts on the scene that is leaving.</summary>
    public Node3D? Scene { get { Flush(); return _scene; } }
    void Flush() { if (_swap is { } s) { _swap = null; s(); } }
    public override void _Ready()
    {
        Layer = 0; AddChild(_v); _r.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); _black.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); AddChild(_r); AddChild(_black); _r.Texture = _v.GetTexture(); _r.Material = _lens = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/world_lens.gdshader") }; _lens.SetShaderParameter("blur", 0f); Tune(); GetTree().Root.SizeChanged += Fit; Fit();
    }
    public override void _ExitTree() => GetTree().Root.SizeChanged -= Fit;
    void Fit() { var s = GetWindow().Size; float k = Settings.RenderScale * (Settings.Quality == 0 ? .8f : 1); _v.Size = new(Math.Max(64, s.X), Math.Max(64, s.Y)); _v.Scaling3DScale = k; }
    public void Tune() { _lens.SetShaderParameter("grain", Settings.FilmGrain ? .045f : 0f); _v.Msaa3D = Settings.Quality == 2 ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled; Fit(); (_scene as IStageScene)?.Tune(); }
    /// <summary>Puts a scene on stage. keep: the old one is only taken off, not freed, so it can come back at once. The yard is never freed.</summary>
    public void Show(Node3D scene, bool keep = false, bool cut = false)
    {
        Flush(); if (_scene == scene) return; void Do() { if (_scene != null) { _v.RemoveChild(_scene); if (!keep && _scene is not YardScene) _scene.QueueFree(); } _scene = scene; _v.AddChild(scene); (scene as IStageScene)!.Camera.Current = true; }
        if (cut || _scene == null) { Do(); _dip = 1; } else _swap = Do;
    }
    /// <summary>The scene takes no time while a race runs.</summary>
    public void Run(bool on) { Visible = on; _v.RenderTargetUpdateMode = on ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled; ProcessMode = on ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled; }
    public override void _Process(double delta)
    {
        float dt = Math.Min((float)delta, .05f); if (_swap != null) { _dip = Math.Min(1, _dip + dt * 5); if (_dip >= 1) Flush(); } else _dip = Math.Max(0, _dip - dt * 2.6f); _black.Modulate = new(1, 1, 1, _dip);
    }
}
