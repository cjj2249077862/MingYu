using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using static System.MathF;

partial class Hud : Node2D
{
    internal Main Game;
    Battle B => Game.Fight;
    Fighter H => B.Player;
    FightView View => Game.View;
    Screen Page => Game.Page;
    Profile Settings => Game.Prefs;
    readonly List<(Rect2 area, Choice result)> buttons = new();
    public void ClearButtons() => buttons.Clear();
    public Choice Hit(Vector2 pos) => buttons.LastOrDefault(b => b.area.HasPoint(pos)).result;
    readonly Font body = new SystemFont { FontNames = ["Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC"], FontWeight = 550 };
    readonly Font brush = new SystemFont { FontNames = ["STKaiti", "KaiTi", "FangSong", "Microsoft YaHei"], FontWeight = 750 };
    const int Black = 0x0c141e, Gold = 0xffcb75, Cream = 0xffefd0, Ink = 0x141d29, Red = 0xc74127, Muted = 0xb0bec2, Jade = 0x67ddd0;
    float T => View.WorldTime;
    static Color C(int hex, float a = 1) { var c = Shapes.C(hex); c.A = Clamp(a); return c; }
    static float Clamp(float f) => Math.Clamp(f, 0, 1);
    Vector2 P(Vector2 p, float h = 0) => View.Project(p, h);
    Vector2 Mouse => GetViewport().GetMousePosition();
    void Line(float x, float y, float u, float v, int hex, float width = 2, float a = 1) => DrawLine(new(x, y), new(u, v), C(hex, a), width, true);
    void Box(float x, float y, float w, float h, int hex, float a = 1) => DrawRect(new Rect2(x, y, w, h), C(hex, a));
    void Frame(float x, float y, float w, float h, int hex, float a = 1, float thickness = 1.5f) => DrawRect(new Rect2(x, y, w, h), C(hex, a), false, thickness, true);
    void Dot(float x, float y, float radius, int hex, float a = 1) => DrawCircle(new(x, y), radius, C(hex, a), true, -1, true);
    void Diamond(float x, float y, float r, int hex, float a = 1)
    {
        // Shrinking fragments can collapse to a single pixel at the end of a hit.
        if (r < .55f || a < .015f) return;
        DrawColoredPolygon([new(x, y - r), new(x + r, y), new(x, y + r), new(x - r, y)], C(hex, a));
    }
    void Label(string str, float x, float y, int size, int hex = Cream, int align = 0, bool calligraphy = false, float a = 1, bool shadow = true)
    {
        Font f = calligraphy ? brush : body;
        if (align != 0) x -= f.GetStringSize(str, HorizontalAlignment.Left, -1, size).X * (align == 1 ? .5f : 1);
        Vector2 pos = new(Round(x), Round(y) + size * .35f);
        if (shadow) DrawString(f, pos + new Vector2(1, 2), str, HorizontalAlignment.Left, -1, size, C(0x080d18, a * .86f));
        DrawString(f, pos, str, HorizontalAlignment.Left, -1, size, C(hex, a));
    }
    void Button(Choice ch, string name, float x, float y, float w, float h, bool primary = false, int fs = 24)
    {
        var r = new Rect2(x, y, w, h); buttons.Add((r, ch)); bool active = r.HasPoint(Mouse);
        Box(x, y, w, h, active ? 0xa93925 : primary ? 0x972e20 : Ink, .98f);
        Frame(x, y, w, h, active ? Cream : Gold, active ? 1 : .6f);
        if (primary || active) { Line(x + 3, y + 3, x + 3, y + h - 3, Gold, 4); Diamond(x + w - 22, y + h / 2, 5, Gold); }
        Label(name, x + w / 2, y + h / 2, fs, active ? 0xffffff : Cream, 1);
    }
    void Insignia(float x, float y, float s, int tint)
    {
        DrawArc(new(x, y - s * .64f), s * .215f, -PI, 0, 16, C(tint), s * .106f, true);
        DrawColoredPolygon([new(x-s*.43f,y-s*.48f),new(x,y-s*.68f),new(x+s*.43f,y-s*.48f),
            new(x+s*.54f,y+s*.25f),new(x+s*.7f,y+s*.43f),new(x-s*.7f,y+s*.43f),new(x-s*.54f,y+s*.25f)], C(tint));
        Line(x - .51f * s, y + .1f * s, x + .51f * s, y + .1f * s, Black, .076f * s);
        Line(x - .08f * s, y - .53f * s, x + .09f * s, y - .23f * s, Black, .087f * s);
        Line(x + .09f * s, y - .23f * s, x - .1f * s, y, Black, .086f * s);
        Line(x - .1f * s, y, x + .12f * s, y + .43f * s, Black, .086f * s); Dot(x, y + .56f * s, s * .107f, tint);
    }
    void Bar(float x, float y, float w, float h, float pct, int col)
    {
        Box(x - 3, y - 3, w + 6, h + 6, Black, .95f); Frame(x - 3, y - 3, w + 6, h + 6, Gold, .53f, 1);
        Box(x, y, w, h, 0x332b34); Box(x, y, w * Clamp(pct), h, col); Box(x, y, w * Clamp(pct), 2, 0xffefc3, .39f);
    }
    void Status()
    {
        if (H.Flash > 0)
        {
            for (int i = 0; i < 10; i++) Frame(i * 6, i * 6, 1600 - i * 12, 900 - i * 12, 0xe72117, H.Flash * (1 - i * .1f), 7);
        }
        Bar(83, 32, 284, 20, H.Life / 900f, 0xcd3729); Bar(83, 62, 232, 9, H.Stamina / 100, 0x38bbcc);
        Label(H.Life + " / 900", 220, 41, 18, Cream, 1);
        Diamond(55, 55, 46, Gold); Diamond(55, 55, 44, Black); Insignia(55, 55, 32, Gold);
        for (int i = 0; i < 4; i++)
        {
            Diamond(112 + i * 29, 94, 12, Gold); Diamond(112 + i * 29, 94, 10, i < H.Energy ? Gold : Black);
        }
        if (B.Stage != Rooms.Finale)
        {
            if (B.Stage is Rooms.Fork or Rooms.Stairs)
                Box(B.Assault != null ? 1276 : 1395, 19, B.Assault != null ? 307 : 188,
                    B.Assault?.Beats > 0 ? 111 : 88, Black, .72f);
            Label(B.Formation == CrowdDrill.Compact ? "鬼市旧场" : Rooms.Label(B.Stage, B.Hard), 1542, 46, 32, Cream, 2, true);
            if (B.Stage >= Rooms.Fork) NightStatus();
            else Label($"第 {Math.Max(1, B.Wave)} / {B.Waves} 波", 1542, 88, 20, Gold, 2);
        }
        else
        {
            Label(Rooms.Label(B.Stage, B.Hard), 1542, 46, 31, Cream, 2, true);
            if (B.Boss is Mob king)
            {
                Label(king.Intent == Intent.Broken ? "无面天王  ·  破势" : "无面天王", 800, 32, 30, Cream, 1, true);
                Bar(558, 61, 484, 13, king.Life / king.Health, 0xde3d28); Bar(648, 84, 304, 6, king.Stance / 100, 0xf1ae40);
            }
        }
        Box(1556, 29, 21, 36, Red); Label(B.Training ? "试" : B.Stage.ToString(), 1566, 46, 15, Cream, 1);
        if (H.Combo > 1) { Label(H.Combo.ToString(), 1477, 167, 64, Gold, 2, true); Label("连击", 1490, 180, 25, Cream, 0, true); Line(1422, 206, 1422 + 117 * H.ComboLeft / 2.5f, 198, Gold, 3); }
        int index = H.Arts.Active ? ArtStatus() : 0;
        foreach (var gift in H.Gifts) Label("◆  " + Blessings.Name(gift), 26, 135 + index++ * 30, 18, Gold);
        Skill(697, "Q", "锁魂", H.CoolQ, false);
        Skill(800, "E", H.Counter > 0 ? "反击" : "震魂", H.Counter > 0 ? 0 : H.CoolE, H.Counter > 0);
        Skill(903, "R", H.Energy == 4 ? "归寂" : $"{H.Energy} / 4", H.Energy == 4 ? 0 : -1, H.Energy == 4);
        if (B.Training)
        {
            Box(18, 811, 413, 69, Black, .8f);
            Label("左键  连击    右键  蓄力    F  格挡", 34, 830, 18, Cream);
            Label("WASD  移动    Shift  闪避    Esc  暂停", 34, 858, 17, Muted);
        }
        if (B.Crowd && B.Formation is CrowdDrill.Waves or CrowdDrill.Compact)
        {
            var floor = B.Field;
            Box(1193, 816, 379, 62, Black, .74f);
            Label($"{floor.Width:0.##} × {floor.Depth:0.##} 米    ·    {(floor.Fixed ? "固定" : "跟随")}镜头", 1555, 834, 19, Gold, 2);
            Label("围攻修习    ·    不计入纪录", 1555, 861, 16, Cream, 2);
        }
        else if (B.NightPractice)
        {
            Box(1275, 831, 308, 39, Black, .76f);
            Label("夜行修习   ·   N 重选   ·   不计纪录", 1570, 850, 18, Gold, 2);
        }
        else if (B.Training) Label("修 习   ·   不计入纪录", 1570, 850, 20, Gold, 2);
        else if (Page == Screen.Pause) Label($"{B.Stage} / {Rooms.Finale}     ·     斩敌  {B.Kills}     ·     {(int)B.Time / 60:00} : {(int)B.Time % 60:00}", 1566, 850, 20, Cream, 2);
        if (Game.RoomIntro > 0 && Page == Screen.Fight && B.Training)
        {
            float f = Clamp(Game.RoomIntro * 2.6f);
            if (B.InTrial)
            {
                Box(483, 98, 634, 68, Black, f * .82f);
                int tint = Disciplines.Tint(B.Trial);
                Label($"{Disciplines.Name(B.Trial)}流  ·  {H.Arts.Total}阶", 510, 132, 24, tint, a: f);
                Line(697, 117, 697, 147, tint, 2, .58f * f);
                Label(Disciplines.Guide(B.Trial), 904, 132, 21, Cream, 1, a: f);
            }
            else if (B.Formation is CrowdDrill.Melee or CrowdDrill.Gather or CrowdDrill.Toll)
            {
                string move = B.Formation switch
                {
                    CrowdDrill.Melee => "按住左键三连击　·　或蓄满右键再松开",
                    CrowdDrill.Gather => "Q 拉到身前　·　左键上金纹　·　E 引爆",
                    _ => "等敌人靠近　·　按 R 震飞敌群"
                };
                Box(534, 122, 532, 52, Black, f * .73f);
                Label(move, 800, 148, 22, Cream, 1, a: f);
            }
            else if (B.Duel)
            {
                string drill = B.Drill switch { DuelDrill.Marked => "金纹  ·  破阵钟印", DuelDrill.Break => "破势  ·  半架势", _ => "普通反击" };
                Box(555, 116, 490, 85, Black, f * .78f);
                Label(drill, 800, 141, 29, Gold, 1, true, f);
                Label("重练第一刀      1  普通      2  金纹      3  破势", 800, 177, 18, Cream, 1, a: f);
            }
        }
        if (B.Stage is Rooms.Fork or Rooms.Stairs) { NightHints(); return; }
        string hint = B.Stage switch
        {
            3 when B.InTrial => "1 共鸣    2 御钟    3 重钟      Tab 换阶位     V 重选",
            1 when H.Arts.Active => Disciplines.Guide(H.Arts.Last),
            1 => "鼠标指向敌人  ·  按住左键横扫  ·  E 引爆金纹",
            2 => "Q 聚拢刀鬼  ·  满蓄重击可打断枪刺",
            3 when B.Crowd && B.Formation is CrowdDrill.Waves or CrowdDrill.Compact =>
                "1  连击    2  聚怪    3  清场      4  旧场    T  桥头",
            3 when B.Crowd => "1  连击重砸      2  聚怪引爆      3  万鬼归寂      T  四波围攻",
            3 => "四格回响后按 R 清场  ·  躲出带斜纹的符阵",
            4 => "金纹持续四秒  ·  完美格挡可接 E 反击",
            _ => DuelHint()
        };
        if (B.Training || Game.RoomIntro > 0 && H.Combo == 0 && B.Kills == 0)
        {
            float alpha = B.Training ? 1 : Mathf.SmoothStep(0, .64f, Game.RoomIntro);
            Box(511, 729, 578, 44, Black, .74f * alpha);
            Label(hint, 800, 751, 20, Cream, 1, a: alpha);
        }
    }
    void Skill(float x, string key, string text, float cd, bool lit)
    {
        int shade = lit ? Gold : cd != 0 ? 0x98a3ad : 0xf5c379;
        bool caption = B.Training || cd > 0 || lit || Page == Screen.Pause;
        if (lit) Halo(new(x,831), 95, 0xfa8c20,.5f);
        Box(x - 44, 790, 88, 89, Black, .91f); Frame(x - 44, 790, 88, 89, shade, lit ? 1 : .76f, lit ? 3 : 1);
        Box(x - 18, 775, 36, 30, Black); Box(x - 16, 777, 32, 26, cd != 0 ? shade : Cream);
        Label(key, x, 790, 18, Black, 1, false, 1, false);
        float mid = caption ? 826 : 837;
        if (key == "R") Insignia(x, mid, caption ? 22 : 28, shade);
        else if (key == "Q")
        {
            Vector2 along = new Vector2(1,-1).Normalized();
            var origin = new Vector2(x,mid);
            for (int i = -1; i <= 1; i++)
            {
                var p = origin + along * ((caption ? 14 : 18) * i);
                float half = caption ? 4.5f : 5.8f;
                var a = p - along * half;
                var b = p + along * half;
                DrawArc(a, 5, PI*.25f, PI*1.25f, 10, C(shade), 3.6f, true);
                DrawArc(b, 5, PI*1.25f, PI*2.25f, 10, C(shade), 3.6f, true);
                var v = along.Orthogonal() * 5;
                DrawLine(a-v,b-v,C(shade),3.6f,true);
                DrawLine(a+v,b+v,C(shade),3.6f,true);
            }
            for (int j=-1;j<=1;j+=2)
                DrawLine(origin+along*(4*j),origin+along*(15*j),C(shade),3,true);
        }
        else
        {
            for (int i = 0; i < 4; i++)
            {
                float top = mid - 16 + Abs(i-1) * 2;
                Box(x - 15 + i * 8, top, 6.5f, mid-2-top, shade);
            }
            DrawColoredPolygon([new(x-15,mid), new(x+15,mid), new(x+12,mid+8),
                new(x+9,mid+16), new(x-8,mid+16), new(x-14,mid+9)], C(shade));
            Line(x-19,mid+3,x-9,mid-6,Black,10);
            Line(x-19,mid+3,x-9,mid-6,shade,6);
            Line(x-18,mid+2,x-9,mid+13,shade,6);
            if (!caption) Box(x-9,mid+18,19,5,shade);
        }
        if (lit) Frame(x - 47, 787, 94, 95, Gold, .34f + .23f * Sin(T * 8), 3);
        if (caption) Label(cd > 0 ? cd.ToString("0.0") + "s" : text, x, 858, 19, shade, 1);
    }
    public override void _Draw()
    {
        ClearButtons();
        Ambience();
        if (Page is Screen.Fight or Screen.Pause)
        {
            CounterLight(); ArtAuras(); WeaponEffects(); DrawNumbers(); NightCues(); Telegraphs(); Feedback(); Bearings(); Status(); GuardCue();
        }
        if (Page != Screen.Fight) Menus();
    }
}
