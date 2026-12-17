using Godot;
using static System.MathF;

// The gameplay simulation owns positions. The rig interpolates joints to match them.
sealed class Figure
{
    public readonly Node3D Root=new(), Frame=new(), Torso=new();
    public readonly MeshInstance3D Shadow;
    readonly Node3D[] limbs=new Node3D[10];
    readonly Node3D weapon,head;
    readonly Node3D[] cloth;
    readonly Role role;
    readonly float size;
    public Vector3 Hand {get; private set;}
    public static Vector3 W(Vector2 p,float h=0)=>new(p.X,h,p.Y);
    public Figure(Node3D parent,Costume c,Role kind)
    {
        role=kind;size=c.Size;
        parent.AddChild(Root);Root.AddChild(Frame); Frame.AddChild(Torso);
        Frame.Scale=Vector3.One*c.Size;
        Shapes.Attach(Torso,c.Chest);
        head=Shapes.Attach(Torso,c.Head,new(0,1.657f,0));
        Shadow=Shapes.Attach(Root,c.Shadow,new(.07f,.024f,.08f));Shadow.Scale=Frame.Scale;
        if(c.Weapon!=null) weapon=Shapes.Attach(Frame,c.Weapon);
        for(int i=0;i<2;i++){
            limbs[i*5]=Shapes.Attach(Frame,c.Thigh);limbs[i*5+1]=Shapes.Attach(Frame,c.Shin);
            limbs[i*5+2]=Shapes.Attach(Frame,c.Boot);limbs[i*5+3]=Shapes.Attach(Frame,c.Arm);
            limbs[i*5+4]=Shapes.Attach(Frame,c.Glove);
        }
        if(kind==Role.Hero){
            var m=new Shapes();m.Box(0,.5f,0,.14f,1,.032f,0xf02e1e);
            var band=m.Bake();cloth=new Node3D[10];
            for(int i=0;i<cloth.Length;i++)cloth[i]=Shapes.Attach(Frame,band);
        }
    }
    public static void Span(Node3D mesh, Vector3 a,Vector3 b,float width=1)
    {
        Vector3 y=b-a;if(y.LengthSquared()<.000001f)y=Vector3.Up*.003f;
        Vector3 x=(Abs(y.Normalized().Dot(Vector3.Back))<.94f?y.Cross(Vector3.Back):y.Cross(Vector3.Right)).Normalized();
        mesh.Transform=new Transform3D(new Basis(x*width,y,x.Cross(y).Normalized()*width),a);
    }
    public void Pose(Vector2 pos,Vector2 dir,float clock,float walk,float push,float raise,float down,float air,float stun,bool guard=false)
    {
        Root.Position=W(pos);
        Frame.Position=new(0,air+.044f*Abs(Sin(clock*11))*walk,0);
        float yaw=-Atan2(dir.Y,dir.X);
        Frame.Rotation=new(0,yaw,-down*.9f+stun*.18f);
        float lean=push*.2f-down*.25f+walk*.073f;
        Torso.Rotation=new(0,-.34f*push,-lean);
        Torso.Position=new(-lean,-.13f*push-.12f*down,0);
        head.Rotation=new(0,.23f*push,.7f*lean);
        float bounce=Sin(clock*2.4f)*.028f;
        for(int j=0;j<2;j++){
            int i=j*5;float side=2*j-1;
            float stride=Sin(clock*11)*side*walk;
            Vector3 foot=new(side*(.154f+.17f*push)+stride*.29f,Max(0,Cos(clock*11)*side)*.245f*walk,.204f*side);
            var hip=new Vector3(0,.868f-.12f*push,side*.153f);
            var knee=foot.Lerp(hip,.5f)+new Vector3(.112f+push*.122f+foot.Y*.62f,0,.049f*side);
            Span(limbs[i],hip,knee);Span(limbs[i+1],knee,foot+Vector3.Up*.118f);limbs[i+2].Position=foot;
            var shoulder=Torso.Transform*new Vector3(0,1.353f,.338f*side);
            float reach=j==1?push:push*.63f;
            Vector3 hand=shoulder+new Vector3(.26f+reach*.45f-.217f*stride,-.545f+.463f*reach+bounce,.055f*side);
            if(guard) hand=new(.52f,1.45f,side*.116f);
            else if(raise>0) hand=hand.Lerp(new Vector3(.21f,1.96f,.22f*side),raise);
            if(j==0&&role==Role.Hero&&!guard)hand.X-=push*.68f;
            var elbow=shoulder.Lerp(hand,.5f)+new Vector3(-.142f,-.093f,side*.11f);
            Span(limbs[i+3],shoulder,elbow);Span(limbs[i+4],elbow,hand);
            if(j==1){
                Hand=Frame.GlobalTransform*hand;
                if(weapon!=null){
                    float angle=role is Role.Pike or Role.Elite?1.07f+.55f*push-.43f*raise:.43f-1.29f*raise+1.31f*push;
                    weapon.Position=hand;weapon.Rotation=new Vector3(.12f,0,-angle);
                }
            }
        }
        if(cloth!=null)for(int j=0;j<2;j++){
            var start=Torso.Transform*new Vector3(-.19f,1.421f,j*.166f-.083f);
            for(int k=0;k<5;k++){
                var end=start+new Vector3(-.255f-j*.039f,.075f*Sin(clock*6-k*1.25f+j)-.09f+walk*.1f,.087f*(2*j-1)+.096f*Cos(clock*4-k));
                Span(cloth[j*5+k],start,end,1.37f-k*.143f);start=end;
            }
        }
    }
}

sealed class BronzeBell
{
    readonly Node3D bell;
    readonly Node3D[] links=new Node3D[10];
    public BronzeBell(Node3D parent)
    {
        var m=new Shapes();
        m.Tube(0,-.531f,0,.519f,.337f,.815f,0x634330,14);
        m.Tube(0,.275f,0,.34f,.169f,.156f,0x80563a,14);
        m.Tube(0,-.6f,0,.595f,.495f,.17f,0x3d2b2b,14);
        m.Tube(0,-.604f,0,.62f,.62f,.035f,0xffb135,14);
        m.Tube(0,-.31f,0,.495f,.462f,.114f,0xf0a12e,14);
        m.Tube(0,.102f,0,.409f,.389f,.102f,0xed9823,14);
        m.Tube(0,.41f,0,.167f,.16f,.078f,0xf7bd43,10);
        for(int i=0;i<8;i++){
            Vector3 Hook(float a)=>new(.14f*Cos(a),.584f+.14f*Sin(a),0);
            m.Rod(Hook(i*Tau/8),Hook((i+1)*Tau/8),.048f,.048f,0xc98933,5);
        }
        for(int i=0;i<3;i++)for(int j=0;j<6;j++){
            Vector3 Crack(int n)=>new Vector3((n%2-.5f)*.124f,.24f-.13f*n,.362f+n*.029f).Rotated(Vector3.Up,2.094f*i);
            m.Rod(Crack(j),Crack(j+1),.02f,.023f,0xffda54,4,1,1.28f);
        }
        bell=Shapes.Attach(parent,m.Bake());
        m=new();m.Tube(0,0,0,.047f,.047f,1,0x352734,5);m.Tube(0,.05f,0,.075f,.073f,.37f,0x9c652e,6);
        var link=m.Bake();
        for(int i=0;i<links.Length;i++)links[i]=Shapes.Attach(parent,link);
    }
    public void Place(Vector3 hand,Vector3 center,Vector2 dir,float tilt)
    {
        bell.Position=center;bell.Rotation=new(0,-Atan2(dir.Y,dir.X),tilt);
        var end=bell.Transform*new Vector3(0,.647f,0);
        float slack=.21f*Max(0,1.7f-hand.DistanceTo(end));
        Vector3 a=hand;
        for(int i=0;i<links.Length;i++){
            float t=(i+1f)/links.Length;var b=hand.Lerp(end,t)-Vector3.Up*(Sin(t*PI)*slack);
            Figure.Span(links[i],a,b);a=b;
        }
    }
}
