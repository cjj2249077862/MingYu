using Godot;
using static System.MathF;

// All endpoints, area indicators and cast timers come from the same world
// state used by the hit checks. Draw warnings after the player's splash FX.
partial class Hud
{
    void LampSign(Mob lamp)
    {
        float height = SpiritTowers.HeightScale(lamp, H.Pos);
        var top = markers[lamp];
        var fire = P(lamp.Pos, 2.03f * height);
        float pulse = .5f + .5f * Sin(T * 5 + lamp.Id);
        for (int i = 0; i < 5; i++) Dot(fire.X, fire.Y, 17 + 11 * i + 7 * pulse, Jade, .051f);
        Bar(top.X - 39, top.Y, 78, 5, lamp.Life / lamp.Health, 0x46e8ba);
        if (lamp.Mark > 0) Diamond(top.X, top.Y - 15, 7, Gold);
        Ellipse(lamp.Pos, 1.06f, Jade, .47f + .3f * pulse, 2);
        for (int j = 0; j < 7; j++)
        {
            float a = T * 1.18f + j * 2.4f;
            var u = P(lamp.Pos + Vector2.FromAngle(a) * (.62f + j * .068f), .2f + (j * .86f + T) % 2.72f);
            Diamond(u.X, u.Y, 2.8f + pulse * 1.5f, 0xacffe7, .68f);
        }
    }

    void NightCues()
    {
        if (B.Lamps != null)
            for (int i = 0; i < B.Lamps.Sources.Count; i++)
            {
                var a = B.Lamps.Sources[i].Pos;
                var b = B.Doors[i].point;
                var p = P(a.Lerp(b, Clamp(1 - B.SpawnIn)), B.SpawnIn * 2.1f);
                DrawLine(P(a, 1.94f), P(b), C(Jade, .47f), 2, true);
                Diamond(p.X, p.Y, 8, Jade);
            }

        var show = B.Play;
        if (show?.Master is not { Alive: true } lead) return;
        var anchor = View.HandPoint(lead) ?? P(lead.Pos, 1.91f);
        for (int i = 0; i < show.Actors.Length; i++)
        {
            var actor = show.Actors[i];
            if (actor == null) continue;
            bool swap = actor == show.Partner;
            int tint = swap ? Gold : show.Threatened[i] ? 0xff6b5c : Silk;
            var end = P(actor.Pos, actor.Kind == Role.Pike ? 2.16f : 1.71f);
            var arc = new Vector2[17];
            for (int j = 0; j < arc.Length; j++)
            {
                float u = j / 16f;
                arc[j] = anchor.Lerp(end, u) + new Vector2(0, Sin(PI * u) *
                    (-42 - i * 14 + 7 * Sin(u * 7 + T * 5)));
            }
            DrawPolyline(arc, C(Black, .66f), swap ? 6 : 4, true);
            DrawPolyline(arc, C(tint, swap ? 1 : .81f), swap ? 3 : 1.8f, true);
            var knot = arc[(int)(T * (swap ? 28 : 14)) % 16];
            Diamond(knot.X, knot.Y, 4.4f, Cream, .9f);
            Diamond(end.X, end.Y, 7, tint);
            if (swap)
            {
                foreach (var at in new[] { lead.Pos, actor.Pos })
                {
                    Ellipse(at, 1.12f, Black, .78f, 7);
                    Ellipse(at, 1.12f, Gold, .87f, 4, -PI / 2, -PI / 2 + Max(.01f, Tau * show.Progress));
                    Ellipse(at, 1.12f + (1 - show.Progress) * .62f, Gold, .52f, 2);
                }
            }
            if (show.Threatened[i]) CutZone(show.Marks[i], show.Progress);
        }
    }

    static readonly Vector2 SilkAxis = Vector2.FromAngle(.64f);

    void CutZone(Vector2 at, float progress)
    {
        const float radius = PuppetShow.Radius;
        const int tint = 0xff4941;
        Vector2[] disc = new Vector2[40];
        for (int i = 0; i < disc.Length; i++) disc[i] = P(at + Vector2.FromAngle(i * Tau / disc.Length) * radius);
        DrawColoredPolygon(disc, C(0xd12641, .17f + progress * .16f));
        for (int i = -4; i <= 4; i++)
        {
            float k = i * .21f;
            var off = SilkAxis * (radius * k);
            var span = SilkAxis.Orthogonal() * (radius * Sqrt(1 - k * k));
            DrawLine(P(at + off + span), P(at + off - span), C(tint, .67f), 2, true);
        }
        Ellipse(at, radius, Black, .79f, 7);
        Ellipse(at, radius, tint, 1, 3);
        Ellipse(at, Max(.02f, radius * progress), 0xffac77, .93f, 3.5f);
    }

    // Sever the same nine threads as the warning, in the same footprint.
    // Each end recoils towards its own anchor, shedding a single hot fleck.
    void SnappedThreads(Notice n, float t)
    {
        float fade = 1 - t;
        var along = SilkAxis.Orthogonal();
        for (int i = -4; i <= 4; i++)
        {
            float k = i * .21f;
            float span = n.Radius * Sqrt(1 - k * k);
            var center = n.At + SilkAxis * (n.Radius * k);
            float cut = .22f * Sin(5 * i);
            float open = 1 - Pow(fade, 2 + .6f * Sin(i));
            for (int side = -1; side <= 1; side += 2)
            {
                var loose = center + along * (Mathf.Lerp(cut, side, open) * span);
                var p = P(loose, .1f + Sin(PI * t) * (.66f + .31f * Cos(i * 7 + side)));
                var end = P(center + along * (side * span), AttackWarnings.Height);
                if (p.DistanceSquaredTo(end) < 1) continue;
                var edge = (end - p).Normalized().Orthogonal() * ((5.5f - 2 * Abs(k)) * fade);
                DrawColoredPolygon([p + edge, end, p - edge], C(0xef3214, fade * .88f));
                DrawLine(p, end, C(0xff942b, fade), 3.5f * fade, true);
                DrawLine(p, p.Lerp(end, .78f), C(0xfff3c0, fade), 1.4f, true);
                Halo(p, 18 * fade, 0xff5c16, .87f * fade);
                Diamond(p.X, p.Y, (i % 2 == 0 ? 4 : 2.5f) * fade, Cream, fade);
            }
        }
    }

    void NightFlash(Notice n, float k)
    {
        if (n.Kind == Effect.CutStrings) { SnappedThreads(n, k); return; }
        float f = 1 - k, eased = 1 - f * f * f;
        int tint = n.Tint;
        bool swap = n.Kind == Effect.ThreadStep;
        bool drum = n.Kind == Effect.DrumBeat;
        if (swap)
        {
            var thread = P(n.At, 1.1f).Lerp(P(n.To, 1.1f), k);
            DrawLine(P(n.At, 1.1f), P(n.To, 1.1f), C(Silk, f), 4 * f, true);
            Diamond(thread.X, thread.Y, 10 * f, tint);
            Ellipse(n.To, .08f + 1.5f * eased, Silk, f, 6);
        }
        float radius = .07f + n.Radius * eased;
        Ellipse(n.At, radius, tint, .9f * f, 6);
        Ellipse(n.At, radius * .87f, tint, .25f * f, 18);
        Ellipse(n.At, radius * .63f, Cream, .63f * f, 3);
        int pieces = drum ? 12 : 25;
        for (int j = 0; j < pieces; j++)
        {
            float angle = j * Tau / pieces + .06f * Sin(j * 19);
            var dir = Vector2.FromAngle(angle);
            var q = n.At + dir * (radius * (.31f + .59f * Abs(Sin(j * 32.7f))));
            float height = drum ? 0 : Sin(k * PI) * (1.24f + .87f * Sin(j)) + f;
            var p = P(q, height);
            var tail = P(q - dir * f * .42f, height + (drum ? 0 : f * .4f));
            DrawLine(p, tail, C(j % 3 == 0 ? Cream : tint, f), 2 + 4 * f, true);
        }
    }
}
