using Godot;
using static System.MathF;

// Cosmetic flight only. The first few ticks stay in the hand so a held
// impact frame cannot fling the weapon before the body has started to move.
sealed class FallingWeapon
{
    float released, balance, spin, gravity;
    Vector3 center, velocity, axis;
    Basis blade;

    public bool Enabled { get; private set; }

    public void Arm(bool release)
    {
        Enabled = release;
        released = -1;
    }

    public void Draw(Mob mob,float age,Skeleton3D rig,int joint)
    {
        if (!Enabled || age < .08f) return;
        var frame = rig.GlobalTransform;
        if (released < 0)
        {
            released = age;
            var grip = frame * rig.GetBoneGlobalPose(joint);
            balance = mob.Kind switch { Role.Pike => .9f, Role.Caster => .26f, _ => .49f };
            blade = grip.Basis;
            center = grip.Origin + blade.Y*balance;
            float side = mob.Id%2==0 ? -1 : 1;
            var heading = Battle.Dir(mob.Kick,-mob.Face);
            velocity = Figure.W(heading.Rotated(side*.84f)*(mob.Light ? 6.18f : 4.32f),4.62f);
            spin = side * (7.7f+mob.Id%5*.71f);
            axis = new Vector3(.53f*side,.86f,1).Normalized();
            // Solve a parabola through the release point and the ground at
            // the end of the defeat animation, even on a late render frame.
            float span = Max(.03f,GuardCast.Lifetime-released);
            gravity = 2*(Max(.01f,center.Y)+velocity.Y*span)/(span*span);
        }
        float t = age-released;
        var at = center + velocity*t - Vector3.Up*(.5f*gravity*t*t);
        float size = 1-.976f*Mathf.SmoothStep(.318f,GuardCast.Lifetime,age);
        var turning = new Basis(axis,spin*t)*blade.Scaled(Vector3.One*size);
        var destination = new Transform3D(turning,at-turning.Y*balance);
        rig.SetBoneGlobalPose(joint,frame.AffineInverse()*destination);
    }
}
