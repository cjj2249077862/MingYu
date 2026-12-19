using Godot;

// Focused visual capture for the awakened King's distance-closing Rush.
// Uses the real B-practice HUD, camera, animation and guard rules; only the
// opening distance and rotation state are arranged so the move is guaranteed.
public partial class Main
{
    bool kingRushShow;
    int kingRushFrame;
    bool rushWindShot, rushDashShot, rushImpactShot, rushImpactPending;

    void KingRushShowcase()
    {
        if (kingRushFrame == 0)
        {
            Begin(Rooms.Finale, practice: true, fresh: true);
            Fight.Doors.Clear(); Fight.Wave = Fight.Waves; Fight.Foes.Clear();
            var king = new Mob(Role.King, new Vector2(3.2f, .6f), 99) { SpawnTime = 0, Stagger = 0 };
            Fight.AwakenKing(king);
            var mind = king.Mind;
            king.Clock = 0; mind.Turn = 5; mind.LastPattern = KingPattern.Quake; mind.LastRun = 1;
            king.Face = Vector2.Left; Fight.Foes.Add(king);
            Fight.Player.Pos = new Vector2(-3.3f, .6f); Fight.Player.Face = Vector2.Right;
            Fight.Player.Invincible = 0;
            RoomIntro = 0; Timer = 0;
        }
        kingRushFrame++;
        if (rushImpactPending && !rushImpactShot)
        {
            // The queued HUD redraw happens at the end of the previous frame;
            // capture now so the health text reflects the landed hit.
            TourShot("king-rush-impact");
            rushImpactShot = true;
            GD.Print("BOSS SHOW PASS rush wind/dash/impact");
            kingRushShow = false;
            Shutdown();
            return;
        }
        var boss = Fight.Boss;
        StepGame(1f / 60f, new Command(Vector2.Zero, boss.Pos));
        Hud.UpdateFx(1f / 60f, Fight.WorldRate);
        View.Draw(Fight, kingRushFrame / 60f, 1f / 60f, false, Prefs.Shake);
        Hud.QueueRedraw();
        if (!rushWindShot && boss.Intent == Intent.Wind && boss.Attack == Strike.Rush && boss.Clock is > .10f and < .27f)
        {
            TourShot("king-rush-wind");
            rushWindShot = true;
        }
        if (!rushDashShot && boss.Intent == Intent.Strike && boss.Attack == Strike.Rush)
        {
            TourShot("king-rush-dash");
            rushDashShot = true;
        }
        if (!rushImpactShot && boss.Intent == Intent.Impact && boss.Attack == Strike.Rush)
        {
            GD.Print($"RUSH SHOW impact hp={Fight.Player.Life} invincible={Fight.Player.Invincible:F3} gap={boss.Pos.DistanceTo(Fight.Player.Pos):F2}");
            rushImpactPending = true;
        }
        if (kingRushFrame > 180)
        {
            GD.PrintErr($"BOSS SHOW FAIL rush stages missing wind={rushWindShot} dash={rushDashShot} intent={boss.Intent} attack={boss.Attack} clock={boss.Clock:F2}");
            kingRushShow = false;
            Shutdown();
        }
    }
}
