using Godot;
using System.Linq;

sealed partial class Battle
{
    public Art Trial { get; private set; }
    public bool InTrial => Trial != Art.None;
    public void ArrangeTrial(Art art, int rank)
    {
        if (!Crowd || Player.Arts.Active || art == Art.None || rank is < 1 or > Disciplines.Limit) return;
        Trial = art;
        for (int i = 0; i < rank; i++) Player.Arts.Learn(art);

        // Identical openings for all builds. A close pack and two staggered
        // rows behind it let the player see how far a single attack carries.
        Doors.Clear();
        foreach (var d in new Vector2[] { new(2.8f, -1.17f), new(2.68f, 0), new(2.8f, 1.17f),
            new(5.19f, .61f), new(8.16f, -1.65f), new(9.89f, 0) })
            Doors.Add((Player.Pos + d.Rotated(-.31f), Role.Blade));
        Doors.Add((Player.Pos + new Vector2(4.91f, -1.36f).Rotated(-.31f), Role.Pike));
        Doors.Add((Player.Pos + new Vector2(7.36f, .79f).Rotated(-.31f), Role.Pike));
        Doors.Add((Player.Pos + new Vector2(5.76f, 2.47f).Rotated(-.31f), Role.Elite));
        var siege = Rooms.Groups(Rooms.Siege, false);
        groups = [Doors.Select(s => s.role).ToArray(), siege[1], siege[2], siege[3]];
        Player.Face = Vector2.FromAngle(-.31f);
    }
}
