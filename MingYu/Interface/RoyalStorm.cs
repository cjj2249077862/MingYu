using Godot;
using static System.MathF;

// The Unmasked King's "Royal Storm" reading goes through one HUD-only path.
// Everything is driven by each sword's Timer / Age, so a paused sim leaves the
// seals, falling blades and lingering sparks frozen exactly where they were.
partial class Hud
{
    const int StormInk = 0x130d18;
    const int StormCrimson = 0xff4b39;
    const int StormAmber = 0xffb34c;
    const int StormHot = 0xfff7dc;

    // Small fixed scratch buffers for the convex vector fills. They are reused
    // in order and never outlive a Draw call; no effect history is stored here.
    readonly Vector2[] stormDisc = new Vector2[40];
    readonly Vector2[] stormFive = new Vector2[5];
    readonly Vector2[] stormGuard = new Vector2[6];
    readonly Vector2[] stormQuad = new Vector2[4];

    static float StormHash(int seed, int index, float salt)
    {
        float n = Sin(seed * 12.9898f + index * 78.233f + salt * 37.719f) * 43758.5453f;
        return n - Floor(n);
    }

    void StormDisc(Vector2 at, float radius, int tint, float alpha, float height = 0)
    {
        if (radius <= .001f || alpha <= .005f) return;
        for (int i = 0; i < stormDisc.Length; i++)
            stormDisc[i] = P(at + Vector2.FromAngle(i * Tau / stormDisc.Length) * radius, height);
        DrawColoredPolygon(stormDisc, C(tint, alpha));
    }

    // Kept as one entry point: normal seals/swords/impacts are laid down first
    // and the Final is laid over them in each layer, without changing draw order
    // inside the rest of Hud.
    void RoyalStormCues()
    {
        var swords = B.RainSwords;
        if (swords == null || swords.Count == 0) return;
        for (int pass = 0; pass < 2; pass++)
        {
            bool big = pass == 1;
            for (int i = 0; i < swords.Count; i++)
            {
                var s = swords[i];
                if (s == null || s.Landed || s.Final != big) continue;
                RoyalStormSeal(s);
            }
        }
        for (int pass = 0; pass < 2; pass++)
        {
            bool big = pass == 1;
            for (int i = 0; i < swords.Count; i++)
            {
                var s = swords[i];
                if (s == null || s.Landed || s.Final != big) continue;
                RoyalStormSword(s);
            }
        }
        for (int pass = 0; pass < 2; pass++)
        {
            bool big = pass == 1;
            for (int i = 0; i < swords.Count; i++)
            {
                var s = swords[i];
                if (s == null || !s.Landed || s.Final != big) continue;
                RoyalStormImpact(s);
            }
        }
    }

    // Ground read: a fixed red boundary (the real hit radius) around a warm
    // cinnabar disc and clipped hatching, with a gold lotus ring collapsing
    // toward a bright centre. Final adds a second petal tier and finer ticks.
    void RoyalStormSeal(RainSword s)
    {
        bool big = s.Final;
        float r = Max(.12f, s.Radius);
        float p = Clamp(1f - s.Timer / Max(.01f, s.Warning));
        float focus = p * p * (3f - 2f * p);
        float pulse = .5f + .5f * Sin(p * (big ? 36f : 28f) + s.Order * 1.37f);
        float late = Clamp((p - .68f) / .32f);
        late = late * late * (3f - 2f * late);
        float spin = p * (big ? 1.7f : 1.35f) + s.Order * .43f;
        float u = r * View.Scale;
        Vector2 at = s.Target;
        Vector2 center = P(at);

        Halo(center, u * (big ? 2.05f : 2.25f), 0xff542f, (big ? .15f : .11f) + .08f * p + .035f * pulse);
        StormDisc(at, r, big ? 0xa7202b : 0xa5232b, (big ? .19f : .155f) + .085f * p, 0);

        // Clipped strokes: the dark hairline keeps them legible over lamps and
        // bright floor marks. The angled hatching echoes the other unblockables.
        float hatchR = r * .86f;
        Vector2 hDir = Vector2.FromAngle(.64f), hSpan = hDir.Orthogonal();
        for (int j = -3; j <= 3; j++)
        {
            float k = j * .25f;
            Vector2 chord = hSpan * (hatchR * Sqrt(1f - k * k));
            Vector2 mid = at + hDir * (hatchR * k);
            Vector2 a = P(mid + chord), b = P(mid - chord);
            DrawLine(a, b, C(0x210c16, .44f), big ? 3.6f : 3.0f, true);
            DrawLine(a, b, C(0xff7b51, .46f + .22f * p), big ? 2.25f : 1.7f, true);
        }
        if (big)
        {
            Vector2 gDir = Vector2.FromAngle(-.64f), gSpan = gDir.Orthogonal();
            for (int j = -2; j <= 2; j++)
            {
                float k = j * .28f;
                Vector2 chord = gSpan * (hatchR * Sqrt(1f - k * k));
                Vector2 mid = at + gDir * (hatchR * k);
                DrawLine(P(mid + chord), P(mid - chord), C(0xffc46c, .20f + .13f * p), 1.45f, true);
            }
        }

        // Fixed damage rim: ink backing, ruby line and a hotter echo in the last
        // third of the countdown. Final carries a thin outer gold ring as well.
        Ellipse(at, r, StormInk, .8f, big ? 9.4f : 7.2f);
        if (big) Ellipse(at, r * 1.065f, Gold, .40f + .26f * p, 1.55f);
        Ellipse(at, r, StormCrimson, .95f, big ? 3.25f : 2.55f);
        Ellipse(at, r * .982f, 0xffb45e, .34f + .2f * p, 1.25f);
        if (late > .01f) Ellipse(at, r, StormHot, (.58f + .34f * late) * late, big ? 2.25f : 1.7f);

        int ticks = big ? 24 : 12;
        for (int j = 0; j < ticks; j++)
        {
            Vector2 d = Vector2.FromAngle(j * Tau / ticks + spin * .22f);
            bool major = j % 3 == 0;
            float inner = r * (major ? .87f : .925f);
            float outer = r * (major ? (big ? 1.105f : 1.075f) : 1.025f);
            DrawLine(P(at + d * inner, .012f), P(at + d * outer, .012f),
                C(major ? StormHot : StormAmber, (major ? .88f : .58f) * (.72f + .28f * p)),
                major ? (big ? 2.7f : 2.2f) : 1.45f, true);
        }

        float petalA = .58f + .33f * p;
        if (!big)
        {
            float ring = r * Mathf.Lerp(.90f, .26f, focus);
            Ellipse(at, ring, StormInk, .56f, 4.8f);
            Ellipse(at, ring, 0xffc870, .28f + .18f * p, 1.15f);
            float step = Tau / 6f, start = -spin + s.Order * .31f;
            for (int j = 0; j < 6; j++)
            {
                float a0 = start + j * step;
                Ellipse(at, ring, j % 2 == 0 ? Cream : Gold, petalA + .08f * pulse, 2.0f + .8f * p, a0, a0 + step * .54f);
            }
            var bead = P(at + Vector2.FromAngle(start + step * .54f) * ring, .04f);
            Diamond(bead.X, bead.Y, 4.2f + 1.6f * p, Cream, .9f);
        }
        else
        {
            // Static outer twelve-petal tier, then a smaller eight-petal ring
            // that follows the countdown inward to the same bright point.
            float lotus = r * .82f;
            Ellipse(at, lotus, StormInk, .42f, 4.4f);
            Ellipse(at, lotus, 0xffc36c, .30f + .2f * p, 1.25f);
            float step = Tau / 12f, start = spin * .72f + s.Order * .19f;
            for (int j = 0; j < 12; j++)
            {
                float a0 = start + j * step;
                Ellipse(at, lotus, j % 3 == 0 ? Cream : Gold, .50f + .28f * p + .10f * pulse, 1.6f + .55f * p, a0, a0 + step * .54f);
            }
            float ring = r * Mathf.Lerp(.68f, .24f, focus);
            Ellipse(at, ring, StormInk, .60f, 5.4f);
            Ellipse(at, ring, 0xffd985, .34f + .25f * p, 1.35f);
            float innerStep = Tau / 8f, innerStart = -spin * 1.12f + s.Order * .31f;
            for (int j = 0; j < 8; j++)
            {
                float a0 = innerStart + j * innerStep;
                Ellipse(at, ring, j % 2 == 0 ? StormHot : Gold, petalA + .10f * pulse, 2.5f + .9f * p, a0, a0 + innerStep * .50f);
            }
            var bead = P(at + Vector2.FromAngle(innerStart + innerStep * .50f) * ring, .04f);
            Diamond(bead.X, bead.Y, 5.0f + 1.8f * p, Cream, .92f);
        }

        // A few motes spiral inward repeatedly. Their short phase comes from
        // Order and countdown progress, never from Random or wall-clock time.
        int motes = big ? 10 : 5;
        for (int j = 0; j < motes; j++)
        {
            float seed = StormHash(s.Order + 41, j, 3.17f);
            float phase = seed + p * (big ? 1.45f : 1.1f) + j * .173f;
            phase -= Floor(phase);
            float a0 = j * Tau / motes + (seed - .5f) * .8f + p * 1.7f;
            float rad = r * (.82f - .58f * phase);
            var q = P(at + Vector2.FromAngle(a0) * rad, .05f + .22f * (1f - phase));
            float a = Sin(PI * phase);
            Diamond(q.X, q.Y, (big ? 3.1f : 2.3f) * (.65f + .55f * a), j % 3 == 0 ? Cream : Gold, a * .8f);
        }

        Halo(center, u * (.46f + .20f * focus + .06f * pulse), 0xffb541, .28f + .32f * focus + .06f * pulse);
        float grow = .86f + .22f * focus + .07f * pulse;
        Diamond(center.X, center.Y, (big ? 11.6f : 8.2f) * grow, 0xffc45c, .92f);
        Diamond(center.X, center.Y, (big ? 8.2f : 5.7f) * grow, StormInk, .93f);
        Diamond(center.X, center.Y, (big ? 4.5f : 3.2f) * grow, Cream, .98f);
        Dot(center.X, center.Y, (big ? 4.7f : 3.4f) + 2.4f * focus + .6f * pulse, StormHot, .95f);
    }

    // A vertical celestial blade: pale column first, then a gold comet halo,
    // ink-edged faceted blade, jewel guard and narrow hilt. Height falls with
    // Pow(p, 2.35), so it hangs high and then accelerates into the seal.
    void RoyalStormSword(RainSword s)
    {
        bool big = s.Final;
        float p = Clamp(1f - s.Timer / Max(.01f, s.Warning));
        float u = Max(.12f, s.Radius) * View.Scale;
        float enter = Clamp(p / .16f);
        enter = enter * enter * (3f - 2f * enter);
        Vector2 ground = P(s.Target);
        float dropHeight = big ? 12.8f : 9.4f;
        Vector2 tip = P(s.Target, dropHeight * (1f - Pow(p, 2.35f)));
        float x = tip.X, tipY = tip.Y;

        float beam = .55f + .45f * enter;
        Line(x, -30f, x, ground.Y, 0xff5a28, u * (big ? 1.65f : 1.45f), (.060f + .035f * p) * beam);
        Line(x, -30f, x, ground.Y, 0xffb448, u * (big ? .74f : .64f), (.070f + .050f * p) * beam);
        Line(x, -30f, x, ground.Y, 0xffefbe, u * .20f, (.085f + .095f * p) * beam);
        if (enter <= .012f) return;

        float length = u * (big ? 3.08f : 3.0f);
        float bodyY = tipY - length * .38f;
        float lit = enter * (.91f + .09f * Sin(p * 21f + s.Order * 1.1f));
        Halo(new(x, bodyY), length * (big ? .62f : .55f), 0xff8f2c, (.25f + .15f * p) * lit);
        Halo(new(x, tipY - length * .17f), length * (big ? .35f : .30f), 0xffdb7c, (.20f + .14f * p) * lit);

        float trailIn = Clamp((p - .06f) / .20f);
        if (trailIn > .01f)
        {
            int wisps = big ? 8 : 5;
            for (int j = 0; j < wisps; j++)
            {
                float side = (j % 2 == 0 ? 1f : -1f) * u * Mathf.Lerp(.50f, 1.45f, StormHash(s.Order + 7, j, 1.3f)) * (big ? 1.2f : 1f);
                float headY = tipY - length * (.48f + .72f * StormHash(s.Order + 11, j, 4.9f));
                float span = length * (.18f + .34f * StormHash(s.Order + 13, j, 8.1f));
                Line(x + side, headY, x + side * .86f, headY - span, j % 3 == 0 ? 0xffefbf : 0xffc86c,
                    big ? 3.4f : 2.2f, (.34f + .22f * p) * trailIn * enter);
            }
        }

        float bw = length * (big ? .082f : .074f);
        float guardY = tipY - length * .70f;
        float gw = length * (big ? .215f : .185f);
        float gh = length * (big ? .052f : .047f);
        float pommelY = tipY - length + length * .045f;
        float gripTop = pommelY + length * .02f;
        float gripBottom = guardY - gh * .10f;
        float hiltWidth = length * (big ? .068f : .060f);
        Line(x, gripBottom, x, gripTop, StormInk, hiltWidth + (big ? 3.5f : 2.5f), .94f * enter);
        Line(x, gripBottom, x, gripTop, 0x8e4b21, hiltWidth, enter);
        Line(x, gripBottom, x, gripTop, 0xd99b4c, hiltWidth * .46f, .84f * enter);
        int wraps = big ? 6 : 4;
        float gripHalf = length * (big ? .033f : .028f);
        for (int j = 0; j < wraps; j++)
        {
            float bandY = Mathf.Lerp(gripBottom, gripTop, (j + .5f) / wraps);
            Line(x - gripHalf, bandY, x + gripHalf, bandY, 0x291624, big ? 2.6f : 2.0f, .72f * enter);
            Line(x - gripHalf * .72f, bandY - (big ? 1.5f : 1.2f), x + gripHalf * .42f, bandY - (big ? 1.5f : 1.2f),
                Cream, big ? 1.35f : 1.0f, .58f * enter);
        }
        float pr = length * (big ? .054f : .046f);
        Diamond(x, pommelY, pr, StormInk, .95f * enter);
        Diamond(x, pommelY, pr * .82f, big ? 0xffd06a : 0xffc25a, enter);
        Diamond(x, pommelY, pr * .48f, 0x9a311d, enter);
        Diamond(x, pommelY, pr * .22f, Cream, .95f * enter);

        // Blade silhouette in ink, then a warm gold fill, two bevel facets,
        // a pale fuller and alternating red/gold rune diamonds.
        float midY = tipY - length * .095f;
        float inkBw = bw + (big ? 2.8f : 2.1f);
        stormFive[0] = new(x, tipY + (big ? 3.0f : 2.3f));
        stormFive[1] = new(x + inkBw * .52f, midY);
        stormFive[2] = new(x + inkBw, guardY - 1.5f);
        stormFive[3] = new(x - inkBw, guardY - 1.5f);
        stormFive[4] = new(x - inkBw * .52f, midY);
        DrawColoredPolygon(stormFive, C(StormInk, .95f * enter));

        float midHalf = bw * .52f;
        stormFive[0] = new(x, tipY);
        stormFive[1] = new(x + midHalf, midY);
        stormFive[2] = new(x + bw, guardY);
        stormFive[3] = new(x - bw, guardY);
        stormFive[4] = new(x - midHalf, midY);
        DrawColoredPolygon(stormFive, C(big ? 0xf7b94e : 0xf0aa3d, enter));

        stormQuad[0] = new(x, tipY);
        stormQuad[1] = new(x + midHalf, midY);
        stormQuad[2] = new(x + bw, guardY);
        stormQuad[3] = new(x, guardY);
        DrawColoredPolygon(stormQuad, C(big ? 0xa45a1a : 0xb26720, .46f * enter));

        stormQuad[0] = new(x, tipY);
        stormQuad[1] = new(x, guardY);
        stormQuad[2] = new(x - bw, guardY);
        stormQuad[3] = new(x - midHalf, midY);
        DrawColoredPolygon(stormQuad, C(0xffe08f, .34f * enter));

        float ridgeTop = guardY + length * .03f;
        float ridgeBottom = tipY - length * .15f;
        float ridgeHalf = bw * .36f;
        float ridgeMid = Mathf.Lerp(ridgeTop, ridgeBottom, .36f);
        stormQuad[0] = new(x, ridgeTop);
        stormQuad[1] = new(x + ridgeHalf, ridgeMid);
        stormQuad[2] = new(x, ridgeBottom);
        stormQuad[3] = new(x - ridgeHalf, ridgeMid);
        DrawColoredPolygon(stormQuad, C(big ? 0xffffdf : 0xfff1c3, .8f * enter));

        DrawLine(new(x - midHalf, midY), new(x - bw, guardY), C(0xfff8db, .86f * enter), big ? 2.1f : 1.5f, true);
        DrawLine(new(x + midHalf, midY), new(x + bw, guardY), C(0xffe2a0, .66f * enter), big ? 1.9f : 1.3f, true);
        int runes = big ? 5 : 3;
        for (int j = 0; j < runes; j++)
        {
            float runeY = ridgeTop + length * (.085f + j * (big ? .105f : .125f));
            float runeR = bw * (j % 2 == 0 ? .20f : .145f);
            Diamond(x, runeY, runeR * 1.28f, 0xb14721, .9f * enter);
            Diamond(x, runeY, runeR * .55f, Cream, .92f * enter);
        }

        // Winged guard with an ink silhouette and a red jewel. The Final has
        // extra studs and spans roughly twice the blade width on either side.
        float guardMidY = guardY - gh * .15f;
        stormGuard[0] = new(x, guardMidY - gh * 1.30f);
        stormGuard[1] = new(x + gw * 1.075f, guardMidY - gh * .05f);
        stormGuard[2] = new(x + gw * .60f, guardMidY + gh * .80f);
        stormGuard[3] = new(x, guardMidY + gh * 1.10f);
        stormGuard[4] = new(x - gw * .60f, guardMidY + gh * .80f);
        stormGuard[5] = new(x - gw * 1.075f, guardMidY - gh * .05f);
        DrawColoredPolygon(stormGuard, C(StormInk, .96f * enter));

        stormGuard[0] = new(x, guardMidY - gh * 1.10f);
        stormGuard[1] = new(x + gw, guardMidY - gh * .02f);
        stormGuard[2] = new(x + gw * .56f, guardMidY + gh * .64f);
        stormGuard[3] = new(x, guardMidY + gh * .90f);
        stormGuard[4] = new(x - gw * .56f, guardMidY + gh * .64f);
        stormGuard[5] = new(x - gw, guardMidY - gh * .02f);
        DrawColoredPolygon(stormGuard, C(big ? 0xffc75c : 0xf6b347, enter));

        stormQuad[0] = new(x, guardMidY - gh * .90f);
        stormQuad[1] = new(x + gw * .70f, guardMidY - gh * .12f);
        stormQuad[2] = new(x, guardMidY + gh * .10f);
        stormQuad[3] = new(x - gw * .70f, guardMidY - gh * .12f);
        DrawColoredPolygon(stormQuad, C(0xffe7a5, .62f * enter));

        float jewel = gh * (big ? .96f : .86f);
        Diamond(x, guardMidY, jewel, 0xff983b, .96f * enter);
        Diamond(x, guardMidY, jewel * .68f, big ? 0xb52f22 : 0x702819, enter);
        Diamond(x, guardMidY, jewel * .30f, Cream, .96f * enter);
        Diamond(x - gw * .79f, guardMidY - gh * .05f, gh * .28f, big ? Cream : Gold, .88f * enter);
        Diamond(x + gw * .79f, guardMidY - gh * .05f, gh * .28f, Gold, .88f * enter);
        if (big)
        {
            Diamond(x - gw * .54f, guardMidY + gh * .32f, gh * .27f, 0xffdf8e, .82f * enter);
            Diamond(x + gw * .54f, guardMidY + gh * .32f, gh * .27f, 0xffdf8e, .82f * enter);
        }

        float glint = enter * (.66f + .34f * p);
        Halo(tip, u * (big ? 1.0f : .78f), 0xffcf72, .32f * glint);
        Diamond(x, tipY, (big ? 6.4f : 4.5f) * glint, Cream, .95f * glint);
        float arm = u * (big ? 1.05f : .76f) * (.5f + .5f * p);
        Line(x - arm, tipY, x + arm, tipY, Cream, big ? 2.2f : 1.5f, .55f * glint);
    }

    // Landing stage. Normal effects settle before their .65 s cleanup; the
    // Final carries a slower broken-petal echo, more fragments and a longer arc.
    void RoyalStormImpact(RainSword s)
    {
        float age = Max(0f, s.Age);
        if (age >= .65f) return;
        bool big = s.Final;
        float r = Max(.12f, s.Radius);
        float u = r * View.Scale;
        float view = View.Scale / 54f;
        int seed = s.Order + (big ? 23 : 7);
        RoyalStormShock(s, age, r);
        RoyalStormFlash(s, age, u, P(s.Target, .18f));
        RoyalStormStreaks(s, age, r, view, seed, big);
        RoyalStormEmbers(s, age, view, seed, big);
    }

    void RoyalStormShock(RainSword s, float age, float r)
    {
        bool big = s.Final;
        Vector2 at = s.Target;

        float bloomTime = big ? .28f : .20f;
        float bloomK = Clamp(age / bloomTime);
        if (bloomK < 1f)
        {
            float fade = Pow(1f - bloomK, 1.65f);
            float grow = 1f - Pow(1f - bloomK, 2.2f);
            float radius = r * (.58f + (big ? .58f : .42f) * grow);
            StormDisc(at, radius, 0xff5b2c, (big ? .25f : .18f) * fade, 0);
            StormDisc(at, radius * .52f, 0xffd37c, (big ? .24f : .16f) * fade * fade, 0);
        }

        // The whole damage circle flashes gold once at contact.
        float rim = Clamp(1f - age / (big ? .22f : .14f));
        if (rim > .01f)
        {
            Ellipse(at, r, StormInk, .60f * rim, big ? 6.4f : 4.8f);
            Ellipse(at, r, 0xffd987, .92f * rim, big ? 3.4f : 2.4f);
            Ellipse(at, r * 1.045f, 0xff5e3a, .58f * rim, 1.8f);
        }

        float primaryTime = big ? .46f : .34f;
        float k1 = Clamp(age / primaryTime);
        if (k1 < 1f)
        {
            float fade = Pow(1f - k1, 1.4f);
            float grow = 1f - Pow(1f - k1, 2.45f);
            float radius = r * Mathf.Lerp(.34f, big ? 1.82f : 1.58f, grow);
            float thick = (big ? 4.8f : 3.4f) * (.45f + .55f * fade);
            Ellipse(at, radius, 0xff7c34, .32f * fade, thick * 3.0f);
            Ellipse(at, radius * 1.035f, 0xff4b36, .68f * fade, thick * .84f);
            Ellipse(at, radius, StormInk, .48f * fade, thick + 2.8f);
            Ellipse(at, radius, 0xffdc85, .96f * fade, thick);
            Ellipse(at, radius * .983f, Cream, .72f * fade, Max(1.1f, thick * .30f));
        }

        float delay2 = big ? .055f : .035f;
        float secondTime = big ? .58f : .44f;
        if (age > delay2)
        {
            float k2 = Clamp((age - delay2) / secondTime);
            if (k2 < 1f)
            {
                float fade = Pow(1f - k2, 1.5f);
                float grow = 1f - Pow(1f - k2, 2.15f);
                float radius = r * Mathf.Lerp(.42f, big ? 2.12f : 1.86f, grow);
                Ellipse(at, radius, 0xff4938, .74f * fade, big ? 2.8f : 2.0f);
                Ellipse(at, radius * 1.012f, 0xff8d55, .45f * fade, 1.1f);
            }
        }

        if (!big) return;
        float delay3 = .14f;
        if (age <= delay3) return;
        float k3 = Clamp((age - delay3) / (.65f - delay3));
        if (k3 >= 1f) return;
        float f3 = Pow(1f - k3, 1.35f);
        float grow3 = 1f - Pow(1f - k3, 2.1f);
        float echo = r * Mathf.Lerp(.90f, 2.40f, grow3);
        Ellipse(at, echo, 0xffb354, .44f * f3, 2.0f);
        Ellipse(at, echo * 1.026f, Cream, .42f * f3, .95f);
        float start = .18f + k3 * .72f + s.Order * .13f;
        for (int j = 0; j < 12; j++)
        {
            float a = start + j * Tau / 12f;
            Ellipse(at, echo * 1.026f, j % 3 == 0 ? Cream : 0xffd98b, .72f * f3,
                j % 3 == 0 ? 2.5f : 1.7f, a, a + .30f);
        }
    }

    void RoyalStormFlash(RainSword s, float age, float u, Vector2 center)
    {
        bool big = s.Final;
        float flashTime = big ? .24f : .17f;
        float flash = Pow(Clamp(1f - age / flashTime), 1.3f);
        float spread = 1f - Pow(1f - Clamp(age / (flashTime * 1.9f)), 2f);
        if (flash > .008f)
        {
            Halo(center, u * (big ? 3.75f : 2.95f) * (.58f + .42f * spread), 0xff8125, (big ? .52f : .42f) * flash);
            Halo(center, u * (big ? 2.15f : 1.73f) * (.55f + .45f * spread), 0xffd06a, .55f * flash);
            Halo(center, u * (big ? 1.08f : .86f) * (.52f + .48f * spread), 0xfff8d9, .82f * flash);
            Dot(center.X, center.Y, u * (big ? .26f : .19f) * (.55f + .55f * spread), 0xffffec, .92f * flash);
        }

        float rayLife = big ? .27f : .195f;
        if (age >= rayLife) return;
        float a = Pow(1f - age / rayLife, 1.25f);
        float grow = 1f - Pow(1f - Clamp(age / (rayLife * .88f)), 2.2f);
        int rays = big ? 26 : 14;
        float spin = s.Order * .61f + .16f;
        for (int j = 0; j < rays; j++)
        {
            float f = StormHash(s.Order + 5, j, 2.7f);
            float g = StormHash(s.Order + 17, j, 7.3f);
            float angle = j * Tau / rays + spin + (g - .5f) * .16f;
            float reach = u * (big ? (j % 4 == 0 ? 3.15f : 2.32f) : (j % 3 == 0 ? 2.42f : 1.78f)) * (.62f + .50f * f);
            Vector2 tip = center + Vector2.FromAngle(angle) * (reach * (.30f + .70f * grow));
            float width = (big ? 7.2f : 5.1f) * (.48f + .56f * f) * a;
            Ray(center, tip, width, j % 2 == 0 ? 0xffe8a2 : 0xffb548, .88f * a);
            Ray(center, center.Lerp(tip, .82f), width * .45f, Cream, .94f * a);
        }
    }

    void RoyalStormStreaks(RainSword s, float age, float r, float view, int seed, bool big)
    {
        int count = big ? 20 : 11;
        float baseAngle = s.Order * .83f + (big ? .17f : .39f);
        float baseLife = big ? .32f : .22f;
        float lifeSpread = big ? .22f : .14f;
        float reach = r * (big ? 1.95f : 1.55f);
        for (int j = 0; j < count; j++)
        {
            float f = StormHash(seed, j, 2.11f);
            float g = StormHash(seed, j, 6.37f);
            float a = age - (.012f + .065f * g);
            float life = baseLife + lifeSpread * f;
            if (a <= 0f || a >= life) continue;
            float k = a / life;
            float outK = 1f - Pow(1f - k, 2.4f);
            Vector2 dir = Vector2.FromAngle(baseAngle + j * Tau / count + (g - .5f) * .22f);
            float dist = r * .18f + reach * (.55f + .45f * f) * outK;
            float back = r * (.22f + .20f * f) * (1f - k) + .05f;
            float h = .035f + .09f * Sin(k * PI);
            Vector2 head = P(s.Target + dir * dist, h);
            Vector2 tail = P(s.Target + dir * Max(.05f, dist - back), h * .6f);
            float fade = Sin(PI * k);
            if (fade < .015f) continue;
            float alpha = fade * (.68f + .28f * f);
            int tint = j % 4 == 0 ? Cream : j % 3 == 0 ? 0xffe09a : 0xffb54a;
            DrawLine(tail, head, C(0xffe3a0, alpha * .25f), (big ? 6.5f : 4.6f) * fade * view + .3f, true);
            DrawLine(tail, head, C(tint, alpha), (big ? 2.7f : 1.9f) * fade * view + .4f, true);
        }
    }

    // Ballistic gold leaf and embers. Positions, delays, arcs and lifetimes are
    // analytic functions of seed (= Order + tier) and Age. No Random is used.
    void RoyalStormEmbers(RainSword s, float age, float view, int seed, bool big)
    {
        int count = big ? 36 : 18;
        float gravity = big ? 15f : 14f;
        for (int j = 0; j < count; j++)
        {
            float f = StormHash(seed, j, 4.43f);
            float g = StormHash(seed + 3, j, 8.17f);
            float h = StormHash(seed + 9, j, 1.61f);
            float delay = .008f + .060f * h;
            float life = (big ? .36f : .25f) + (big ? .22f : .16f) * f;
            float a = age - delay;
            if (a <= 0f || a >= life) continue;
            float k = a / life;
            float fade = Pow(1f - k, 1.12f) * Clamp(k * 9f);
            if (fade < .02f) continue;
            float angle = seed * 1.27f + j * Tau / count + (g - .5f) * .62f;
            Vector2 dir = Vector2.FromAngle(angle);
            float speed = s.Radius * (big ? Mathf.Lerp(1.15f, 2.9f, f) : Mathf.Lerp(.9f, 2.35f, f));
            float vz = big ? Mathf.Lerp(2.8f, 7.8f, g) : Mathf.Lerp(2.1f, 5.6f, g);
            float height = .06f + vz * a - gravity * a * a * .5f;
            if (height <= 0f) continue;
            float past = Max(0f, a - .028f);
            float oldHeight = Max(.025f, .06f + vz * past - gravity * past * past * .5f);
            Vector2 head = P(s.Target + dir * (speed * a), height);
            Vector2 tail = P(s.Target + dir * (speed * past), oldHeight);
            int tint = j % 5 == 0 ? Cream : j % 4 == 0 ? 0xff6f38 : j % 3 == 0 ? 0xffd36e : 0xffaa3b;
            DrawLine(tail, head, C(0xff8d2e, fade * .24f), (big ? 7.0f : 5.0f) * fade * view + .3f, true);
            DrawLine(tail, head, C(tint, fade * .92f), (big ? 3.0f : 2.1f) * fade * view + .45f, true);
            if (j % 3 == 0)
            {
                Vector2 axis = Vector2.FromAngle(j * 1.73f + a * (9f + j % 7));
                float len = (big ? 10f : 7f) * (.62f + .55f * h) * fade * view;
                Ray(head, head + axis * len, len * .32f, j % 2 == 0 ? Cream : 0xffe39a, fade);
                Ray(head, head - axis * len * .72f, len * .30f, 0xffb248, fade * .9f);
            }
            else if (j % 3 == 1)
                Diamond(head.X, head.Y, (big ? 4.9f : 3.6f) * (.62f + .55f * h) * fade * view, tint, fade);
            else
                Dot(head.X, head.Y, (big ? 2.6f : 2.0f) * fade * view + .35f, StormHot, fade * .95f);
        }
    }
}
