using Godot;
using System;

// Only settings and records persist. Test runs use a separate user directory.
sealed class Profile
{
    const string Path = "user://playtest.cfg";
    public int Stage, Combo, Wins;
    public bool Shake = true, Numbers = true, Mute, Recovered;
    public bool Sandbox;
    public void Read()
    {
        if (Sandbox || !FileAccess.FileExists(Path)) return;
        var cfg = new ConfigFile();
        try
        {
            if (cfg.Load(Path) != Error.Ok || cfg.GetValue("save", "format", 0).AsInt32() != 1) throw new FormatException();
            Stage = Math.Clamp(cfg.GetValue("save", "room", 0).AsInt32(), 0, ExpeditionRun.Floors);
            Combo = cfg.GetValue("save", "combo", 0).AsInt32();
            Wins = cfg.GetValue("save", "wins", 0).AsInt32();
            Shake = cfg.GetValue("settings", "shake", true).AsBool(); Numbers = cfg.GetValue("settings", "numbers", true).AsBool();
            Mute = cfg.GetValue("settings", "mute", false).AsBool();
        }
        catch
        {
            Recovered = true;
            DirAccess.CopyAbsolute(ProjectSettings.GlobalizePath(Path), ProjectSettings.GlobalizePath("user://backup-" + DateTime.UtcNow.Ticks + ".cfg"));
        }
    }
    public void Save()
    {
        if (Sandbox) return;
        var cfg = new ConfigFile();
        cfg.SetValue("save", "format", 1); cfg.SetValue("save", "room", Stage); cfg.SetValue("save", "combo", Combo); cfg.SetValue("save", "wins", Wins);
        cfg.SetValue("settings", "numbers", Numbers); cfg.SetValue("settings", "shake", Shake); cfg.SetValue("settings", "mute", Mute);
        if (cfg.Save(Path) != Error.Ok) GD.PushWarning("本机记录未能保存");
    }
    public void Record(Battle b, bool victory = false)
    {
        if (b.Training) return;
        Stage = Math.Max(Stage, Math.Min(b.Stage, ExpeditionRun.Floors)); Combo = Math.Max(Combo, b.Player.Best);
        if (victory) Wins++; Save();
    }
    // Records the furthest expedition room actually cleared. Settings, best
    // combo and total victories remain the only persistent progression.
    public void RecordExpedition(ExpeditionRun run, Fighter hero, bool victory = false)
    {
        if (run == null) return;
        Stage = Math.Max(Stage, run.ClearedRooms); Combo = Math.Max(Combo, hero.Best);
        if (victory) Wins++; Save();
    }
}
