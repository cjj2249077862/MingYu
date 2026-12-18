using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;

// Local Windows player for the workstation with the Godot .NET editor installed.
internal static class LocalPlayer
{
    [STAThread]
    static int Main(string[] args)
    {
        string root = AppDomain.CurrentDomain.BaseDirectory;
        string game = Path.Combine(root, "MingYu");
        string editor = Environment.GetEnvironmentVariable("MINGYU_GODOT");
        if (String.IsNullOrWhiteSpace(editor))
            editor = @"D:\coder\soft\godot\Godot_v4.7.2_mono.exe";

        bool check = args.Length == 1 && args[0] == "--verify";
        try
        {
            if (!File.Exists(editor)) throw new FileNotFoundException("未找到 Godot .NET 4.7.2，请检查 " + editor);
            if (!File.Exists(Path.Combine(game, @"project.godot")) ||
                !File.Exists(Path.Combine(game, @".godot\mono\temp\bin\Debug\MingYu.dll")))
                throw new FileNotFoundException("未找到已构建的 MingYu 游戏目录，请将启动器放在项目根目录。");

            var info = new ProcessStartInfo(editor) {
                WorkingDirectory = game,
                UseShellExecute = false, CreateNoWindow = true, Arguments = "--path ."
            };
            string dotnet = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"dotnet");
            if (File.Exists(Path.Combine(dotnet, "dotnet.exe")))
            {
                info.EnvironmentVariables["DOTNET_ROOT"] = dotnet;
                info.EnvironmentVariables["PATH"] = dotnet + ";" + info.EnvironmentVariables["PATH"];
            }
            if (check)
            {
                string dest = Path.Combine(root, @"output\runtime-check");
                Directory.CreateDirectory(dest);
                info.WindowStyle = ProcessWindowStyle.Hidden;
                info.EnvironmentVariables["APPDATA"] = dest;
                info.EnvironmentVariables["LOCALAPPDATA"] = dest;
                info.Arguments += " --windowed --position -6000,-5000 --resolution 1280x720 --audio-driver Dummy --quit-after 5000" +
                    " --log-file \"" + Path.Combine(dest, "launcher.log") + "\" -- --qa-tour \"" + dest + "\"";
            }
            using (var player = Process.Start(info))
            {
                if (!check) return 0;
                if (!player.WaitForExit(90000)) return 2;
                if (player.ExitCode != 0) return player.ExitCode;
                var log = File.ReadAllText(Path.Combine(root, @"output\runtime-check\launcher.log"));
                return log.Contains("PRACTICE PASS") && log.Contains("CROWD PASS") && log.Contains("GUARD PASS") &&
                       log.Contains("ARTS PASS") && log.Contains("SCHOOLS PASS") && log.Contains("FIELD PASS") &&
                       log.Contains("NIGHT PASS") && log.Contains("NIGHT CAMPAIGN PASS") &&
                       log.Contains("COUNTER PASS normal") && log.Contains("COUNTER PASS gold") &&
                       log.Contains("COUNTER PASS break") && log.Contains("TOUR PASS") &&
                       !log.Contains("ERROR:") && !log.Contains("WARNING:") ? 0 : 3;
            }
        }
        catch (Exception ex)
        {
            if (!check) MessageBox.Show(ex.Message, "鸣狱 · 启动失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 1;
        }
    }
}
