using System;
using System.Linq;
using Godot;

// A real input policy. No writes to health, clocks or enemy state.
static class Autoplay
{
    public static bool Hard(int room, int route) => room switch
    {
        2 => (route & 1) != 0, 4 => (route & 2) != 0, Rooms.Fork => (route & 4) != 0, _ => false
    };
    public static Mob Target(Battle b)
    {
        var hero = b.Player.Pos;
        var tower = b.Foes.Where(e => e.Lamp).MinBy(e => e.Pos.DistanceSquaredTo(hero));
        if (tower != null) return tower;
        return b.Foes.MinBy(e => e.Pos.DistanceSquaredTo(hero));
    }
    public static bool CutDanger(Battle b, out Vector2 away)
    {
        away = Vector2.Zero;
        if (b.Play is not { Cue: StageCue.Sever } show || show.Remaining > .54f) return false;
        for (int i = 0; i < show.Actors.Length; i++)
        {
            var gap = b.Player.Pos - show.Marks[i];
            if (show.Threatened[i] && gap.Length() < PuppetShow.Radius + .36f)
                away += Battle.Dir(gap, Vector2.Up);
        }
        return away != Vector2.Zero;
    }
    public static Command Decide(Battle b, bool parry = true)
    {
        var h = b.Player;
        var nearest = Target(b);
        if (CutDanger(b, out var escape)) return new(escape, h.Pos + escape, Dodge: b.Play.Remaining < .29f);
        if (nearest == null) return new((Vector2.Zero - h.Pos).LimitLength(1), Vector2.Up);
        var danger = b.Foes.Where(e => e.Guardable && e.TimeToHit < b.SlowMotion.WorldAhead(.116f) &&
            e.Pos.DistanceTo(h.Pos) < e.AttackDist).MinBy(e => e.TimeToHit);
        var q = b.Foes.FirstOrDefault(e => e.Intent == Intent.Wind && e.Attack is Strike.Quake or Strike.Hex
           && e.Place.DistanceTo(h.Pos) < e.AttackDist + .3f);
        var target = parry && danger != null ? danger : nearest;
        var dir = Battle.Dir(target.Pos - h.Pos, Vector2.Right);
        float distance = target.Pos.DistanceTo(h.Pos);
        bool avoid = q != null && q.Clock < .58f;
        var motion = avoid ? Battle.Dir(h.Pos - q.Place, -dir) : distance > 2f ? dir : Vector2.Zero;
        bool guard = parry && danger != null && !avoid;
        bool attack = !guard && !avoid && distance < 3.2f;
        bool punch = attack && (h.Counter > 0 || h.CoolE <= 0 && target.Mark > 0);
        bool pull = !avoid && !guard && h.CoolQ <= 0 && distance > 3.8f && target.Light;
        return new(motion, target.Pos, attack, Dodge: avoid && q.Clock < .11f, Guard: guard, Q: pull, E: punch, R: attack && h.Energy == 4 && !punch);
    }
    public static void Route(int path)
    {
        var b = new Battle(279 + path);
        float seconds = 0;
        for (int room = 1; room <= Rooms.Finale; room++)
        {
            bool hard = Hard(room, path);
            b.Begin(room, hard);
            int frame = 0, parries = 0;
            b.Effects = e => { if (e.Kind == Effect.Defend) parries++; };
            for (; frame < 60 * 120 && b.Player.Life > 0 && !b.Cleared; frame++)
                b.Step(1f / 60, Decide(b));
            seconds += frame / 60f;
            GD.Print($"Path={path} room={room} life={b.Player.Life} kills={b.Kills} parries={parries} time={frame / 60f:0.0}s done={b.Cleared}");
            if (!b.Cleared) break;
            if (room == Rooms.Finale) { GD.Print($"ROUTE {path} WIN time={seconds:0.0}s"); return; }
            Rooms.ApplyRecovery(b);
            if (!Rooms.GivesGift(room)) continue;
            var cards = Blessings.Deal(b.Player.Gifts, new Random(126 + room + path));
            b.Player.Gifts.Add(cards[room == 1 ? path % 3 : 0]);
        }
        throw new Exception($"Path {path} did not finish");
    }
}
