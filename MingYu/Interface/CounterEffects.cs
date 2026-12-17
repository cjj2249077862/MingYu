using Godot;
using static System.MathF;

partial class Hud
{
    // A soft pool of light keeps the contact point readable without dimming
    // the enemy telegraphs, the player's controls or the HUD.
    void CounterLight()
    {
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

    void BellBurst(Notice n, float k, float fade)
    {
        var at = P(n.At, 1.22f);
        float flash = fade * fade * fade;
        for (int j = 0; j < 15; j++)
        {
            var v = Vector2.FromAngle(Tau * j / 15) * (90 + 37 * (j % 4));
            DrawLine(at + v * k, at + v * (.72f + .28f * k), C(n.Tint, flash), j % 3 == 0 ? 5 : 2, true);
        }
        for (int i = 1; i <= 7; i++) Dot(at.X, at.Y, 15 * i, 0xffdf76, flash * .12f);
        DrawLine(at - Vector2.Right * 200, at + Vector2.Right * 200, C(Cream, flash), 4.5f, true);
        Ellipse(n.At, 1.2f + 3.2f * (1 - fade * fade), n.Tint, fade, 6 * fade, height: .12f);
    }
}
