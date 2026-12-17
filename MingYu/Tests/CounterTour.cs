using Godot;
using System;

// One simulation tick per render. The optional movie follows the same input
// sequence without the pause test. The duel starts with normal B-menu state.
public partial class Main
{
    bool checkingGuard, counterMovie, pausedDuringCounter;
    int guardFrames, counterFrame;
    float pausedWindow, pausedEnemy;

    void CheckCounter()
    {
        var boss = Fight.Boss;
        var hero = Fight.Player;
        var clock = Fight.SlowMotion;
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
        if (hero.Guard.Result == GuardResult.Perfect && Fight.Stop <= 0)
        {
            if (counterFrame <= 42 && clock.Rate != CounterTime.SlowRate)
                throw new Exception("Slow motion released before the bell");
            if (counterFrame > 42 && clock.Active) throw new Exception("Slow motion persisted after contact");
            switch (counterFrame)
            {
                case 0:
                    if (guardFrames != 15 || hero.Counter <= 0 || boss.Stance != 70)
                        throw new Exception("Unexpected guard timing or reward");
                    TourShot("guard-success");
                    GD.Print("GUARD PASS 15 cue ticks / F at red +50 ms / full HP / E ready");
                    break;
                case 12 when !counterMovie:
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
                case 38: TourShot("counter-wind"); break;
                case 43:
                    if (hero.Action != Move.Punch || !hero.ReturnHit || !hero.Connected ||
                        Math.Abs(hero.Age - Fighter.PunchTime) > .0001f)
                        throw new Exception("Incorrect E contact frame");
                    break;
                case 45: TourShot("counter-bell"); break;
                case 54: TourShot("counter-hit"); break;
                case 78:
                    if (boss.Stance != 50 || boss.Life != boss.Health - 120 || View.Focus > 0)
                        throw new Exception("Counter did not hit or camera did not reset");
                    GD.Print("COUNTER PASS F / world 20% / E at 500ms / 200ms punch / world 100% / stance 50");
                    checkingGuard = false;
                    if (counterMovie) { Shutdown(); return; }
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
