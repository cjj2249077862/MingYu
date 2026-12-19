using Godot;

public partial class Main
{
    // Start inside the real AI's attack range. Use normal inputs throughout
    // the swing, including misses, hit stop and both links of the triple.
    static readonly (Role role, Strike last, Vector2 offset, bool sidestep)[] ImpactScenes =
    [
        (Role.Blade, Strike.Slash, new(-.83f, 1.08f), false),
        (Role.Pike, Strike.Thrust, new(2.92f, .62f), true),
        (Role.Caster, Strike.Hex, new(-4.6f, 1.24f), true),
        (Role.Elite, Strike.Follow, new(-3.1f, .8f), false),
        (Role.Weaver, Strike.Slash, new(1.56f, 1.9f), false),
        (Role.King, Strike.Quake, new(-1.8f, 3.2f), false),
        (Role.King, Strike.Verdict, new(-2.2f, 3.05f), false)
    ];
    int impactScene = -1, impactFrame;
    bool sawLast;

    void ImpactPreview()
    {
        var (role, last, offset, sidestep) = ImpactScenes[impactScene];
        if (impactFrame++ == 0)
        {
            Begin(Rooms.Finale, practice: true, fresh: true);
            Fight.Doors.Clear();
            Fight.Wave = Fight.Waves;
            Fight.Foes.Clear();
            var enemy = new Mob(role, new Vector2(0, .64f) - offset * .5f, 7) { SpawnTime = 0 };
            if (last == Strike.Quake) enemy.Sequence = 1;
            if (last == Strike.Verdict)
            {
                Fight.AwakenKing(enemy);
                enemy.Life = enemy.Health * .5f;
                enemy.Mind.PhaseRainDone = true;
            }
            Fight.Foes.Add(enemy);
            Fight.Player.Pos = enemy.Pos + offset;
            Fight.Player.Face = -offset.Normalized();
            RoomIntro = 0;
            sawLast = false;
            return;
        }

        var actor = Fight.Foes[0];
        if (impactFrame > 420 || Page != Screen.Fight)
        {
            GD.PrintErr($"INK TOUR FAIL {role} missing {last}");
            GetTree().Quit(1);
            return;
        }
        if (actor.TimeToHit is > .027f and < .044f)
            TourShot($"{role}-{actor.Attack}-travel");
        foreach (var hit in View.Ink.Releases)
        {
            float phase = hit.Phase(Fight.WorldClock);
            string name = $"{role}-{hit.Mark.Attack}";
            if (phase == 0) TourShot(name + "-contact");
            if (phase is > .19f and < .32f) TourShot(name + "-carry");
            if (phase is > .49f and < .64f) TourShot(name + "-fade");
            if (hit.Mark.Attack == last) sawLast = true;
        }
        if (sawLast && View.Ink.Releases.Count == 0)
        {
            GD.Print($"INK TOUR {role} through {last} hp={Fight.Player.Life} cleared={impactFrame}");
            if (++impactScene == ImpactScenes.Length)
            {
                GD.Print("INK TOUR PASS");
                impactScene = -1;
                Shutdown();
            }
            impactFrame = 0;
            return;
        }
        Vector2 move = sidestep && actor.TimeToHit < .32f ? Vector2.Up : Vector2.Zero;
        StepGame(1/60f, new(move, actor.Pos));
    }
}
