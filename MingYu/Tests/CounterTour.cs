using Godot;
using System;

// One simulation tick per render. The optional movie follows the same input
// sequence without the pause test. The duel starts with normal B-menu state.
public partial class Main
{
    bool checkingGuard, counterMovie, pausedDuringCounter;
    int guardFrames, counterFrame;
    DuelDrill testDrill;
    float pausedWindow, pausedEnemy;

    void CheckCounter()
    {
        var boss = Fight.Boss;
        var hero = Fight.Player;
        var clock = Fight.SlowMotion;
        if (Fight.Drill != testDrill) throw new Exception("Duel preset did not switch");
        if (boss != null && Fight.ParryCue(boss))
        {
            guardFrames++;
            if (guardFrames == 5) TourShot("guard-ready");
            if (guardFrames == 13)
            {
                if (boss.Intent != Intent.Strike || Math.Abs(boss.Clock - .05f) > .0001f)
                    throw new Exception("Guard cue lost sync with the blade");
                TourShot("guard-contact");
                Send(Key.F);
            }
        }
        if (hero.Life != 900) throw new Exception("Late tap missed");
        if (hero.Guard.Result == GuardResult.Perfect && (counterFrame > 0 || Fight.Stop <= 0))
        {
            bool broken = testDrill == DuelDrill.Break, marked = testDrill == DuelDrill.Marked;
            int before = broken ? 20 : 70;
            int damage = broken ? 150 : marked ? 240 : 120;
            string name = broken ? "break" : marked ? "gold" : "normal";
            if (counterFrame < 40 && clock.Rate != CounterTime.SlowRate)
                throw new Exception("Slow motion released before the bell");
            if (counterFrame >= 40 && clock.Active) throw new Exception("Slow motion persisted after contact");
            if (counterFrame < 42 && (boss.Life != boss.Health || boss.Stance != before || (boss.Mark > 0) != marked))
                throw new Exception("Early hit or wrong pre-hit state");
            bool stopped = counterFrame >= 42 && counterFrame < (broken ? 47 : 46);
            if ((Fight.Stop > 0) != stopped) throw new Exception($"Unexpected hit stop at frame {counterFrame}");
            switch (counterFrame)
            {
                case 0:
                    if (guardFrames != 15 || hero.Counter <= 0)
                        throw new Exception("Unexpected guard timing or reward");
                    TourShot("guard-success");
                    GD.Print("GUARD PASS 15 cue ticks / F at red +50 ms / full HP / E ready");
                    break;
                case 12 when !counterMovie && testDrill == DuelDrill.Standard:
                    if (!pausedDuringCounter)
                    {
                        pausedDuringCounter = true;
                        pausedWindow = hero.Counter; pausedEnemy = boss.Clock;
                        Send(Key.Escape);
                        return;
                    }
                    if (pausedWindow != hero.Counter || pausedEnemy != boss.Clock)
                        throw new Exception("Pause advanced slow motion");
                    break;
                case 24:
                    if (Math.Abs(hero.Counter - .8f) > .0001f || View.Focus < .9f)
                        throw new Exception("Counter timer or camera out of sync");
                    TourShot("counter-slow");
                    break;
                case 30: Send(Key.E); break;
                case 36: TourShot("counter-wind"); break;
                case 40:
                    if (hero.Action != Move.Punch || !hero.ReturnHit || !hero.Connected ||
                        Math.Abs(hero.Age - .15f) > .0001f)
                        throw new Exception("Incorrect E contact frame");
                    TourShot("counter-bell");
                    break;
                case 42:
                    if (boss.Stance != before - 20 || boss.Life != boss.Health - damage || boss.Mark != 0 ||
                        boss.RecoilTier != (broken ? CounterTier.Break : marked ? CounterTier.Marked : CounterTier.Normal))
                        throw new Exception("Unexpected damage, mark, stance or counter tier");
                    TourShot("impact-" + name);
                    break;
                case 48: TourShot("recoil-" + name); break;
                case 54: TourShot("after-" + name); break;
                case 65 when broken:
                    if (!boss.CounterBroken || CounterPose.Reaction(boss).Kneel < .99f)
                        throw new Exception("Sword failed to ground");
                    TourShot("king-sword");
                    break;
                case 72 when broken: TourShot("king-down"); break;
                case 86 when !broken:
                case 110 when broken:
                    if (boss.Stance != before - 20 || boss.Life != boss.Health - damage || View.Focus > 0)
                        throw new Exception("Counter did not hit or camera did not reset");
                    GD.Print($"COUNTER PASS {name} / 20% / E at 500ms / 150ms punch / 100% / +2 ticks / HP -{damage} / stance {boss.Stance}");
                    if (!broken)
                    {
                        testDrill = marked ? DuelDrill.Break : DuelDrill.Marked;
                        guardFrames = counterFrame = 0;
                        Send(marked ? Key.Key3 : Key.Key2);
                        return;
                    }
                    checkingGuard = false;
                    if (counterMovie) { tourEnabled = false; Shutdown(); return; }
                    Send(Key.Key1);
                    if (Fight.Drill != DuelDrill.Standard || Fight.Player.Gifts.Count > 0 || Fight.SlowMotion.Active ||
                        Fight.Player.Counter > 0 || Fight.Stop > 0) throw new Exception("Duel restart leaked state");
                    Send(Key.Escape);
                    Select(Choice.Leave);
                    Select(Choice.Confirm);
                    return;
            }
            counterFrame++;
        }
        StepGame(1 / 60f, controls.Poll(boss?.Pos ?? Vector2.Zero));
    }
}
