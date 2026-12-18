using Godot;
using System.Collections.Generic;
using static System.MathF;

sealed class SpiritTowers
{
    readonly Node3D root;
    readonly ArrayMesh stand, soul;
    readonly Dictionary<Mob, (Node3D body, MeshInstance3D fire)> live = new();

    public SpiritTowers(Node3D parent)
    {
        root = parent;
        const int dark = 0x1b3038, bronze = 0xc99247, green = 0x4deeca;
        var m = new Shapes();
        m.Tube(0, .015f, 0, .98f, .98f, .073f, 0x14242d, 8);
        m.Tube(0, .07f, 0, .86f, .74f, .32f, 0x3c5360, 8);
        m.Tube(0, .39f, 0, .73f, .45f, .22f, bronze, 8);
        m.Tube(0, .57f, 0, .47f, .33f, .61f, dark, 8);
        m.Tube(0, .89f, 0, .44f, .47f, .09f, green, 8);
        m.Tube(0, 1.12f, 0, .41f, .81f, .24f, bronze, 8);
        m.Tube(0, 1.34f, 0, .81f, .76f, .11f, dark, 8);
        m.Tube(0, 2.51f, 0, .93f, .86f, .093f, bronze, 8);
        m.Tube(0, 2.57f, 0, .92f, .21f, .36f, 0x235063, 8);
        m.Tube(0, 2.89f, 0, .22f, .12f, .18f, bronze, 8);
        m.Gem(0, 3.15f, 0, .12f, .208f, 1, green);
        for (int i = 0; i < 8; i++)
        {
            Vector3 u = new(Cos(i * PI / 4), 0, Sin(i * PI / 4));
            Vector3 end = u * 1.03f + Vector3.Up * 2.71f;
            m.Rod(u * .71f + Vector3.Up * 1.43f, u * .7f + Vector3.Up * 2.53f, .056f, .052f, dark, 5);
            m.Rod(Vector3.Up * 2.99f, end, .031f, .044f, bronze);
            if (i % 2 != 0) continue;
            var chime = end - Vector3.Up * .4f;
            m.Rod(end, chime, .022f, .022f, bronze);
            m.Gem(chime.X, chime.Y, chime.Z, .086f, .138f, 1, 0xffc659);
        }
        stand = m.Bake();
        m = new();
        m.Gem(0, 0, 0, .54f, .58f, 1, 0x20bd9e, 8);
        m.Tube(0, -.26f, 0, .546f, .54f, .52f, 0x7dffcf, 8);
        for (int j = 0; j < 4; j++)
        {
            float a = j * PI / 2;
            m.Box(.527f * Cos(a), 0, .527f * Sin(a), .052f, .44f, .135f, 0xf5ffb8, a);
        }
        soul = m.Bake();
    }

    public void Clear()
    {
        foreach (var v in live.Values) v.body.QueueFree();
        live.Clear();
    }
    public static float HeightScale(Mob lamp, Vector2 hero)
    {
        var gap = lamp.Pos - hero;
        float occludes = (1 - Mathf.SmoothStep(.7f, 1.36f, Abs(gap.X))) *
            Mathf.SmoothStep(-.16f, .58f, gap.Y) * (1 - Mathf.SmoothStep(3.12f, 4.1f, gap.Y));
        return 1 - .58f * occludes;
    }

    public void Draw(Battle b)
    {
        foreach (var lamp in b.Foes)
        {
            if (!lamp.Lamp || live.ContainsKey(lamp)) continue;
            var body = Shapes.Attach(root, stand, Figure.W(lamp.Pos));
            live[lamp] = (body, Shapes.Attach(body, soul, Vector3.Up * 1.96f));
        }
        foreach (var (lamp, v) in live)
        {
            if (!lamp.Alive) { v.body.QueueFree(); live.Remove(lamp); continue; }
            float clock = (float)b.WorldClock;
            float size = .91f + .064f * Sin(clock * 5 + lamp.Id) + lamp.Shock;
            v.body.Scale = new(1, HeightScale(lamp, b.Player.Pos) - lamp.Shock * .54f, 1);
            v.fire.Rotation = new(0, clock + lamp.Id, 0);
            v.fire.Scale = Vector3.One * size;
        }
    }
}
