using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

partial class Hud
{
    readonly List<(Notice n, float age)> fx = new();
    public void Reset() { fx.Clear(); strikes.Clear(); numbers.Clear(); }
    public void Spawn(Notice n)
    {
        if (n.Kind == Effect.Damage && n.StrikeId != 0) CountHit(n);
        else if (n.Kind is Effect.SweepHit or Effect.Fracture
            or Effect.Resonance or Effect.Toll or Effect.Detonate or Effect.Burst or Effect.Embers
            or Effect.SoulPath or Effect.SoulRing or Effect.SoulFall or Effect.Choir or Effect.OrbitCut
            or Effect.Tide or Effect.Quake or Effect.Vortex or Effect.Descent)
        {
            bool beat = B.UltimateImpact.Active;
            strikes.Add((n, beat ? B.ImpactClock : B.WorldClock, beat));
        }
        else fx.Add((n, 0));
    }
    public void UpdateFx(float dt, float worldRate)
    {
        // The room-clear beat is a deliberate close on combat feedback: let
        // the sparks and rings keep slowing with the world, but retire the
        // last damage numerals and combat captions immediately so they do not
        // bury the symbols flying out of the final corpse.
        if (B.InExpedition && B.RoomClear.Triggered)
        {
            numbers.Clear();
            for (int i = fx.Count - 1; i >= 0; i--)
                if (fx[i].n.Kind == Effect.Text) fx.RemoveAt(i);
        }
        TickNumbers(dt);
        for (int i = strikes.Count - 1; i >= 0; i--)
            if ((strikes[i].beat ? B.ImpactClock : B.WorldClock) - strikes[i].start >= strikes[i].notice.Duration)
                strikes.RemoveAt(i);
        for (int i = fx.Count - 1; i >= 0; i--)
        {
            var (n, age) = fx[i];
            float step = n.Kind is Effect.Sparks or Effect.Slash or Effect.Smash or Effect.Ring or Effect.Hit
                or Effect.LampBreak or Effect.ThreadStep or Effect.CutStrings or Effect.DrumBeat
                ? dt * worldRate : dt;
            if (n.Kind == Effect.CounterHit && B.Stop > 0) step *= .32f;
            if (age + step >= n.Duration) fx.RemoveAt(i); else fx[i] = (n, age + step);
        }
    }
    // A single feathered stamp per light, shared with impact sparks and tea steam.
    static readonly GradientTexture2D halo = new()
    {
        Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new(.5f,.5f), FillTo = new(1,.5f),
        Gradient = new Gradient {
            Offsets = [0, .14f, .42f, .77f, 1],
            Colors = [new(1,1,1,1), new(1,1,1,.79f), new(1,1,1,.39f), new(1,1,1,.066f), new(1,1,1,0)]
        }
    };
    void Halo(Vector2 center, float r, int tint, float alpha)
    {
        var half = Vector2.One * r;
        DrawTextureRect(halo, new(center-half, half*2), false, C(tint, alpha));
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
            if (p.X < 0 || p.X > 1600 || p.Y < -88 || p.Y > 988) continue;
            float size = v.Y < 0 ? .46f : 1;
            int light = B.Lamps != null ? 0x60ffca : 0xff9c32;
            Halo(p, 83 * (1 + .069f * Sin(T * 3 + v.X)) * size, light, .31f);
            Halo(p, 32 * size, B.Lamps == null ? 0xffdc69 : 0xaeffcd, .34f);
        }
        foreach (var v in View.Steam)
        {
            var spout = P(new(v.X, v.Z), v.Y);
            if (spout.X < -40 || spout.X > 1640 || spout.Y < 0 || spout.Y > 990) continue;
            for (int j = 0; j < 11; j++)
            {
                float t = (T * .69f + j / 11f) % 1;
                var curl = new Vector2(17 * t + 8 * t * Cos(t * 10 - T * 3 + v.X), -51 * t);
                Halo(spout + curl, 6 + 23*t, 0xffe7c3, .196f * Sin(PI * t));
            }
        }
        for (int i = 0; i < 56; i++)
        {
            float x = (i * 467 + T * 24 + 17 * Cos(i + T)) % 1600, y = (i * 179 + T * (12 + i % 18)) % 900;
            float u = 3 * Sin(T * 2 + i);
            if (B.Play != null && i % 4 == 0) Line(x, y, x + u * 2, y + 8, 0xffdb95, 5, .45f);
            else Line(x, y, x + u, y + 4, B.Lamps != null ? Jade : 0xffac49, 2.6f, .27f + .24f * Sin(T * 3 + i));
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
        int warnings = 0;
        foreach (var e in B.Foes) if (e.Intent is Intent.Wind or Intent.Strike) warnings++;
        float fill = warnings >= 3 ? .56f : warnings == 2 ? .74f : 1;
        foreach (var spawn in B.Doors)
        {
            Ellipse(spawn.point, .55f, 0xffb642, .9f, 3);
            Ellipse(spawn.point, .55f + B.SpawnIn * .66f, 0xffbc52, .72f);
        }
        foreach (var e in B.Foes)
        {
            if (e.Lamp) { LampSign(e); continue; }
            var q = markers.GetValueOrDefault(e);
            if (ShowsHealthBar(e)) EnemyMeters(e, q);
            if (e.Mark > 0) { Diamond(q.X, q.Y - 12, 7, Gold); Diamond(q.X, q.Y - 12, 3, Black); }
            if (e.Intent is not (Intent.Wind or Intent.Strike)) continue;
            // Golden wheel swords are telegraphed at their own landing marks.
            if (e.Attack == Strike.Rain && e.Mind != null) continue;
            bool falling = e.Intent == Intent.Strike;
            float progress = falling ? 1 : 1 - e.Clock / e.Duration;
            float a = e.Aim.Angle(), r = e.AttackDist;
            bool canParry = B.ParryCue(e);
            int col = canParry ? 0xffdb8e : 0xff4b40;
            bool verdict = e.Attack == Strike.Verdict && e.Mind != null;
            float width = (canParry ? 4 : 2) + (verdict ? 1 : 0);
            bool floor = !e.Guardable;
            Vector2 origin = e.Place;
            if (B.Tactics && e.Attack is Strike.Thrust or Strike.Hex)
                StaffCue(e, progress, canParry);
            if (e.Attack is Strike.Thrust or Strike.Rush)
            {
                bool rush = e.Attack == Strike.Rush;
                Vector2 n = e.Aim.Orthogonal() * (rush ? .74f : .58f), v = e.Aim * r;
                var quad = new Vector2[] { P(origin + n), P(origin + n + v), P(origin - n + v), P(origin - n) };
                DrawColoredPolygon(quad, falling ? C(Gold, (rush ? .23f : .17f) * fill) : C(0xff3223, (rush ? .3f : .26f) * fill));
                var outline = new Vector2[] { quad[0], quad[1], quad[2], quad[3], quad[0] };
                if (strikes.Count > 0) DrawPolyline(outline, C(Black, .83f), width + 3, true);
                DrawPolyline(outline, C(col), width, true);
                DrawLine(P(origin), P(origin + v * progress), C(col, .65f), rush ? 5 : 4, true);
                if (rush)
                {
                    Vector2 side = e.Aim.Orthogonal();
                    for (int i = 1; i <= 3; i++)
                    {
                        float u = i / 4f, dash = (1 - progress * 4 + i * .27f) % 1;
                        Vector2 mark = origin + e.Aim * (r * u) + side * (dash < .5f ? .26f * Sin(T * 12 + i) : 0);
                        Diamond(P(mark).X, P(mark).Y, 4.5f + 2.5f * (1 - progress), col, .56f * fill);
                    }
                }
                continue;
            }
            // A disk has no center vertex on its perimeter. Repeating the start
            // point or including the center would make the polygon self-touch.
            Vector2[] wedge = new Vector2[floor ? 44 : 46];
            if (!floor) wedge[0] = P(origin);
            for (int i = 0; i < (floor ? 44 : 45); i++)
                wedge[i + (floor ? 0 : 1)] = P(origin + Vector2.FromAngle(a - e.Angle + e.Angle * 2 * i / 44) * r);
            DrawColoredPolygon(wedge, falling ? C(Gold, .12f * fill) : C(0xe22432, (.18f + .12f * progress) * fill));
            if (strikes.Count > 0)
            {
                DrawPolyline(wedge, C(Black, .83f), width + 3, true);
                DrawLine(wedge[^1], wedge[0], C(Black, .83f), width + 3);
            }
            DrawPolyline(wedge, C(col, .9f), width, true); DrawLine(wedge[^1], wedge[0], C(col, .85f), width);
            if (!falling) Ellipse(origin, r * progress, col, .77f, 3, a - e.Angle, a + e.Angle);
            if (verdict)
            {
                Ellipse(origin, r * (.94f - .035f * progress), 0xffb43c, .62f * fill, 2, a - e.Angle * .82f, a + e.Angle * .82f, .015f);
                for (int i = -2; i <= 2; i++)
                {
                    Vector2 mark = origin + Vector2.FromAngle(a + e.Angle * .61f * i) * (r * .78f);
                    Diamond(P(mark).X, P(mark).Y, i == 0 ? 5.5f : 3.5f, Gold, .72f * fill);
                }
            }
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
        if (B.Training || B.Foes.Count > 8) Ellipse(H.Pos, .72f, Jade, .5f, 1.65f);
        if (H.Action == Move.Guard) Ellipse(H.Pos, 1.27f, H.Guard.Perfect ? Gold : Jade, .92f, 6, H.Face.Angle() - 1.2f, H.Face.Angle() + 1.2f, .65f);
        if (H.Action == Move.Charge) Ellipse(H.Pos, 1.03f, H.Full ? Gold : Cream, .95f, 5, 0, Max(.005f, H.ChargePower * Tau));
        if (H.Counter > 0) Ellipse(H.Pos, 1.25f, Gold, .9f, 3, 0, Max(.01f, H.Counter * Tau / Fighter.CounterWindow));
    }
    void EnemyMeters(Mob e, Vector2 q)
    {
        float width = HealthBarWidth(e);
        float height = HealthBarHeight(e);
        Bar(q.X - width * .5f, q.Y, width, height, e.Life / e.Health, e.Bound ? 0xff68b1 : 0xf75139);
        if (!ShowsStanceBar(e)) return;
        float stance = StanceBarWidth(e);
        float stanceHeight = StanceBarHeight(e);
        float stanceY = q.Y + height + 7;
        Bar(q.X - stance * .5f, stanceY, stance, stanceHeight, e.Stance / 100, 0xf1ae40);
        if (e.Intent == Intent.Broken) Label("破势", q.X + stance * .5f + 8, stanceY + stanceHeight * .5f, 19, Gold, 0, true);
    }
    void RushSlashFx(Notice n, float age, float fade)
    {
        float k = Clamp(age / n.Duration);
        Vector2 dir = n.To.Normalized(), side = dir.Orthogonal();
        // RushSlash carries the full hit line: At is the captured windup
        // origin and Radius is AttackDist, so the blade trail ends exactly
        // where Covers stops. The King stops two metres short of that tip.
        Vector2 tail = n.At, tip = n.At + dir * n.Radius;
        Vector2 body = tip - dir * 2f;
        float reach = Mathf.SmoothStep(0, 1, Clamp(k / .24f));
        Vector2 head = tail.Lerp(tip, reach);
        DrawLine(P(tail, .34f), P(head, .46f), C(0xff7a32, .26f * fade), 30, true);
        DrawLine(P(tail, .52f), P(head, .56f), C(0xffc954, .62f * fade), 12, true);
        DrawLine(P(tail, .56f), P(head, .58f), C(0xfff9dc, fade), 3.4f, true);
        for (int i = -2; i <= 2; i++)
        {
            if (i == 0) continue;
            float off = i * .23f;
            Vector2 from = tail + side * off + dir * ((1 - reach) * n.Radius * .42f);
            Vector2 to = tip + side * off;
            DrawLine(P(from, .44f + Abs(i) * .055f), P(to, .5f + Abs(i) * .05f),
                C(i > 0 ? 0xffdb88 : 0xffb052, (.5f - .13f * Abs(i)) * fade), 3.2f, true);
        }
        Ellipse(body, 1.08f + .54f * k, 0xffc65d, .88f * fade, 7.5f, dir.Angle() - 1.32f, dir.Angle() + 1.3f, .56f);
        Ellipse(body, .9f + .38f * k, 0xfff4c5, .7f * fade, 2.4f, dir.Angle() - 1.12f, dir.Angle() + 1.1f, .64f);
    }
    void VerdictSlashFx(Notice n, float age, float fade)
    {
        float k = Clamp(age / n.Duration);
        float angle = n.To.Angle();
        float grow = .8f + .2f * Mathf.SmoothStep(0, 1, Clamp(k / .32f));
        float r = n.Radius * grow;
        Ellipse(n.At, r, 0xffa13c, fade * fade, 25, angle - 1.08f, angle + 1.08f, .4f);
        Ellipse(n.At, r * .965f, 0xffe190, fade, 12, angle - 1f, angle + 1f, .56f);
        Ellipse(n.At, r * .915f, 0xfffbdd, fade, 4f, angle - .91f, angle + .91f, .7f);
        for (int i = -6; i <= 6; i++)
        {
            float a = angle + i * .17f;
            float d = r * (.38f + .52f * Clamp(k * 1.5f + i * .023f));
            Vector2 at = P(n.At + Vector2.FromAngle(a) * d, .48f + .22f * k);
            Diamond(at.X, at.Y, (i % 3 == 0 ? 6.5f : 3.6f) * fade, i % 2 == 0 ? 0xffd36d : 0xffefbd, fade);
        }
        for (int i = 0; i < 10; i++)
        {
            float a = angle + (i - 4.5f) * .19f;
            Vector2 from = P(n.At + Vector2.FromAngle(a) * r * (.54f + .06f * (i % 3)), .48f);
            Vector2 to = P(n.At + Vector2.FromAngle(a) * r * (1.01f + .07f * k), .42f + .19f * k);
            DrawLine(from, to, C(i % 2 == 0 ? 0xffe8a4 : 0xff9b42, fade * .58f), 2.2f * fade, true);
        }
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
                case Effect.LampBreak or Effect.ThreadStep or Effect.CutStrings or Effect.DrumBeat:
                    NightFlash(n, k); break;
                case Effect.Sparks: GuardSparks(n, age, f); break;
                case Effect.Rebound: BellBurst(n, age, f); break;
                case Effect.CounterHit: BodyImpact(n, age, f); break;
                case Effect.SwordFall: SwordImpact(n, age, f); break;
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
                case Effect.RushSlash:
                    RushSlashFx(n, age, f); break;
                case Effect.VerdictSlash:
                    VerdictSlashFx(n, age, f); break;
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
                        var pos = P(n.At, 3.11f + k * .9f); Label(n.Text, pos.X, pos.Y, (int)(25 * r), tint, 1, false, Min(1, 2 * f));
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
