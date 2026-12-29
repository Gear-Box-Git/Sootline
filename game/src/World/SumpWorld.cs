using Godot;
using Sootline.Core;
namespace Sootline.Game;

/// <summary>Everything seen on a water course: sky, sea and the drowned oil field. Visual only.</summary>
public static class SumpWorld
{
    /// <summary>Direction toward the sun. The shaders hold the same constant.</summary>
    public static readonly Vector3 Sun = new(.4461f, .1736f, -.8780f);
    public static Node3D Build(RaceSim sim)
    {
        var root = new Node3D { Name = "Sump" };
        root.AddChild(Air()); root.AddChild(SunLight());
        var water = new WaterView(sim); root.AddChild(water);
        return root;
    }
    static DirectionalLight3D SunLight() => new()
    {
        Basis = Basis.LookingAt(-Sun, Vector3.Up), LightColor = new(1f, .86f, .62f), LightEnergy = 1.7f, ShadowEnabled = true, DirectionalShadowMaxDistance = 260,
        DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, LightAngularDistance = 1.2f, ShadowBlur = 1.5f
    };
    static WorldEnvironment Air() => new()
    {
        Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water_sky.gdshader") }, ProcessMode = Sky.ProcessModeEnum.Quality, RadianceSize = Sky.RadianceSizeEnum.Size128 },
            AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 1.5f, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Aces, TonemapExposure = 1.35f, TonemapWhite = 6,
            GlowEnabled = true, GlowIntensity = .55f, GlowStrength = 1.05f, GlowBloom = .04f, GlowHdrThreshold = 1.1f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen,
            FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = .0011f, FogAerialPerspective = 1, FogSkyAffect = 0, FogLightColor = new("8b8c78"),
        }
    };
}
