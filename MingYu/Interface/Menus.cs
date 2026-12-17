using System;
using Godot;
using static System.MathF;
using System.Linq;

partial class Hud
{
    void Menus()
    {
        if (Page == Screen.Title) { Title(); return; }
        Box(0, 0, 1600, 900, 0x040b16, .73f);
        switch (Page)
        {
            case Screen.Pick: Rewards(); return;
            case Screen.Path:
                int n = B.Stage + 1;
                Heading("选择下一站", $"第 {n} 站    /    五站行程");
                Card(0, 362, 321, 403, 280, Rooms.Label(n, false), "普通路线", n == 2 ? "迎战三队刀鬼和枪卫。" : "三波敌人，后两波有投符鬼。", $"清场回复 {Rooms.Recovery} 点生命", Jade);
                Card(1, 835, 321, 403, 280, Rooms.Label(n, true), "精英路线", n == 2 ? "巡街统领会在直刺后再挥一刀。" : "统领与投符鬼同时出现。躲开符阵。", "本次奖励可重选一次", 0xff874e);
                Label($"当前生命   {H.Life} / 900", 800, 700, 24, Cream, 1); return;
            case Screen.Guide:
                Box(265, 85, 1070, 730, Black, .95f); Frame(265, 85, 1070, 730, Gold, .55f);
                Label("掌钟诀", 800, 157, 58, Gold, 1, true);
                string[] tips ={"WASD   ·   鼠标|移动与瞄准分开。铜钟朝光标方向挥动。","左键   ·   右键|按住左键三连，末击击飞。按住右键蓄力，松开砸地。",
                    "Q    锁魂|瞄准敌群聚拢轻敌。枪卫和首领不会被拉动。","E    震魂拳|普攻挂上四秒金纹。敲钟引爆金纹，打出双倍基础伤害。",
                    "R    万鬼归寂|末击、满蓄重击、震魂拳命中或精准接刀攒回响，四格释放。",
                    "F    镇狱|面向敌人，金边亮时点按接刀，成功后按 E。长按可减伤。","Shift / 空格|冲刺闪避。带斜纹的圆形攻击无法格挡，及时离开。",
                    "Esc   ·   F11|暂停、切换全屏。每局五站，中途退出不保留本局进度。"};
                for (int i = 0; i < tips.Length; i++)
                {
                    var pair = tips[i].Split('|'); float y = 252 + i * 55;
                    Label(pair[0], 322, y, 21, Gold); Label(pair[1], 530, y, 21, Cream);
                }
                Button(Choice.Menu, "返回", 663, 715, 274, 61, true); return;
            case Screen.Pause:
                Box(517, 104, 566, 700, Black, .96f); Frame(517, 104, 566, 700, Gold, .51f);
                Label("暂 歇", 800, 183, 51, Gold, 1, true);
                Button(Choice.Resume, "继续战斗    Esc", 610, 267, 380, 60, true);
                Button(Choice.Sound, Settings.Mute ? "声音    关" : "声音    开", 610, 347, 380, 55);
                Button(Choice.Shake, Settings.Shake ? "镜头震动    开" : "镜头震动    关", 610, 416, 380, 55);
                Button(Choice.Numbers, Settings.Numbers ? "伤害数字    开" : "伤害数字    关", 610, 485, 380, 55);
                Label("Q 聚怪    E 引爆    R 清场    F 迎击", 800, 600, 19, Muted, 1);
                Button(Choice.Leave, "结束本局", 610, 664, 380, 58); return;
            case Screen.Abandon:
                Heading("放弃本局？", "强化与当前进度将清空，历史纪录保留");
                Button(Choice.Resume, "继续战斗", 452, 461, 320, 65, true); Button(Choice.Confirm, "返回标题", 825, 461, 320, 65); return;
        }
        bool win = Page == Screen.Win, practice = Page == Screen.PracticeDone;
        Heading(practice ? "修习完成" : win ? "长夜破晓" : "钟声未尽", practice ? "再练一次，或踏上正途" : win ? "无面天王已败，寂照寺钟声重现" : "最后一击来自  ·  " + B.Cause);
        Label($"{Rooms.Label(B.Stage, B.Hard)}     /     斩敌 {B.Kills}     /     最高 {H.Best} 连击     /     {(int)B.Time / 60:00} 分 {(int)B.Time % 60:00} 秒", 800, 407, 28, Cream, 1);
        Label(H.Gifts.Count == 0 ? "未携带强化" : string.Join("    ·    ", H.Gifts.Select(Blessings.Name)), 800, 491, 25, Gold, 1);
        Button(practice ? (B.Stage == Rooms.Finale ? Choice.Duel : Choice.Crowd) : Choice.Start, "再来一局    Enter", 479, 615, 310, 65, true);
        Button(Choice.Menu, "返回标题", 810, 615, 310, 65);
    }
    void Title()
    {
        for (int i = 0; i < 64; i++) Box(i * 16, 0, 16, 900, 0x070e1b, Clamp(1.08f - i * .017f));
        Box(114, 99, 47, 2, Gold); Label("镇  狱  司       /       试  玩  壹", 179, 99, 18, Gold);
        Label("鸣狱", 107, 241, 149, Cream, 0, true);
        Box(440, 167, 42, 91, Red); Label("归", 461, 190, 26, Cream, 1, true); Label("寂", 461, 231, 26, Cream, 1, true);
        Label("一声钟响，百鬼退散。", 124, 366, 27, Gold, 0, true);
        Button(Choice.Start, "出   征       Enter", 121, 447, 380, 72, true, 29);
        Button(Choice.Crowd, "围攻修习   T", 121, 538, 182, 55, false, 19);
        Button(Choice.Duel, "天王对练   B", 319, 538, 182, 55, false, 19);
        Button(Choice.Guide, "掌钟诀   H", 121, 609, 182, 55, false, 19);
        Button(Choice.Exit, "退出", 319, 609, 182, 55, false, 19);
        Label(Settings.Stage > 0 ? $"最远  {Settings.Stage} / {Rooms.Finale}     ·     最高 {Settings.Combo} 连击     ·     通关 {Settings.Wins}" : "五站短局     ·     键鼠操作     ·     F11 全屏", 123, 743, 18, Muted);
        if (Settings.Recovered) Label("已备份异常存档，设置已重置", 122, 793, 17, Gold);
        Label("M I N G   Y U     /     0.1.2", 123, 844, 15, 0x8095a6);
    }
    void Heading(string name, string sub)
    {
        Label(name, 800, 166, 67, Gold, 1, true);
        Label(sub, 800, 250, 24, Cream, 1);
        Line(491, 297, 763, 297, Gold, 1, .55f); Diamond(800, 297, 7, Gold); Line(837, 297, 1109, 297, Gold, 1, .55f);
    }
    void Rewards()
    {
        Heading("择一钟印", Game.Reroll ? "精英奖励   ·   可按 Tab 重选一次" : B.Hard ? "重选已用完" : Rooms.HasChoice(B.Stage) ? $"战后调息   ·   回复 {Rooms.Recovery} 生命" : "选择一项强化，持续至本局结束");
        for (int i = 0; i < Game.Cards.Length; i++)
        {
            var info = Blessings.Book[Game.Cards[i]];
            var (school, tint) = info.School switch
            {
                School.Thunder => ("雷霆", Jade),
                School.Resonance => ("震荡", Gold),
                School.Parry => ("反击", 0xff876b),
                _ => throw new ArgumentOutOfRangeException()
            };
            Card(i, 200 + 410 * i, 349, 380, 308, info.Name, school, info.Text, "选择此印", tint);
        }
        if (Game.Reroll) Button(Choice.Reroll, "重选一次   Tab", 646, 719, 308, 58);
        else Label("按数字键 1 / 2 / 3 或点击选择", 800, 743, 20, Muted, 1);
    }
    void Card(int i, float x, float y, float w, float h, string name, string kind, string desc, string prize, int tint)
    {
        Rect2 r = new(x, y, w, h); buttons.Add((r, Choice.First + i));
        bool hover = r.HasPoint(Mouse);
        Box(x, y, w, h, hover ? 0x263544 : Black, .96f); Frame(x, y, w, h, tint, hover ? 1 : .63f, hover ? 3 : 1);
        Box(x, y, w, 4, tint);
        Label(kind, x + 28, y + 43, 19, tint); Diamond(x + w - 40, y + 42, 18, tint); Label((i + 1).ToString(), x + w - 40, y + 41, 18, Black, 1, false, 1, false);
        Label(name, x + 27, y + 104, 37, Cream, 0, true);
        int k = 0;
        while (desc.Length > 0)
        {
            int n = Math.Min(15, desc.Length);
            if (n < desc.Length)
            {
                while (n > 1 && (char.IsDigit(desc[n - 1]) || desc[n - 1] == '.') && (char.IsDigit(desc[n]) || desc[n] == '.')) n--;
                if ("，。%".Contains(desc[n])) n++;
            }
            Label(desc[..n].Trim(), x + 28, y + 155 + k * 31, 20, 0xd0dadb); desc = desc[n..].TrimStart(); k++;
        }
        Label(prize, x + w / 2, y + h - 37, 20, tint, 1);
    }
}
