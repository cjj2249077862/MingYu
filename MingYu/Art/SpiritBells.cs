using Godot;
using static System.MathF;

// Spectral bells share their geometry, but never move the hand-held weapon.
// Radius and angle come from the simulation, including hit stop and pause.
sealed class SpiritBells
{
    readonly Node3D[] satellites = new Node3D[4];
    readonly Node3D sky;

    public SpiritBells(Node3D parent)
    {
        var bronze = Cast(false);
        for (int i = 0; i < satellites.Length; i++)
            satellites[i] = Shapes.Attach(parent, bronze);
        sky = Shapes.Attach(parent, Cast(true));
        Clear();
    }

    static ArrayMesh Cast(bool mountain)
    {
        int shell = mountain ? 0x9e3220 : 0x077067;
        int edge = mountain ? 0xffad30 : 0x58ffe5;
        int jewel = mountain ? 0xffda74 : 0xd0fff2;
        var m = new Shapes();
        m.Tube(0, -.52f, 0, .54f, .35f, .88f, shell, 12);
        m.Tube(0, -.57f, 0, .62f, .53f, .16f, 0x292331, 12);
        m.Tube(0, -.59f, 0, .62f, .62f, .072f, edge, 12, 1, 1.35f);
        m.Tube(0, -.39f, 0, .54f, .50f, .067f, 0xffb042, 12);
        m.Tube(0, .26f, 0, .418f, .38f, .1f, 0xffb042, 12);
        m.Tube(0, .36f, 0, .374f, .12f, .19f, shell, 12);
        m.Gem(0, .636f, 0, .14f, .21f, 1, jewel);
        m.Gem(0, -.64f, 0, .18f, .24f, 1, 0xffb73c);
        for (int i = 0; i < 6; i++)
        {
            float a = i * Tau / 6;
            Vector3 Rim(float angle, float h) => Figure.W(Vector2.FromAngle(a + angle) * (.453f - h * .21f), h);
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 mid = Rim(.43f * side, -.03f);
                m.Rod(Rim(0, .26f), mid, .031f, .026f, edge, 5, 1, 1.4f);
                m.Rod(mid, Rim(0, -.33f), .026f, .031f, edge, 5, 1, 1.4f);
            }
            m.Rod(Rim(0, -.144f), Rim(0, .114f), .07f, .028f, jewel, 5, 1, 1.3f);
        }
        return m.Bake();
    }

    public void Clear()
    {
        foreach (var node in satellites) node.Visible = false;
        sky.Visible = false;
    }

    public void Draw(Battle b)
    {
        var wheel = b.Orbit;
        for (int i = 0; i < satellites.Length; i++)
        {
            var node = satellites[i];
            node.Visible = i < wheel.Count;
            if (!node.Visible) continue;
            float a = wheel.Phase + i * Tau / wheel.Count;
            node.Position = Figure.W(wheel.Points[i], 1.01f + .134f * Sin(a * 2));
            node.Rotation = new(-.29f, -a, .54f + .084f * Sin(3 * a));
            node.Scale = Vector3.One * (.73f + wheel.Flash[i] * 1.16f + (wheel.Rush > 0 ? .074f : 0));
        }
        var slam = b.Mountain;
        sky.Visible = slam.Rank == 5 && slam.Age > .27f;
        if (!sky.Visible) return;
        float drop = Mathf.Clamp((slam.Age - .27f) / (MountainState.Landing - .27f), 0, 1);
        float grow = Mathf.SmoothStep(.0f, .37f, drop);
        float fade = 1 - Mathf.SmoothStep(MountainState.Landing + .06f, MountainState.Landing + .23f, slam.Age);
        float size = Max(.01f, 2.76f * grow * fade);
        sky.Scale = Vector3.One * size;
        sky.Position = Figure.W(slam.Site, .59f * size + 5.35f * (1 - drop * drop));
        sky.Rotation = new(0, drop * PI * .65f, 0);
    }
}
