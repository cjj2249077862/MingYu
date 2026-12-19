using Godot;

// The three late rooms have different objectives, but share the combat
// simulation, warnings, door queue and the same exit drain as the first four.
sealed partial class Battle
{
    public LanternRite Lamps { get; private set; }
    public PuppetShow Play { get; private set; }
    public StairAssault Assault { get; private set; }
    public bool NightPractice => Training && Stage is Rooms.Fork or Rooms.Stairs;
    bool beatQueued;

    void StartRoom()
    {
        Lamps = null; Play = null; Assault = null;
        switch (Field.Site)
        {
            case Site.SpiritMarket:
                Lamps = new();
                OpenMarket();
                break;
            case Site.Playhouse:
                Play = new();
                CallActors(true);
                break;
            case Site.Stairway:
                Assault = new(groups);
                March(true);
                break;
            default:
                PlanWave(true);
                break;
        }
    }

    void ScheduleNext(float dt)
    {
        if (InExpedition) { ScheduleJourney(); return; }
        if (Assault != null) { AdvanceStairs(dt); return; }
        if (Doors.Count != 0) return;
        if (Lamps != null) { InviteGhosts(dt); return; }
        if (Wave >= groups.Length) return;
        if (Play != null)
        {
            if (Play.Master is { Alive: false }) Wave = groups.Length;
            else if (Foes.Count <= 3) CallActors(false);
            return;
        }
        if (Foes.Count <= 2) PlanWave(false);
    }

    void CallActors(bool first)
    {
        var group = groups[Wave];
        if (Field.Expanded && Field.Site == Site.Playhouse)
        {
            if (first)
            {
                // The opening tableau stays in the main hall where it reads on
                // entry. Later curtain calls emerge from the far galleries and
                // the pit via the distributed field posts.
                Vector2[] opening =
                [
                    new(0, -4.85f), new(-8f, -3.3f), new(8f, -3.3f), new(-10.4f, 3f), new(10.4f, 3f),
                    new(-6.4f, 7.4f), new(6.4f, 7.4f)
                ];
                for (int i = 0; i < group.Length; i++) Doors.Add((opening[i], group[i]));
            }
            else
                for (int i = 0; i < group.Length; i++)
                    Doors.Add((ExpandedGatePoint(i, Wave + 1, group.Length, group[i]), group[i]));
            SpawnIn = first ? .48f : 1.24f;
            ClearGates();
            return;
        }
        Vector2[] marks = first
            ? [new(0, -5.44f), new(-3.9f, -2.45f), new(3.9f, -2.45f), new(-7, -3.5f), new(7, -3.5f),
               new(-5.5f, 2.35f), new(5.5f, 2.35f)]
            : [new(0, -7.4f), new(-9, -6.7f), new(9, -6.7f), new(-10.4f, 2), new(10.4f, 2)];
        for (int i = 0; i < group.Length; i++) Doors.Add((marks[i], group[i]));
        SpawnIn = first ? .48f : 1.24f;
        ClearGates();
    }
}
