using Godot;
using static System.MathF;

// Wordless linked-attack warning. The enemy wears a small seal above its
// health bars: one little blade per strike the AI has committed to. A blade
// that already landed dims to bronze, the current one burns (hotter for a
// follow-up), and blades still owed are hollow. As soon as the opening blow
// resolves, the same idiom grows into a warm bottom seal so it remains visible
// through hit stop, slow motion and an E counter. No labels, numbers or fonts.
partial class Hud
{
    internal const float ChainFirstHeight = 34f, ChainSecondHeight = 38f, ChainAlertHeight = 62f;
    internal const float ChainBadgeGap = 8f, ChainAlertY = 738f;
    internal const float ChainFirstGlyphRadius = 6f, ChainSecondGlyphRadius = 7.1f, ChainAlertGlyphRadius = 13.5f;
    internal const float ChainFirstGlyphStep = 20f, ChainSecondGlyphStep = 22f, ChainAlertGlyphStep = 46f;
    const int ChainInk = 0x101923, ChainHotInk = 0x37150f;
    const int ChainAmber = 0xffb25e, ChainGold = 0xffcf80;

    internal static float ChainGlyphRowWidth(int total, float radius, float step) =>
        Max(1, total - 1) * step + radius * 2f;
    internal static float ChainBadgeHeight(AttackChainState state) => state.IsFollowUp ? ChainSecondHeight : ChainFirstHeight;
    float ChainBadgeWidth(AttackChainState state)
    {
        bool follow = state.IsFollowUp;
        return ChainGlyphRowWidth(state.Total, follow ? ChainSecondGlyphRadius : ChainFirstGlyphRadius,
            follow ? ChainSecondGlyphStep : ChainFirstGlyphStep) + (follow ? 20f : 17f) * 2;
    }
    float ChainAlertWidth(AttackChainState state) =>
        ChainGlyphRowWidth(state.Total, ChainAlertGlyphRadius, ChainAlertGlyphStep) + 52f * 2;

    static bool IsFollowUpStrike(Mob e) => e.Attack is Strike.Follow or Strike.Verdict;
    static float ChainProgress(Mob e)
    {
        if (!IsFollowUpStrike(e)) return 0;
        float total = Max(.001f, e.Duration + GuardState.Travel);
        return Clamp(1 - e.TimeToHit / total);
    }

    static Vector2[] ChainOctagon(float x, float y, float w, float h, float cut) =>
    [
        new(x + cut, y), new(x + w - cut, y), new(x + w, y + cut), new(x + w, y + h - cut),
        new(x + w - cut, y + h), new(x + cut, y + h), new(x, y + h - cut), new(x, y + cut)
    ];

    void ChainPlate(float x, float y, float w, float h, float cut, int fill, float fillAlpha,
        int border, float borderAlpha, float thickness)
    {
        var oct = ChainOctagon(x, y, w, h, cut);
        DrawColoredPolygon(oct, C(fill, fillAlpha));
        var path = new Vector2[oct.Length + 1];
        for (int i = 0; i < oct.Length; i++) path[i] = oct[i];
        path[^1] = oct[0];
        DrawPolyline(path, C(border, borderAlpha), thickness, true);
    }

    // A tiny downward blade: pointed tip, bright fuller, short grip and guard.
    // Filled gold = current opening blow; muted bronze = already landed;
    // hollow amber = still owed; pulsing orange with a halo = follow-up now.
    void ChainGlyph(float cx, float cy, float r, bool spent, bool current, bool follow, float pulse, int ink)
    {
        if (current)
        {
            if (follow) Halo(new(cx, cy), r * 3.15f, 0xff7a26, .56f);
            else Halo(new(cx, cy), r * 2.3f, 0xffbf5b, .28f + .08f * pulse);
        }
        float rr = current ? r * (1f + (follow ? .065f : .035f) * pulse) : r;
        var blade = new Vector2[]
        {
            new(cx - rr * .29f, cy - rr * 1.04f), new(cx + rr * .29f, cy - rr * 1.04f),
            new(cx + rr * .58f, cy - rr * .23f), new(cx, cy + rr * 1.50f),
            new(cx - rr * .58f, cy - rr * .23f)
        };
        if (current || spent)
        {
            int outer = current ? (follow ? 0xffa23f : 0xffd17a) : 0xb98951;
            int core = current ? 0xffffe9 : 0xe3bf86;
            float alpha = current ? 1f : .68f;
            DrawColoredPolygon(blade, C(outer, alpha));
            Line(cx - rr * .13f, cy - rr * .77f, cx - rr * .13f, cy + rr * .48f, core, rr * .21f, alpha * .88f);
            Line(cx - rr * .86f, cy - rr * 1.11f, cx + rr * .86f, cy - rr * 1.11f, outer, rr * .34f, alpha);
            Line(cx, cy - rr * 1.48f, cx, cy - rr * 1.02f, outer, rr * .28f, alpha);
            Dot(cx, cy - rr * 1.59f, rr * .27f, outer, alpha);
        }
        else
        {
            // Hollow blade: dark inside so it reads as a strike still owed.
            DrawColoredPolygon(blade, C(ink, .97f));
            var outline = new Vector2[] { blade[0], blade[1], blade[2], blade[3], blade[4], blade[0] };
            int tint = 0xe6a45d;
            float a = .60f + .32f * pulse;
            DrawPolyline(outline, C(tint, a), Max(1.35f, rr * .25f), true);
            Line(cx - rr * .86f, cy - rr * 1.11f, cx + rr * .86f, cy - rr * 1.11f, tint, Max(1.3f, rr * .30f), a * .9f);
            Line(cx, cy - rr * 1.48f, cx, cy - rr * 1.02f, tint, Max(1.2f, rr * .24f), a * .85f);
            Dot(cx, cy - rr * 1.59f, rr * .25f, tint, a);
        }
    }

    void ChainGlyphs(float left, float y, AttackChainState state, float radius, float step, float pulse, int ink)
    {
        for (int i = 1; i <= state.Total; i++)
        {
            float cx = left + radius + (i - 1) * step;
            bool current = i == state.Hit, owed = i > state.Hit;
            ChainGlyph(cx, y, radius, !current && !owed, current, state.IsFollowUp, pulse, ink);
        }
    }

    void ChainBadge(Mob e, Vector2 bar, AttackChainState state)
    {
        bool follow = state.IsFollowUp;
        float w = Ceiling(ChainBadgeWidth(state)), h = ChainBadgeHeight(state);
        float x = bar.X - w * .5f, y = bar.Y - ChainBadgeGap - h;
        // Do not leave a detached seal where the model has left the viewport;
        // the big follow-up seal at the bottom still covers that case.
        if (x < 8 || x + w > 1592 || y < 8 || y > 824) return;
        float pulse = .5f + .5f * Sin(Game.Timer * 13f + e.Id * .73f);
        float cy = y + h * .5f;
        int border = follow ? ChainAmber : 0xcda45f;
        if (follow)
        {
            Halo(new(x + w * .5f, cy), w * .92f + 10 * pulse, 0xff762f, .23f + .10f * pulse);
            ChainPlate(x - 4, y - 4, w + 8, h + 8, 9, ChainHotInk, .34f + .15f * pulse,
                ChainGold, .24f + .24f * pulse, 1.3f);
        }
        else
        {
            // Still an advance notice, not decoration: a slow gold breath
            // draws the eye to how many blades are queued before the first hit.
            Halo(new(x + w * .5f, cy), w * .88f + 5 * pulse, 0xffbf5a, .19f + .06f * pulse);
            ChainPlate(x - 3, y - 3, w + 6, h + 6, 10, ChainInk, .22f + .10f * pulse,
                ChainGold, .22f + .16f * pulse, 1.1f);
        }
        ChainPlate(x, y, w, h, follow ? 9f : 8f, follow ? ChainHotInk : ChainInk, follow ? .98f : .95f,
            border, follow ? .96f : .84f, follow ? 2f : 1.4f);
        float r = follow ? ChainSecondGlyphRadius : ChainFirstGlyphRadius;
        float step = follow ? ChainSecondGlyphStep : ChainFirstGlyphStep;
        float left = x + (w - ChainGlyphRowWidth(state.Total, r, step)) * .5f;
        ChainGlyphs(left, cy - (follow ? 1.2f : .8f), state, r, step, pulse, follow ? ChainHotInk : ChainInk);
        if (follow && IsFollowUpStrike(e))
        {
            float fill = Max(0, w - 20) * ChainProgress(e);
            Box(x + 10, y + h - 5, w - 20, 2, 0x612b1c, .92f);
            Box(x + 10, y + h - 5, fill, 2, 0xffd27a, .98f);
        }
    }

    void ChainAlert(Mob e, AttackChainState state)
    {
        float w = Ceiling(ChainAlertWidth(state));
        float x = 800 - w * .5f, y = ChainAlertY, h = ChainAlertHeight;
        float pulse = .5f + .5f * Sin(Game.Timer * 13f);
        float cy = y + h * .5f;
        Halo(new(800, cy), w * .58f + 10 * pulse, 0xff762f, .25f + .10f * pulse);
        ChainPlate(x - 5, y - 5, w + 10, h + 10, 14, ChainHotInk, .28f + .13f * pulse,
            ChainGold, .32f + .28f * pulse, 1.4f);
        ChainPlate(x, y, w, h, 11, ChainHotInk, .97f, ChainAmber, .98f, 2.2f);
        // Echo the hot outer edge with a second thin inner fire line.
        ChainPlate(x + 5, y + 5, w - 10, h - 10, 7, ChainHotInk, .08f,
            0xffd27a, .22f + .18f * pulse, 1f);
        float r = ChainAlertGlyphRadius, step = ChainAlertGlyphStep;
        float left = x + (w - ChainGlyphRowWidth(state.Total, r, step)) * .5f;
        ChainGlyphs(left, cy - 2f, state, r, step, pulse, ChainHotInk);
        if (IsFollowUpStrike(e))
        {
            float fill = Max(0, w - 42) * ChainProgress(e);
            Box(x + 21, y + h - 7, w - 42, 2.5f, 0x652b1d, .94f);
            Box(x + 21, y + h - 7, fill, 2.5f, 0xffd27a, .99f);
        }
    }

    void AttackChainCues()
    {
        Mob urgent = null;
        AttackChainState urgentState = AttackChainState.None;
        foreach (var e in B.Foes)
        {
            var state = EnemyAttackChain.Read(e);
            if (!state.Active) continue;
            Vector2 bar = markers.TryGetValue(e, out var marker) ? marker : View.MaskBar(e);
            ChainBadge(e, bar, state);
            if (state.IsFollowUp && (urgent == null || e.TimeToHit < urgent.TimeToHit))
            {
                urgent = e;
                urgentState = state;
            }
        }
        if (urgent != null) ChainAlert(urgent, urgentState);
    }
}
