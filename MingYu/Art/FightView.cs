using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static System.MathF;
using static Figure;

sealed class FightView
{
    readonly Node3D root=new(),market=new(),temple=new();
    readonly Arena street,yard;
    readonly Camera3D camera=new(){Projection=Camera3D.ProjectionType.Orthogonal,KeepAspect=Camera3D.KeepAspectEnum.Width,Size=27,Near=.1f,Far=100};
    readonly Figure hero;
    readonly BronzeBell bell;
    readonly Dictionary<Role,Costume> looks=new();
    readonly Dictionary<Mob,Figure> cast=new();
    readonly List<(Mob actor,Figure rig,float age)> bodies=new();
    const float Pitch=.785398f;
    Vector2 drift;
    float tremor;
    public float Scale=>1600/camera.Size;
    public Vector2 BellAt;
    public IReadOnlyList<Vector3> Lamps=>temple.Visible?yard.Lights:street.Lights;
    public FightView(Node3D parent){
        parent.AddChild(root);root.AddChild(market);root.AddChild(temple);
        street=new(market,false);yard=new(temple,true);
        foreach(Role k in Enum.GetValues<Role>())looks[k]=new(k);
        hero=new(root,looks[Role.Hero],Role.Hero);bell=new(root);
        root.AddChild(camera);camera.Current=true;
        camera.Rotation=new(-Pitch,0,0);
    }
    public void Clear()
    {
        foreach(var f in cast.Values)f.Root.QueueFree();
        foreach(var s in bodies)s.rig.Root.QueueFree();
        bodies.Clear();cast.Clear();tremor=0;
    }
    public Vector2 Project(Vector2 p,float h=0)=>new(800+(p.X-drift.X)*Scale,450+((p.Y-drift.Y)*Sin(Pitch)-h*Cos(Pitch))*Scale);
    public Vector2 Ground(Vector2 pixel)=>drift+new Vector2((pixel.X-800)/Scale,(pixel.Y-450)/Scale/Sin(Pitch));
    public void Shake(float amt)=>tremor=Max(tremor,amt);
    public void Draw(Battle b,float t,float dt,bool title,bool shake)
    {
        temple.Visible=b.Stage==5;market.Visible=!temple.Visible;
        tremor=Max(0,tremor-dt*1.26f);
        camera.Size=title?17.6f:27.8f;
        drift=title?new(-2.88f,-1.1f):new Vector2(0,-.48f);
        if(shake&&!title)drift+=new Vector2(Cos(t*253),Sin(t*184))*tremor;
        camera.Position=W(drift,24)+Vector3.Back*(24/Tan(Pitch));
        foreach(var e in b.Foes){
            if(!cast.TryGetValue(e,out var a)){
                a=new(root,looks[e.Kind],e.Kind);cast[e]=a;
            }
            float wind=e.Intent==Intent.Wind?Min(1,(1-e.Clock/e.Duration)*3):0;
            float push=e.Intent==Intent.Strike?1:e.Intent==Intent.Rest?Max(0,1-(e.Recover-e.Clock)*4):0;
            if(title)wind=.19f+.075f*Sin(t*1.85f);
            a.Pose(e.Pos,e.Face,e.Moving?e.Walk:t,e.Moving?1:0,push,wind,e.Intent==Intent.Broken?.66f:0,
                e.Air>0?Sin(e.Air/.39f*PI)*.67f:0,e.Shock*7);
            a.Frame.Scale=Vector3.One*looks[e.Kind].Size*Max(.04f,1-e.SpawnTime/.38f);
        }
        foreach(var e in cast.Keys.Where(k=>!k.Alive).ToArray()){
            bodies.Add((e,cast[e],0));cast.Remove(e);
        }
        for(int i=bodies.Count-1;i>=0;i--){
            var (e,rig,age)=bodies[i];age+=dt;
            if(age>.52f){rig.Root.QueueFree();bodies.RemoveAt(i);continue;}
            float k=age/.52f;
            var p=e.Pos+Battle.Dir(e.Kick,-e.Face)*(k*1.9f);
            rig.Pose(p,e.Face,t,0,0,0,-k*1.58f,Sin(k*PI)*1.15f,0);
            rig.Frame.Scale=Vector3.One*looks[e.Kind].Size*(1-Mathf.SmoothStep(.61f,1,k));bodies[i]=(e,rig,age);
        }
        PosePlayer(b.Player,t,title);
    }
    void PosePlayer(Fighter h,float t,bool title)
    {
        float p=h.Progress,arc=Sin(PI*p),lift=.84f+.046f*Sin(t*3),reach=1.23f,angle=.44f,tilt=.34f,push=0,raise=0;
        bool block=h.Action==Move.Guard;
        switch(h.Action)
        {
            case Move.Swing when h.Chain<2:
                angle=h.SweepAngle;reach=1.21f+arc*1.56f;lift=1.01f;tilt=arc*1.38f;push=arc;break;
            case Move.Charge:
                angle=-1.89f;lift=1.4f+h.Charge*1.83f;raise=h.Charge;tilt=1.3f;break;
            case Move.Heavy: case Move.Swing:
                float wind=h.Action==Move.Heavy?.22f:.26f;
                raise=1-Mathf.SmoothStep(.04f,wind,h.Age);
                lift=.64f+raise*2.38f;angle=.06f;reach=1.64f;push=1-raise;tilt=raise*1.4f;break;
            case Move.Pull:
                reach=1.05f+arc*(h.Pos.DistanceTo(h.Target)-1);tilt=1.45f;push=arc;angle=0;break;
            case Move.Ultimate: case Move.Punch:
                reach=.98f;tilt=0;angle=0;push=arc;lift=.64f;raise=Max(0,1-2.26f*p);break;
            case Move.Guard:
                reach=1.02f;tilt=-.43f;angle=0;lift=1.28f;break;
            case Move.Dash: push=.89f;angle=2.81f;break;
        }
        if(title){reach=1.75f;lift=1.19f;angle=.17f+.08f*Sin(t*1.4f);tilt=.85f;push=.32f;}
        Vector2 dir=h.Face.Rotated(angle);
        BellAt=h.Pos+dir*reach;
        var body=h.Action==Move.Swing&&h.Chain<2?h.Face.Rotated(angle*.41f):h.Face;
        hero.Pose(h.Pos,body,h.Stepping?h.Stride:t,h.Stepping?1:0,push,raise,0,0,h.Flash*4,block);
        bell.Place(hero.Hand,W(BellAt,lift),dir,tilt);
    }
}
