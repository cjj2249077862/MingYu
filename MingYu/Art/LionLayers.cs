using Godot;
using System;
using System.Linq;
using static System.MathF;

// Moving while braced must not interrupt the upper body's action or move the
// weapon sockets. The four shorter cycles animate only the legs and tassets.
sealed class LionLayers
{
    readonly Skeleton3D skeleton;
    readonly int chest, silkL, silkR;
    readonly record struct Step(Animation Clip, int[] Tracks)
    {
        public Quaternion At(int joint, float phase, Quaternion rest)
        {
            int index = Tracks[joint];
            // Interpolated glTF rotations may be slightly shorter than one.
            // Godot checks both inputs again on a second, directional slerp.
            return index < 0 ? rest : Clip.RotationTrackInterpolate(index, phase*Clip.Length).Normalized();
        }
    }
    readonly Step forward, backward, left, right;
    readonly int[] lowerBody;
    float weight, heading;
    Vector2 direction;

    public LionLayers(Skeleton3D rig, AnimationPlayer player)
    {
        skeleton = rig;
        chest = rig.FindBone("Chest");
        silkL = rig.FindBone("Silk_L0"); silkR = rig.FindBone("Silk_R0");
        forward = Read(player.GetAnimation("March"));
        backward = Read(player.GetAnimation("MarchBack"));
        left = Read(player.GetAnimation("MarchLeft"));
        right = Read(player.GetAnimation("MarchRight"));
        lowerBody = Enumerable.Range(0,rig.GetBoneCount()).Where(i =>
            forward.Tracks[i] >= 0 || backward.Tracks[i] >= 0 || left.Tracks[i] >= 0 || right.Tracks[i] >= 0).ToArray();
    }

    Step Read(Animation clip)
    {
        var tracks = new int[skeleton.GetBoneCount()];
        Array.Fill(tracks, -1);
        for (int i=0; i<clip.GetTrackCount(); i++)
        {
            if (clip.TrackGetType(i) != Animation.TrackType.Rotation3D) continue;
            using var path = clip.TrackGetPath(i);
            if (path.GetSubNameCount() == 0) continue;
            string joint = path.GetSubName(0);
            if (!joint.StartsWith("Thigh_") && !joint.StartsWith("Shin_") && !joint.StartsWith("Boot_") &&
                !joint.StartsWith("Plate") && joint != "Tabard") continue;
            int index = skeleton.FindBone(joint);
            if (index >= 0) tracks[index] = i;
        }
        if (tracks.Count(index => index >= 0) < 6) throw new InvalidOperationException("Missing footwork channels");
        return new(clip,tracks);
    }

    public void Pose(Fighter h, Vector2 move, float dt, bool reset)
    {
        float yaw = h.Face.Angle();
        if (reset) { weight = 0; heading = yaw; direction = Vector2.Zero; }
        heading = Mathf.LerpAngle(heading, yaw, 1-Exp(-15*dt));
        float bend = Mathf.Clamp(Mathf.AngleDifference(heading,yaw),-1.14f,1.14f) * .65f;
        if (Abs(bend) > .001f)
        {
            // Defer the tails a little when aim changes, keeping the knot pinned.
            var up = skeleton.GetBoneGlobalPose(chest).Basis.Inverse() * Vector3.Up;
            var turn = new Quaternion(up.Normalized(),bend);
            skeleton.SetBonePoseRotation(silkL,(turn*skeleton.GetBonePoseRotation(silkL)).Normalized());
            skeleton.SetBonePoseRotation(silkR,(turn*skeleton.GetBonePoseRotation(silkR)).Normalized());
        }

        float mix = h.Action switch
        {
            Move.Guard => .84f, Move.Charge => .72f, Move.Swing when h.Chain < 2 => .42f,
            _ => 0
        };
        if (mix == 0) { weight = 0; return; }
        weight = Mathf.MoveToward(weight, h.Stepping ? 1 : 0, dt*10);
        if (weight == 0) return;
        var local = new Vector2(h.Face.Dot(move), h.Face.Cross(move));
        direction = direction == Vector2.Zero ? local : direction.Lerp(local,1-Exp(-21*dt));
        float f = Abs(direction.X), s = Abs(direction.Y);
        if (f+s < .001f) return;
        float side = s / (s+f);
        // The feet travel 1.37 game units per cycle. Stride accumulates
        // distance at the player's existing rate even in counter slow motion.
        float phase = h.Stride / (.23f * 1.37f) % 1;
        var march = direction.X >= 0 ? forward : backward;
        var cross = direction.Y >= 0 ? right : left;
        foreach (int joint in lowerBody)
        {
            var held = skeleton.GetBonePoseRotation(joint).Normalized();
            var step = march.At(joint,phase,held);
            var across = cross.At(joint,phase,held);
            var target = step.Slerp(across,side).Normalized();
            skeleton.SetBonePoseRotation(joint,held.Slerp(target,mix*weight).Normalized());
        }
    }
}
