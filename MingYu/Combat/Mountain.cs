using Godot;
using static System.MathF;

sealed class MountainState
{
    public const float Aftershock = .29f, Landing = .64f;
    public Vector2 Site;
    public float Age;
    public int Rank;

    public void Reset() { Rank = 0; Age = 0; Site = Vector2.Zero; }
    public static float Radius(int rank) => rank >= 3 ? 5 : rank >= 1 ? 2.98f : 2.02f;
    public static float Scale(Fighter h)
    {
        int rank = h.Arts[Art.Mountain];
        if (rank == 0 || h.Action is not (Move.Heavy or Move.Charge)) return 1;
        float glow = Mathf.SmoothStep(.12f, 1, h.ChargePower);
        float decay = h.Action == Move.Heavy ? 1 - Mathf.SmoothStep(.275f, h.Length, h.Age) : 1;
        return 1 + (rank >= 3 ? 1.24f : .59f) * glow * decay;
    }
}

sealed partial class Battle
{
    public readonly MountainState Mountain = new();
    void DrawToSite()
    {
        var at = Player.Pos + Player.Locked * 1.64f;
        Fx(Effect.Vortex, at, 6.48f, Fighter.HeavyTime, 0xff995b);
        foreach (var e in Foes)
        {
            if (!e.Alive || !e.Light || e.SpawnTime > 0 || e.Pos.DistanceTo(at) > 6.48f) continue;
            e.Kick = (at - e.Pos) * 4.58f;
        }
    }
    void Quakes(float dt)
    {
        var m = Mountain;
        if (m.Rank == 0) return;
        float previous = m.Age;
        m.Age += dt;
        if (previous < MountainState.Aftershock && m.Age >= MountainState.Aftershock)
        {
            BurstAt(m.Site, MountainState.Radius(m.Rank) + 1.02f, 174, Effect.Quake, 0xff9041);
            SoundAt(Sound.Rumble);
        }
        if (m.Rank == 5 && previous < MountainState.Landing && m.Age >= MountainState.Landing)
        {
            BurstAt(m.Site, 6.54f, 326, Effect.Descent, 0xffbb64);
            SoundAt(Sound.Descent);
        }
        if (m.Age >= MountainState.Landing + .23f) m.Reset();
    }
}
