using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// Isolate the counter's contact, wave and recovery from the telegraph.
// The launcher tour also plays all three openers through the real F/E inputs.
static class ImpactChecks
{
    const float Dt = 1f / 60;
    static readonly Command Idle = new(Vector2.Zero, new Vector2(6, 0));
    sealed class Trial
    {
        public readonly Battle Fight = new(264);
        public readonly List<Sound> Sounds = new();
        public readonly List<CounterImpact> Hits = new();
        public readonly List<Notice> Fx = new();
        public readonly Mob King;
        public Fighter Hero => Fight.Player;

        public Trial(bool marked = false, int stance = 70, float distance = 4.43f)
        {
            Fight.Begin(Rooms.Finale);
            Fight.Doors.Clear(); Fight.Wave = Fight.Waves;
            Hero.Pos = Vector2.Zero; Hero.Counter = 1.2f;
            King = new Mob(Role.King, new(distance, 0), 1)
            {
                SpawnTime = 0, Stance = stance, Mark = marked ? 4 : 0,
                Clock = 1.9f, Intent = Intent.Rest, Face = Vector2.Left
            };
            Fight.Foes.Add(King);
            Fight.Audio = Sounds.Add;
            Fight.Effects = Fx.Add;
            Fight.CounterLanded = Hits.Add;
            Fight.SlowMotion.Start();
        }
        public void Steps(int n)
        {
            for (int i = 0; i < n; i++) Fight.Step(Dt, Idle);
        }
        public void Punch(int ticks)
        {
            Fight.Step(Dt, Idle with { E = true });
            Steps(ticks);
        }
    }

    static void CheckTier(Action<bool, string> expect, bool marked, bool broken)
    {
        var test = new Trial(marked, broken ? 20 : 70);
        var king = test.King;
        var b = test.Fight;
        var tier = broken ? CounterTier.Break : marked ? CounterTier.Marked : CounterTier.Normal;
        var sound = broken ? Sound.CrownBreak : marked ? Sound.GoldShatter : Sound.BodyBlow;
        test.Punch(8);
        bool wind = !test.Hero.Connected && b.SlowMotion.Rate == .2f && test.Sounds.SequenceEqual([Sound.ChainPull]);
        test.Steps(1);
        bool bell = test.Hero.Connected && b.SlowMotion.Rate == 1 && b.Stop == 0 && test.Sounds.Last() == Sound.Rebound;
        test.Steps(1);
        bool traveling = king.Life == king.Health && b.Stop == 0 && test.Hits.Count == 0;
        test.Steps(1);
        var impact = test.Fx.Single(n => n.Kind == Effect.CounterHit);
        expect(wind && bell && traveling && test.Hits.Count == 1 && test.Hits[0].Tier == tier &&
            impact.Tier == tier && impact.Marked == marked && test.Sounds.SequenceEqual([Sound.ChainPull, Sound.Rebound, sound]),
            $"{tier} mark={marked}: bell on tick 9, one body impact on tick 11");
        float loss = (marked ? 240 : 120) * (broken ? 1.25f : 1);
        expect(king.Health - king.Life == loss && king.Mark == 0 && king.Stance == (broken ? 0 : 50) &&
            king.CounterBroken == broken && b.SlowMotion.Rate == 1 && test.Hero.Energy == 0,
            $"{tier} original damage {loss}, stance, marks and energy");
        int stop = broken ? 5 : 4;
        float age = test.Hero.Age, remaining = king.Clock;
        test.Steps(stop - 1);
        bool held = b.Stop > 0 && test.Hero.Age == age && king.Clock == remaining && king.Recoil > 0;
        test.Steps(1);
        expect(held && b.Stop == 0 && b.SlowMotion.Rate == 1, $"{tier} one {stop}-tick hit stop at normal world rate");
        test.Steps(22);
        expect(test.Sounds.Count(s => s == Sound.SwordFall) == (broken ? 1 : 0) &&
            test.Hits.Count == 1 && test.Fx.Count(n => n.Kind == Effect.SwordFall) == (broken ? 1 : 0) &&
            CounterPose.Reaction(king).Kneel == (broken ? 1 : 0), $"{tier} sword and knee match stance break");
        if (!broken) return;
        test.Steps(130);
        expect(!king.CounterBroken && king.Stance == 100 && king.Intent != Intent.Broken &&
            CounterPose.Reaction(king) == default && test.Sounds.Count(s => s == Sound.SwordFall) == 1,
            "2.5s break recovers once, wheel and pose reset");
    }

    public static void Run(Action<bool, string> expect)
    {
        foreach (bool marked in new[] { false, true })
            foreach (bool broken in new[] { false, true }) CheckTier(expect, marked, broken);

        var t = new Trial(distance: 5);
        t.Punch(26);
        expect(t.Sounds.SequenceEqual([Sound.ChainPull, Sound.Rebound]) && t.Hits.Count == 0 &&
            t.King.Life == t.King.Health && !t.Fight.SlowMotion.Active && t.Fight.Stop == 0, "whiff rings bell without body impact");
        t = new Trial(marked: true);
        t.Fight.SlowMotion.Reset(); t.Hero.Counter = 0;
        t.Punch(11);
        bool normal = !t.Hero.Connected && t.Sounds.Count == 0;
        t.Steps(1);
        normal &= t.Hero.Connected && t.Sounds.SequenceEqual([Sound.Ding]);
        t.Steps(6);
        normal &= t.King.Life == t.King.Health;
        t.Steps(1);
        expect(normal && t.King.Life == t.King.Health - 240 && t.Hits.Count == 0 && t.Fight.Stop == .052f &&
            t.King.Stance == 70 && t.Hero.Energy == 1, "regular E remains 200ms + 140ms wave, original stop and rewards");

        t = new Trial(stance: 0);
        t.King.Intent = Intent.Broken;
        t.Steps(60);
        t.Punch(20);
        expect(t.Hits.Single().Tier == CounterTier.Normal && !t.King.CounterBroken && t.King.Health - t.King.Life == 150,
            "late E against an already broken king never retriggers the break");

        t = new Trial(stance: 35);
        t.Hero.Gifts.AddRange([Gift.Counter, Gift.Crush, Gift.Cure, Gift.Echo]);
        t.Hero.Life = 740;
        t.Fight.Foes.Insert(0, new Mob(Role.Pike, new(1.65f, 0), 2) { Mark = 4, SpawnTime = 0 });
        t.Punch(11);
        expect(t.Hits.Single().Tier == CounterTier.Break && t.Hits[0].Direction == Vector2.Right &&
            t.King.Health - t.King.Life == 350 && t.Hero.Life == 770 && t.Fx.Count(n => n.Kind == Effect.CounterHit) == 2,
            "near marked grunt and distant boss share one break hit stop, damage bonuses and one heal");
        t.Steps(45);
        expect(t.King.Health - t.King.Life == 425 && t.Hits.Count == 1 && t.Hero.Life == 770,
            "echo does not repeat counter reactions or healing");

        t = new Trial(distance: 1.4f);
        t.Punch(9);
        t.Fight.Step(Dt, Idle with { GuardPressed = true });
        t.Steps(4);
        expect(t.Hero.Action == Move.Guard && t.Hero.Guard.Perfect, "F buffered during close-range counter stop");
        t = new Trial();
        t.Fight.Begin(Rooms.Finale, drill: DuelDrill.Break);
        t.Steps(29);
        expect(!t.Fight.Training && t.Fight.Drill == DuelDrill.Standard && t.Fight.Boss.Stance == 100 &&
            t.Hero.Gifts.Count == 0, "practice presets cannot alter a campaign boss");
    }
}
