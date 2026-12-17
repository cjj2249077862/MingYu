using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

partial class Hud
{
    readonly List<(Notice n, float age)> fx = new();
    public void Reset() => fx.Clear();
    public void Spawn(Notice n) => fx.Add((n, 0));
    public void UpdateFx(float dt, float worldRate)
    {
        for (int i = fx.Count - 1; i >= 0; i--)
        {
            var (n, age) = fx[i];
            float step = n.Kind is Effect.Sparks or Effect.Slash or Effect.Smash or Effect.Ring or Effect.Hit
                ? dt * worldRate : dt;
            if (age + step >= n.Duration) fx.RemoveAt(i); else fx[i] = (n, age + step);
        }
    }
    void Ambience()
    {
        for (int i = 0; i < 48; i++)
        {
            float a = .28f * (1 - i / 48f) * (1 - i / 48f);
            Box(0, i * 3, 1600, 3, 0x080f23, a); Box(0, 897 - i * 3, 1600, 3, 0x080f23, a);
            Box(i * 3, 0, 3, 900, 0x080f23, a); Box(1597 - i * 3, 0, 3, 900, 0x080f23, a);
        }
        foreach (var v in View.Lamps)
        {
            var p = P(new(v.X, v.Z), v.Y);
            if (p.X < 0 || p.X > 1600) continue;
            for (int i = 0; i < 10; i++) Dot(p.X, p.Y, (11 + i * 7) * (1 + .08f * Sin(T * 3 + v.X)), 0xff9c32, .023f);
        }
        for (int i = 0; i < 56; i++)
        {
            float x = (i * 467 + T * 24 + 17 * Cos(i + T)) % 1600, y = (i * 179 + T * (12 + i % 18)) % 900;
            float u = 3 * Sin(T * 2 + i); Line(x, y, x + u, y + 4, 0xffac49, 2.6f, .27f + .24f * Sin(T * 3 + i));
        }
    }
    void Ellipse(Vector2 p, float r, int color, float a, float thick = 2, float from = 0, float to = Tau, float height = 0)
    {
        int n = (int)(Abs(to - from) * 10) + 1;
        Vector2[] pts = new Vector2[n + 1];
        for (int i = 0; i <= n; i++) pts[i] = P(p + Vector2.FromAngle(Mathf.Lerp(from, to, i / (float)n)) * r, height);
        DrawPolyline(pts, C(color, a), thick, true);
    }
    void Telegraphs()
    {
        foreach (var spawn in B.Doors)
        {
            Ellipse(spawn.point, .55f, 0xffb642, .9f, 3);
            Ellipse(spawn.point, .55f + B.SpawnIn * .66f, 0xffbc52, .72f);
        }
        foreach (var e in B.Foes)
        {
            Vector2 q = P(e.Pos, e.Boss ? 4.7f : e.Tough ? 3.33f : 2.4f);
            if (!e.Boss && (e.Life < e.Health || e.Tough || e.Intent == Intent.Wind)) Bar(q.X - 24, q.Y, 48, 4, e.Life / e.Health, 0xf75139);
            if (e.Mark > 0) { Diamond(q.X, q.Y - 12, 7, Gold); Diamond(q.X, q.Y - 12, 3, Black); }
            if (e.Intent is not (Intent.Wind or Intent.Strike)) continue;
            bool falling = e.Intent == Intent.Strike;
            float progress = falling ? 1 : 1 - e.Clock / e.Duration;
            float a = e.Aim.Angle(), r = e.AttackDist;
            bool canParry = B.ParryCue(e);
            int col = canParry ? 0xffdb8e : 0xff4b40;
            float width = canParry ? 4 : 2;
            bool floor = !e.Guardable;
            Vector2 origin = e.Place;
            if (e.Attack == Strike.Thrust)
            {
                Vector2 n = e.Aim.Orthogonal() * .58f, v = e.Aim * r;
                var quad = new Vector2[] { P(origin + n), P(origin + n + v), P(origin - n + v), P(origin - n) };
                DrawColoredPolygon(quad, falling ? C(Gold, .17f) : C(0xff3223, .26f));
                DrawPolyline([quad[0], quad[1], quad[2], quad[3], quad[0]], C(col), width, true);
                DrawLine(P(origin), P(origin + v * progress), C(col, .65f), 4, true); continue;
            }
            // A disk has no center vertex on its perimeter. Repeating the start
            // point or including the center would make the polygon self-touch.
            Vector2[] wedge = new Vector2[floor ? 44 : 46];
            if (!floor) wedge[0] = P(origin);
            for (int i = 0; i < (floor ? 44 : 45); i++)
                wedge[i + (floor ? 0 : 1)] = P(origin + Vector2.FromAngle(a - e.Angle + e.Angle * 2 * i / 44) * r);
            DrawColoredPolygon(wedge, falling ? C(Gold, .12f) : C(0xe22432, .18f + .12f * progress));
            DrawPolyline(wedge, C(col, .9f), width, true); DrawLine(wedge[^1], wedge[0], C(col, .85f), width);
            if (!falling) Ellipse(origin, r * progress, col, .77f, 3, a - e.Angle, a + e.Angle);
            if (floor)
            {
                for (float k = -.85f; k <= .86f; k += .18f)
                {
                    var offset = new Vector2(k * r, 0).Rotated(.64f);
                    var stroke = new Vector2(0, Sqrt(1 - k * k) * r).Rotated(.64f);
                    DrawLine(P(origin + offset + stroke), P(origin + offset - stroke), C(col, .4f), 2);
                }
                var loc = P(origin); Label("闪避", loc.X, loc.Y + 34, 19, Cream, 1);
            }
        }
        Ellipse(H.Pos, .63f, Jade, .77f, 2);
        if (H.Action == Move.Guard) Ellipse(H.Pos, 1.27f, H.Guard.Perfect ? Gold : Jade, .92f, 6, H.Face.Angle() - 1.2f, H.Face.Angle() + 1.2f, .65f);
        if (H.Action == Move.Charge) Ellipse(H.Pos, 1.03f, H.Full ? Gold : Cream, .95f, 5, 0, Max(.005f, H.Charge / .7f * Tau));
        if (H.Action == Move.Swing && H.Chain < 2 && H.Age > .07f && H.Age < .34f)
        {
            float a = H.Face.Angle() + H.SweepAngle;
            for (int k = 0; k < 7; k++) Ellipse(H.Pos, 2.69f - k * .077f, 0xffcf69, .84f - k * .113f, 4, a - (1.32f - .11f * k) * H.Hand, a, .85f);
        }
        if (H.Counter > 0) Ellipse(H.Pos, 1.25f, Gold, .9f, 3, 0, Max(.01f, H.Counter * Tau / 1.2f));
    }
    void Feedback()
    {
        foreach (var (n, age) in fx)
        {
            float k = age / n.Duration, f = 1 - k;
            if (f < .02f) continue;
            Vector2 p = P(n.At);
            int tint = n.Tint; float r = n.Radius;
            switch (n.Kind)
            {
                case Effect.Sparks: GuardSparks(n, age, f); break;
                case Effect.Rebound: BellBurst(n, k, f); break;
                case Effect.Ring:
                    float ramp = Min(1, age / Max(.07f, n.Duration - .27f));
                    float rad = Max(.02f, r < 0 ? r * (k - 1) : r * ramp);
                    Ellipse(n.At, rad, tint, Min(1, 2 * f), 3.5f);
                    Ellipse(n.At, rad * .97f, tint, .32f * f, 19);
                    Ellipse(n.At, rad * .82f, tint, .67f * f);
                    if (r > 2) for (int j = 0; j < 18; j++)
                    {
                        var dir = Vector2.FromAngle(j * 2.4f);
                        var pt = n.At + dir * rad;
                        DrawLine(P(pt), P(pt + dir * .24f, Sin(k * PI) * .42f), C(tint, f), 3);
                    }
                    break;
                case Effect.Slash:
                    Ellipse(n.At, r, tint, f, 8, n.To.Angle() - 1, n.To.Angle() + 1, .5f); break;
                case Effect.Bolt:
                    var a = P(n.At, 1); var b = P(n.To, 1); var prev = a;
                    for (int i = 1; i <= 7; i++)
                    {
                        var next = i == 7 ? b : a.Lerp(b, i / 7f) + new Vector2(Sin(i * 18), Cos(i * 3)) * 13;
                        DrawLine(prev, next, C(tint, f * .48f), 10, true); DrawLine(prev, next, C(Cream, f), 3, true); prev = next;
                    }
                    break;
                case Effect.Dash:
                    for (int i = -1; i <= 1; i++) DrawLine(P(n.At, .43f + i * .24f), P(n.To, .54f + i * .22f), C(tint, .7f * f), 5, true); break;
                case Effect.Text:
                    var loc = P(n.At, 2.8f + .55f * k);
                    Label(n.Text, loc.X, loc.Y, 35, tint, 1, true, Min(1, 2 * f)); break;
                case Effect.Damage:
                    if (Settings.Numbers)
                    {
                        var pos = P(n.At, 2.21f + k * .9f); Label(n.Text, pos.X, pos.Y, (int)(25 * r), tint, 1, false, Min(1, 2 * f));
                    }
                    break;
                case Effect.Defend:
                case Effect.Hit:
                case Effect.Smash:
                case Effect.Bell:
                    p = P(n.At, 1.08f); bool smoke = n.Kind == Effect.Smash;
                    if (n.Kind == Effect.Defend) DrawArc(p, 100 * k, 0, Tau, 38, C(tint, f), 5, true);
                    for (int j = 0; j < 9; j++)
                    {
                        var v = Vector2.FromAngle(j * 2.4f + n.At.X) * r * (22 + j * 4);
                        if (smoke) { var debris = p + v * k + new Vector2(0, -Sin(k * PI) * 35); Diamond(debris.X, debris.Y, 9 * f, tint, f); }
                        else DrawLine(p + v * (k * k), p + v * (k + .47f), C(tint, f), 5 * f + .2f, true);
                    }
                    if (!smoke)
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            var axis = Vector2.FromAngle(.33f + i * .7854f);
                            float len = (i % 2 == 0 ? 32 : 17) * f * r;
                            if (len > 1) DrawColoredPolygon([p - axis * len, p + axis.Orthogonal() * len * .12f, p + axis * len, p - axis.Orthogonal() * len * .12f], C(0xfff0ab, f));
                        }
                        Dot(p.X, p.Y, 4.5f * f * r, 0xfff8c9, f);
                    }
                    break;
            }
        }
    }
}
