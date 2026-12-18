using Godot;
using System.Linq;

enum CrowdDrill { Waves, Melee, Gather, Toll, Compact }

// T and 4 compare the same four formations on two different floors.
// The three short drills retain their original marks, camera and timing.
sealed partial class Battle
{
    public bool Crowd => Training && Stage == Rooms.Siege && Trial == Art.None;
    public CrowdDrill Formation { get; private set; }
    public void ArrangeCrowd(CrowdDrill drill)
    {
        if (!Crowd || drill == CrowdDrill.Waves) return;
        Formation = drill;
        Doors.Clear();
        Field = Battlefield.Small;
        Camera.Reset(Field);
        if (drill == CrowdDrill.Compact)
        {
            PlanWave(true);
            return;
        }
        Vector2 forward = Vector2.FromAngle(-.45f);
        Vector2 side = forward.Rotated(Mathf.Pi / 2);
        void Add(Vector2 offset, Role kind = Role.Blade) => Doors.Add((Player.Pos + offset, kind));
        switch (drill)
        {
            case CrowdDrill.Melee:
                for (int i = -1; i <= 1; i++) Add(forward * (3.14f - .22f * i * i) + side * (i * 1.16f));
                break;
            case CrowdDrill.Gather:
                for (int i = 0; i < 6; i++)
                    Add(forward * 2.06f + forward.Rotated((i - 2.5f) * .69f) * 2.54f);
                Add(new(3.82f, .91f), Role.Pike);
                break;
            case CrowdDrill.Toll:
                for (int i = 0; i < 12; i++)
                {
                    var dir = Vector2.FromAngle(i * Mathf.Tau / 12 + .16f);
                    Add(new Vector2(dir.X * 5.82f, dir.Y * 4.35f) * (i % 2 == 0 ? .86f : 1.06f));
                }
                break;
        }
        groups = [Doors.Select(spawn => spawn.role).ToArray()];
    }
}
