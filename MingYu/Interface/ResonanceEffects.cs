using Godot;
using static System.MathF;

partial class Hud
{
    void DrawTether(Notice n, float age, float fade)
    {
        var point = n.To;
        foreach (var e in B.Foes)
            if (e.Id == n.TargetId) { point = e.Pos; break; }
        var from = P(n.At, .84f);
        var to = P(point, 1.12f);
        var span = to - from;
        float length = span.Length();
        if (length < 7) return;
        var d = span / length;
        var side = d.Orthogonal();
        float tension = Clamp(age / .067f);
        float a = Min(1, 2.4f * fade);
        DrawLine(from, to, C(n.Tint, .24f * a), 13, true);
        DrawLine(from, to, C(Ink, a), 5, true);
        int links = (int)Max(2, Round(length / 15));
        float r = length / links * .62f;
        for (int j = 0; j < links; j++)
        {
            float t = (j + .5f) / links;
            var p = from + span * t + side * (Sin(t * PI) * (1 - tension) * 8);
            if ((j & 1) == 0)
            {
                var w = side * 4;
                DrawPolyline([p - d * r, p + w, p + d * r, p - w, p - d * r], C(0xb1fff5, a), 2.5f, true);
            }
            else DrawLine(p - d * r, p + d * r, C(0xffdb79, a), 3, true);
        }
        DrawArc(to, 13 + 13 * (1 - tension), 0, Tau, 14, C(n.Tint, a), 3, true);
        var dash = to.Lerp(from, Clamp(age / .18f));
        Diamond(dash.X, dash.Y, 6, Cream, a);
    }

    void Converge(Notice n, float age, float fade)
    {
        float r = .2f + n.Radius * Pow(1 - Clamp(age / .218f), 2);
        if (age < .22f)
        {
            Ellipse(n.At, r, n.Tint, fade * .87f, 3);
            for (int i = 0; i < 11; i++)
            {
                var dir = n.To.Rotated(i * Tau / 11);
                Ray(P(n.At + dir * r, .6f), P(n.At + dir * (r + .71f), .71f), 3, 0xa6faf5, fade);
            }
        }
        else Ellipse(n.At, .45f + 6 * (age - .22f), n.Tint, fade, 4);
    }

    void Inhale()
    {
        float k = Clamp(H.Age / Fighter.UltimateTime);
        var hit = View.BellPixel;
        for (int j = 0; j < 6; j++) Dot(hit.X, hit.Y, 31 + j * 9, 0xffbb32, k * .084f);
        float a = H.Locked.Angle();
        for (int i = 0; i < 18; i++)
        {
            var d = Vector2.FromAngle(a + Tau * i / 18 + k * .4f);
            float distance = .43f + (1 - k) * (3.2f + .41f * (i % 4));
            var p = P(H.Impact + d * distance, .46f + .77f * k);
            var q = P(H.Impact + d * (distance + k * 1.02f), .36f + .77f * k);
            Ray(p, q, 3 + 3 * k, i % 2 == 0 ? Cream : Gold, k * .94f);
        }
        for (int i = 0; i < 4; i++)
        {
            float start = a + i * PI * .5f - k;
            Ellipse(H.Impact, .73f + 2.68f * (1 - k), Gold, k, 3, start, start + 1.07f);
        }
    }

    void Resonance(Notice n, float age, float fade)
    {
        bool big = n.Kind == Effect.Toll;
        float travel = big ? Battle.TollTravel : Battle.PunchTravel;
        float reach = Max(.01f, n.Radius * Clamp(age / travel));
        float front = Clamp((n.Duration - age) / (n.Duration - travel));
        float flash = Clamp(1 - age / (big ? .18f : .117f));
        float power = big ? 1.48f : .89f;
        if (flash > 0)
        {
            var p = P(n.At, 1.23f);
            for (int i = 0; i < 5; i++) Dot(p.X, p.Y, (13 + i * 11) * power, 0xffc43b, .126f * flash);
            for (int i = 0; i < 12; i++)
            {
                var d = Vector2.FromAngle(n.To.Angle() + i * Tau / 12);
                var tip = p + d * ((i % 3 == 0 ? 88 : 42) * power * (1.54f - flash));
                Ray(p, tip, 7 * power * flash, Gold, flash);
                Ray(p, p.Lerp(tip, .86f), 4 * power * flash, 0xfff9d6, flash);
            }
        }
        // Only the leading edge deals damage. The trailing rings soften as
        // they move out from the same bell and never overtake the front.
        Ellipse(n.At, reach, 0xff8a14, .23f * front, 17 * power);
        Ellipse(n.At, reach, 0xffe48e, .97f * front, 3.3f * power);
        Ellipse(n.At, reach * .952f, n.Tint, .62f * front, 2.1f);
        if (big)
        {
            float echo = n.Radius * Clamp((age - .118f) / travel);
            if (echo > .01f)
            {
                Ellipse(n.At, echo, n.Tint, .67f * fade, 5);
                Ellipse(n.At, echo * .79f, Gold, .37f * fade, 3);
            }
        }
        int count = big ? 24 : 12;
        for (int i = 0; i < count; i++)
        {
            float angle = i * Tau / count + n.To.Angle();
            var dir = Vector2.FromAngle(angle);
            float length = Min(reach * .37f, (i % 3 == 0 ? 1.18f : .53f) * power);
            var head = P(n.At + dir * reach, .13f);
            var tail = P(n.At + dir * (reach - length), .32f + .18f * Cos(i));
            Ray(head, tail, 4.2f * power, 0xffdf84, .89f * fade);
            if (big && i % 2 == 0)
            {
                Ellipse(n.At, reach * .89f, n.Tint, fade * .88f, 6, angle + .025f, angle + .36f);
                Diamond(head.X, head.Y, 8 * front, 0xffb529, front);
                Diamond(head.X, head.Y, 4 * front, Cream, front);
            }
        }
    }

    void Expel(Notice n, float age, float fade)
    {
        bool marked = n.Kind == Effect.Detonate;
        var at = P(n.At, 1.12f);
        var axis = (P(n.At + n.To) - P(n.At)).Normalized();
        float t = 1 - Pow(1 - Clamp(age / .255f), 2.53f);
        float scale = Min(1.19f, n.Radius) * (marked ? 1.16f : .82f);
        float flash = Clamp(1 - age / .129f);
        if (flash > 0)
        {
            Dot(at.X, at.Y, 19 * scale, n.Tint, flash * .58f);
            for (int i = 0; i < 6; i++)
            {
                var d = axis.Rotated(i * Tau / 6);
                Ray(at, at + d * ((i == 0 ? 76 : 33) * scale * (.83f + t)),
                    (marked ? 6 : 4) * flash, 0xffefad, flash);
            }
        }
        if (marked)
        {
            // Keep the four broken corners recognisable at crowd scale.
            for (int i = 0; i < 4; i++)
            {
                var d = Vector2.FromAngle(i * PI * .5f + t * .62f);
                var center = at + d * (21 + 52 * t) * scale + axis * (32 * t);
                var side = d.Orthogonal() * ((18 - 9 * t) * scale);
                DrawPolyline([center + side + d * 12, center, center - side + d * 12], C(0xffa821, fade), 6 * fade, true);
                DrawPolyline([center + side + d * 12, center, center - side + d * 12], C(Cream, fade), 2 * fade, true);
            }
        }
        for (int i = 0; i < (marked ? 11 : 6); i++)
        {
            var d = axis.Rotated(1.44f * Sin(i * 7.9f + n.At.X));
            var pt = at + d * (14 + (54 + i % 5 * 12) * t) * scale;
            Ray(pt, pt - d * (38 * fade), 3 * fade, i % 3 == 0 ? Cream : n.Tint, fade);
        }
    }
}
