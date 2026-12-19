using Godot;
using System;
using System.Collections.Generic;
using static System.Math;

// The orthographic view needs one shadow frustum. Local lanterns share a
// baked world-space irradiance map, including for fighters walking under them.
static class StreetLight
{
    public static readonly ShaderMaterial Paint = CreatePaint();
    const int Pixels = 256;
    const float Density = 4;
    const string Root = "res://Art/Market/";

    static Texture2D LoadMap(string name)
    {
        // The local .NET player also runs after a clean checkout without an
        // editor import. Exported builds use Godot's remapped textures.
        string path = Root + name + ".png";
        // An editor run normally keeps the raw-file fallback so a fresh
        // checkout works before its first import. Once Godot has imported the
        // texture, load the imported resource instead: mixing a sibling .import
        // with Image.LoadFromFile logs an "will not work on export" warning.
        if (ArtSource.Imported || ResourceLoader.Exists(path))
        {
            var imported = GD.Load<Texture2D>(path);
            if (imported != null) return imported;
        }
        using var source = Image.LoadFromFile(path);
        source.GenerateMipmaps();
        return ImageTexture.CreateFromImage(source);
    }

    static ShaderMaterial CreatePaint()
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>(Root + "LanternNight.gdshader") };
        paint.SetShaderParameter("slate", LoadMap("Slate"));
        paint.SetShaderParameter("shops", LoadMap("Shops"));
        paint.SetShaderParameter("inlays", LoadMap("Inlays"));
        return paint;
    }

    public static void Install(Node3D root)
    {
        var sun = new DirectionalLight3D
        {
            Name = "Moonlight",
            ShadowEnabled = true,
            ShadowBias = .112f,
            ShadowNormalBias = 1.1f,
            ShadowBlur = 1.15f,
            DirectionalShadowMaxDistance = 48,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal
        };
        root.AddChild(sun);
        sun.LookAtFromPosition(new Vector3(7.1f, 15, -8.8f), Vector3.Zero, Vector3.Up);
    }

    public static ImageTexture Bake(IReadOnlyList<Vector3> lamps)
    {
        var map = new byte[Pixels * Pixels];
        foreach (var lamp in lamps)
        {
            if (lamp.Y < 0) continue;
            float u = lamp.X * Density + Pixels / 2f, v = lamp.Z * Density + Pixels / 2f;
            float radius = Math.Clamp(2.6f + lamp.Y * .64f, 2.8f, 4.32f) * Density;
            float strength = lamp.Y < 1 ? .94f : .41f;
            for (int y = Max(0, (int)(v - radius)); y <= Min(Pixels - 1, (int)(v + radius)); y++)
                for (int x = Max(0, (int)(u - radius)); x <= Min(Pixels - 1, (int)(u + radius)); x++)
                {
                    float du = x + .5f - u, dv = y + .5f - v;
                    float t = (du * du + dv * dv) / (radius * radius);
                    if (t >= 1) continue;
                    float power = strength * (1 - t) * (1 - t) / (1 + t * 4);
                    int index = y * Pixels + x;
                    // Overlapping lanterns in a row share a pool without
                    // turning the alley beneath into a strip of white.
                    map[index] = Max(map[index], (byte)(255 * power));
                }
        }
        using var image = Image.CreateFromData(Pixels, Pixels, false, Image.Format.R8, map);
        return ImageTexture.CreateFromImage(image);
    }
    public static void Switch(Site site, ImageTexture map)
    {
        Paint.SetShaderParameter("lamplight", map);
        Paint.SetShaderParameter("jade", site == Site.SpiritMarket);
    }
    public static void Crown(float phase) => Paint.SetShaderParameter("crown_heat", phase);
    public static void Tick(float clock) => Paint.SetShaderParameter("wind", clock);
    public static void Ember(Vector3 at, float power) =>
        Paint.SetShaderParameter("ember", new Vector4(at.X, at.Y, at.Z, power));
}
