using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// Deterministic coverage for the awakened King. These checks drive the real
// Battle state machine; only the player's position/durability is pinned so a
// long rotation can be observed without the duel ending early.
static class BossDanceChecks
{
    const float Dt = 1f / 60f;
    readonly record struct Cast(Strike attack, bool next);

    static (Battle battle, Mob king) Arena(int seed, float gap, float? life = null)
    {
        var battle = new Battle(seed);
        battle.Begin(Rooms.Finale);
        battle.Doors.Clear(); battle.Wave = battle.Waves; battle.Foes.Clear();
        var king = new Mob(Role.King, Vector2.Zero, 1) { SpawnTime = 0, Stagger = 0 };
        battle.AwakenKing(king);
        if (life.HasValue) king.Life = life.Value;
        battle.Foes.Add(king);
        battle.Player.Pos = king.Pos + new Vector2(gap, 0);
        battle.Player.Face = Vector2.Left;
        return (battle, king);
    }

    static List<Cast> Sample(Battle battle, Mob king, float gap, int primaries)
    {
        var casts = new List<Cast>();
        bool wind = false;
        for (int frame = 0; frame < 30000 && primaries > 0; frame++)
        {
            battle.Player.Pos = king.Pos + new Vector2(gap, 0);
            battle.Player.Face = Vector2.Left;
            battle.Player.Invincible = 1e9f;
            battle.Step(Dt, new Command(Vector2.Zero, king.Pos));
            bool now = king.Intent == Intent.Wind;
            if (now && !wind)
            {
                casts.Add(new(king.Attack, king.Next));
                if (king.Attack is not (Strike.Follow or Strike.Verdict)) primaries--;
            }
            wind = now;
        }
        return casts;
    }

    static void Activation(Action<bool, string> expect)
    {
        var legacy = new Battle(279);
        legacy.Begin(Rooms.Finale);
        for (int i = 0; i < 120 && legacy.Boss == null; i++) legacy.Step(Dt, new Command(Vector2.Zero, legacy.Player.Pos));
        bool oldPath = legacy.Boss is { Mind: null };

        var duel = new Battle(279);
        duel.Begin(Rooms.Finale, training: true);
        for (int i = 0; i < 120 && duel.Boss == null; i++) duel.Step(Dt, new Command(Vector2.Zero, duel.Player.Pos));
        bool practice = duel.Duel && duel.Boss?.Mind != null;

        bool expeditions = true;
        foreach (Site site in new[] { Site.Sanctuary, Site.Stairway, Site.Playhouse })
        {
            var run = new Battle(279);
            run.BeginRoom(new ExpeditionRoom
            {
                Depth = ExpeditionRun.Floors, Kind = ExpeditionRoomKind.Boss, Site = site,
                Name = "无面天王", Groups = [[Role.King]]
            });
            for (int i = 0; i < 120 && run.Boss == null; i++) run.Step(Dt, new Command(Vector2.Zero, run.Player.Pos));
            expeditions &= run.InExpedition && run.Boss?.Mind != null;
        }
        expect(oldPath && practice && expeditions,
            "boss activation: B practice and all three expedition boss sites awaken; legacy regression finale keeps its old script");
    }

    static void PhaseOne(Action<bool, string> expect)
    {
        bool ok = true;
        foreach (int seed in new[] { 279, 811, 1601 })
        {
            var (battle, king) = Arena(seed, 4.35f);
            var casts = Sample(battle, king, 4.35f, 18);
            bool first = casts.Count > 0 && casts[0] == new Cast(Strike.Cleave, false);
            bool onlyBase = casts.All(c => c.attack is not (Strike.Rain or Strike.Verdict));
            bool singles = casts.Any(c => c.attack == Strike.Cleave && !c.next);
            bool doubles = casts.Any(c => c.attack == Strike.Cleave && c.next);
            bool quakes = casts.Any(c => c.attack == Strike.Quake);
            bool rushes = casts.Any(c => c.attack == Strike.Rush);
            bool linked = true;
            for (int i = 0; i < casts.Count; i++)
                if (casts[i] == new Cast(Strike.Follow, false))
                    linked &= i > 0 && casts[i - 1] == new Cast(Strike.Cleave, true);
                else if (casts[i].attack == Strike.Follow) linked = false;
            ok &= first && onlyBase && singles && doubles && quakes && rushes && linked && king.Mind.LastRun <= 2;
        }
        expect(ok, "boss rotation I: one familiar cut, then varied single/double/quake/rush with linked follow-ups and no triple or rain");
    }

    static void Wrath(Action<bool, string> expect)
    {
        var (battle, king) = Arena(279, 3.8f, 4000f);
        var casts = Sample(battle, king, 3.8f, 22);
        bool opening = casts.Count >= 4 && casts[0] == new Cast(Strike.Rain, false) &&
            casts[1] == new Cast(Strike.Cleave, true) && casts[2] == new Cast(Strike.Follow, true) &&
            casts[3] == new Cast(Strike.Verdict, false);
        bool storms = casts.Count(c => c.attack == Strike.Rain) >= 2;
        bool finishers = casts.Count(c => c.attack == Strike.Verdict) >= 1;
        bool ok = opening && storms && finishers && king.Mind.TripleShown && king.Mind.LastRun <= 2;
        expect(ok, "boss rotation II: wrath opens with rain then cleave-follow-verdict, and storms return after cooldown");
    }

    static void Rush(Action<bool, string> expect)
    {
        var (battle, king) = Arena(279, 7f);
        var marks = new List<AttackMark>();
        battle.EnemyReleased = (mark, _) => marks.Add(mark);
        var mind = king.Mind;
        king.Clock = 0; mind.Turn = 5; mind.LastPattern = KingPattern.Quake; mind.LastRun = 1;
        for (int i = 0; i < 120 && king.Intent != Intent.Wind; i++)
            battle.Step(Dt, new Command(Vector2.Zero, king.Pos));
        bool windup = king.Intent == Intent.Wind && king.Attack == Strike.Rush && king.Next == false &&
            king.Guardable && Math.Abs(king.Duration - .70f) < .0001f && king.Mind.RushTravel > 5f;
        Vector2 origin = king.Pos;
        int frames = 0;
        for (; frames < 120 && king.Intent != Intent.Impact; frames++)
            battle.Step(Dt, new Command(Vector2.Zero, king.Pos));
        bool dived = king.Intent == Intent.Impact && king.Pos.DistanceTo(origin) > 5f &&
            Math.Abs(king.Pos.X - origin.X - king.Mind.RushTravel) < .08f &&
            battle.Player.Life == 770;
        expect(marks.Count == 1 && marks[0].Place == origin && marks[0].Linear &&
            marks[0].Reach == king.Reach && marks[0].HalfWidth == .72f,
            "ink: rush starts at the locked origin and spans the full lane after the king moves");

        var (parry, guarded) = Arena(279, 7f);
        var pm = guarded.Mind;
        guarded.Clock = 0; pm.Turn = 5; pm.LastPattern = KingPattern.Quake; pm.LastRun = 1;
        bool pressed = false;
        int cues = 0;
        for (int i = 0; i < 150 && guarded.Intent != Intent.Impact && parry.Player.Counter <= 0; i++)
        {
            bool cue = parry.ParryCue(guarded);
            if (cue) cues++;
            parry.Step(Dt, new Command(Vector2.Zero, guarded.Pos, GuardPressed: cue && !pressed));
            if (cue) pressed = true;
        }
        bool perfect = parry.Player.Life == 900 && parry.Player.Counter > 0 && guarded.Stance == 62 && cues == 15;
        expect(windup && dived && perfect, $"boss rush: lane-closing lunge from 7m hits 130, has 15 gold cues and perfect parry removes 38 stance (windup={windup}, dived={dived}, perfect={perfect}, moved={king.Pos.DistanceTo(origin):F2}, life={battle.Player.Life}, travel={king.Mind.RushTravel:F2}, cues={cues}, stance={guarded.Stance}, parryHP={parry.Player.Life}, counter={parry.Player.Counter})");
    }

    static (Battle battle, Mob king) VerdictSetup(int seed)
    {
        var (battle, king) = Arena(seed, 4f);
        king.Attack = Strike.Verdict; king.Intent = Intent.Wind; king.Next = false;
        king.Duration = king.Clock = 54f / 60f; king.AttackDist = 6.05f; king.Angle = 1.32f; king.Recover = .92f;
        king.Place = king.Pos; king.Aim = king.Face = (battle.Player.Pos - king.Pos).Normalized();
        return (battle, king);
    }

    static void Verdict(Action<bool, string> expect)
    {
        var (parry, guarded) = VerdictSetup(279);
        bool pressed = false; int cues = 0;
        for (int i = 0; i < 160 && guarded.Intent != Intent.Impact && parry.Player.Counter <= 0; i++)
        {
            bool cue = parry.ParryCue(guarded);
            if (cue) cues++;
            parry.Step(Dt, new Command(Vector2.Zero, guarded.Pos, GuardPressed: cue && !pressed));
            if (cue) pressed = true;
        }
        var (hit, foe) = VerdictSetup(811);
        for (int i = 0; i < 160 && foe.Intent != Intent.Impact; i++)
            hit.Step(Dt, new Command(Vector2.Zero, foe.Pos));
        bool perfect = guarded.Guardable && cues == 15 && parry.Player.Life == 900 && parry.Player.Counter > 0 && guarded.Stance == 55;
        bool damages = foe.Guardable && hit.Player.Life == 720 && foe.Stance == 100;
        expect(perfect && damages, $"boss verdict: heavy finisher deals 180, has 15 gold cues and perfect parry removes 45 stance (cues={cues}, parry stance={guarded.Stance}, hit HP={hit.Player.Life})");
    }

    static void Rain(Action<bool, string> expect)
    {
        var (battle, king) = Arena(279, 2.5f, 4000f);
        int extraMarks = 0;
        battle.EnemyReleased = (_, _) => extraMarks++;
        battle.Effects = n => { if (n.Kind == Effect.Ring) extraMarks++; };
        bool started = false, firstHit = false, unguardable = false;
        var seen = new Dictionary<int, RainSword>();
        var hitLife = new List<int>();
        int lastLife = battle.Player.Life;
        int firstLife = -1;
        for (int frame = 0; frame < 1200; frame++)
        {
            battle.Step(Dt, new Command(Vector2.Zero, king.Pos, Guard: true));
            if (king.Intent == Intent.Wind && king.Attack == Strike.Rain)
            {
                started = true;
                unguardable |= !king.Guardable && !battle.ParryCue(king);
            }
            foreach (var sword in battle.RainSwords)
            {
                if (!seen.ContainsKey(sword.Order)) seen[sword.Order] = new RainSword
                {
                    Order = sword.Order, Final = sword.Final, Radius = sword.Radius, Damage = sword.Damage, Warning = sword.Warning
                };
                if (!firstHit && sword.Landed && sword.Age == 0 && battle.Player.Life < 900)
                {
                    firstHit = true;
                    firstLife = battle.Player.Life;
                    unguardable &= battle.Player.Life == 815 && battle.Player.Counter == 0 && battle.Player.Stamina == 100;
                }
            }
            if (battle.Player.Life != lastLife)
            {
                lastLife = battle.Player.Life;
                hitLife.Add(lastLife);
                if (battle.Player.Life < 900)
                {
                    firstHit = true;
                    if (firstLife < 0)
                    {
                        firstLife = lastLife;
                        unguardable &= battle.Player.Life == 815 && battle.Player.Counter == 0 && battle.Player.Stamina == 100;
                    }
                }
            }
            if (started && king.Intent == Intent.Rest && king.Attack == Strike.Rain && seen.Count == 6 &&
                battle.RainSwords.All(s => s.Landed)) break;
        }
        bool six = seen.Count == 6 &&
            seen.Values.Count(s => s.Final && s.Radius > 1.5f && s.Damage == 150) == 1 &&
            seen.Values.Count(s => !s.Final && s.Radius < 1.3f && s.Damage == 85) == 5;
        bool allHit = hitLife.SequenceEqual(new[] { 815, 730, 645, 560, 475, 325 });
        bool unblockable = started && unguardable && firstHit && allHit;
        expect(six && extraMarks == 0, "ink: the six falling swords produce no duplicate rings or caster strike");
        expect(unblockable && six, $"wheel storm: guard cannot stop six tracking swords; stationary hits land for 85x5+150 and 900->325 HP (first={firstLife}, lives={string.Join(',', hitLife)}, started={started}, unguardable={unguardable}, seen={seen.Count})");

        var (interrupted, casting) = Arena(279, 2.5f, 4000f);
        interrupted.Player.Invincible = 1e9f;
        for (int i = 0; i < 300 && (interrupted.RainSwords.Count < 2 || casting.Intent != Intent.Wind); i++)
            interrupted.Step(Dt, new Command(Vector2.Zero, casting.Pos));
        int pending = interrupted.RainSwords.Count;
        bool broke = interrupted.Break(casting, 100, false);
        interrupted.Player.Invincible = 0;
        for (int i = 0; i < 90; i++) interrupted.Step(Dt, new Command(Vector2.Zero, casting.Pos));
        bool cancelled = broke && pending >= 2 && casting.Intent == Intent.Broken && casting.Mind.RainActive == false &&
            interrupted.RainSwords.Count == 0 && interrupted.Player.Life == 900;
        expect(cancelled, $"wheel storm: breaking the cast cancels all pending and landed swords (pending={pending}, intent={casting.Intent}, remaining={interrupted.RainSwords.Count})");
    }

    public static void Run(Action<bool, string> expect)
    {
        Activation(expect);
        PhaseOne(expect);
        Wrath(expect);
        Rush(expect);
        Verdict(expect);
        Rain(expect);
    }
}
