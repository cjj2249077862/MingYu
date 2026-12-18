using Godot;
using System;
using System.Linq;

public partial class Main
{
    void VerifyArtTrials()
    {
        Send(Key.V);
        if (Page != Screen.Schools || !ChoosingTrial) throw new Exception("V menu");
        Send(Key.Key1);
        var rows = Fight.Doors.ToArray();
        foreach (var (key, art) in new[] { (Key.Key1, Art.Soul), (Key.Key2, Art.Orbit), (Key.Key3, Art.Mountain) })
        {
            Send(key);
            foreach (int rank in new[] { 5, 1, 3 })
            {
                if (Fight.Trial != art || Fight.Player.Arts[art] != rank || !Fight.Training || Fight.Crowd ||
                    Fight.Player.Energy != 4 || !Fight.Doors.SequenceEqual(rows) || Fight.Waves != 4 || Fight.Kills > 0)
                    throw new Exception($"Bad trial shortcut {art}/{rank}");
                Send(Key.R);
                StepGame(1 / 60f, controls.Poll(Vector2.Right));
                if (Fight.Player.Action != Move.Ultimate) throw new Exception("No R on trial start");
                Send(Key.Tab);
            }
        }
        Send(Key.Escape); Send(Key.Key2); Send(Key.Tab);
        if (Page != Screen.Pause || Fight.Trial != Art.Mountain) throw new Exception("Paused trial received input");
        Send(Key.Left);
        if (NextArt != Art.Orbit || Fight.Player.Arts[Art.Mountain] != 5 || Fight.Player.Arts[Art.Orbit] != 0)
            throw new Exception("Reading a different school changed the build");
        Send(Key.Escape); Send(Key.V); Send(Key.Key2);
        FinishPracticeRoom();
        if (Page != Screen.PracticeDone || Prefs.Stage != 0 || Prefs.Wins != 0 || Fight.Kills != 39)
            throw new Exception("Trial did not complete independently of records");
        PageAge = 1; Send(Key.Enter);
        if (Page != Screen.Fight || Fight.Trial != Art.Orbit || Fight.Player.Arts.Total != 5 ||
            Fight.Orbit.Contacts != 0 || Fight.Player.Combo != 0 || Fight.Player.Life != 900 || !rows.SequenceEqual(Fight.Doors))
            throw new Exception("Trial replay");
        Send(Key.V); Send(Key.Escape);
        if (Page != Screen.Title) throw new Exception("Leave trial menu");
        GD.Print("ARTS PASS V / 3 schools / Tab 5-1-3 / pause / 39 kills / replay / records unchanged");
    }

    void FinishPracticeRoom()
    {
        for (int frame = 0; frame < 7200 && Page == Screen.Fight; frame++)
            StepGame(1 / 60f, Autoplay.Decide(Fight));
    }

    void VerifySchoolRewards()
    {
        Send(Key.Enter); Send(Key.Key0);
        if (Page != Screen.Fight || Fight.Player.Arts.Active || Fight.Training) throw new Exception("Original mode");
        FinishPracticeRoom();
        PageAge = 1; Send(Key.Key1);
        if (Page != Screen.Path || Fight.Player.Arts.Active || Fight.Player.Gifts.Count != 1)
            throw new Exception("Unwanted school rank in original mode");
        Title();
        Send(Key.Enter); Send(Key.Key3);
        FinishPracticeRoom();
        if (Page != Screen.Pick || NextArt != Art.Mountain) throw new Exception("Initial school lost");
        Send(Key.Right); Send(Key.Left); Send(Key.Left);
        Send(Key.Key1);
        if (NextArt != Art.Orbit || Fight.Player.Arts.Total != 1 || Fight.Player.Gifts.Count != 0)
            throw new Exception("Preview spent a rank");
        PageAge = 1; Send(Key.Key2);
        if (Page != Screen.Path || Fight.Player.Arts[Art.Orbit] != 1 || Fight.Player.Gifts.Count != 1)
            throw new Exception("Missing joint reward");
        PageAge = 1; Send(Key.Key2);
        FinishPracticeRoom();
        if (Page != Screen.Pick || !Reroll || NextArt != Art.Orbit) throw new Exception("Elite reward");
        Send(Key.Left); Send(Key.Tab);
        if (Reroll || Fight.Player.Arts.Total != 2 || NextArt != Art.Soul) throw new Exception("Reroll changed school");
        PageAge = 1; Send(Key.Key3);
        if (Fight.Stage != Rooms.Siege || Fight.Player.Gifts.Count != 2 ||
            Disciplines.Schools.Any(a => Fight.Player.Arts[a] != 1))
            throw new Exception("Mixed build missing upgrades");
        Title();
        GD.Print("SCHOOLS PASS original / mixed / early click ignored / path / elite reroll / gifts separate");
    }
}
