using Godot;
using static System.MathF;

partial class Hud
{
    void ArtImpact(Notice n, float age, float fade)
    {
        switch (n.Kind)
        {
            case Effect.SoulPath: Thread(n, age, fade); break;
            case Effect.SoulRing:
            case Effect.SoulFall:
            case Effect.Choir: Chime(n, age, fade); break;
            case Effect.OrbitCut:
            case Effect.Tide: Turquoise(n, age, fade); break;
            case Effect.Quake:
            case Effect.Descent:
            case Effect.Vortex: Rockfall(n, age, fade); break;
        }
    }

    void Thread(Notice n, float age, float fade)
    {
        var a = P(n.At, 1.18f); var b = P(n.To, 1.18f);
        if (a.DistanceSquaredTo(b) < 25) return;
        var p = a;
        float reach = Clamp(age / .098f);
        float lift = Min(54, a.DistanceTo(b) * .36f);
        for (int j = 1; j <= 10; j++)
        {
            float t = reach * j / 10;
            var next = a.Lerp(b, t) + Vector2.Up * (4 * lift * t * (1 - t));
            DrawLine(p, next, C(0xbc67ff, .39f * fade), 7 * n.Radius, true);
            DrawLine(p, next, C(0xffebff, .97f * fade), 2.25f, true);
            p = next;
        }
        Diamond(p.X, p.Y, 9 * fade, n.Tint);
        Diamond(p.X, p.Y, 4 * fade, Cream);
    }

    void Chime(Notice n, float age, float fade)
    {
        bool chorus = n.Kind == Effect.Choir;
        bool host = n.Kind == Effect.SoulRing;
        float t = 1 - Pow(1 - Clamp(age / (chorus ? .42f : .235f)), 2);
        float radius = Max(.02f, n.Radius * t);
        float alpha = fade * (host || chorus ? 1 : .62f);
        int tint = n.Tint;
        var p = P(n.At, 1.36f + (1 - fade) * 1.18f);
        if (host)
        {
            for (int i = 0; i < 5; i++) Dot(p.X, p.Y, 20 + i * 10, 0xbb50ff, .102f * fade);
            float s = Min(1, fade * 2);
            if (s > .21f) Insignia(p.X, p.Y, 23 * s, 0xffdcff);
            DrawArc(p, 22 + 23 * t, 0, Tau, 28, C(tint, fade), 2.1f, true);
            Ellipse(n.At, radius * .85f, 0xffc6ff, .33f * alpha, 3, height: .78f);
        }
        Ellipse(n.At, radius, tint, alpha * .2f, chorus ? 24 : 11);
        Ellipse(n.At, radius, tint, alpha, chorus ? 5 : 2.5f);
        int count = chorus ? 24 : 9;
        for (int i = 0; i < count; i++)
        {
            float angle = Tau * i / count + n.At.X + .54f * t;
            var d = Vector2.FromAngle(angle);
            var point = P(n.At + d * radius, .19f + .43f * Sin(t * PI));
            if (host || chorus) Diamond(point.X, point.Y, 7 * fade, tint, alpha);
            Ray(point, point + Vector2.Up * (14 + (i * 13 % 6) * 7) * fade, 2.6f, 0xffceff, alpha);
        }
    }

    void Turquoise(Notice n, float age, float fade)
    {
        var p = P(n.At, 1);
        float t = 1 - Pow(fade, 3);
        if (n.Kind == Effect.OrbitCut)
        {
            var d = (P(n.At + n.To) - P(n.At)).Normalized();
            for (int i = -2; i <= 2; i++)
            {
                var dir = d.Rotated(i * .44f);
                var end = p + dir * (t * 76 + 12);
                Ray(end - dir * (fade * 52), end, (i == 0 ? 7 : 4) * fade, i % 2 == 0 ? Cream : n.Tint, fade);
            }
            return;
        }
        Ellipse(n.At, t * n.Radius, n.Tint, fade * .22f, 16);
        Ellipse(n.At, t * n.Radius, 0xa0ffef, fade, 3.5f);
        for (int i = 0; i < 6; i++)
        {
            float a = i * PI / 3 - fade;
            Ellipse(n.At, t * n.Radius * (.68f + .13f * (i % 2)), n.Tint, fade, 5, a, a + .8f, fade * .58f);
        }
    }

    void Rockfall(Notice n, float age, float fade)
    {
        bool falling = n.Kind == Effect.Descent;
        bool inward = n.Kind == Effect.Vortex;
        float r = n.Radius * (inward ? fade : 1 - Pow(fade, 3));
        if (!inward)
        {
            Ellipse(n.At, r, 0xff6020, .23f * fade, falling ? 32 : 14);
            Ellipse(n.At, r, n.Tint, .94f * fade, falling ? 6 : 3.5f);
            if (falling) Scatter(n.At, Vector2.Up, age, fade, 27, n.Tint);
        }
        for (int j = 0; j < 18; j++)
        {
            float a = Tau * j / 18;
            var d = Vector2.FromAngle(a);
            var p = P(n.At + d * r);
            float k = (j % 3 == 0 ? 1.23f : .72f) * (falling ? 1.44f : 1);
            var tip = P(n.At + d * (inward ? r + k : r - k), .17f + .41f * fade);
            Ray(p, tip, 5 * fade, n.Tint, fade);
            if (!inward) Ellipse(n.At, r * .93f, n.Tint, .91f * fade, 5, a, a + .19f);
        }
    }
}
