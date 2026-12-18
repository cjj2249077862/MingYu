using Godot;
using System;
using static System.MathF;

partial class Hud
{
    const int Silk = 0xff85af;
    const string MarketGoal = "击碎三座招魂灯塔，借碎灯的冲击震散鬼兵，再肃清余敌。";
    const string PlayGoal = "追击傀儡戏师，击倒连线的傀儡可打断换位或解除断弦。";

    void LastFork()
    {
        Card(0, 362, 321, 403, 280, Rooms.Label(Rooms.Fork, false), "破阵", MarketGoal,
            $"清场回复 {Rooms.Recovery} 点生命", Jade);
        Card(1, 835, 321, 403, 280, Rooms.Label(Rooms.Fork, true), "精英", PlayGoal, "本次钟印可重选一次", Silk);
        Label($"当前生命   {H.Life} / 900", 800, 672, 24, Cream, 1);
        Label("再取一枚钟印，登长阶，入寂照寺", 800, 736, 21, Muted, 1);
    }

    void NightMenu()
    {
        var art = Game.NightArt;
        Heading("夜行修习", "单独试战    ·    满回响入场    ·    倒下自动复原    ·    不计入出征纪录");
        Card(0, 193, 335, 386, 307, "招魂灯市", "破阵", MarketGoal, "追随青火，斩断灯阵", Jade);
        Card(1, 607, 335, 386, 307, "百鬼戏台", "精英", PlayGoal, "金线换位，红圈断弦", Silk);
        Card(2, 1021, 335, 386, 307, "万鬼长阶", "群战",
            $"五波共 {StairAssault.Headcount} 名敌人。鼓面亮起时按 G，提前引来下一波。", "击鼓催阵，直抵山门", Gold);
        string name = art == Art.None ? "原式" : Disciplines.Name(art) + "五阶";
        Button(Choice.NextSchool, $"当前  {name}     ·     Tab 换钟法", 588, 686, 424, 59, false, 21);
        Label("按 1 / 2 / 3 试战      ←  → 切换钟法      Esc 返回", 800, 797, 20, Muted, 1);
    }

    string DrumSummary() => $"催阵 {B.Assault.Beats} 次     ·     {B.Assault.Grade}";

    void SummitMenu()
    {
        Heading("长阶已尽", "第 六 站    /    万鬼长阶");
        var army = B.Assault;
        Label(army.Grade, 800, 390, 48, Gold, 1, true);
        for (int i = 0; i < 4; i++)
        {
            float x = 731 + i * 46;
            Diamond(x, 455, 13, Gold, .76f);
            Diamond(x, 455, 10, i < army.Beats ? Gold : Ink);
        }
        Label($"斩敌 {army.Fallen}     ·     同场最多 {army.Peak} 人     ·     击鼓催阵 {army.Beats} 次", 800, 512, 23, Cream, 1);
        Label($"生命 {H.Life} / 900         回响 {H.Energy} / 4", 800, 577, 21, Jade, 1);
        Button(Choice.EnterTemple, "入寂照寺     Enter", 604, 644, 392, 70, true, 26);
        Label("终站    ·    无面天王", 800, 771, 22, Muted, 1);
    }

    void NightStatus()
    {
        if (B.Lamps != null)
        {
            int left = LanternRite.Shrines.Length - B.Lamps.Broken;
            Label(left > 0 ? $"破灯    {B.Lamps.Broken} / 3" : "肃清余敌", 1542, 88, 20, Jade, 2);
            return;
        }
        if (B.Play is PuppetShow show)
        {
            var actor = show.Master;
            if (actor is { Alive: true })
            {
                Box(608, 11, 384, 70, Black, .68f);
                Label("傀儡戏师", 800, 34, 28, Cream, 1, true);
                Bar(627, 61, 346, 9, actor.Life / actor.Health, 0xcb4560);
            }
            bool alert = show.Cue != StageCue.Idle;
            var cue = show.Cue switch { StageCue.Exchange => "换位", StageCue.Sever => "断弦",
                _ => actor is { Alive: false } ? "肃清余敌" : actor == null || !Array.Exists(show.Actors, a => a != null) ? "追击戏师" : "牵丝" };
            Label(cue, 1542, 88, 21, alert && show.Cue == StageCue.Exchange ? Gold : Silk, 2);
            return;
        }
        var army = B.Assault;
        Label($"第 {army.Number} / {B.Waves} 波     斩敌 {army.Fallen} / {army.Total}", 1542, 88, 20, Gold, 2);
        if (B.DrumReady)
        {
            float pulse = .5f + .5f * Sin(6 * T);
            Box(1323, 734, 244, 54, Black, .88f);
            DrawCircle(new(1355, 761), 16, C(0x9f3026));
            DrawArc(new(1355, 761), 17 + 4 * pulse, 0, Tau, 32, C(Gold, .86f - pulse * .5f), 2, true);
            Label("G", 1355, 761, 19, Cream, 1);
            Label("击鼓提前引敌", 1462, 761, 21, Gold, 1);
        }
        if (army.Beats > 0)
            for (int i = 0; i < 4; i++) Diamond(1532 - 20 * (3 - i), 118, 6, i < army.Beats ? Gold : Muted, i < army.Beats ? 1 : .45f);
    }

    void NightHints()
    {
        if (!B.NightPractice && Game.RoomIntro <= 0) return;
        bool shortcut = B.NightPractice && Game.RoomIntro <= 0;
        string hint = shortcut ? "1 灯市    2 戏台    3 长阶    Tab 换钟法并重练" :
            B.Lamps != null ? "循青火破三灯   ·   灯碎时震退周围鬼兵" :
            B.Play != null ? "金线换位   ·   斜纹圈要闪避   ·   杀傀儡断线" :
            "鼓面亮起可按 G 提前引敌   ·   击鼓越多评价越高";
        Box(511, 729, 578, 44, Black, .74f);
        Label(hint, 800, 751, 20, Cream, 1);
    }
}
