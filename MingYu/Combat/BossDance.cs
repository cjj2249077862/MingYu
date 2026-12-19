using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

// The awakened King: a readable opener followed by a range-aware, weighted
// rotation. Phase one teaches the single cut, linked double and quake. Phase
// two opens with the wheel storm, then mixes triple cuts, rushes and storms.
enum KingPattern { Cleave, Double, Triple, Quake, Rush, Rain }

sealed class RainSword
{
    public Vector2 Target;
    public float Timer, Warning, Radius;
    public int Damage;
    public bool Landed;
    public float Age;
    public int Order;
    public bool Final;
}

sealed class BossMind
{
    public int Turn, LastRun, FollowUps, RainCooldown, RainSpawned;
    public KingPattern LastPattern = KingPattern.Cleave;
    public bool PhaseRainDone, TripleShown, RainActive;
    public float RainElapsed;
    public Vector2 PreviousPlayerPos, PlayerMotion;
    public float RushTravel;
}

sealed partial class Battle
{
    public readonly List<RainSword> RainSwords = new();
    const float KingRushReach = 9.2f;
    static readonly float[] StormMarks = [.10f, .32f, .54f, .76f, .98f, 1.18f];

    void ResetBossDance() => RainSwords.Clear();

    // Only the formal eighth room and the B duel use the awakened rotation.
    // Legacy regression routes and scripted demonstrations keep the old exact
    // choreography so their combat timing remains comparable.
    internal void AwakenKing(Mob e)
    {
        if (e.Boss) e.Mind = new BossMind();
    }

    bool Awakened(Mob e) => e.Boss && e.Mind != null;
    bool Wrath(Mob e) => e.Life <= e.Health * .5f;

    float AwakenedReach(Mob e, float reach)
    {
        if (!Awakened(e) || e.Mind.Turn == 0) return reach;
        var m = e.Mind;
        bool waitingSpecial = Wrath(e) && (!m.PhaseRainDone || !m.TripleShown);
        return !waitingSpecial && m.LastPattern != KingPattern.Rush ? Max(reach, KingRushReach) : reach;
    }

    void PrepareAwakened(Mob e, Vector2 d, bool follow)
    {
        var m = e.Mind;
        if (follow)
        {
            m.FollowUps = Math.Max(0, m.FollowUps - 1);
            e.Attack = e.Attack switch { Strike.Cleave => Strike.Follow, Strike.Follow => Strike.Verdict, _ => Strike.Follow };
            e.Next = m.FollowUps > 0;
            BeginAwakenedStrike(e, d);
            return;
        }
        m.Turn++;
        KingPattern pick = PickKingPattern(e, m);
        if (m.LastPattern == pick) m.LastRun++;
        else { m.LastPattern = pick; m.LastRun = 1; }
        if (pick != KingPattern.Rain && m.RainCooldown > 0) m.RainCooldown--;
        m.FollowUps = pick switch { KingPattern.Double => 1, KingPattern.Triple => 2, _ => 0 };
        e.Attack = pick switch { KingPattern.Rush => Strike.Rush, KingPattern.Rain => Strike.Rain,
            KingPattern.Quake => Strike.Quake, _ => Strike.Cleave };
        e.Next = m.FollowUps > 0;
        if (pick == KingPattern.Rain) m.RainCooldown = 4 + rand.Next(2);
        if (pick == KingPattern.Triple) m.TripleShown = true;
        BeginAwakenedStrike(e, d);
    }

    KingPattern PickKingPattern(Mob e, BossMind m)
    {
        bool wrath = Wrath(e);
        if (!wrath)
        {
            // One familiar cut opens every duel. Everything after it varies.
            if (m.Turn == 1) return KingPattern.Cleave;
            float gap = e.Pos.DistanceTo(Player.Pos);
            if (gap > 4.02f && m.LastPattern != KingPattern.Rush) return KingPattern.Rush;
            var bag = new List<(KingPattern pattern, int weight)>();
            Add(bag, m, KingPattern.Cleave, 34);
            Add(bag, m, KingPattern.Double, 36);
            Add(bag, m, KingPattern.Quake, 30);
            if (gap > 3.05f && m.LastPattern != KingPattern.Rush) Add(bag, m, KingPattern.Rush, 24);
            return Draw(bag);
        }
        // Entering wrath always announces the wheel storm, then the triple cut.
        if (!m.PhaseRainDone) { m.PhaseRainDone = true; return KingPattern.Rain; }
        if (!m.TripleShown) return KingPattern.Triple;
        float distance = e.Pos.DistanceTo(Player.Pos);
        if (distance > 4.02f && m.LastPattern != KingPattern.Rush) return KingPattern.Rush;
        var deck = new List<(KingPattern pattern, int weight)>();
        Add(deck, m, KingPattern.Triple, 42);
        Add(deck, m, KingPattern.Double, 18);
        Add(deck, m, KingPattern.Cleave, 16);
        Add(deck, m, KingPattern.Quake, 24);
        if (distance > 3.05f && m.LastPattern != KingPattern.Rush) Add(deck, m, KingPattern.Rush, 18);
        if (m.RainCooldown <= 0) Add(deck, m, KingPattern.Rain, 34);
        return Draw(deck);
    }

    static void Add(List<(KingPattern pattern, int weight)> bag, BossMind m, KingPattern pattern, int weight)
    {
        if (weight > 0 && !(m.LastPattern == pattern && m.LastRun >= 2)) bag.Add((pattern, weight));
    }

    KingPattern Draw(List<(KingPattern pattern, int weight)> bag)
    {
        if (bag.Count == 0) return KingPattern.Cleave;
        int total = 0;
        foreach (var (_, weight) in bag) total += weight;
        int roll = rand.Next(total);
        foreach (var (pattern, weight) in bag)
        {
            if (roll < weight) return pattern;
            roll -= weight;
        }
        return bag[^1].pattern;
    }

    void BeginAwakenedStrike(Mob e, Vector2 d)
    {
        float range, span, time, recover;
        switch (e.Attack)
        {
            case Strike.Quake:
                (range, span, time, recover) = (5.96f, PI, 1.4f, 1.6f); break;
            case Strike.Follow:
                (range, span, time, recover) = (5.38f, 1.52f, .49f, 1.8f); break;
            case Strike.Rush:
            {
                float gap = Math.Clamp(e.Pos.DistanceTo(Player.Pos), 3f, 9.35f);
                e.Mind.RushTravel = Max(1.65f, gap - 1.35f);
                (range, span, time, recover) = (gap + .65f, 0f, 42f / 60f, .82f);
                break;
            }
            case Strike.Verdict:
                (range, span, time, recover) = (6.05f, 1.32f, 54f / 60f, .92f); break;
            case Strike.Rain:
                (range, span, time, recover) = (0f, 0f, 92f / 60f, 1.05f); break;
            default:
                (range, span, time, recover) = (5.53f, 1.07f, 1f, 1.2f); break;
        }
        e.AttackDist = range; e.Angle = span; e.Duration = e.Clock = time; e.Recover = recover;
        e.Place = e.Pos; e.Aim = e.Face = d; e.Intent = Intent.Wind;
        if (e.Attack == Strike.Rain)
        {
            var m = e.Mind;
            m.RainActive = true; m.RainSpawned = 0; m.RainElapsed = 0;
            m.PreviousPlayerPos = Player.Pos; m.PlayerMotion = Vector2.Zero;
            SoundAt(Sound.GreatBell);
        }
        if (!e.Light || e.Kind == Role.Caster) SoundAt(Sound.Alert);
    }

    void TickAwakened(Mob e, float dt)
    {
        var m = e.Mind;
        if (m == null) return;
        if (e.Attack == Strike.Rush && e.Intent is Intent.Wind or Intent.Strike)
        {
            float progress = Mathf.SmoothStep(0, 1, Math.Clamp((.38f - e.TimeToHit) / .36f, 0, 1));
            Vector2 goal = e.Place + e.Aim * (m.RushTravel * progress);
            e.Pos = MoveBody(e.Pos, goal - e.Pos, e.Radius);
        }
        if (e.Intent == Intent.Wind && e.Attack == Strike.Rain && m.RainActive)
        {
            Vector2 delta = Player.Pos - m.PreviousPlayerPos;
            m.PlayerMotion = delta * (1f / Max(dt, .001f));
            m.PreviousPlayerPos = Player.Pos;
            m.RainElapsed += dt;
            while (m.RainSpawned < StormMarks.Length && m.RainElapsed >= StormMarks[m.RainSpawned])
                SpawnRainSword(e, m.RainSpawned++);
        }
    }

    void SpawnRainSword(Mob e, int order)
    {
        var m = e.Mind;
        bool final = order == StormMarks.Length - 1;
        float lead = order switch { 1 => .16f, 3 => .18f, 5 => .12f, _ => 0f };
        Vector2 motion = m.PlayerMotion.LimitLength(9.5f);
        Vector2 target = Bounds(Player.Pos + motion * lead);
        RainSwords.Add(new RainSword
        {
            Target = target, Timer = final ? .88f : .68f, Warning = final ? .88f : .68f,
            Radius = final ? 1.92f : 1.08f, Damage = final ? 150 : 85, Order = order, Final = final
        });
    }

    void CancelAwakenedCast(Mob e)
    {
        if (e.Mind == null) return;
        e.Mind.RainActive = false;
        RainSwords.Clear();
    }

    void TickRainSwords(float dt)
    {
        if (RainSwords.Count == 0) return;
        var owner = Boss;
        for (int i = RainSwords.Count - 1; i >= 0; i--)
        {
            var sword = RainSwords[i];
            if (!sword.Landed)
            {
                sword.Timer -= dt;
                if (sword.Timer > 0) continue;
                sword.Timer = 0; sword.Landed = true; sword.Age = 0;
                Fx(Effect.Ring, sword.Target, sword.Radius * 1.12f, .36f, sword.Final ? 0xffd36d : 0xffbd58);
                SoundAt(sword.Final ? Sound.SwordFall : Sound.Drop);
                Shake?.Invoke(sword.Final ? .2f : .065f);
                if (owner != null && Player.Life > 0 && Player.Pos.DistanceTo(sword.Target) <= sword.Radius)
                    Hurt(owner, sword.Damage, false, sword.Target, .14f, sword.Final ? .34f : .08f);
            }
            else
            {
                sword.Age += dt;
                if (sword.Age >= .7f) RainSwords.RemoveAt(i);
            }
        }
    }
}
