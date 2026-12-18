using System;
using Godot;
using static System.MathF;

// Off-screen inspection only. Use the production meshes, shader, chain, rig and
// attack poses. Normal gameplay never changes its framing to these close-ups.
public partial class Main
{
    int lionShot = -1;
    static readonly (string label, float yaw, float pitch, Move action, float age, int phase)[] Studies =
    [
        ("front", 90, 11, Move.Free, 0, 0),
        ("side", 0, 11, Move.Free, 0, 0),
        ("back", -90, 11, Move.Free, 0, 0),
        ("idle", 69, 50, Move.Free, 0, 0),
        ("run", -12, 50, Move.Free, .235f, 1),
        ("guard", 22, 50, Move.Guard, .2f, 0),
        ("catch", -18, 50, Move.Guard, .2f, 1),
        ("sweep", -28, 50, Move.Swing, .18f, 0),
        ("backhand", -28, 50, Move.Swing, .159f, 1),
        ("overhead", -15, 50, Move.Swing, .128f, 2),
        ("wind", -20, 50, Move.Charge, .45f, 0),
        ("charged", 31, 50, Move.Charge, .76f, 0),
        ("smash", -15, 50, Move.Heavy, Fighter.HeavyTime, 0),
        ("pull", -21, 50, Move.Pull, Fighter.PullTime, 0),
        ("load", 21, 50, Move.Punch, .083f, 1),
        ("punch", 21, 50, Move.Punch, Fighter.PunchTime, 0),
        ("counter", 12, 50, Move.Punch, CounterImpact.Contact, 1),
        ("toll", -20, 50, Move.Ultimate, Fighter.UltimateTime, 0),
        ("dash", 4, 50, Move.Dash, .063f, 0)
    ];

    void LionStudy()
    {
        try
        {
            if (lionShot == 0)
            {
                Begin(1, fresh: true);
                Fight.Foes.Clear(); Fight.Doors.Clear();
                Hud.Hide();
            }
            int i = lionShot/3;
            if (lionShot % 3 == 2) TourShot("lion-" + Studies[i].label);
            if (lionShot % 3 == 0)
            {
                var (_, yaw, pitch, action, age, phase) = Studies[i];
                var h = Fight.Player;
                View.Clear();
                h.Enter(Vector2.Zero);
                h.Face = h.Locked = Vector2.FromAngle(yaw * PI / 180);
                h.Action = action; h.Age = age;
                h.Target = h.Face * 3.1f;
                h.Length = action switch
                {
                    Move.Swing => phase == 2 ? .52f : .36f, Move.Heavy => .54f,
                    Move.Pull => .31f, Move.Punch => .42f, Move.Ultimate => .62f, Move.Dash => .178f, _ => 0
                };
                if (action == Move.Swing) h.Chain = phase;
                if (action == Move.Charge) h.Charge = Min(age, Fighter.ChargeTime);
                if (action == Move.Heavy) h.Charge = Fighter.ChargeTime;
                if (action == Move.Punch) h.ReturnHit = phase == 1;
                if (action == Move.Guard && phase == 1) h.Counter = Fighter.CounterWindow;
                if (action == Move.Free && phase == 1)
                {
                    for (int f=0; f<14; f++)
                    {
                        Fight.Step(1/60f, new(h.Face,h.Pos+h.Face));
                        View.Draw(Fight, f/60f, 1/60f, false, false);
                    }
                }
                View.Draw(Fight, 0, 0, false, false);
                var camera = GetViewport().GetCamera3D();
                Vector3 center = Figure.W(h.Pos,1.44f);
                float a = pitch * PI / 180;
                camera.Size = pitch < 30 ? 7.7f : 8.6f;
                camera.LookAtFromPosition(center + new Vector3(0, Sin(a), Cos(a))*31, center, Vector3.Up);
                GD.Print($"LION {Studies[i].label} hand spark {View.FistPixel} bell {View.BellCenter}");
            }
            if (++lionShot == Studies.Length*3)
            {
                GD.Print("LION STUDY PASS");
                Shutdown();
            }
        }
        catch (Exception e)
        {
            GD.PrintErr("LION STUDY FAIL ",e);
            GetTree().Quit(1);
        }
    }
}
