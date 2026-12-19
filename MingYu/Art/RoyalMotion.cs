using Godot;
using System;
using static System.MathF;

// The twelve articulated sections are part of the Blender rig. A separate
// rotor keeps continuous phase across clip changes and stops with the fight.
sealed class RoyalMotion
{
    readonly Skeleton3D rig;
    readonly int rotor;
    readonly Quaternion rest;
    double previous;
    float spin, heat;

    public RoyalMotion(Skeleton3D bones)
    {
        rig = bones;
        rotor = rig.FindBone("Rotor");
        if (rotor<0) throw new InvalidOperationException("King has no wheel");
        rest = rig.GetBoneRest(rotor).Basis.GetRotationQuaternion().Normalized();
    }

    public void Reset()
    {
        previous = -1;
        heat = spin = 0;
    }

    public static GuardStrike StrikePose(Mob foe)
    {
        // Place is the origin captured on windup. A hit or a moving camera
        // cannot replace a clip halfway through its anticipation.
        bool low = foe.Place.Y < -3.7f;
        return foe.Attack switch
        {
            Strike.Rush => new("Rush",42,48,96),
            Strike.Verdict => new("Verdict",54,60,126),
            Strike.Rain => new("Rain",92,92,180),
            Strike.Quake => new(low ? "LowQuake" : "Quake",77,84,143),
            Strike.Follow => new("Follow",29,35,84),
            _ when foe.Next => new(low ? "LowDouble" : "Double",60,66,111),
            _ => new(low ? "LowCleave" : "Cleave",60,66,111)
        };
    }

    public static GuardPose Watch(Mob foe, float step, double now)
    {
        bool wrath = foe.Life <= foe.Health*.5f;
        if (foe.Moving) return new(wrath ? "Pursue" : "Advance",step*.8f,.14f);
        return new(wrath ? "Wrath" : "Idle",(float)(now%2.4),.16f);
    }

    public static GuardPose Broken(Mob foe)
    {
        float age = CounterImpact.BrokenTime-foe.Clock;
        if (age < CounterImpact.Fall)
            return GuardPose.At(foe.CounterBroken ? "Break" : "Buckle",18*age/CounterImpact.Fall,
                foe.CounterBroken ? 0 : .042f);
        const float recover = 19/60f;
        if (foe.Clock <= recover) return new("Rise",recover-foe.Clock,.031f);
        return new("Kneel",(age-CounterImpact.Fall)%1f,0);
    }

    public void Advance(Mob foe,double now,CounterPose reaction)
    {
        float dt = previous<0 ? 0 : Max(0,(float)(now-previous));
        float target = foe.Life <= foe.Health*.5f ? 1 : 0;
        heat = previous<0 ? target : Mathf.MoveToward(heat,target,dt*2.6f);
        previous = now;
        bool storm = foe.Intent == Intent.Wind && foe.Attack == Strike.Rain;
        float rate = foe.Intent==Intent.Broken ? .036f : (.176f+.473f*heat) * (storm ? 2.4f : 1f);
        if (!foe.Alive) rate = 2;
        spin = (spin+rate*dt)%Tau;
        rig.SetBonePoseRotation(rotor,(rest*new Quaternion(Vector3.Up,spin)).Normalized());
        float radius = 1+.124f*heat+.086f*reaction.Fracture+.046f*reaction.Recoil + (storm ? .07f : 0f);
        rig.SetBonePoseScale(rotor,Vector3.One*radius);
        StreetLight.Crown(heat);
    }
}
