using Godot;
using static System.MathF;

// Keep the blades with their owner. Only echo an urgent follow-up below
// the action when the overhead row would be clipped by the viewport.
partial class Hud
{
    internal const float ChainFirstHeight = 34f, ChainSecondHeight = 38f, ChainAlertHeight = 62f;
    internal const float ChainBadgeGap = 8f, ChainAlertY = 738f;
    internal const float ChainFirstGlyphRadius = 8f, ChainSecondGlyphRadius = 9.5f, ChainAlertGlyphRadius = 13.5f;
    internal const float ChainFirstGlyphStep = 24f, ChainSecondGlyphStep = 27f, ChainAlertGlyphStep = 46f;
    internal static float ChainGlyphRowWidth(int total, float radius, float step) =>
        Max(1, total - 1) * step + radius * 2f;
    internal static float ChainBadgeHeight(AttackChainState state) => state.IsFollowUp ? ChainSecondHeight : ChainFirstHeight;
    float ChainBadgeWidth(AttackChainState state)
    {
        bool follow = state.IsFollowUp;
        return ChainGlyphRowWidth(state.Total, follow ? ChainSecondGlyphRadius : ChainFirstGlyphRadius,
            follow ? ChainSecondGlyphStep : ChainFirstGlyphStep) + (follow ? 20f : 17f) * 2;
    }

    void ChainGlyph(float cx, float cy, float r, bool spent, bool current, bool parry, float pulse)
    {
        int accent = parry ? 0xffc04f : 0xff4227;
        Halo(new(cx, cy), r * 2.55f, Black, .94f);
        if (current) Halo(new(cx, cy), r * (2.3f + .5f * pulse), accent, .82f);
        float rr = current ? r * (1f + .06f * pulse) : r;
        var blade = new Vector2[]
        {
            new(cx - rr * .29f, cy - rr * 1.04f), new(cx + rr * .29f, cy - rr * 1.04f),
            new(cx + rr * .58f, cy - rr * .23f), new(cx, cy + rr * 1.50f),
            new(cx - rr * .58f, cy - rr * .23f)
        };
        if (current || spent)
        {
            int outer = current ? accent : 0x978e83;
            int core = current ? 0xffffe9 : 0xb4a792;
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
            DrawColoredPolygon(blade, C(Black, .88f));
            var outline = new Vector2[] { blade[0], blade[1], blade[2], blade[3], blade[4], blade[0] };
            int tint = 0xe6a45d;
            float a = .60f + .32f * pulse;
            DrawPolyline(outline, C(tint, a), Max(1.35f, rr * .25f), true);
            Line(cx - rr * .86f, cy - rr * 1.11f, cx + rr * .86f, cy - rr * 1.11f, tint, Max(1.3f, rr * .30f), a * .9f);
            Line(cx, cy - rr * 1.48f, cx, cy - rr * 1.02f, tint, Max(1.2f, rr * .24f), a * .85f);
            Dot(cx, cy - rr * 1.59f, rr * .25f, tint, a);
        }
    }

    void ChainGlyphs(Mob e, AttackChainState state, Vector2 center, float r, float step)
    {
        float pulse = .5f + .5f * Sin((float)B.WorldClock * 13f + e.Id * .73f);
        for (int i = 1; i <= state.Total; i++)
        {
            float offset = i - (state.Total + 1) * .5f;
            ChainGlyph(center.X + offset * step, center.Y + Abs(offset) * 2, r,
                i < state.Hit, i == state.Hit, B.ParryCue(e), pulse);
        }
    }

    bool ChainBadge(Mob e, Vector2 bar, AttackChainState state)
    {
        float w = ChainBadgeWidth(state), h = ChainBadgeHeight(state);
        float top = bar.Y - ChainBadgeGap - h;
        if (bar.X < w * .5f + 8 || bar.X > 1592 - w * .5f || top < 8 || top > 824) return false;
        bool follow = state.IsFollowUp;
        ChainGlyphs(e, state, new(bar.X, top + h * .5f),
            follow ? ChainSecondGlyphRadius : ChainFirstGlyphRadius,
            follow ? ChainSecondGlyphStep : ChainFirstGlyphStep);
        return true;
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
            if (ChainBadge(e, bar, state)) continue;
            if (state.IsFollowUp && (urgent == null || e.TimeToHit < urgent.TimeToHit))
            {
                urgent = e;
                urgentState = state;
            }
        }
        if (urgent != null)
            ChainGlyphs(urgent, urgentState, new(800, ChainAlertY + ChainAlertHeight * .5f),
                ChainAlertGlyphRadius, ChainAlertGlyphStep);
    }
}
