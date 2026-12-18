using Godot;
using static System.MathF;

partial class Hud
{
    void Crest(Art school, float x, float y, int color)
    {
        Vector2 p = new(x, y);
        for (int i = 0; i < 6; i++) Dot(x, y, 96 - i * 12, color, .022f);
        DrawArc(p, 78, 0, Tau, 80, C(color, .25f), 1.5f, true);
        for (int i = 0; i < 4; i++)
        {
            float a = i * PI / 2;
            DrawArc(p, 72, a + .14f, a + 1.43f, 22, C(color, .65f), 2, true);
            Diamond(x + Cos(a) * 72, y + Sin(a) * 72, 4, color);
        }
        if (school == Art.Soul)
        {
            for (int j = 0; j < 3; j++)
            {
                var node = p + Vector2.FromAngle(j * Tau / 3 - PI / 2) * 43;
                DrawLine(p, node, C(color, .93f), 2, true);
                for (int k = 0; k < 2; k++) DrawArc(node, 13 + k * 6, 0, Tau, 22, C(color, .75f - k * .35f), 2, true);
                Diamond(node.X, node.Y, 8, color);
            }
            Insignia(x, y, 23, color);
        }
        else if (school == Art.Orbit)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = i * Tau / 3 - .48f;
                DrawArc(p, 49, a + .31f, a + 1.79f, 33, C(color), 3, true);
                DrawArc(p, 43, a + .42f, a + 1.32f, 19, C(color, .42f), 2, true);
                Insignia(x + Cos(a) * 49, y + Sin(a) * 49, 16, color);
            }
            Diamond(x, y, 19, color); Diamond(x, y, 12, Ink); Diamond(x, y, 5, color);
        }
        else
        {
            Insignia(x, y - 9, 53, color);
            for (int j = -1; j <= 1; j += 2)
            {
                Line(x + 26 * j, y + 33, x + 48 * j, y + 24, color, 3);
                Line(x + 16 * j, y + 38, x + 31 * j, y + 49, color, 3);
                Line(x + 40 * j, y - 37, x + 40 * j, y - 4, color, 2, .79f);
            }
        }
    }

    void SchoolMenu()
    {
        bool trial = Game.ChoosingTrial;
        Label(trial ? "流派试炼" : "择法出征", 800, 91, 58, Cream, 1, true);
        Label(trial ? "五阶起步    ·    同一座桥，四波围攻    ·    不计入纪录" :
            "选一门起手    ·    前四站各修一阶，可专精或混搭", 800, 161, 23, Gold, 1);
        foreach (var a in Disciplines.Schools)
        {
            int i = (int)a - 1, tint = Disciplines.Tint(a);
            float x = 157 + i * 437, cx = x + 206;
            Rect2 r = new(x, 217, 412, 485);
            bool over = r.HasPoint(Mouse);
            buttons.Add((r, Choice.First + i));
            Box(x, 217, 412, 485, 0x0a1320, .97f);
            Box(x, 217, 412, 485, tint, over ? .135f : .032f);
            Frame(x, 217, 412, 485, tint, over ? 1 : .58f, over ? 3 : 1);
            Box(x, 217, 412, 4, tint);
            Label($"0{i + 1}", x + 26, 250, 23, tint);
            Crest(a, cx, 339, tint);
            Label(Disciplines.Name(a) + "流", cx, 468, 45, Cream, 1, true);
            Label(Disciplines.Guide(a), cx, 535, 19, tint, 1);
            string high = a switch
            {
                Art.Soul => "连环炸响，五响追击全场",
                Art.Orbit => "三钟环身，闪避再添一钟",
                _ => "聚敌撼地，天降巨钟追砸"
            };
            Label(high, cx, 574, 20, Muted, 1);
            Line(x + 38, 616, x + 374, 616, tint, 1, .42f);
            Label($"{i + 1}      " + (trial ? "试炼" : "出征"), cx, 656, 24, over ? Cream : tint, 1);
        }
        if (!trial) Button(Choice.Original, "原式出征    0", 480, 762, 293, 57, false, 20);
        Button(Choice.Menu, "返回    Esc", trial ? 654 : 827, 762, 293, 57, false, 20);
    }

    void SchoolBook()
    {
        Art viewed = Game.NextArt;
        int tint = Disciplines.Tint(viewed);
        Box(726, 104, 742, 700, Black, .97f);
        Frame(726, 104, 742, 700, tint, .68f);
        Label("钟法录", 767, 165, 38, Cream, 0, true);
        Label("←  →  或点击切换查阅", 1431, 165, 19, Muted, 2);
        foreach (var school in Disciplines.Schools)
        {
            int slot = (int)school - 1, color = Disciplines.Tint(school);
            float x = 765 + 226 * slot;
            Rect2 r = new(x, 213, 212, 54);
            buttons.Add((r, Choice.TrainSoul + slot));
            bool active = viewed == school;
            Box(x, 213, 212, 54, color, active ? .17f : r.HasPoint(Mouse) ? .12f : .04f);
            Frame(x, 213, 212, 54, color, active ? 1 : .38f, active ? 2 : 1);
            int current = H.Arts[school];
            Label(Disciplines.Name(school) + "流" + (current == 0 ? "" : $"    {current}阶"),
                x + 106, 240, 22, active ? color : Cream, 1);
        }
        Label(Disciplines.Guide(viewed), 1097, 309, 21, tint, 1);
        for (int rank = 1; rank <= Disciplines.Limit; rank++)
        {
            var step = Disciplines.Step(viewed, rank);
            int y = 376 + 87 * (rank - 1);
            bool unlocked = H.Arts[viewed] >= rank;
            Line(768, y - 32, 1426, y - 32, tint, 1, .22f);
            Diamond(792, y + 12, 16, unlocked ? tint : 0x354359);
            Label(rank.ToString(), 792, y + 12, 17, unlocked ? Ink : Muted, 1, shadow: false);
            Label(step.Name, 831, y - 3, 23, unlocked ? tint : Cream);
            if (unlocked) Label("已习得", 1424, y - 3, 16, tint, 2);
            Label(step.Text, 831, y + 28, 19, unlocked ? Cream : Muted);
        }
    }

    void Develop(string reward)
    {
        Label("修习钟法", 800, 74, 48, Cream, 1, true);
        Label("先选升阶方向    ·    ←  → 切换或点击    ·    默认沿用上次选择", 800, 128, 20, Muted, 1);
        foreach (var a in Disciplines.Schools)
        {
            int i = (int)a - 1, tint = Disciplines.Tint(a);
            float x = 200 + 410 * i;
            int next = H.Arts[a] + 1;
            Rect2 area = new(x, 166, 380, 83);
            buttons.Add((area, Choice.TrainSoul + i));
            bool active = Game.NextArt == a;
            Box(x, 166, 380, 83, Black, .97f);
            Box(x, 166, 380, 83, tint, active ? .17f : area.HasPoint(Mouse) ? .10f : 0);
            Frame(x, 166, 380, 83, tint, active ? 1 : .46f, active ? 3 : 1);
            Label($"{Disciplines.Name(a)}   {next}阶", x + 24, 206, 26, active ? tint : Muted);
            Label(Disciplines.Step(a, next).Name, x + 325, 206, 23, active ? Cream : Muted, 2);
            if (active) Diamond(x + 351, 206, 8, tint);
        }
        Art art = Game.NextArt;
        var step = Disciplines.Step(art, H.Arts[art] + 1);
        Label(step.Name + "    ·    " + step.Text, 800, 294, 24, Disciplines.Tint(art), 1);
        Line(200, 340, 1400, 340, Gold, 1, .36f);
        Label("再择一枚钟印", 200, 384, 30, Cream, 0, true);
        Label(reward, 1400, 385, 21, Gold, 2);
    }
}
