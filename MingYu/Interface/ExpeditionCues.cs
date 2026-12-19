using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

// In-run HUD for the branching rooms: status, the far-gate choice itself,
// and the flight of next-room symbols from the final corpse into those gates.
partial class Hud
{
    const float GateLabelY = 44;

    void JourneyStatus()
    {
        var room = B.JourneyRoom;
        if (room == null) return;
        int tint = ExpeditionCatalog.Tint(room.Kind);
        Box(1128, 15, 434, 88, Black, .76f);
        Frame(1128, 15, 434, 88, tint, .42f);
        Label(room.Name, 1542, 45, 29, Cream, 2, true);
        string state;
        if (B.Cleared) state = "门关已开 · 择一处前行";
        else if (B.RoomClear.Triggered)
            state = B.RoomClear.Landed ? "去路已落定 · 门关亮起" : "最后一敌已倒 · 去路正飞出";
        else if (room.Kind == ExpeditionRoomKind.Boss) state = $"第 {room.Depth} / {ExpeditionRun.Floors} 房 · 首领战 · 无面天王";
        else
        {
            int wave = B.Wave + (B.Doors.Count > 0 ? 1 : 0);
            state = $"第 {room.Depth} / {ExpeditionRun.Floors} 房 · {room.KindName} · {wave}/{B.Waves} 波 · 来敌 {B.Foes.Count + B.Doors.Count}";
        }
        Label(state, 1542, 82, 18, tint, 2);
    }

    void JourneyHints()
    {
        if (Page != Screen.Fight || Game.Journey == null) return;
        var run = Game.Journey;
        if (B.Cleared)
        {
            int near = Game.JourneyExitSlot;
            string text = near >= 0
                ? $"踏入「{run.Exits[near].Name}」 · {run.Exits[near].KindName}     Enter 或继续向前"
                : "择一处亮起的门关 · 走近即可进入下一房";
            CombatHint(text);
            return;
        }
        if (B.Wave > 0 && B.Wave < B.Waves && B.Foes.Count == 0)
        {
            AdvanceChevrons();
            return;
        }
        if (!B.RoomClear.Triggered && B.WorldClock < 3.4f && B.Kills == 0)
            CombatHint(B.JourneyRoom?.Brief ?? "循着前路清尽本房鬼兵");
    }

    // Only between packs. Follow the walkable bend rather than pointing
    // across water. Gold rings still show the actual queued formation.
    void AdvanceChevrons()
    {
        Vector2 target = B.Doors.Count > 0 ? B.Doors[0].point : B.JourneyNextStation;
        if (H.Pos.DistanceSquaredTo(target) < 9) return;
        Vector2 direction = B.Guide(H.Pos, target, (target - H.Pos).Normalized());
        Vector2 foot = P(H.Pos, .08f);
        Vector2 u = (P(H.Pos + direction, .08f) - foot).Normalized();
        Vector2 side = u.Orthogonal() * 12;
        for (int i = 0; i < 2; i++)
        {
            var tip = foot + u * (100 + i * 17 + 4 * Sin(T * 8));
            Vector2 tail = tip - u * 10;
            DrawPolyline([tail + side, tip, tail - side], C(Black, .72f), 8, true);
            DrawPolyline([tail + side, tip, tail - side], C(Jade, .94f - .22f * i), 4, true);
        }
    }

    void JourneyOverlay()
    {
        var run = Game.Journey;
        if (run == null || !B.InExpedition) return;
        int count = run.Exits.Length;
        if (count == 0) return;
        var layout = B.JourneyRoom.Layout;
        bool awake = B.RoomClear.Triggered && B.RoomClear.Landed;
        bool active = Page == Screen.Fight && B.Cleared && !run.RewardPending && !run.Finished;
        Vector2 hero = P(H.Pos, .95f);
        var labels = new List<Rect2>();
        for (int i = 0; i < count; i++)
        {
            var option = run.Exits[i];
            Vector2 gate = layout.Gate(count, i);
            Vector2 at = P(gate, .08f);
            int tint = ExpeditionCatalog.Tint(option.Kind);
            if (!awake)
            {
                // Dormant stations are visible from the entrance, so the far
                // end already reads as the destination without offering a
                // choice or revealing the next room before the fight is over.
                Ellipse(gate, .99f, 0x4d687a, .4f, 2);
                Ellipse(gate, .65f, 0x4d687a, .22f, 1.5f);
                Diamond(at.X, at.Y, 4.5f, 0x7893a3, .6f);
                continue;
            }
            // Doors stay dim while the symbols are flying. Only the landing
            // wakes their colour, label and pulse.
            float reveal = Mathf.SmoothStep(0, 1, Clamp((B.RoomClear.Elapsed - RoomClearBeat.Arrival + .035f) / .16f));
            float pulse = .5f + .5f * Sin(T * 5.2f + i * .8f);
            float lift = P(gate, 2.65f).Y;
            float a = reveal * (.72f + .2f * pulse);
            Line(at.X, at.Y, at.X, lift, tint, 13, .10f * a);
            Line(at.X, at.Y, at.X, lift, tint, 3, .47f * a);
            Halo(at, 70 + 11 * pulse, tint, .22f * reveal);
            Ellipse(gate, 1.09f + .065f * pulse, tint, .86f * reveal, 3.2f);
            Ellipse(gate, .67f, tint, .52f * reveal, 2);
            for (int j = 0; j < 3; j++)
            {
                float h = (j - 1) * 13;
                Line(at.X + h * .62f, at.Y - 28, at.X + h * .28f, lift + 12 + j * 8, tint, 2, .26f * reveal);
            }
            // Small upward chevrons at the gate head.
            float bob = 4.5f * pulse;
            Diamond(at.X, lift - 4 - bob, 7, tint, reveal);
            Diamond(at.X, lift + 15 - bob, 3.5f, Cream, reveal * .9f);

            bool onScreen = ClearGateOnScreen(at);
            if (onScreen)
            {
                // At 4 m spacing there are 216 HUD pixels per door. Keep
                // all three names intact by moving kind to the reward line.
                int tagSize = count == 3 ? 17 : 20;
                string tag = count == 3 ? option.Name : $"{option.KindName} · {option.Name}";
                string hint = count != 3 ? option.RewardHint : option.Kind == ExpeditionRoomKind.Elite
                    ? "精英房 · 习得或精进钟法" : "普通房 · 调息或钟印";
                float w = count == 3 ? 202 : Math.Max(body.GetStringSize(tag, HorizontalAlignment.Left, -1, tagSize).X,
                    body.GetStringSize(hint, HorizontalAlignment.Left, -1, 15).X) + 34;
                float x = Mathf.Clamp(at.X, w / 2 + 20, 1580 - w / 2);
                if (count == 3)
                {
                    float mid = P(layout.Gates[1], .08f).X;
                    x = Mathf.Clamp(mid, 337, 1263) + (i - 1) * 216;
                }
                float y = at.Y + GateLabelY;
                if (y > 780) y = at.Y - 119;
                Box(x - w / 2, y, w, 61, Black, .86f * reveal);
                Frame(x - w / 2, y, w, 61, tint, .8f * reveal, 1.6f);
                Box(x - w / 2, y, 4, 61, tint, reveal);
                Label(tag, x, y + 21, tagSize, tint, 1, false, reveal);
                Label(hint, x, y + 44, 15, Cream, 1, false, reveal);
                if (active)
                {
                    for (int j = 0; j < 3; j++)
                    {
                        float reach = 1.25f + j * .13f;
                        Ellipse(gate, reach, tint, (.24f - j * .06f) * (.6f + .4f * pulse), 2.4f);
                    }
                    if (Game.JourneyExitSlot == i && Game.JourneyExitProgress > 0)
                    {
                        DrawArc(at, 39, -PI / 2, -PI / 2 + Tau * Clamp(Game.JourneyExitProgress), 32, C(Cream), 5, true);
                    }
                }
            }
            else if (awake)
                JourneyBearing(hero, at, tint, option, i, reveal, labels);
        }
        if (B.RoomClear.Triggered && !B.Cleared && Page == Screen.Fight)
        {
            DrawClearFlight(run, count, layout, hero);
            float e = B.RoomClear.Elapsed;
            float fade = Clamp((e + .02f) / .08f) * Clamp((RoomClearBeat.Total - e) / .07f);
            string line = e < RoomClearBeat.Arrival
                ? "最后一敌已倒 · 去路正从它的残骸中飞向门关"
                : "去路已落定 · 看清想去的那扇门";
            Box(500, 748, 600, 48, Black, .76f * fade);
            Frame(500, 748, 600, 48, Gold, .38f * fade, 1.2f);
            Label(line, 800, 772, 23, Gold, 1, true, fade);
        }
    }

    static Vector2 FlightFan(Vector2 origin, int index, int count)
    {
        float mid = (count - 1) * .5f;
        float arc = mid > 0 ? 1f - Abs(index - mid) / mid : 0f;
        float sign = origin.Y < 255 ? 1f : -1f;
        Vector2 q = origin + new Vector2((index - mid) * (count == 2 ? 215 : 176), sign * (98 + arc * 34));
        q.X = Mathf.Clamp(q.X, 126, 1474);
        q.Y = Mathf.Clamp(q.Y, 170, 762);
        return q;
    }

    static Vector2 FlightBezier(Vector2 a, Vector2 c, Vector2 b, float t) => a.Lerp(c, t).Lerp(c.Lerp(b, t), t);

    static bool ClearGateOnScreen(Vector2 at) =>
        at.X > 68 && at.X < 1532 && at.Y > 118 && at.Y < 805 &&
        !(at.X < 330 && at.Y < 305) && !(at.X > 1100 && at.Y < 182);

    Vector2 JourneyBearingTip(Vector2 hero, Vector2 target)
    {
        Vector2 delta = target - hero;
        if (delta.LengthSquared() < 1) return target;
        Vector2 unit = delta.Normalized();
        float x = Abs(unit.X) < .0001f ? float.PositiveInfinity : ((unit.X > 0 ? 1524 : 76) - hero.X) / unit.X;
        float y = Abs(unit.Y) < .0001f ? float.PositiveInfinity : ((unit.Y > 0 ? 770 : 128) - hero.Y) / unit.Y;
        Vector2 tip = hero + unit * Min(x, y);
        if (tip.X < 340 && tip.Y < 310) { tip.X = 330; tip.Y = 330; }
        return ClearSkillBar(tip, false);
    }

    void DrawClearFlight(ExpeditionRun run, int count, ExpeditionLayout layout, Vector2 hero)
    {
        float e = B.RoomClear.Elapsed;
        if (e >= RoomClearBeat.Arrival + .18f) return;
        Vector2 origin = P(B.LastKillAt, B.LastKillHeight);
        if (e >= RoomClearBeat.EjectAt && e < RoomClearBeat.FanAt + .16f)
        {
            float pulse = Clamp((e - RoomClearBeat.EjectAt) / .30f);
            float a = (1 - pulse) * (1 - pulse);
            Halo(origin, 42 + 150 * pulse, 0xffd37a, .58f * a);
            for (int j = 0; j < 10; j++)
            {
                Vector2 ray = Vector2.FromAngle(j * Tau / 10 + .3f);
                float distance = 18 + pulse * (58 + (j % 3) * 16);
                Vector2 dot = origin + ray * distance;
                Diamond(dot.X, dot.Y, 6.5f - j % 3, j % 2 == 0 ? Cream : Gold, a);
            }
        }
        for (int i = 0; i < count; i++)
        {
            var option = run.Exits[i];
            int tint = ExpeditionCatalog.Tint(option.Kind);
            Vector2 gate = layout.Gate(count, i);
            Vector2 ground = P(gate, .08f);
            bool onScreen = ClearGateOnScreen(ground);
            Vector2 gateTarget = onScreen ? P(gate, .93f) : JourneyBearingTip(hero, ground);
            if (e >= RoomClearBeat.Arrival)
            {
                // Landing punctuation: a bright burst on each door as its
                // symbol enters, then the coloured door itself takes over.
                float k = Clamp((e - RoomClearBeat.Arrival) / .18f);
                float a = (1 - k);
                Vector2 at = onScreen ? P(gate, .82f) : gateTarget;
                Halo(at, 54 + 58 * k, tint, .57f * a);
                DrawArc(at, 26 + 74 * k, 0, Tau, 32, C(tint, a), 4, true);
                DrawArc(at, 12 + 48 * k, 0, Tau, 24, C(Cream, a * .8f), 2, true);
                continue;
            }
            if (e < RoomClearBeat.EjectAt) continue;
            float spread = Mathf.SmoothStep(0, 1, Clamp((e - RoomClearBeat.EjectAt) / (RoomClearBeat.FanAt - RoomClearBeat.EjectAt)));
            float fly = Mathf.SmoothStep(0, 1, Clamp((e - RoomClearBeat.DepartAt) / (RoomClearBeat.Arrival - RoomClearBeat.DepartAt)));
            Vector2 hover = FlightFan(origin, i, count);
            Vector2 pos = origin.Lerp(hover, spread);
            Vector2 ctrl = hover.Lerp(gateTarget, .5f) + new Vector2(0, -94f - 22f * Abs(i - (count - 1) * .5f));
            if (fly > 0) pos = FlightBezier(hover, ctrl, gateTarget, fly);
            pos.Y += 4.2f * Sin((e - RoomClearBeat.FanAt) * 8 + i * 1.7f) * spread * (1 - fly);
            if (fly > 0)
            {
                // Luminous afterimages trace the arc from the hanging option
                // into its far gate.
                for (int k = 1; k <= 5; k++)
                {
                    float tail = Math.Clamp(fly - k * .034f, 0, 1);
                    Vector2 p = FlightBezier(hover, ctrl, gateTarget, tail);
                    Dot(p.X, p.Y, 17 - k * 2.4f, tint, .25f * (1 - k / 6.5f) * (1 - fly * .38f));
                }
            }
            float born = Clamp((e - RoomClearBeat.EjectAt) / .07f);
            float pop = 1 + .12f * Sin(PI * spread) * (1 - fly);
            float scale = Mathf.Lerp(.22f, 1f, spread) * pop * Mathf.Lerp(1f, .56f, Mathf.SmoothStep(.68f, 1f, fly));
            Halo(pos, 53 * scale, tint, .34f * born * (1 - .3f * fly));
            Diamond(pos.X, pos.Y, 32 * scale, Black, .9f * born);
            DrawArc(pos, 31 * scale, -PI / 2 + e * 2.8f + i, PI / 2 + e * 2.8f + i, 17, C(Cream, .78f * born), 2.4f, true);
            Diamond(pos.X, pos.Y, 26 * scale, tint, born);
            Diamond(pos.X, pos.Y, 16 * scale, Ink, .92f * born);
            string glyph = option.Kind switch { ExpeditionRoomKind.Normal => "普", ExpeditionRoomKind.Elite => "精", _ => "王" };
            Label(glyph, pos.X, pos.Y - 1, Math.Max(8, (int)Round(20 * scale)), Cream, 1, true, born, false);
            float tagAlpha = spread * (1 - Mathf.SmoothStep(0, .42f, fly));
            if (tagAlpha > .015f)
            {
                string kind = option.KindName;
                float w = body.GetStringSize(kind, HorizontalAlignment.Left, -1, 16).X + 24;
                float y = pos.Y + 37 * scale;
                Box(pos.X - w / 2, y, w, 26, Black, .72f * tagAlpha);
                Frame(pos.X - w / 2, y, w, 26, tint, .65f * tagAlpha, 1.2f);
                Label(kind, pos.X, y + 13f, 16, tint, 1, false, tagAlpha);
            }
        }
    }

    void JourneyBearing(Vector2 hero, Vector2 target, int tint, ExpeditionRoom option, int index, float alpha, List<Rect2> labels)
    {
        Vector2 delta = target - hero;
        if (delta.LengthSquared() < 1) return;
        Vector2 unit = delta.Normalized(), side = unit.Orthogonal();
        Vector2 tip = JourneyBearingTip(hero, target);
        float bob = 3f * Sin(T * 6 + index);
        tip += unit * bob;
        DrawColoredPolygon([tip + unit * 14, tip - unit * 11 + side * 10, tip - unit * 11 - side * 10], C(Black, .86f * alpha));
        DrawColoredPolygon([tip + unit * 10, tip - unit * 8 + side * 7, tip - unit * 8 - side * 7], C(tint, alpha));
        string tag = $"{option.KindName} · {option.Name}";
        float w = body.GetStringSize(tag, HorizontalAlignment.Left, -1, 17).X + 26;
        Vector2 at = tip - unit * 44;
        float baseX = Mathf.Clamp(at.X, w / 2 + 14, 1586 - w / 2);
        float tx = baseX;
        float ty = Mathf.Clamp(at.Y, 154, 776);
        // Three doors can all lie above the visible hall at once. Stack their
        // tags horizontally instead of printing three labels over one another.
        for (int attempt = 0; attempt < 16; attempt++)
        {
            int ring = (attempt + 1) / 2;
            float sign = attempt % 2 == 0 ? 1 : -1;
            tx = Mathf.Clamp(baseX + sign * ring * (w * .62f + 22), w / 2 + 10, 1590 - w / 2);
            Rect2 box = new(tx - w / 2 - 7, ty - 24, w + 14, 48);
            bool hit = false;
            foreach (var taken in labels) if (taken.Intersects(box)) { hit = true; break; }
            if (!hit) break;
        }
        labels.Add(new Rect2(tx - w / 2 - 7, ty - 24, w + 14, 48));
        Box(tx - w / 2, ty - 17, w, 34, Black, .84f * alpha);
        Frame(tx - w / 2, ty - 17, w, 34, tint, .8f * alpha);
        Label(tag, tx, ty, 17, tint, 1, false, alpha);
    }
}
