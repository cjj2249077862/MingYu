using Godot;

public partial class Main
{
    internal bool ChoosingTrial;
    internal Art NextArt;

    void OpenSchools(bool trial)
    {
        ChoosingTrial = trial;
        SetPage(Screen.Schools);
    }

    void StartArt(Art art, bool trial, int rank = Disciplines.Limit)
    {
        if (!trial) { StartExpedition(art); return; }
        Begin(Rooms.Siege, practice: true, fresh: true);
        Fight.ArrangeTrial(art, rank);
    }

    bool ArtKey(Key k)
    {
        if ((Page == Screen.Pick && Rooms.GivesRank(Fight.Stage) || Page == Screen.Pause)
            && Fight.Player.Arts.Active && k is Key.Left or Key.Right)
        {
            int slot = ((int)NextArt - 1 + (k == Key.Right ? 1 : 2)) % 3;
            Select(Choice.TrainSoul + slot);
            return true;
        }
        if (Page is not (Screen.Fight or Screen.PracticeDone) || !Fight.InTrial) return false;
        if (k == Key.V) { OpenSchools(true); return true; }
        if (k is not (Key.Key1 or Key.Key2 or Key.Key3 or Key.Tab)) return false;
        var school = k switch { Key.Key1 => Art.Soul, Key.Key2 => Art.Orbit, Key.Key3 => Art.Mountain, _ => Fight.Trial };
        int rank = Fight.Player.Arts.Total;
        if (k == Key.Tab) rank = rank == 5 ? 1 : rank + 2;
        StartArt(school, true, rank);
        return true;
    }
}
