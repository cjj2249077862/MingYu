using Godot;
using static System.MathF;

// Continuous rolled strips. The knot follows the torso, while the free ends
// trail in the facing frame so they fan out as the torso twists into a hit.
sealed class SilkTails
{
    readonly ImmediateMesh mesh = new();
    const int Steps = 15;
    public SilkTails(Node3D parent)
    {
        Shapes.Attach(parent, mesh);
    }

    public void Pose(Transform3D torso, Vector2 facing, float clock, float walk, float drive, AttackPose attack)
    {
        mesh.ClearSurfaces();
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,StreetLight.Paint);
        mesh.SurfaceSetUV(new(-(int)Shapes.Surface.Silk,0));
        for (int s=-1;s<=1;s+=2)
        {
            var knot=torso*new Vector3(-.297f,1.458f,.062f*s);
            float length=1.86f-.135f*s+.14f*walk+.22f*drive+.21f*attack.Push;
            float lift=walk*.32f+.56f*drive+.43f*attack.Jump+.24f*attack.Brace;
            Vector3 At(float t)
            {
                float ripple=Sin(4.85f*clock-8.23f*t+.4f*s);
                float curl=Sin(3.47f*clock-6.35f*t+1.11f*s);
                return knot + new Vector3(-length*t,
                    t*(lift-.225f-s*.173f+.17f*ripple) + .146f*Sin(PI*t),
                    t*(.458f*s+.215f*curl-.451f*attack.Whip));
            }
            Vector3 Edge(float t,int edge)
            {
                float angle=-.91f*facing.X+.57f*Cos(4*clock-8*t+.51f*s);
                float width=.124f+.034f*Sin(PI*t)-.092f*Pow(t,5);
                float split=edge==0 ? 0 : edge*.044f*Pow(t,4)*s;
                return At(t+split) + new Vector3(0,width*edge*Sin(angle),width*edge*Cos(angle))
                    + (edge == 0 ? new Vector3(0,.039f,-.013f) : Vector3.Zero);
            }
            for(int i=0;i<Steps;i++)
            for(int j=-1;j<=0;j++)
            {
                float t=i/(float)Steps, u=(i+1)/(float)Steps;
                var a=Edge(t,j); var b=Edge(t,j+1);
                var c=Edge(u,j+1); var d=Edge(u,j);
                var n=(b-a).Cross(d-a).Normalized();
                var red=Shapes.C(j==0 ? 0xfb2b14 : 0xa91913, .93f+.1f*Sin(i*.63f+clock*4));
                mesh.SurfaceSetNormal(n);
                mesh.SurfaceSetColor(red);
                mesh.SurfaceAddVertex(a); mesh.SurfaceAddVertex(b); mesh.SurfaceAddVertex(c);
                mesh.SurfaceAddVertex(c); mesh.SurfaceAddVertex(d); mesh.SurfaceAddVertex(a);
            }
        }
        mesh.SurfaceEnd();
    }
}
