using Godot;
using static System.MathF;

sealed partial class Battle
{
    // Secondary strikes never call Control, Freeze, Break, GiveEnergy or the
    // direct wave logic. Negative IDs keep their damage labels independent.
    int secondary;
    float accent;
    bool HoldArts => SlowMotion.Active || Player.Counter > 0 || Player.Action == Move.Guard && Player.Guard.Perfect ||
        Player.Action == Move.Punch && Player.ReturnHit;

    void ResetArts()
    {
        secondary = 0; accent = 0;
        songs.Clear(); LastChain = 0; ChainTime = 0;
        Orbit.Reset();
        Mountain.Reset();
    }

    void TickArts(float dt)
    {
        // The player's own dash and release still count if used instead of E.
        // Pending automatic hits wait until the parry sequence is finished.
        if (Player.Age == 0)
        {
            if (Player.Action == Move.Dash && Player.Arts[Art.Orbit] >= 4) Orbit.Rush = 2;
            if (Player.Action == Move.Heavy && Player.Full && Player.Arts[Art.Mountain] >= 4)
                DrawToSite();
        }
        if (HoldArts)
        {
            if (Orbit.Count > 0) Orbit.Place(Player.Pos, Player.Arts[Art.Orbit], 0);
            return;
        }
        Dec(ref accent, dt);
        ChainTime = Max(0, ChainTime - dt);
        if (songs.Count > 0) Sing(dt);
        if (Player.Arts[Art.Orbit] > 0) Revolve(dt);
        if (Player.Arts[Art.Mountain] > 0) Quakes(dt);
    }

    void Accent(Sound sound, float gap = .09f)
    {
        if (accent > 0) return;
        SoundAt(sound); accent = gap;
    }

    void SecondaryHit(Mob enemy, int damage, Vector2 from, int group, float strength)
    {
        Vector2 d = Dir(enemy.Pos - from, Dir(enemy.Pos - Player.Pos, Player.Face));
        // No permanent stun loop from orbiting bells. The last hit still
        // throws the defeated enemy out along the actual impact direction.
        Deal(enemy, damage, d * 1.12f, active: false, launch: strength, strikeId: group);
    }

    void BurstAt(Vector2 center, float radius, int damage, Effect kind, int tint, bool mark = false)
    {
        Fx(kind, center, radius, .44f, tint);
        int group = --secondary;
        foreach (var e in Foes)
        {
            if (!e.Alive || e.SpawnTime > 0 || e.Pos.DistanceTo(center) > radius + e.Radius * .32f) continue;
            SecondaryHit(e, damage, center, group, kind == Effect.Descent ? 1.54f : .84f);
            if (mark && e.Alive) e.Mark = 4;
        }
        HitPropsCircle(center, radius, damage);
    }
}
