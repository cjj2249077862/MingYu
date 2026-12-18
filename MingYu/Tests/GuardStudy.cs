using System;
using Godot;
using static System.MathF;

// Fixed poses in the real scene. The inspection camera and disabled HUD are
// restricted to --qa-guardians. Live combat is covered by the regular tours.
public partial class Main
{
    int guardShot = -1;
    readonly record struct Frame(string Label, Role[] Actors, float Angle, float Pitch,
        Intent Intent = Intent.Track, float Remaining = 0, Strike Move = Strike.Slash,
        StageCue Cue = StageCue.Idle, bool Phase = false);
    static readonly Role[] Patrol = [Role.Blade,Role.Pike,Role.Caster];
    static readonly Frame[] Inspection =
    [
        new("watch",Patrol,108,15),
        new("watch-back",Patrol,-72,15),
        new("watch-above",Patrol,117,50),
        new("prepare",Patrol,121,43,Intent.Wind,.022f),
        new("contact",Patrol,115,50,Intent.Impact),
        new("knife",[Role.Blade],45,50,Intent.Strike,.035f),
        new("pike",[Role.Pike],16,46,Intent.Impact),
        new("cast",[Role.Caster],80,46,Intent.Wind,.27f),
        new("elite",[Role.Elite,Role.Weaver],107,15),
        new("elite-above",[Role.Elite,Role.Weaver],109,50),
        new("elite-back",[Role.Elite,Role.Weaver],-73,17),
        new("captain-ready",[Role.Elite],43,46,Intent.Wind,.017f,Strike.Thrust),
        new("captain-thrust",[Role.Elite],26,41,Intent.Impact,0,Strike.Thrust),
        new("captain-turn",[Role.Elite],79,50,Intent.Wind,.04f,Strike.Follow),
        new("captain-sweep",[Role.Elite],56,42,Intent.Impact,0,Strike.Follow),
        new("weaver-ready",[Role.Weaver],83,32,Intent.Wind,.07f),
        new("weaver-hit",[Role.Weaver],31,50,Intent.Impact),
        new("weaver-swap",[Role.Weaver],110,38,Remaining:.3f,Cue:StageCue.Exchange),
        new("weaver-lift",[Role.Weaver],97,29,Remaining:.18f,Cue:StageCue.Sever),
        new("weaver-cut",[Role.Weaver],127,46,Remaining:.008f,Cue:StageCue.Sever),
        new("king",[Role.King],101,14),
        new("king-back",[Role.King],-78,17),
        new("king-above",[Role.King],104,45),
        new("king-wrath",[Role.King],112,45,Phase:true),
        new("king-wind",[Role.King],118,45,Intent.Wind,.021f,Strike.Cleave),
        new("king-cleave",[Role.King],47,45,Intent.Impact,0,Strike.Cleave),
        new("king-return",[Role.King],76,45,Intent.Wind,.04f,Strike.Follow,Phase:true),
        new("king-quake",[Role.King],111,45,Intent.Wind,.144f,Strike.Quake),
        new("king-quake-floor",[Role.King],49,45,Intent.Impact,0,Strike.Quake),
        new("king-shatter",[Role.King],110,35,Intent.Broken,2.36f),
        new("king-kneel",[Role.King],136,31,Intent.Broken,2.17f),
        new("king-rise",[Role.King],110,45,Intent.Broken,.138f)
    ];

    void GuardStudy()
    {
        try
        {
            int index = guardShot/3;
            var view = Inspection[index];
            if (guardShot%3 == 0)
            {
                if (view.Actors[0]==Role.Weaver) Begin(Rooms.Fork,hard:true,fresh:true);
                else Begin(view.Actors[0] == Role.King ? Rooms.Finale : 1, fresh:true);
                Fight.Foes.Clear();
                Fight.Doors.Clear();
                Hud.Hide();
                Fight.Player.Pos = new(-30,-20);
                int count = view.Actors.Length;
                for (int j=0; j<count; j++)
                {
                    Role role = view.Actors[j];
                    var pos = new Vector2((j-(count-1)*.5f)*(count==2 ? 5.64f : 3.54f),0);
                    var mob = new Mob(role,pos,j+1) { SpawnTime=0, Intent=view.Intent, Duration=1,
                        Clock=view.Remaining, Face=Vector2.FromAngle(view.Angle*PI/180),
                        Attack=role switch
                        {
                            Role.Caster => Strike.Hex,
                            Role.Pike => Strike.Thrust,
                            _ => view.Move
                        }
                    };
                    if (mob.Intent==Intent.Impact) mob.Clock=.16f-(mob.Guardable ? GuardState.Travel : 0);
                    if (view.Phase) mob.Life=mob.Health*.5f;
                    if (view.Intent==Intent.Broken) mob.CounterBroken=true;
                    if (view.Cue!=StageCue.Idle)
                    {
                        Fight.Play.Master=mob;
                        Fight.Play.Begin(view.Cue,1);
                        Fight.Play.Remaining=view.Remaining;
                    }
                    Fight.Foes.Add(mob);
                }
                View.Draw(Fight,0,0,false,false);
                var camera=GetViewport().GetCamera3D();
                var center = new Vector3(0,1.7f,0);
                float pitch = view.Pitch*PI/180;
                camera.Size = count==1 ? 9.5f : 11.7f;
                if (count==2) { camera.Size=12.94f; center.Y=1.97f; }
                if (view.Actors[0]==Role.King)
                {
                    center.Y=2.93f;
                    camera.Size=view.Pitch<=20 ? 13.24f : 16.8f;
                    if (view.Move==Strike.Quake && view.Intent==Intent.Wind) center.Y=4.12f;
                    if (view.Intent==Intent.Impact) { center.X=1.34f; center.Y=1.98f; }
                    if (view.Intent==Intent.Broken) center.Y=1.99f;
                }
                if (view.Label is "pike" or "captain-thrust") center.X=1.1f;
                camera.LookAtFromPosition(center+new Vector3(0,Sin(pitch),Cos(pitch))*31,center,Vector3.Up);
            }
            if (guardShot%3 == 2) TourShot("guardians-"+view.Label);
            if (++guardShot==Inspection.Length*3)
            {
                GD.Print($"GUARDIANS STUDY PASS {Inspection.Length} views");
                Shutdown();
            }
        }
        catch (Exception e)
        {
            GD.PrintErr("GUARDIANS STUDY FAIL ",e);
            GetTree().Quit(1);
        }
    }
}
