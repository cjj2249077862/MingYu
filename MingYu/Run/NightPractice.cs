using Godot;

public partial class Main
{
    internal Art NightArt = Art.Mountain;
    void BeginNight(int slot)
    {
        Begin(slot == 2 ? Rooms.Stairs : Rooms.Fork, slot == 1, practice: true, fresh: true);
        if (NightArt != Art.None)
            for (int i = 0; i < Disciplines.Limit; i++) Fight.Player.Arts.Learn(NightArt);
    }
    void ReplayNight() => BeginNight(Fight.Stage == Rooms.Stairs ? 2 : Fight.Hard ? 1 : 0);

    void CycleNight(int direction)
    {
        NightArt = (Art)(((int)NightArt + direction + 4) % 4);
        if (Page != Screen.Night) ReplayNight();
    }

    bool NightKey(Key key)
    {
        if (Page == Screen.Summit && key == Key.Enter) { Select(Choice.EnterTemple); return true; }
        if (Page != Screen.Night && !(Page is Screen.Fight or Screen.PracticeDone && Fight.NightPractice)) return false;
        if (key == Key.N) { Select(Choice.Night); return true; }
        if (key is Key.Tab or Key.Left or Key.Right)
        {
            CycleNight(key == Key.Left ? -1 : 1);
            return true;
        }
        if (key is not (Key.Key1 or Key.Key2 or Key.Key3)) return false;
        int slot = key == Key.Key1 ? 0 : key == Key.Key2 ? 1 : 2;
        if (Page == Screen.Night) Select(Choice.First + slot);
        else BeginNight(slot);
        return true;
    }
}
