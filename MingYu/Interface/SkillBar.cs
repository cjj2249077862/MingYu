using Godot;
using static System.MathF;

partial class Hud
{
    // Align with the bell by the life bar. Leave the bottom-left corner
    // for the practice controls and the upper-left for schools and gifts.
    const float SkillX = 55, FirstSkillY = 570, SkillPitch = 76, SkillRadius = 29;
    const float LastSkillY = FirstSkillY + 2 * SkillPitch;
    bool ShowSkillNames => B.Training || Page == Screen.Pause;

    // Bearings point to offscreen threats. Ease them around the inner edge
    // of the stack, keeping space for their dark outline and pulse.
    internal static Vector2 ClearSkillBar(Vector2 tip, bool captions)
    {
        float edge = SkillX + (captions ? 97 : 52);
        if (tip.X >= edge) return tip;
        float inset = Mathf.SmoothStep(FirstSkillY - 128, FirstSkillY - 56, tip.Y)
            * (1 - Mathf.SmoothStep(LastSkillY + 56, LastSkillY + 110, tip.Y));
        tip.X = Max(tip.X, Mathf.Lerp(34, edge, inset));
        return tip;
    }

    void SkillBar()
    {
        bool counter = H.Counter > 0;
        bool full = H.Energy == 4;
        Skill(FirstSkillY, "Q", "锁魂", H.CoolQ, 1 - H.CoolQ / Fighter.PullCooldown, false);
        // A counter can interrupt the normal E cooldown. Show the window
        // instead of an unavailable punch until it expires or is spent.
        Skill(FirstSkillY + SkillPitch, "E", counter ? "反击" : "震魂", counter ? 0 : H.CoolE,
            counter ? H.Counter / Fighter.CounterWindow : 1 - H.CoolE / Fighter.PunchCooldown, counter);
        Skill(LastSkillY, "R", full ? "归寂" : ShowSkillNames ? $"{H.Energy}/4" : "", 0, H.Energy / 4f, full);
    }

    void Skill(float y, string key, string name, float cooldown, float progress, bool lit)
    {
        var center = new Vector2(SkillX, y);
        bool bell = key == "R";
        bool counter = key == "E" && lit;
        bool cooling = cooldown > 0;
        const int ash = 0x97a8ba, copper = 0xcb995c;
        int tint = lit ? 0xffe5a3 : bell ? ash : Gold;
        if (lit) Halo(center, 49, 0xff9622, .58f + .14f * Sin(T * 7));
        Dot(SkillX, y, SkillRadius + 3, 0x050e19, .85f);
        Dot(SkillX, y, SkillRadius, lit ? 0x902b1c : Black, lit ? .96f : .77f);
        if (lit) Halo(center, 27, 0xf76f12, .52f);

        const float start = -PI / 2;
        if (bell)
        {
            // Four separate arcs echo the four diamonds at the life bar.
            for (int i = 0; i < 4; i++)
            {
                float a = start + i * PI / 2;
                DrawArc(center, SkillRadius, a + .079f, a + PI / 2 - .079f, 16,
                    C(i < progress * 4 ? Gold : 0x626e7e), 3, true);
            }
        }
        else
        {
            DrawArc(center, SkillRadius, 0, Tau, 48, C(cooling || counter ? 0x536171 : copper), 1.6f, true);
            if ((cooling || counter) && progress > 0)
                DrawArc(center, SkillRadius, start, start + Clamp(progress) * Tau, 48,
                    C(counter ? Gold : Jade), 3, true);
        }
        if (lit)
            DrawArc(center, SkillRadius + 3, 0, Tau, 48, C(Gold, .55f + .3f * Sin(T * 7)), 1.5f, true);

        if (cooling)
            Label($"{Max(.1f, cooldown):0.0}", SkillX, y - 1, 21, Cream, 1);
        else if (bell) Insignia(SkillX, y + 1, 20, tint);
        else if (key == "Q") ChainIcon(center + new Vector2(2, -2), tint);
        else PunchIcon(center, tint);

        // Keep the hotkey legible at 720p, even over lamps or hit flashes.
        float x = SkillX - 26;
        Box(x - 13, y + 10, 26, 26, Black);
        Box(x - 11, y + 12, 22, 22, lit ? Gold : cooling || bell ? 0xb4c1cd : Cream);
        Label(key, x, y + 22, 17, Black, 1, shadow: false);
        if (ShowSkillNames || counter)
        {
            Box(SkillX + 34, y - 14, 42, 28, Black, .76f);
            Label(name, SkillX + 55, y, 17, lit ? Gold : Cream, 1);
        }
    }

    void ChainIcon(Vector2 center, int tint)
    {
        var along = new Vector2(1, -1).Normalized();
        var side = along.Orthogonal() * 5;
        for (int i = -1; i <= 1; i += 2)
        {
            var p = center + along * (9 * i);
            var a = p - along * 5;
            var b = p + along * 5;
            DrawArc(a, 5, PI * .25f, PI * 1.25f, 12, C(tint), 3.3f, true);
            DrawArc(b, 5, PI * 1.25f, PI * 2.25f, 12, C(tint), 3.3f, true);
            DrawLine(a - side, b - side, C(tint), 3.3f, true);
            DrawLine(a + side, b + side, C(tint), 3.3f, true);
        }
        DrawLine(center - along * 10, center + along * 10, C(tint), 3.2f, true);
    }

    void PunchIcon(Vector2 center, int tint)
    {
        float x = center.X + 1, y = center.Y;
        for (int i = 0; i < 4; i++)
        {
            float top = y - 14 + Abs(i - 1) * 1.5f;
            Box(x - 12 + i * 6.5f, top, 5, y - 2 - top, tint);
        }
        DrawColoredPolygon([new(x - 12, y), new(x + 12, y), new(x + 7, y + 10),
            new(x - 7, y + 10), new(x - 12, y + 5)], C(tint));
        Line(x - 15, y + 3, x - 6, y - 5, Black, 9);
        Line(x - 15, y + 3, x - 6, y - 5, tint, 5);
        Line(x - 14, y + 2, x - 7, y + 9, tint, 5);
        Box(x - 7, y + 12, 14, 3, tint);
    }
}
