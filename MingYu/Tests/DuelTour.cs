using System;
using Godot;

// Rehearse both linked weapons through the training menu. Use live inputs,
// never set health, stance, positions, attacks or animation times.
public partial class Main
{
    bool duelMovie, temple;
    int duelTick, duelFrame;
    bool thrust, sweep, quake, firstBlade, returnBlade;
    Intent? observedIntent;
    float highestTip = float.MaxValue;

    Command DuelInput(Mob foe)
    {
        var hero = Fight.Player;
        if (temple && foe == null) return new(Vector2.Zero,Vector2.Up);
        if (temple && !foe.Next && foe.Attack != Strike.Follow)
            return Autoplay.Decide(Fight);

        Vector2 stride = !temple && duelTick < 35 ? Vector2.FromAngle(.48f) : Vector2.Zero;
        if (temple && foe.Pos.DistanceTo(hero.Pos)>2.65f)
            stride = (foe.Pos-hero.Pos).Normalized();
        bool block = foe?.TimeToHit < .082f;
        bool counter = hero.Counter is > 0 and < .91f;
        return new(stride, foe?.Pos ?? hero.Pos+Vector2.Right, Guard: block, E: counter, R: !temple && duelTick==69);
    }

    void WatchBlade(Notice notice)
    {
        if (notice.Kind != Effect.Defend) return;
        var enemy = Fight.Foes.Find(x=>x.Id==notice.TargetId);
        if (enemy == null || !enemy.Tough) return;
        GD.Print($"DUEL {duelFrame} {enemy.Kind} block {enemy.Attack} linked={enemy.Next}");
        if (enemy.Boss)
        {
            firstBlade |= enemy.Next;
            returnBlade |= enemy.Attack == Strike.Follow;
        }
        else
        {
            thrust |= enemy.Attack == Strike.Thrust;
            sweep |= enemy.Attack == Strike.Follow;
        }
    }

    void WatchDuel(Mob foe)
    {
        if (foe == null || foe.SpawnTime > 0) return;
        if (View.StaffPoint(foe) is not Vector2 point || !point.IsFinite())
            throw new Exception($"Missing {foe.Kind} weapon at {duelFrame}");
        if (foe.Boss && foe.Intent is Intent.Wind or Intent.Strike)
        {
            if (previewPath != null && foe.Intent == Intent.Wind && foe.Clock < .42f * foe.Duration)
                TourShot($"wind-{foe.Attack}-{EnemyAttackChain.Read(foe).Total}");
            if (previewPath != null && foe.Attack == Strike.Follow && Fight.ParryCue(foe))
                TourShot($"return-{EnemyAttackChain.Read(foe).Total}");
            highestTip = Math.Min(highestTip,point.Y);
            if (previewPath != null && foe.Attack == Strike.Quake && foe.Clock < .23f)
                TourShot("duel-King-Quake-raised");
        }
        if (observedIntent == foe.Intent) return;
        observedIntent = foe.Intent;
        if (foe.Intent is not (Intent.Wind or Intent.Strike or Intent.Broken or Intent.Impact)) return;
        if (foe.Intent == Intent.Impact && foe.Attack == Strike.Quake) quake = true;
        string combo = foe.Next ? "linked" : "single";
        GD.Print($"DUEL {duelFrame} {foe.Kind} {foe.Attack} {combo} {foe.Intent} " +
            $"hp={foe.Life} stance={foe.Stance} player={Fight.Player.Life} tip={point}");
        if (previewPath != null)
            TourShot($"duel-{foe.Kind}-{foe.Attack}-{combo}-{foe.Intent}");
    }

    void WatchChainDuringCounter(Mob foe)
    {
        if (previewPath == null || foe == null) return;
        var hero = Fight.Player;
        // Evidence for the feedback case: the player has just parried the
        // opening blow and is already throwing E while the return is coming.
        if (hero.Action == Move.Punch && hero.ReturnHit && hero.Age is >= .06f and <= .15f &&
            EnemyAttackChain.Read(foe).IsFollowUp)
            TourShot("twohit-counter-" + (foe.Boss ? "King" : "Elite"));
    }

    void DuelTour()
    {
        try
        {
            if (duelTick == 0)
            {
                if (temple)
                {
                    Send(Key.Escape); Select(Choice.Leave); Select(Choice.Confirm);
                    Send(Key.B);
                }
                else { Send(Key.V); Send(Key.Key2); Send(Key.Tab); Send(Key.Tab); }
                if (!Prefs.Sandbox || (temple ? !Fight.Duel : !Fight.InTrial))
                    throw new Exception("Duel practice start");
                observedIntent = null;
                Fight.Effects += WatchBlade;
            }
            if (Page != Screen.Fight)
            {
                if (!temple || Page != Screen.PracticeDone || Fight.Kills!=1)
                    throw new Exception("Duel ended early");
                GD.Print($"DUEL END frame={duelFrame} thrust={thrust} sweep={sweep} quake={quake} linked={firstBlade} reverse={returnBlade}");
                GD.Print($"DUEL VISIBILITY highest={highestTip:F1}");
                if (highestTip < 8) throw new Exception("Duel windup clipped by viewport");
                if (!thrust || !sweep || !quake || !firstBlade || !returnBlade) throw new Exception("Missing exchange");
                GD.Print("DUEL TOUR PASS");
                duelMovie = false;
                Shutdown();
                return;
            }
            var foe = temple ? Fight.Boss : Fight.Foes.Find(x=>x.Kind==Role.Elite);
            WatchDuel(foe);
            StepGame(1/60f,DuelInput(foe));
            WatchChainDuringCounter(foe);
            duelFrame++;
            if (++duelTick == 272 && !temple)
            {
                if (Fight.Player.Life != 900 || !thrust || !sweep) throw new Exception("Captain got through");
                temple = true;
                duelTick = 0;
            }
            if (duelFrame > 4400) throw new Exception("Duel timed out");
        }
        catch (Exception e)
        {
            GD.PrintErr("DUEL TOUR FAIL ",e);
            duelMovie = false;
            GetTree().Quit(1);
        }
    }
}
