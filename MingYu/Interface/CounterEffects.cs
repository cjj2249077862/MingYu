using Godot;
using static System.MathF;

partial class Hud
{
    // A soft pool of light keeps the contact point readable without dimming
    // the enemy telegraphs, the player's controls or the HUD.
    void CounterLight()
    {
        if (H is { Action: Move.Punch, ReturnHit: true, Connected: false }) DrawIn();
        float focus = View.Focus;
        if (focus <= .001f) return;
        Vector2 center = P(H.Pos, 1);
        Color inside = C(0x08122b, .03f * focus), edge = C(0x05102e, .45f * focus);
        Color[] fade = [inside, inside, edge, edge];
        Color[] outer = [edge, edge, edge, edge];
        var a = Vector2.Right;
        for (int i = 1; i <= 48; i++)
        {
            var b = Vector2.FromAngle(i * Tau / 48);
            DrawPolygon([center + a * 98, center + b * 98, center + b * 715, center + a * 715], fade);
            DrawPolygon([center + a * 715, center + b * 715, center + b * 2000, center + a * 2000], outer);
            a = b;
        }

        Vector2 bell = View.BellPixel;
        float glow = focus * (.85f + .15f * Sin(Game.Timer * 13));
        for (int i = 1; i <= 10; i++)
            Dot(bell.X, bell.Y, 24 + i * 4.8f, 0xffae31, .04f * glow);
        for (int i = 0; i < 3; i++)
        {
            float start = 2.0944f * i + T * 1.6f;
            DrawArc(bell, 41, start, start + 1.3f, 16, C(0xffdb78, glow * .82f), 2.1f, true);
        }
    }

    // Ballistic trajectories in arena coordinates, projected after camera zoom.
    void GuardSparks(Notice n, float t, float fade)
    {
        for (int j = 0; j < 31; j++)
        {
            var dir = Vector2.FromAngle(n.To.Angle() + j * 2.4f);
            float speed = 3 + (j * 13 % 17) * .65f;
            float rise = (j * 7 % 19) * .51f - 1.7f;
            Vector2 Position(float age) => P(n.At + dir * (.12f + speed * age), Max(.04f, 1.18f + rise * age - 12 * age * age));
            var tip = Position(t);
            var tail = Position(Max(0, t - .012f - .004f * (j % 4)));
            int color = j % 3 == 0 ? 0xff9834 : n.Tint;
            DrawLine(tail, tip, C(color, .22f * fade), 6, true);
            DrawLine(tail, tip, C(0xfff7c6, fade), j % 3 == 0 ? 2.5f : 1.5f, true);
            if (j % 4 == 0) Diamond(tip.X, tip.Y, 4 * fade, color, fade);
        }
    }

    void DrawIn()
    {
        float k = Clamp(H.Age / CounterImpact.Contact);
        var at = View.FistPixel;
        for (int j = 0; j < 17; j++)
        {
            float u = Clamp(k * 1.23f - .06f * (j % 5));
            var ray = Vector2.FromAngle(j * 2.4f + .45f * u);
            var head = at + ray * (6 + (88 + j % 4 * 16) * (1 - u) * (1 - u));
            var tail = head + ray.Rotated(-.34f) * (26 * (1 - u));
            DrawLine(head, tail, C(0xffc548, Sin(PI * u) * .8f), 2, true);
            Diamond(head.X, head.Y, 3.5f * Sin(PI * u), 0xffed99, .95f);
        }
        for (int i = 1; i <= 5; i++) Dot(at.X, at.Y, 7 * i, 0xffac26, k * .105f);
        Dot(at.X, at.Y, 3 + 6 * k, 0xfff9cb, k);
    }

    void BellBurst(Notice n, float age, float fade)
    {
        var at = P(n.At, 1.25f);
        float flash = Clamp(1 - age / .084f);
        float ramp = Clamp(age / CounterImpact.Travel);
        float r = Max(.02f, n.Radius * ramp);
        float aim = n.To.Angle();
        // Keep the full damage boundary readable, with the bright leading
        // edge generally facing the impact. Only the enemy gets the big flare.
        Ellipse(n.At, r, 0xffb245, .75f * fade, 2.5f);
        Ellipse(n.At, r * .94f, 0xffae3e, .27f * fade, 15 * fade);
        Ellipse(n.At, r, 0xfff6ce, fade, 4.5f * fade, aim - 1.16f, aim + 1.16f, .18f);
        Ellipse(n.At, r * .86f, n.Tint, .64f * fade, 2 * fade, aim - .96f, aim + .96f, .38f);
        if (flash <= 0) return;
        for (int j = -4; j <= 4; j++)
        {
            var dir = Vector2.FromAngle(aim + j * .15f);
            var tip = P(n.At + dir * r, 1.25f + ramp * (.4f + .12f * j));
            Ray(at.Lerp(tip, .24f + .07f * Abs(j)), tip, 4, 0xffe89e, flash);
        }
        for (int i = 1; i <= 6; i++) Dot(at.X, at.Y, 11 * i, 0xffdf76, flash * .11f);
        Ray(at, at + Vector2.Right * 86, 4, Cream, flash);
        Ray(at, at - Vector2.Right * 86, 4, Cream, flash);
    }
}
