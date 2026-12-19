using Godot;
using static System.MathF;

partial class Hud
{
    // A close target can hide the whole spear line. Carry the light down
    // the real blade for its contact pose, without repeating the parry star.
    void WeaponAfterglow(Mob e)
    {
        if (View.StaffPoint(e) is not Vector2 tip || View.HandPoint(e) is not Vector2 grip) return;
        float fade = e.Clock / e.ImpactDuration;
        float size = e.Boss ? 24 : e.Elite ? 17 : 13;
        var start = grip.Lerp(tip, e.Linear ? .66f : .26f);
        if (tip.DistanceSquaredTo(start) > 4)
        {
            DrawLine(start, tip, C(0xff4210, .39f * fade), size * .62f, true);
            DrawLine(start, tip, C(0xffad39, fade), size * .24f, true);
            DrawLine(start, tip, C(0xfffada, fade), 1.7f, true);
        }
        Halo(tip, size * 1.7f, 0xff4112, .87f * fade);
        Halo(tip, size * .6f, 0xfff7b0, fade);
    }

    void WeaponWarning(Mob e)
    {
        float p = AttackWarnings.Charge(e);
        if (e.Attack == Strike.Quake) QuakeStones(e.Place, e.Reach, p);
        if (View.StaffPoint(e) is not Vector2 tip) return;
        if (e.Attack == Strike.Hex)
        {
            PaperSeal(e, tip, p);
            return;
        }
        if (View.HandPoint(e) is not Vector2 grip) return;
        bool gold = B.ParryCue(e);
        float force = e.Boss ? 1 : e.Elite ? .72f : .42f;
        float size = 12 + force * 22;
        int tint = gold ? 0xffba47 : 0xff351c;
        int light = gold ? 0xfffce0 : 0xff9360;
        float heat = gold ? 1 : .42f + .54f * p;
        // A crowded pack can occlude the entire floor mark. Keep just the
        // threatened rim legible across silhouettes and player attack trails.
        if (!e.Boss && e.Guardable && e.Covers(H.Pos) && B.Foes.Count >= 4)
        {
            float opacity = gold ? .85f : .46f + .26f * p;
            if (e.Linear)
            {
                var offset = e.Aim.Orthogonal() * e.HalfWidth;
                for (int i = -1; i <= 1; i += 2)
                {
                    var start = e.Place + i * offset;
                    DrawLine(P(start, AttackWarnings.Height), P(start + e.Aim * e.Reach, AttackWarnings.Height), C(tint, opacity), 1.7f, true);
                }
            }
            else
                Ellipse(e.Place, e.Reach, tint, opacity, 2, e.Aim.Angle()-e.HalfAngle, e.Aim.Angle()+e.HalfAngle, AttackWarnings.Height);
        }
        Vector2 d = (tip - grip).Normalized();
        Vector2 side = d.Orthogonal();
        var root = grip.Lerp(tip, e.Linear ? .75f : .22f);
        // Follow the animated bone, including the backhand and the brief
        // strike travel. No stale trail remains after a stagger or break.
        if (tip.DistanceSquaredTo(root) > 4)
        {
            DrawLine(root, tip, C(tint, .17f * heat), size * .5f, true);
            DrawLine(root, tip, C(tint, heat), 3 + force * 3, true);
            DrawLine(root, tip, C(light, heat), 1.4f + force, true);
            if (e.Boss && !gold)
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    var prev = root;
                    for (int i = 1; i <= 24; i++)
                    {
                        float u = i / 24f;
                        float curl = Sin(u * 14 - p * 13 + j) * 8 + 19;
                        var v = root.Lerp(tip,u) + side * (j * curl * Sin(u * PI));
                        DrawLine(prev, v, C(tint, heat * (.3f + .36f * u)), 1.5f, true);
                        prev = v;
                    }
                }
            }
        }
        Halo(tip, size * 1.65f, tint, heat * .81f);
        Halo(tip, size * .51f, light, heat);
        if (gold)
        {
            var star = tip.Lerp(root, .21f);
            Halo(star, size, Gold, .88f);
            for (int i = 0; i < 4; i++)
            {
                var ray = Vector2.FromAngle(.41f + i * PI / 2);
                var edge = ray.Orthogonal() * (size * .095f);
                DrawColoredPolygon([star - edge, star + ray * (size * (i % 2 == 0 ? 1 : 1.65f)), star + edge],
                    C(0xffffec));
            }
        }
        else
        {
            int count = e.Boss ? 11 : 3;
            for (int i = 0; i < count; i++)
            {
                float t = (p * 2.3f + i * .618f) % 1;
                var ray = Vector2.FromAngle(i * 2.4f + e.Id);
                var spark = tip + ray * (size * (1.6f - 1.52f * t));
                DrawLine(spark, spark + ray * (2 + 6 * t), C(light, Sin(t * PI) * heat), 1.6f, true);
            }
        }
        if (e.Linear)
        {
            var point = P(e.Place + e.Aim * (p * e.Reach), .065f);
            Halo(point, 17, tint, .95f);
            Diamond(point.X, point.Y, 4.7f, 0xffefda);
        }
    }

    void QuakeStones(Vector2 center, float reach, float p, float fall = 0)
    {
        for (int i = 0; i < 9; i++)
        {
            var point = center + Vector2.FromAngle(i * Tau / 9 + .15f) * (reach * (.62f + .13f * Sin(7 * i) + .19f * fall));
            float lift = Mathf.SmoothStep(.04f + .04f * i, .89f, p);
            if (lift < .1f) continue;
            float height = lift * (.74f + .19f * Cos(12 * p + i)) + fall * (2.6f - 4.8f * fall);
            if (height <= 0) continue;
            var at = P(point, height);
            float r = (7 + 4 * Cos(i * 5)) * lift * (1 - fall * fall);
            Halo(P(point), r * 1.7f, Black, .82f);
            Halo(at, r * 1.7f, 0xff2714, .85f);
            Vector2 a = at + new Vector2(-r, -.24f*r), b = at + new Vector2(.9f*r,-.53f*r);
            Vector2 mid = at + new Vector2(.12f*r,.3f*r);
            DrawColoredPolygon([a, at + new Vector2(-.28f*r,-.76f*r), b, mid], C(0x835451));
            DrawColoredPolygon([a, mid, b, at + new Vector2(0,r)], C(0x35182a));
            DrawLine(a, at + new Vector2(0,r), C(0xff4629), 1.45f, true);
        }
    }
}
