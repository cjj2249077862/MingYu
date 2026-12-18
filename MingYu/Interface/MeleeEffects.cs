using System.Collections.Generic;
using Godot;
using static System.MathF;

partial class Hud
{
    // Advance the wave front and the debris on the simulation clock. A
    // heavy hit must not let the painted wave travel past its next victim.
    readonly List<(Notice notice, double start)> strikes = new();
    void WeaponEffects()
    {
        if (H.Action == Move.Charge) ChargeLight();
        if (H.Action == Move.Ultimate && !H.Connected) Inhale();
        if (H.Action == Move.Pull && !H.Connected)
            Ellipse(H.Target, 3.3f, Jade, .58f * H.Age / Fighter.PullTime, 2);

        foreach (var (n, start) in strikes)
        {
            float age = (float)(B.WorldClock - start);
            float fade = Clamp(1 - age / n.Duration);
            if (fade <= .02f) continue;
            switch (n.Kind)
            {
                case Effect.SweepHit: HitStreak(n, age, fade); break;
                case Effect.Fracture: Fracture(n, age, fade); break;
                case Effect.Tether: DrawTether(n, age, fade); break;
                case Effect.Gather: Converge(n, age, fade); break;
                case Effect.Resonance:
                case Effect.Toll: Resonance(n, age, fade); break;
                case Effect.Detonate:
                case Effect.Burst: Expel(n, age, fade); break;
                case Effect.Embers: Embers(n, age, fade); break;
                default: ArtImpact(n, age, fade); break;
            }
        }
    }

    void Embers(Notice n, float age, float fade)
    {
        if (age < .04f) return;
        float travel = 1 - fade * fade;
        for (int j = 0; j < 7; j++)
        {
            var d = n.To.Rotated(.4f * Sin(j * 11 + n.At.X));
            float distance = travel * (.81f + n.Radius * (.53f + .26f * j));
            Vector2 spot = B.Bounds(n.At + d * distance);
            float h = Max(.05f, .78f + age * (2.6f + (j * 7 % 5) - 13 * age));
            var p = P(spot, h);
            float r = (3 + j % 3) * fade;
            if (j % 3 == 0) Diamond(p.X, p.Y, r * 1.51f, Ink, fade);
            else Ray(p, P(spot - d * (r * .077f), h - .13f), r * .66f, n.Tint, fade);
        }
    }

    void ChargeLight()
    {
        float power = H.ChargePower;
        var center = View.BellPixel;
        float lit = H.Full ? .9f + .1f * Cos(H.Age * 22) : power;
        Halo(center, 88, 0xffab20, .62f * lit);
        for (int i = 0; i < 11; i++)
        {
            float t = (H.Age * 2.14f + i * .39f) % 1;
            var d = Vector2.FromAngle(i * 2.4f + t * .65f);
            var p = center + d * (29 + 62 * (1 - t));
            Ray(p, p + d * (9 + 17 * power), 2.4f, 0xffe599, Sin(PI * t) * lit);
        }
        if (!H.Full) return;
        float blink = Clamp(1 - (H.Age - Fighter.ChargeTime) / .19f);
        if (blink > 0)
        {
            DrawArc(center, 38 + 51 * (1 - blink), 0, Tau, 36, C(0xffedac, blink), 4 * blink, true);
            for (int i = 0; i < 8; i++)
            {
                var dir = Vector2.FromAngle(i * Tau / 8);
                Ray(center + dir * 21, center + dir * (62 + 44 * (1 - blink)), 5 * blink, Cream, blink);
            }
        }
        for (int i = 0; i < 4; i++)
        {
            var p = center + Vector2.FromAngle(i * PI / 2 + .78f) * 39;
            Diamond(p.X, p.Y, 5, 0xffd05a, lit);
            Diamond(p.X, p.Y, 2.5f, Cream, lit);
        }
    }

    void HitStreak(Notice n, float age, float fade)
    {
        var p = P(n.At, 1.24f);
        var axis = (P(n.At + n.To) - P(n.At)).Normalized();
        float flash = Clamp(1 - age / .109f), t = 1 - fade * fade;
        float r = n.Radius * View.Scale;
        if (flash > 0)
        {
            Halo(p, 83, 0xff6b12, .83f * flash);
            Halo(p, 36, 0xffea7c, .87f * flash);
            for (int i = 0; i < 9; i++)
            {
                var d = axis.Rotated(i * Tau / 9 + .095f * Sin(i * 13));
                float len = (i == 0 ? 1.48f : .81f + .35f * Sin(i*9)) * r * (.85f + t);
                Ray(p, p + d * len, 6 * flash, 0xff882a, flash);
                Ray(p, p + d * (len * .76f), 3.4f * flash, 0xfff8ce, flash);
            }
            Dot(p.X, p.Y, 6 * flash, 0xffffdd, flash);
        }
        for (int i = 0; i < 8; i++)
        {
            var d = axis.Rotated((i - 3.5f) * .23f);
            float length = r * (.81f + i * 3 % 5 * .21f);
            var head = p + d * (length * (t + .32f));
            Ray(head - d * (length * fade * .56f), head, 2.6f * fade, i % 2 == 0 ? n.Tint : Cream, fade);
        }
    }

    void Fracture(Notice n, float age, float fade)
    {
        float flash = Clamp(1 - age / .154f);
        if (flash > 0)
        {
            var p = P(n.At, .22f);
            for (int i = 0; i < 10; i++)
            {
                var d = Vector2.FromAngle(i * Tau / 10 + n.To.Angle());
                float len = n.Radius * (i % 2 == 0 ? 85 : 46);
                Ray(p, p + d * len, 7 * flash, 0xffab24, flash);
                Ray(p, p + d * (.78f * len), 3 * flash, 0xfffbd7, flash);
            }
        }
        Scatter(n.At, n.To, age, fade, n.Marked ? 25 : 16, n.Tint);
    }
}
