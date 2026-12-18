using System;
using Godot;

enum StageCue { Idle, Exchange, Sever }

sealed class PuppetShow
{
    public const float Radius = 2.43f;
    public readonly Mob[] Actors = new Mob[2];
    public readonly Vector2[] Marks = new Vector2[2];
    public readonly bool[] Threatened = new bool[2];
    public Mob Master, Partner;
    public StageCue Cue;
    public float Remaining, Duration, Recovery = .96f;
    public bool NextCut;
    public int Swaps, Cuts;
    public float Progress => Duration > 0 ? Math.Clamp(1 - Remaining / Duration, 0, 1) : 0;
    public bool Holds(Mob e) => Cue != StageCue.Idle && (e == Master || e == Partner);

    public void Release(int i)
    {
        if (Actors[i] != null) Actors[i].Bound = false;
        Actors[i] = null;
        Threatened[i] = false;
    }

    public void Finish(float delay)
    {
        if (Master != null) Master.Clock = Math.Max(Master.Clock, .52f);
        if (Partner != null) Partner.Clock = Math.Max(Partner.Clock, .52f);
        Partner = null;
        Cue = StageCue.Idle;
        Recovery = delay;
        Remaining = Duration = 0;
        Array.Clear(Threatened);
    }

    public void Begin(StageCue cue, float seconds)
    {
        Duration = Remaining = seconds;
        Cue = cue;
        NextCut = cue == StageCue.Exchange;
    }
}
