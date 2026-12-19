using Godot;
using System;
using System.Linq;
static class Checks
{
    const float Dt = 1f / 60;
    static int failures;
    static void Expect(bool ok, string name)
    {
        if (!ok) { failures++; GD.PrintErr("FAIL " + name); }
        else GD.Print("PASS " + name);
    }
    static Battle Target(float mark = 0)
    {
        Battle b = new(); b.Begin(Rooms.Finale); b.Doors.Clear(); b.Wave = b.Waves;
        b.Foes.Add(new(Role.King, new(2, 1), 1) { SpawnTime = 0, Stagger = 30, Mark = mark });
        b.Player.Pos = new(0, 1);
        return b;
    }
    static void Advance(Battle b, Command c, int n)
    {
        for (int i = 0; i < n; i++) b.Step(Dt, c);
    }
    static void FightTests()
    {
        Vector2 goal = new(2, 1);
        foreach (bool marked in new[] { false, true }) foreach (bool ult in new[] { false, true })
        {
            Battle b = Target(marked ? 4 : 0); var king = b.Boss;
            b.Player.Energy = 4;
            b.Step(Dt, new(Vector2.Zero, goal, R: ult, E: !ult));
            Advance(b, new(Vector2.Zero, goal), 70);
            Expect(king.Health - king.Life == (ult ? 312 : 120) * (marked ? 2 : 1) && king.Mark == 0 && b.Player.Energy == (ult ? 0 : 4), $"wave mark={marked} ult={ult}");
        }
        var a = Target(); var h = a.Player;
        Advance(a, new(Vector2.Zero, goal, Swing: true), 21);
        Expect(a.Boss.Health - a.Boss.Life == 86 && h.Combo == 1, "one swing, one damage");
        a = Target(); Advance(a, new(Vector2.Zero, new(-4, 1), Swing: true), 24);
        Expect(a.Boss.Life == a.Boss.Health, "whiff");
        a = Target(); a.Player.Energy = 3; Advance(a, new(Vector2.Zero, goal, R: true), 25);
        Expect(a.Player.Energy == 3 && a.Player.Action == Move.Free, "ultimate requires four");
        a = Target(); a.Boss.Stagger = 0;
        for (int i = 0; i < 115; i++) a.Step(Dt, new(Vector2.Zero, goal, Guard: a.Boss.Intent == Intent.Wind && a.Boss.Clock < .12f));
        Expect(a.Player.Life == 900 && a.Player.Counter > 0 && a.Boss.Stance == 70, "perfect window");
        a.Step(Dt, new(Vector2.Zero, goal, E: true)); Advance(a, new(Vector2.Zero, goal), 25);
        Expect(a.Boss.Stance == 50 && a.Player.Energy == 1, "perfect E no energy loop");
        a = Target(); a.Boss.Stagger = 0;
        Advance(a, new(Vector2.Zero, goal, Guard: true), 112);
        Expect(a.Player.Life == 855 && a.Player.Counter == 0, "early block");
        a = Target(); a.Boss.Stagger = 0; Advance(a, new(Vector2.Zero, new(-5, 1), Guard: true), 112);
        Expect(a.Player.Life == 750, "rear hit not blocked");
        a = Target(); a.Player.Life = 1; a.Boss.Stagger = 0; Advance(a, new(Vector2.Zero, goal), 180);
        Expect(a.Player.Life == 0 && a.Cause == "无面天王", "death source");
        a = Target(); a.Player.Gifts.Add(Gift.Echo); Advance(a, new(Vector2.Zero, goal, E: true), 61);
        Expect(a.Boss.Life == a.Boss.Health - 180, "echo once");
        a = Target(); a.Player.Gifts.Add(Gift.Hammer); Advance(a, new(Vector2.Zero, goal, Held: true), 60);
        Advance(a, new(Vector2.Zero, goal), 34);
        Expect(a.Boss.Life == a.Boss.Health - 240 && a.Boss.Stance == 88, "heavy");
    }
    static void Cards()
    {
        var random = new Random(57);
        bool good = true, rerolls = true;
        Expect(Enum.GetValues<Gift>().All(Blessings.Book.ContainsKey), "every gift has a definition");
        for (int j = 0; j < 100; j++)
        {
            Fighter h = new();
            for (int i = 0; i < Rooms.Fork; i++)
            {
                var cards = Blessings.Deal(h.Gifts, random);
                good &= cards.Length == 3 && cards.Distinct().Count() == 3;
                foreach (Gift g in cards)
                {
                    good &= !h.Has(g) && (Blessings.Book[g].Requires is not Gift r || h.Has(r));
                }
                if (Rooms.HasChoice(i + 1))
                {
                    var next = Blessings.Deal(h.Gifts, random, cards);
                    int fresh = Blessings.Book.Keys.Count(g => !h.Has(g) && !cards.Contains(g) &&
                        (Blessings.Book[g].Requires is not Gift r || h.Has(r)));
                    rerolls &= next.Distinct().Count() == 3 && next.Except(cards).Count() == Math.Min(fresh, 3);
                }
                h.Gifts.Add(cards[random.Next(3)]);
            }
        }
        Expect(good, "500 card offers, no duplicates or missing prerequisites");
        Expect(rerolls, "300 elite rerolls prioritize fresh cards");
    }
    public static void Run(Main main)
    {
        try
        {
            if (OS.GetCmdlineUserArgs().Contains("--qa-paths"))
            {
                ExpeditionChecks.Run(Expect);
                ExpeditionRoutes.Run(Expect);
                GD.Print("MINGYU paths checks failed: " + failures);
                main.GetTree().Quit(failures > 0 ? 1 : 0);
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--qa-pace"))
            {
                PaceChecks.Run(Expect);
                GD.Print("MINGYU pace checks failed: " + failures);
                main.GetTree().Quit(failures > 0 ? 1 : 0);
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--qa-boss"))
            {
                BossDanceChecks.Run(Expect);
                GD.Print("MINGYU boss checks failed: " + failures);
                main.GetTree().Quit(failures > 0 ? 1 : 0);
                return;
            }
            FightTests();
            MapChecks.Run(Expect);
            MapPlayChecks.Run(Expect);
            LionChecks.Run(main, Expect);
            GuardChecks.Run(main, Expect);
            ParryChecks.Run(Expect);
            CounterTimeChecks.Run(Expect);
            ImpactChecks.Run(Expect);
            WeaponChecks.Run(Expect);
            UltimateBeatChecks.Run(Expect);
            WeaponChecks.Arts(Expect);
            FieldChecks.Run(Expect);
            NightChecks.Run(Expect);
            ExpeditionChecks.Run(Expect);
            PaceChecks.Run(Expect);
            BossHudChecks.Run(Expect);
            ComboCueChecks.Run(Expect);
            AttackInkChecks.Run(main, Expect);
            BossDanceChecks.Run(Expect);
            Cards();
            ArtRoutes.Run(Expect);
            ExpeditionRoutes.Run(Expect);
            for (int i = 0; i < 8; i++) try { Autoplay.Route(i); } catch (Exception e) { Expect(false, e.Message); }
        }
        catch (Exception e) { Expect(false, e.ToString()); }
        GD.Print("MINGYU checks failed: " + failures);
        main.GetTree().Quit(failures > 0 ? 1 : 0);
    }
}
