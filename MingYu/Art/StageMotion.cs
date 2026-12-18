using System;

// Wind up with the stage director. If the puppets are released early,
// abandon the gesture instead of playing a sever or swap that did not happen.
sealed class StageMotion
{
    StageCue cue;
    double last;
    int completed;

    public void Reset() => cue = StageCue.Idle;

    public GuardPose? Read(Mob foe,PuppetShow show,double time)
    {
        if (show?.Master != foe) { Reset(); return null; }
        if (show.Cue != StageCue.Idle)
        {
            cue = show.Cue;
            last = time;
            completed = show.Swaps + show.Cuts;
        }
        else if (show.Swaps + show.Cuts == completed || foe.Intent != Intent.Track || foe.Recoil > 0)
            Reset();
        if (cue == StageCue.Idle) return null;

        bool cross = cue == StageCue.Exchange;
        int contact = cross ? 59 : 76;
        float frame = show.Cue != StageCue.Idle
            ? contact*show.Progress
            : contact+Math.Max(0,(float)(time-last)*60-1);
        if (frame > (cross ? 86 : 104)) { Reset(); return null; }
        return GuardPose.At(cross ? "Exchange" : "Sever",frame);
    }
}
