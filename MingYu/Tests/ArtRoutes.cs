using Godot;
using System;
using System.Linq;

// Play through all seven rooms without F or any adjustments to combat state.
// Orbit uses only movement and dash. Mountain uses the right mouse button.
// Soul marks targets with the normal combo before triggering E or R.
static class ArtRoutes
{
    internal static Command Play(Battle b, Art art)
    {
        var h = b.Player;
        var enemy = Autoplay.Target(b);
        if (Autoplay.CutDanger(b, out var escape))
            return new(escape, h.Pos + escape, Held: h.Action == Move.Charge, Dodge: b.Play.Remaining < .29f);
        if (enemy == null)
        {
            if (b.InExpedition && !b.Cleared)
            {
                Vector2 post = b.JourneyNextStation;
                if (post.DistanceSquaredTo(h.Pos) > .5f * .5f)
                    return new(b.Guide(h.Pos, post, Battle.Dir(post - h.Pos, Vector2.Up)), post);
            }
            return new((-h.Pos).LimitLength(), Vector2.Up);
        }
        // No-F policies may still walk and dash out of the unguardable storm.
        if (Autoplay.RainEscape(b, out var rainEscape, out float rainTimer))
            return new(Battle.Dir(rainEscape, -Battle.Dir(enemy.Pos - h.Pos, Vector2.Right)), enemy.Pos,
                Held: h.Action == Move.Charge, Dodge: rainTimer < .18f);
        float distance = enemy.Pos.DistanceTo(h.Pos);
        Vector2 approach = b.Guide(h.Pos, enemy.Pos, Battle.Dir(enemy.Pos - h.Pos, Vector2.Right));
        float threat = b.Foes.Where(e => e.Covers(h.Pos)).Select(e => e.TimeToHit)
            .DefaultIfEmpty(float.PositiveInfinity).Min();
        bool dodge = threat <= .1334f && h.Invincible < threat && h.Stamina >= 35 && h.DashCool == 0;
        if (dodge)
            return new(approach, enemy.Pos, Held: h.Action == Move.Charge, Dodge: true);
        if (art == Art.Orbit)
        {
            Vector2 through = distance > 2.42f ? approach : approach.Rotated(1.39f);
            bool rush = h.Arts[Art.Orbit] >= 4 && b.Orbit.Rush == 0 && distance < 4.5f && h.Stamina > 78 && threat > .7f;
            return new(through, enemy.Pos, Dodge: rush);
        }
        if (art == Art.Mountain)
        {
            bool charging = h.Action == Move.Charge;
            // Wait for a safe opening before committing to the downswing.
            bool slam = charging && h.Full && distance < MountainState.Radius(h.Arts[art]) + 1.38f && threat > .382f;
            return new(distance > 2.5f ? approach : Vector2.Zero, enemy.Pos,
                Held: !slam && (charging || distance < 6.5f), Release: slam);
        }
        bool close = distance < 3.15f;
        bool marked = close && enemy.Mark > 0 && threat > .48f;
        bool bell = marked && h.CoolE <= 0;
        return new(distance > 2.16f ? approach : Vector2.Zero, enemy.Pos, Swing: close && threat > .33f,
            E: bell, R: marked && !bell && h.Energy == 4);
    }

    static bool RunPath(Art art, int path)
    {
        int frames = 0, cues = 0, guards = 0;
        var b = new Battle(279 + path);
        b.Effects = n =>
        {
            if (n.Kind == Effect.Defend) guards++;
            if (n.Kind == (art switch { Art.Soul => Effect.SoulRing, Art.Orbit => Effect.Tide, _ => Effect.Descent })) cues++;
        };
        var h = b.Player;
        var rng = new Random(43 + path);
        for (int room = 1; room <= Rooms.Finale; room++)
        {
            if (room == 1 || Rooms.GivesRank(room - 1)) h.Arts.Learn(art);
            b.Begin(room, Autoplay.Hard(room, path));
            for (int i = 0; i < 60 * 150 && h.Life > 0 && !b.Cleared; i++)
            {
                var control = Play(b, art);
                if (control.Guard || control.GuardPressed) throw new Exception("Guard in school route");
                b.Step(1f / 60, control);
                frames++;
            }
            if (!b.Cleared)
            {
                GD.Print($"SCHOOL {art}/{path} stopped room={room} HP={h.Life} remaining={b.Foes.Count} kills={b.Kills} time={frames / 60f:F1}");
                return false;
            }
            if (room == Rooms.Finale) break;
            Rooms.ApplyRecovery(b);
            if (!Rooms.GivesGift(room)) continue;
            var offer = Blessings.Deal(h.Gifts, rng);
            h.Gifts.Add(offer[rng.Next(3)]);
        }
        GD.Print($"SCHOOL {art}/{path} WIN health={h.Life} time={frames / 60f:F1} special={cues} guards={guards}");
        return guards == 0 && cues > 0 && h.Arts[art] == 5 && h.Gifts.Count == 5;
    }

    public static void Run(Action<bool, string> expect)
    {
        foreach (Art art in Disciplines.Schools)
            for (int path = 0; path < 8; path++)
                expect(RunPath(art, path), $"{art} route {path}, seven rooms without F");
    }
}
