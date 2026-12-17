using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

sealed partial class Battle
{
    public readonly Fighter Player=new();
    public readonly List<Mob> Foes=new();
    public readonly List<(Vector2 point,Role role)> Doors=new();
    public Action<Notice> Effects;
    public Action<Sound> Audio;
    public Action<float> Shake;
    public bool Cleared,Training;
    public int Stage,Wave,Kills;
    public bool Hard;
    public float Time,SpawnIn,Stop;
    public string Cause="";
    public int Waves=>groups.Length;
    public Mob Boss=>Foes.Find(e=>e.Boss);
    Role[][] groups;
    int serial;
    readonly Random rand;
    public Battle(int? seed=null)=>rand=seed.HasValue?new Random(seed.Value):new Random();
    public static Vector2 Bounds(Vector2 p)=>new(Mathf.Clamp(p.X,-10.67f,10.67f),Mathf.Clamp(p.Y,-6.27f,6.27f));
    public static Vector2 Dir(Vector2 v,Vector2 fallback)=>v.LengthSquared()>.001f?v.Normalized():fallback;
    static void Dec(ref float t,float dt)=>t=Max(0,t-dt);
    void Fx(Effect k,Vector2 p,float radius,float duration,int color,string text="",Vector2 end=default)=>
        Effects?.Invoke(new(k,p,end,radius,duration,color,text));
    void SoundAt(Sound sound)=>Audio?.Invoke(sound);
    void Freeze(float amount,float shake){
        Stop=Max(Stop,amount);Shake?.Invoke(shake);
    }
    public void Begin(int stage,bool hard=false,bool training=false)
    {
        Stage=stage;Wave=0;Hard=hard;Cleared=false;Training=training;
        Player.Enter(stage==5?new(-2.35f,3.18f):new(0,1.1f));
        if(training){ Player.Life=900;Player.Energy=4; }
        if(stage==5)Player.Face=new Vector2(.64f,-.77f);
        groups=Rooms.Groups(stage,hard);
        serial=0;spawnTimer=Stop=0;
        Foes.Clear();Doors.Clear();pulses.Clear();buffer=Move.Free;bufferTime=0;
        PlanWave(true);
    }
    float spawnTimer;
    void PlanWave(bool first)
    {
        int angle=rand.Next(6);
        var group=groups[Wave];
        for(int i=0;i<group.Length;i++){
            Vector2 p=Stage==5?new(1.53f,-1.54f):Rooms.Spawn(i,group.Length,angle,Player.Pos);
            if(Stage==1&&Wave==0) p=new((i-1)*2.1f,-2.5f-Abs(i-1));
            Doors.Add((p,group[i]));
        }
        SpawnIn=first?.43f:1.2f;
    }
    void Spawn()
    {
        foreach(var spawn in Doors){
            var p=spawn.point;
            if(p.DistanceTo(Player.Pos)<2.25f && Stage!=5)p=-p;
            var e=new Mob(spawn.role,p,++serial);
            e.Face=Dir(Player.Pos-p,Vector2.Down);Foes.Add(e);
            Fx(Effect.Ring,p,.86f,.32f,0xf6a342);
        }
        Wave++;Doors.Clear();
    }
    public void Step(float dt,Command cmd)
    {
        if(Player.Life<=0||Cleared)return;
        Capture(cmd);
        if(Stop>0){Dec(ref Stop,dt);return;}
        Time+=dt;
        if(Doors.Count>0){Dec(ref SpawnIn,dt);if(SpawnIn<=0)Spawn();}
        Control(dt,cmd);
        TickPulses(dt);
        foreach(var e in Foes)if(e.Alive)Think(e,dt);
        Separate();
        Foes.RemoveAll(e=>!e.Alive);
        if(Doors.Count==0 && Wave<groups.Length && Foes.Count<=2)PlanWave(false);
        if(Doors.Count==0 && Wave==groups.Length && Foes.Count==0){
            spawnTimer+=dt;
            if(spawnTimer>.58f)Cleared=true;
        }
    }
    void Separate()
    {
        for(int i=0;i<Foes.Count;i++){
            var e=Foes[i];if(!e.Alive)continue;
            for(int j=0;j<i;j++){
                var other=Foes[j];Vector2 n=e.Pos-other.Pos;
                float dist=e.Radius+other.Radius;
                if(n.LengthSquared()<dist*dist){
                    var part=Dir(n,Vector2.Right)*(dist-n.Length())*.42f;
                    e.Pos+=part;other.Pos=Bounds(other.Pos-part);
                }
            }
            Vector2 gap=e.Pos-Player.Pos;
            if(Player.Action!=Move.Dash && gap.Length()<e.Radius+.45f){
                var repel=Dir(gap,Vector2.Up)*(e.Radius+.45f-gap.Length());
                if(e.Tough)Player.Pos=Bounds(Player.Pos-repel);else e.Pos+=repel;
            }
            e.Pos=Bounds(e.Pos);
        }
    }
    void Hurt(Mob source,int damage,bool canGuard)
    {
        var h=Player;
        if(h.Invincible>0||h.Life<=0)return;
        Vector2 toward=Dir(source.Pos-h.Pos,h.Face);
        if(canGuard&&h.Action==Move.Guard&&h.Face.Dot(toward)>.33f){
            if(h.Perfect>0){
                h.Perfect=0;h.Counter=1.2f;h.GiveEnergy();h.Invincible=.18f;
                Fx(Effect.Defend,h.Pos+toward*.79f,2.4f,.37f,0xffcf59);
                Fx(Effect.Text,h.Pos,1,.85f,0xffdb79,"完美格挡");
                if(h.Has(Gift.Shatter)){source.Mark=4;if(!source.Tough)source.Stagger=.8f;}
                Break(source,30); SoundAt(Sound.Ding);Freeze(.092f,.16f);return;
            }
            float cost=h.Has(Gift.Iron)?15:25;
            if(h.Stamina>=cost){
                h.Stamina-=cost;h.EnergyRegen=.6f;damage=(int)Round(damage*.3f);
                Fx(Effect.Hit,h.Pos+toward*.4f,1,.23f,0x88d6ed);
                SoundAt(Sound.Guard);
            }else{
                h.Stun=.4f;h.Action=Move.Free;Fx(Effect.Text,h.Pos,1,.75f,0xff7952,"失衡");
            }
        }
        h.Life=Math.Max(0,h.Life-damage);h.Invincible=.48f;h.Flash=.28f;h.Combo=0;
        h.Pos=Bounds(h.Pos-toward*.23f);
        Cause=EnemyName(source.Kind);
        Fx(Effect.Damage,h.Pos,1,.57f,0xff613d,"−"+damage);
        SoundAt(Sound.Hurt);Shake?.Invoke(.14f);
        if(h.Life==0 && Training){h.Life=900;Fx(Effect.Text,h.Pos,1,1,0xffdb79,"练习 · 复原");}
    }
    public static string EnemyName(Role role)=>role switch {Role.Pike=>"枪卫",Role.Blade=>"刀鬼",Role.Caster=>"投符鬼",Role.Elite=>"巡街统领",_=>"无面天王"};
    void Break(Mob e,int amount){
        if(!e.Alive||!e.Boss||e.Intent==Intent.Broken)return;
        e.Stance=Max(0,e.Stance-amount);
        if(e.Stance>0)return;
        e.Intent=Intent.Broken;e.Clock=2.5f;e.Next=false;
        Fx(Effect.Text,e.Pos,1,1,0xffd354,"破势"); SoundAt(Sound.Crack);
    }
    void Deal(Mob e,int value,Vector2 force,bool active=true,bool gold=false)
    {
        if(!e.Alive)return;
        if(e.Intent==Intent.Broken)value=(int)Round(value*1.25f);
        e.Life=Max(0,e.Life-value);e.Shock=.126f;
        if(active){Player.ComboLeft=2.5f;Player.Best=Math.Max(Player.Best,++Player.Combo);}
        if(!e.Tough){
            e.Kick+=force*(e.Light?1:.32f);
            if(e.Light && force.Length()>1.8f){
                e.Stagger=.28f;if(force.Length()>9)e.Air=.39f;
                e.Intent=Intent.Track;e.Clock=.28f;
            }
        }
        Fx(Effect.Hit,e.Pos,gold?1.6f:.8f,.2f,gold?0xffbd29:0xffdd84);
        Fx(Effect.Damage,e.Pos+new Vector2(rand.NextSingle()*.44f-.22f,e.Boss?-1.45f:0),gold?1.25f:1,.63f,gold?0xffca48:0xfff4db,value.ToString());
        if(!e.Alive){Kills++;Fx(Effect.Smash,e.Pos,1.4f,.52f,0x392c49,"",Dir(force,e.Face));}
    }
}
