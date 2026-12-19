using Godot;
using System;
using static System.MathF;

// Seconds sampled from 60 Hz actions. No animation event can change a mob's
// intent, time to hit, target, recovery or response to the player's input.
readonly record struct GuardPose(string Name, float Time, float Blend = .065f)
{
    public static GuardPose At(string clip, float frame, float fade = .065f) =>
        new(clip, Max(0,frame)/60f,fade);
}

readonly record struct GuardStrike(string Name, int Release, int Contact, int End)
{
    public static GuardStrike Read(Mob foe) => foe.Kind switch
    {
        Role.Blade => new("Cut",40,46,73),
        Role.Pike => new("Thrust",56,62,89),
        Role.Caster => new("Invoke",57,67,95),
        Role.Elite when foe.Attack == Strike.Follow => new("Follow",29,35,67),
        Role.Elite => new("Thrust",56,62,96),
        Role.Weaver => new("Cut",53,59,94),
        Role.King => RoyalMotion.StrikePose(foe),
        _ => throw new ArgumentOutOfRangeException(nameof(foe.Kind))
    };

    public GuardPose Sample(Mob foe)
    {
        int wind = foe.Guardable ? Release : Contact;
        float frame = foe.Intent switch
        {
            Intent.Wind => wind * Mathf.Clamp(1-foe.Clock / Max(.001f,foe.Duration),0,1),
            Intent.Strike => Mathf.Lerp(Release,Contact,1-foe.Clock/GuardState.Travel),
            Intent.Impact => Contact + 60*(.16f-(foe.Guardable ? GuardState.Travel : 0)-foe.Clock),
            _ => Contact + 60*(.16f-(foe.Guardable ? GuardState.Travel : 0)+foe.Recover-foe.Clock)
        };
        return GuardPose.At(Name,Mathf.Clamp(frame,0,End),foe.Intent == Intent.Wind ? .062f : 0);
    }
}

sealed class GuardMotion
{
    float previousLife, step;
    Vector2 previousAt;
    string injury, gait;
    double hurtAt;
    bool first;
    readonly StageMotion theater = new();

    public void Reset()
    {
        previousLife = 0;
        step = 0;
        injury = gait = null;
        first = true;
        theater.Reset();
    }

    public void Repel(Mob foe,double time)
    {
        // A linked attack can enter its next windup 60 ms after this hit.
        // Keep the direction of the swing that actually met the bell.
        injury = foe.Boss && foe.Attack is Strike.Follow or Strike.Verdict ? "Turned" : "Repelled";
        hurtAt = time;
    }

    static string Reaction(Mob foe)
    {
        if (foe.Light && foe.Stagger > .3f && foe.Launch == 0) return "Catch";
        if (foe.Kind == Role.Pike && foe.Stagger > .3f) return "Brace";
        if (foe.Launch == .52f) return foe.Face.Cross(foe.Kick) > 0 ? "SweepL" : "SweepR";
        if (foe.Recoil > 0 || foe.Launch is .89f or 1.17f or 1.72f) return "Shock";
        if (foe.Launch >= .72f) return "Crush";
        return "Struck";
    }

    public GuardPose Pose(Mob foe, double time, float scale, PuppetShow show)
    {
        Vector2 d = foe.Pos-previousAt;
        if (first) step = (foe.Id*.617f)%1;
        if (foe.Moving && !first && d.LengthSquared() is > .000001f and < 1.45f)
        {
            float f = foe.Face.Dot(d), s = foe.Face.Cross(d);
            gait = Abs(s) > Abs(f) ? (s > 0 ? "CrossR" : "CrossL") : f >= 0 ? "Advance" : "Retreat";
            step = (step + d.Length() / ((gait is "CrossR" or "CrossL" ? 1.15f : 1.46f)*scale)) % 1;
        }
        if ((foe.Life < previousLife || first && foe.Shock > 0) &&
            !(hurtAt == time && injury is ("Repelled" or "Turned")))
        {
            hurtAt = time;
            injury = Reaction(foe);
        }
        previousLife = foe.Life;
        previousAt = foe.Pos;
        first = false;
        if (foe.Boss && foe.Intent==Intent.Broken)
        {
            injury = null;
            return RoyalMotion.Broken(foe);
        }
        if (foe.Kind == Role.Weaver && theater.Read(foe,show,time) is GuardPose conducting)
            return conducting;
        if (foe.Recoil > 0 && foe.TimeToHit > .26f)
        {
            injury = null;
            float progress = 1-foe.Recoil/CounterImpact.Recoil;
            if (foe.Boss) return GuardPose.At(foe.RecoilTier==CounterTier.Marked ? "Marked" : "Counter",21*progress,0);
            return GuardPose.At(foe.RecoilTier==CounterTier.Marked ? "Shock" : "Brace",24*progress,0);
        }
        if (injury != null)
        {
            float age = (float)(time-hurtAt);
            float duration = injury switch
            {
                "Catch" => .47f, "Brace" => .5f, "Struck" => .19f, "Repelled" or "Turned" => .38f, _ => .28f
            };
            // Show the actual strike on the block frame, then flick the weapon
            // back. A linked second blow always gets its own anticipation.
            bool deflect = injury is "Repelled" or "Turned";
            if (age >= duration || (foe.Intent==Intent.Wind && age>=.119f)) injury = null;
            else if ((deflect && age > 0) || foe.Intent is Intent.Track or Intent.Rest)
            {
                if (deflect && foe.Boss)
                    return GuardPose.At(injury,23*age/duration,.021f);
                float span = injury is "SweepL" or "SweepR" ? 17 : 24;
                return GuardPose.At(injury,span*age/duration,deflect ? .029f : .022f);
            }
        }
        if (foe.Intent is Intent.Wind or Intent.Strike or Intent.Impact or Intent.Rest)
        {
            var strike = GuardStrike.Read(foe);
            var pose = strike.Sample(foe);
            if (foe.Intent != Intent.Rest || pose.Time < strike.End/60f) return pose;
        }
        if (foe.Boss) return RoyalMotion.Watch(foe,step,time);
        if (foe.Moving) return new(gait ?? "Advance",step*.6f,.097f);
        return new("Idle",(float)((time+.193*foe.Id)%1.6),.103f);
    }

    public static GuardPose Fallen(Mob foe,float age)
    {
        if (foe.Boss) return GuardPose.At("LastBow",Min(31,age*60),.044f);
        string clip = foe.Launch >= 1.65f ? ((foe.Id%3) switch { 0 => "Fold", 1 => "Spin", _ => "Topple" }) :
            foe.Launch is 1f or 1.32f ? "Fold" : foe.Launch == .52f ? "Spin" : "Topple";
        return GuardPose.At(clip,Min(31,age*60),.038f);
    }
}
