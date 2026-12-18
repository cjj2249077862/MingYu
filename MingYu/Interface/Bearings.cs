using Godot;
using System;
using static System.MathF;

partial class Hud
{
    void StaffCue(Mob e, float progress, bool parry)
    {
        if (View.StaffPoint(e) is not Vector2 p) return;
        if (e.Attack == Strike.Thrust)
        {
            float a = Mathf.SmoothStep(.25f, .88f, progress);
            int tint = parry ? Gold : 0xff6946;
            Dot(p.X, p.Y, 10 + a * 8, tint, a * .26f);
            Diamond(p.X, p.Y, 3 + a * 3, Cream, a);
            if (!parry) return;
            Line(p.X - 18, p.Y, p.X + 18, p.Y, Gold, 2);
            Line(p.X, p.Y - 11, p.X, p.Y + 11, Cream, 2);
            return;
        }
        // A paper seal leaves the caster's staff and falls on the locked
        // location. Hatching stays visible until the normal damage tick.
        var at = P(e.Place, 1.54f * (1 - progress) + .15f);
        float fly = Mathf.SmoothStep(.13f, .94f, progress);
        var paper = p.Lerp(at, fly) + Vector2.Up * (Sin(PI * fly) * 64);
        var side = new Vector2(6, Sin(progress * 16) * 2);
        var up = side.Orthogonal() * 1.86f;
        Dot(p.X, p.Y, 17, 0xfa6ef3, .38f);
        DrawColoredPolygon([paper - up - side, paper - up + side, paper + up + side, paper + up - side], C(0xffd499));
        DrawLine(paper - up * .64f, paper + up * .61f, C(Red), 2.6f);
        Diamond(paper.X, paper.Y, 4.5f, Red);
    }

    // One chevron per visible approach, not one arrow per monster.
    // A gold edge glint is a gate about to open. Ember red means a mob.
    void Bearings()
    {
        if (B.Field.Fixed) return;
        Vector2 hero = P(H.Pos, .94f);
        Span<Vector2> placed = stackalloc Vector2[16];
        int count = 0;
        if (B.Lamps != null)
            foreach (var e in B.Foes)
                if (e.Lamp) Bearing(hero, P(e.Pos, 1.64f), Jade, true, placed, ref count);
        foreach (var e in B.Foes)
        {
            if (e.Lamp) continue;
            Bearing(hero, P(e.Pos, e.Tough ? 1.66f : .96f), e.Tough ? 0xff914c : 0xf35d35,
                e.Tough, placed, ref count);
        }
        foreach (var door in B.Doors)
            Bearing(hero, P(door.point), Gold, false, placed, ref count);
    }

    void Bearing(Vector2 hero, Vector2 target, int color, bool elite, Span<Vector2> placed, ref int count)
    {
        if (count >= placed.Length || target.X is >= 24 and <= 1576 && target.Y is >= 54 and <= 852) return;
        Vector2 u = (target - hero).Normalized();
        float x = Abs(u.X) < .0001f ? float.PositiveInfinity : ((u.X > 0 ? 1566 : 34) - hero.X) / u.X;
        float y = Abs(u.Y) < .0001f ? float.PositiveInfinity : ((u.Y > 0 ? 790 : 119) - hero.Y) / u.Y;
        var tip = hero + u * Min(x, y);
        if (tip.X < 266 && tip.Y < 275) tip.X = 266;
        // Reserve the drum corner for the entire encounter so arrows don't
        // jump each time a new wave is ready to be called.
        if (B.Assault != null && tip.X > 1290) tip.Y = Min(tip.Y, 702);
        tip = ClearSkillBar(tip, ShowSkillNames || H.Counter > 0);
        for (int i = 0; i < count; i++)
            if (placed[i].DistanceSquaredTo(tip) < 95 * 95 || u.Dot((placed[i] - hero).Normalized()) > .963f) return;
        placed[count++] = tip;
        var n = u.Orthogonal();
        float r = elite ? 14 : 11;
        tip += u * (2.4f * Sin(T * 6));
        var a = tip - u * (1.44f * r) + n * r;
        var b = tip - u * (1.44f * r) - n * r;
        DrawColoredPolygon([tip + u * 3, a + n * 3 - u * 2, b - n * 3 - u * 2], C(Black, .83f));
        DrawColoredPolygon([tip, a, b], C(color));
        if (elite) Diamond(tip.X - u.X * 27, tip.Y - u.Y * 27, 5, Gold);
    }
}
