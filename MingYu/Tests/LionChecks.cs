using Godot;
using System;
using System.Linq;

// Run the actual exported skin through Godot, without a renderer or player profile.
static class LionChecks
{
    static void CheckFootwork(LionRig actor, Skeleton3D bones, Action<bool,string> expect)
    {
        // Reproduce diagonal input throughout the cycle, including the
        // near-parallel rotation keys for which Godot uses a linear blend.
        var h = new Fighter { Face = Vector2.Right, Action = Move.Guard };
        var idle = new Vector3[72];
        actor.Reset();
        for (int i=0;i<idle.Length;i++)
        {
            actor.Pose(h,i/60f,false,0,0);
            idle[i] = actor.Hand;
        }
        actor.Reset();
        bool grip = true, unit = true;
        int knee = bones.FindBone("Shin_R");
        Vector3 start = default;
        float span = 0;
        h.Stepping = true;
        for (int i=0;i<420;i++)
        {
            float t = i/60f;
            h.Age = t;
            float speed = 2.36f;
            if (i >= 72 && i < 144)
            {
                h.Action = Move.Charge;
                h.Age = (i-72)/60f;
                h.Charge = Math.Min(Fighter.ChargeTime,h.Age);
            }
            if (i >= 144)
            {
                h.Action = Move.Swing;
                h.Age = ((i-144)%22)/60f;
                h.Chain = (i-144)/22%2;
                h.Length = .36f;
                h.Face = Vector2.FromAngle(t*4.13f);
                speed = 3.88f;
            }
            h.Stride += speed*.23f/60;
            h.Pos += Vector2.FromAngle(.57f+t*2.62f)*(speed/60);
            actor.Pose(h,t,false,0,0);
            if (i < idle.Length)
            {
                grip &= (actor.Hand-Figure.W(h.Pos)).DistanceTo(idle[i]) < .0001f;
                var ankle = bones.GetBoneGlobalPose(bones.FindBone("Boot_R")).Origin;
                if (i == 0) start = ankle;
                span = Math.Max(span,start.DistanceTo(ankle));
            }
            unit &= bones.GetBonePoseRotation(knee).IsNormalized() && actor.Hand.IsFinite();
        }
        expect(grip && span > .15f,"moving guard steps without displacing the suspension hand");
        expect(unit,"diagonal footwork keeps valid rotations while guarding, winding and sweeping");
    }

    public static void Run(Node parent, Action<bool, string> expect)
    {
        var mount = new Node3D();
        parent.AddChild(mount);
        try
        {
            var actor = new LionRig(mount);
            var bones = mount.FindChildren("*","Skeleton3D",true,false).OfType<Skeleton3D>().Single();
            var player = mount.FindChildren("*","AnimationPlayer",true,false).OfType<AnimationPlayer>().Single();
            string[] joints = ["Root","Hips","Head","Grip_L","Grip_R","Pauldron_R","Plate07","Silk_L5","Silk_R5"];
            expect(bones.GetBoneCount() == 45 && joints.All(n => bones.FindBone(n) >= 0),
                "bronze lion skeleton, grip sockets, plates and both tails");
            var skins = mount.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
                .Where(mesh => mesh.Skin != null).ToArray();
            expect(skins.Length == 7 && skins.All(mesh => mesh.MaterialOverride == StreetLight.Paint),
                "seven skinned bronze lion parts use the street lighting");
            string[] names = ["Idle","Ready","Run","Retreat","StepLeft","StepRight","March","MarchBack","MarchLeft","MarchRight","Dash","Stagger",
                "Guard","Deflect","SweepOut","SweepBack","Finisher","Charge","FullCharge","Heavy",
                "Pull","Punch","Counter","Toll"];
            expect(names.All(key => player.HasAnimation(key) && player.GetAnimation(key).GetTrackCount() >= 6),
                "all twenty-four animation clips present in game");
            expect(player.CallbackModeProcess == AnimationMixer.AnimationCallbackModeProcess.Manual,
                "no autoplay clock during hit stop or pause");
            var h = new Fighter { Face = Vector2.Right };
            actor.Pose(h,0,false,0,0);
            Vector3 rest = actor.Fist;
            expect(rest is { X: > .19f and < .7f, Y: > 1.48f and < 1.77f, Z: > .57f and < 1.1f },
                $"golden fist on right at rest {rest}");
            h.Face = Vector2.Down;
            actor.Pose(h,0,false,0,0);
            expect(actor.Fist.IsEqualApprox(new(-rest.Z,rest.Y,rest.X)),
                "local grip turns with aim");
            h.Face = Vector2.Right;
            h.Action = Move.Punch; h.ReturnHit = true; h.Length = .42f;
            h.Age = .083f;
            actor.Pose(h,.2f,false,0,0);
            actor.Pose(h,.27f,false,0,0);
            Vector3 loaded = actor.Fist;
            h.Age = CounterImpact.Contact;
            actor.Pose(h,.34f,false,0,0);
            Vector3 hit = actor.Fist, hook = actor.Hand;
            float gap = new Vector3(.87f,1.25f,0).DistanceTo(hit);
            expect(loaded.X + .51f < hit.X && gap is > .37f and < .65f && hook.Y > hit.Y + .31f,
                $"counter reaches bell with right fist, left keeps chain ({loaded} to {hit}, gap {gap:F3})");
            for (int i=0;i<12;i++) actor.Pose(h,.34f,false,0,0);
            expect(hit.IsEqualApprox(actor.Fist) && hook.IsEqualApprox(actor.Hand),
                "repeated frames preserve both contacts through hit stop");
            actor.Reset();
            h.Action = Move.Heavy; h.Age = Fighter.HeavyTime; h.Charge = Fighter.ChargeTime;
            h.Length = .54f;
            actor.Pose(h,.77f,false,0,0);
            var contact = actor.Fist;
            expect(Math.Abs(player.CurrentAnimationPosition - 13/60.0) < .0001 &&
                contact.X > 1.13f && contact.Y < 1.5f, $"slam is on the contact key at 220 ms {contact}");
            actor.Reset();
            h.Action = Move.Free; h.Age = 0; h.Length = 0;
            actor.Pose(h,0,false,0,0);
            expect(actor.Fist.IsEqualApprox(rest) && actor.Hand.IsEqualApprox(rest),
                "room reset clears blends and old chain hand");
            h.Stepping = true;
            bool walk = LionClip.Sample(h,0,Vector2.Right,0,false).Name == "Run" &&
                        LionClip.Sample(h,0,Vector2.Left,0,false).Name == "Retreat" &&
                        LionClip.Sample(h,0,Vector2.Up,0,false).Name == "StepLeft" &&
                        LionClip.Sample(h,0,Vector2.Down,0,false).Name == "StepRight";
            expect(walk, "strafe and retreat independent of aim");
            CheckFootwork(actor,bones,expect);
        }
        finally { mount.Free(); }
    }
}
