using Godot;
using static System.MathF;

partial class Hud
{
    void Ray(Vector2 from, Vector2 to, float width, int tint, float alpha)
    {
        var delta = to - from;
        if (alpha < .02f || width < .35f || delta.LengthSquared() < 2) return;
        var n = delta.Normalized().Orthogonal() * width;
        DrawColoredPolygon([from + n, to, from - n], C(tint, alpha));
    }

    void BodyImpact(Notice n, float age, float fade)
    {
        bool broken = n.Tier == CounterTier.Break;
        float power = broken ? 1.3f : n.Marked ? 1.13f : 1;
        float flash = Clamp(1 - age / .105f);
        float burst = 1 - Pow(1 - Clamp(age / .20f), 3);
        int edge = broken ? 0xff5629 : n.Marked ? 0xffa20b : 0xf99338;
        var at = P(n.At + n.To * .13f, n.Radius);
        var axis = (P(n.At + n.To) - P(n.At)).Normalized();
        float scale = power * View.Scale / 61;
        // A short, bright point at the chest, then strokes that travel
        // through the silhouette in the direction of the blow.
        if (flash > 0)
        {
            for (int j = 0; j < 6; j++) Dot(at.X, at.Y, scale * (12 + 13 * j), edge, .12f * flash);
            for (int i = 0; i < 12; i++)
            {
                var d = axis.Rotated(i * Tau / 12);
                float len = (i == 0 ? 122 : i % 3 == 0 ? 88 : 39 + i % 4 * 8) * scale * (.64f + burst);
                Ray(at, at + d * len, 9 * scale * flash, edge, flash);
                Ray(at, at + d * (len * .89f), 5 * scale * flash, 0xfffed9, flash);
            }
            Dot(at.X, at.Y, 13 * scale * flash, 0xfff6c4, flash);
        }
        for (int j = 0; j < 14; j++)
        {
            var d = axis.Rotated((j * 13 % 17 - 8) * .138f);
            float len = (70 + j % 5 * 22) * scale;
            var tip = at + d * len * (.14f + burst);
            Ray(tip - d * (len * .59f * fade), tip, (j % 3 + 1.5f) * fade, j % 2 == 0 ? edge : 0xfff2ae, fade * fade);
        }
        if (n.Marked) ShatterGold(n, age, fade);
        if (broken)
        {
            // The seven impact arcs are a short accent inside the broken wheel.
            float r = scale * (48 + 100 * burst);
            for (int i = 0; i < 7; i++)
            {
                float start = i * Tau / 7 + burst * .32f;
                DrawArc(at, r, start, start + .63f, 13, C(0xec5124, fade * fade), 8 * fade, true);
                DrawArc(at, r + 3, start, start + .57f, 13, C(0xffec99, fade), 2 * fade, true);
            }
        }
        Scatter(n.At, n.To, age, fade, broken ? 20 : 10, edge);
    }

    void ShatterGold(Notice n, float age, float fade)
    {
        float t = 1 - Pow(1 - Clamp(age / .26f), 2.25f);
        var at = P(n.At, n.Radius);
        // Split the diamond mark into fours, then let the pieces tumble.
        for (int i = 0; i < 4; i++)
        {
            var a = Vector2.FromAngle(i * PI * .5f + .12f * t);
            var b = a.Rotated(PI * .5f);
            var corner = at + a * (26 + 81 * t);
            var gap = (a + b) * (3 + 18 * t);
            var next = at + b * (26 + 81 * t);
            float alpha = .96f * (1 - t * t);
            DrawLine(corner + gap, next + gap, C(0xffb12c, alpha), 9, true);
            DrawLine(corner + gap, next + gap, C(0xfff8b3, alpha), 2, true);
            var crack = (corner + next) * .5f + gap;
            DrawPolyline([at, at.Lerp(crack, .61f) - a * 12, at.Lerp(crack, .47f) + a * 6, crack],
                C(0xffec89, alpha), 3, true);
        }
        for (int j = 0; j < 23; j++)
        {
            var d = Vector2.FromAngle(j * 2.4f);
            float h = Max(.08f, n.Radius + (j * 7 % 15 - 3) * age - 19 * age * age);
            var p = P(n.At + d * ((.14f + age + .25f * t) * (2 + j * 7 % 6)), h);
            var axis = Vector2.FromAngle(1.73f * j + age * (8 + j % 7));
            float len = (10 + j % 5 * 4) * fade;
            Ray(p, p + axis * len, len * .32f, 0xfff5ac, fade);
            Ray(p, p - axis * len * .7f, len * .32f, 0xf09a15, fade);
        }
    }

    void Scatter(Vector2 at, Vector2 direction, float age, float fade, int count, int tint)
    {
        for (int j = 0; j < count; j++)
        {
            var d = direction.Rotated((j * 7 % 13 - 6) * .37f);
            float speed = 2 + j * 11 % 9;
            float height = (.2f + (j * 5 % 8 + 2) * age - 19 * age * age);
            if (height < 0) continue;
            var pt = at + d * (.27f + speed * age);
            var p = P(pt, height);
            var shadow = P(pt);
            float width = fade * (3 + (j * 3 % 7));
            Dot(shadow.X, shadow.Y, width, 0x090e24, .4f * fade);
            var v = Vector2.FromAngle(j + 11 * age);
            Ray(p, p + v * width * 1.72f, width, j % 4 == 0 ? tint : 0x192339, fade);
            Ray(p, p - v * width * .86f, width, 0xb49674, fade);
        }
    }

    void SwordImpact(Notice n, float age, float fade)
    {
        var tip = View.SwordRest ?? n.At;
        float t = Clamp(age / .13f);
        var d = (tip - n.At).Normalized();
        Ellipse(tip, .27f + 1.82f * (1 - fade * fade * fade), n.Tint, fade * .71f, 4 * fade);
        Scatter(tip, d, age, fade, 18, n.Tint);
        for (int j = 0; j < 8; j++)
        {
            var dir = d.Rotated(j * 2.4f);
            var start = P(tip);
            for (int i = 1; i <= 4; i++)
            {
                var end = P(tip + dir.Rotated(.16f * Sin(j + i * 2.7f)) * (.43f * i * t * (1 + j % 3 * .17f)));
                DrawLine(start, end, C(0x111628, fade), 7 - i, true);
                DrawLine(start, end, C(n.Tint, fade * fade), 2, true);
                start = end;
            }
        }
    }
}
