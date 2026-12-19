using Godot;
using static System.MathF;

partial class Hud
{
    void StrikeSparks(InkRelease hit)
    {
        var m = hit.Mark;
        float t = hit.Phase(B.WorldClock);
        bool king = m.Source == Role.King;
        bool heavy = m.Attack is Strike.Verdict or Strike.Quake;
        if (m.Attack == Strike.Quake) QuakeStones(m.Place, m.Reach, 1, t);
        float size = heavy ? 1.35f : king ? 1 : .64f;
        float dir = m.Attack == Strike.Follow ? -1 : 1;
        int count = heavy ? 46 : king ? 28 : 12;
        for (int i = 0; i < count; i++)
        {
            float u = (i * .618034f + .32f) % 1;
            float v = (i * .414214f + .54f) % 1;
            float w = (i * .732051f + .19f) % 1;
            Vector2 pos, velocity;
            if (m.Floor)
            {
                var ray = Vector2.FromAngle(u * Tau);
                pos = m.Place + ray * (m.Reach * (.08f + .83f * w));
                velocity = ray * (size * (.42f + 1.27f * v));
            }
            else if (m.Linear)
            {
                var side = m.Aim.Orthogonal() * (i % 2 == 0 ? 1 : -1);
                pos = m.Place + m.Aim * (m.Reach * (.42f + .57f * u)) + side * (.38f * w);
                velocity = m.Aim * (.64f + v) + side * (.16f + .86f * w);
            }
            else
            {
                var ray = m.Aim.Rotated(dir * (1 - 2 * u) * m.HalfAngle);
                pos = m.Place + ray * (m.Reach * (.81f + .21f * v));
                velocity = (ray * (.18f + .67f * w) + dir * ray.Orthogonal() * (.7f + 1.8f * v)) * size;
            }
            float k = Min(1, t * (1 + .55f * w));
            float height = hit.ContactHeight + k * (size * (.65f + 2.14f * v) - 2.15f * k);
            if (!m.Linear && !m.Floor)
                height += dir * m.Aim.Cross(pos - m.Place) / m.Reach * (.18f + .32f * size);
            if (height < 0 || k >= 1) continue;
            var point = pos + velocity * (k * (1.48f - .48f * k));
            var pixel = P(point, height);
            var end = P(point - velocity * (.05f + .12f * w), Max(0, height - .12f * (v - k)));
            float light = 1 - k * k;
            int tint = i % 3 == 0 ? 0xff451b : i % 3 == 1 ? 0xffab35 : 0xfff3b0;
            Halo(pixel, (5 + 8 * v) * size, 0xff4d14, light * .56f);
            DrawLine(end.Lerp(pixel,k), pixel, C(tint, light), (1.2f + 1.5f * w) * size, true);
            if (i % 4 == 0) Diamond(pixel.X, pixel.Y, size * (2.2f + w) * light, 0xffed97, light);
        }
        t = hit.StrokePhase(B.WorldClock);
        if (m.Floor || t >= .93f) return;
        float fade = 1 - Mathf.SmoothStep(.18f, .93f, t);
        float head = .5f + .5f * Mathf.SmoothStep(0, .53f, t);
        var rayAt = m.Linear ? m.Aim : m.Aim.Rotated(dir * (1 - 2 * head) * m.HalfAngle);
        var at = m.Place + rayAt * (m.Reach * (m.Linear ? .983f : .97f));
        float h = hit.Height(t);
        if (!m.Linear) h += dir * m.Aim.Cross(rayAt) * (.18f + .32f * size) * (1 - t);
        var spark = P(at, h);
        float radius = (m.Linear ? 40 : 32) * size * fade;
        Halo(spark, radius * 1.8f, 0xff5513, .74f * fade);
        Halo(spark, radius * .71f, 0xffb329, fade);
        Halo(spark, radius * .28f, 0xfffee0, fade);
    }
}
