using Godot;
using System.Collections.Generic;
using static System.MathF;

sealed class LanternRite
{
    public const int Limit = 12;
    public const float Blast = 5.6f;
    public static readonly Vector2[] Shrines = [new(-10.4f, .64f), new(0, -4.42f), new(10.4f, .64f)];
    public readonly List<Mob> Sources = new();
    public int Broken, Calls;
    public float Delay = 2.54f;
}

sealed partial class Battle
{
    void OpenMarket()
    {
        int i = 0;
        foreach (var p in LanternRite.Shrines)
            Foes.Add(new(groups[0][i++], p, ++serial) { SpawnTime = 0 });
        foreach (var offset in new Vector2[] { new(-6.5f, -2), new(6.5f, -2), new(-8.5f, 4.3f), new(8.5f, 4.3f),
                     new(-2.56f, -4), new(2.56f, -4) })
            Doors.Add((offset, groups[0][i++]));
        SpawnIn = .5f;
    }

    // Resolve broken towers before removing corpses. A cast that lost its
    // source during the warning cannot complete on the following tick.
    void ResolveLamps()
    {
        foreach (var lamp in Foes)
        {
            if (!lamp.Lamp || lamp.Alive) continue;
            Lamps.Broken++;
            for (int j = Lamps.Sources.Count - 1; j >= 0; j--)
            {
                if (Lamps.Sources[j] != lamp) continue;
                Lamps.Sources.RemoveAt(j);
                Doors.RemoveAt(j);
            }
            SoundAt(Sound.Glass);
            Fx(Effect.LampBreak, lamp.Pos, LanternRite.Blast, .71f, 0x6fffe1);
            int group = --secondary;
            foreach (var e in Foes)
            {
                if (e.Lamp || !e.Alive || e.Pos.DistanceTo(lamp.Pos) > LanternRite.Blast) continue;
                Deal(e, 328, Dir(e.Pos - lamp.Pos, Vector2.Up) * 24, false, launch: 1.52f, strikeId: group);
            }
        }
    }

    void InviteGhosts(float dt)
    {
        if (Lamps.Broken == LanternRite.Shrines.Length) return;
        Dec(ref Lamps.Delay, dt);
        int room = LanternRite.Limit - (Foes.Count - (LanternRite.Shrines.Length - Lamps.Broken));
        if (Lamps.Delay > 0 || room <= 0) return;
        foreach (var lamp in Foes)
        {
            if (!lamp.Lamp || room <= 0) continue;
            Vector2 side = Vector2.FromAngle((Lamps.Calls + lamp.Id) * 2.4f);
            Doors.Add((lamp.Pos + side * 2.28f, Role.Blade));
            Lamps.Sources.Add(lamp);
            room--;
        }
        if (Doors.Count == 0) return;
        Lamps.Delay = 2.95f;
        Lamps.Calls++;
        SpawnIn = 1.03f;
        ClearGates();
    }
}
