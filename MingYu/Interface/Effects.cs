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
            float step = n.Kind is Effect.Sparks or Effect.Smash or Effect.Ring or Effect.Hit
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
        foreach (var spawn in B.Doors)
        {
            Ellipse(spawn.point, .55f, 0xffb642, .9f, 3);
            Ellipse(spawn.point, .55f + B.SpawnIn * .66f, 0xffbc52, .72f);
        }
        foreach (var e in B.Foes)
        {
            if (e.Lamp) { LampSign(e); continue; }
            if (AttackWarnings.Active(e)) WeaponWarning(e);
            else if (e.Alive && e.Intent == Intent.Impact && e.Guardable) WeaponAfterglow(e);
            var q = markers.GetValueOrDefault(e);
            if (ShowsHealthBar(e)) EnemyMeters(e, q);
            if (e.Mark > 0)
            {
                float x = q.X + (EnemyAttackChain.Read(e).Active ? HealthBarWidth(e) * .43f : 0);
                Diamond(x, q.Y - 12, 7, Gold); Diamond(x, q.Y - 12, 3, Black);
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
    void Feedback()
    {
        foreach (var hit in View.Ink.Releases) StrikeSparks(hit);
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
