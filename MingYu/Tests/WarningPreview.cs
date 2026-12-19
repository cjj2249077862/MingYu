using Godot;
using System.Linq;

public partial class Main
{
    // Don't counter the opener here: in the normal duel tour the E counter
    // breaks the king before the second cut reaches its parry window.
    int warningFrame = -1;
    void WarningPreview()
    {
        if (++warningFrame == 210)
        {
            if (!photos.Any(name => name.StartsWith("pack-")))
            {
                GD.PrintErr("WARNING TOUR FAIL no crowd warnings");
                GetTree().Quit(1);
                return;
            }
            Select(Choice.Menu);
            Send(Key.B);
            return;
        }
        if (warningFrame > 1100 || Page != Screen.Fight)
        {
            GD.PrintErr("WARNING TOUR FAIL missing return");
            GetTree().Quit(1);
            return;
        }
        if (Fight.Boss is Mob boss)
        {
            var chain = EnemyAttackChain.Read(boss);
            if (chain.Total == 2 && AttackWarnings.Active(boss))
            {
                if (chain.Hit == 1 && AttackWarnings.Charge(boss) > .47f) TourShot("opening");
                if (chain.Hit == 2 && !Fight.ParryCue(boss)) TourShot("backhand");
                if (chain.Hit == 2 && Fight.ParryCue(boss) && boss.TimeToHit < .18f)
                {
                    TourShot("return");
                    GD.Print("WARNING TOUR PASS double cut through second parry window");
                    warningFrame = -1;
                    Shutdown();
                    return;
                }
            }
        }
        else if (warningFrame < 210 && Fight.Foes.Any(AttackWarnings.Active))
        {
            int count = Fight.Foes.Count(AttackWarnings.Active);
            TourShot($"pack-{count}-{warningFrame / 18}");
            foreach (var hit in View.Ink.Releases)
                if (hit.Phase(Fight.WorldClock) < .24f) TourShot($"overlap-{hit.Mark.Attack}-{count}");
        }
        // Keep the approach identical to the regular duel until the combo
        // is committed. Hold position for the return instead of pressing E.
        var foe = Fight.Boss;
        Command input = Fight.Duel && foe != null && !foe.Next && foe.Attack != Strike.Follow
            ? Autoplay.Decide(Fight)
            : new(Vector2.Zero, foe?.Pos ?? Fight.Player.Pos + Vector2.Up);
        StepGame(1/60f, input);
    }
}
