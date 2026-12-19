using System;

partial class Hud
{
    // Draw above the hit sparks and numbers. Keep the prompt by the player's feet.
    void GuardCue()
    {
        if (B.Boss is not Mob boss || !B.ParryCue(boss) || !boss.Covers(H.Pos) ||
            B.SlowMotion.WorldAhead(H.Invincible) >= boss.TimeToHit) return;
        var point = P(H.Pos);
        float x = MathF.Round(point.X);
        float y = MathF.Round(point.Y + (point.Y < (B.Duel ? 710 : 639) ? 61 : -135));
        float remaining = Clamp(boss.TimeToHit / B.SlowMotion.WorldAhead(GuardState.Window));
        Halo(new(x,y), 26, Black, .94f);
        Diamond(x, y, 18, Black);
        Diamond(x, y, 16, Gold);
        Diamond(x, y, 13, Ink);
        Label("F", x, y, 17, Cream, 1, shadow: false);
        Line(x - 20 * remaining, y + 19, x + 20 * remaining, y + 19, Gold, 2);
    }

    string DuelHint()
    {
        const string guide = "金边亮起点按 F 接刀  ·  裂纹阵和落剑用 Shift 闪出";
        if (!B.Training) return guide;
        if (B.Boss is { Intent: Intent.Wind, Guardable: false })
            return "裂纹阵和落剑无法格挡  ·  用 Shift 闪出";
        if (H.Guard.ResultAge > 1.65f) return "鼠标指向天王  ·  金边亮起时点按 F 接刀";
        return H.Guard.Result switch
        {
            GuardResult.Perfect when H.Counter > 0 => "完美格挡  ·  现在按 E 反击",
            GuardResult.Block => "普通格挡  ·  下次等金边亮起再按 F",
            GuardResult.Early => "按早了  ·  等金边亮起再点按 F",
            GuardResult.Late => "按晚了  ·  金边一亮就能接刀",
            GuardResult.Rear => "方向偏了  ·  鼠标指向天王再按 F",
            GuardResult.Repeat => "连按太快  ·  等下一刀再点按 F",
            GuardResult.Busy => "招式还没出完  ·  留出接刀的时间",
            GuardResult.Missed => "没接住  ·  鼠标指向天王，金边亮起时按 F",
            _ => guide
        };
    }
}
