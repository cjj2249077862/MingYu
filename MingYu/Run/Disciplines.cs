using System;
using System.Collections.Generic;

enum Art { None, Soul, Orbit, Mountain }
readonly record struct ArtStep(string Name, string Text);

// One starting technique plus four free ranks in a five-room run. The
// ordinary blessing deck is independent, including prerequisites and rerolls.
sealed class Disciplines
{
    public const int Limit = 5;
    public static readonly Art[] Schools = [Art.Soul, Art.Orbit, Art.Mountain];
    public static string Name(Art a) => a switch
    {
        Art.Soul => "共鸣", Art.Orbit => "御钟", Art.Mountain => "重钟", _ => "原式"
    };
    public static int Tint(Art a) => a switch
    {
        Art.Soul => 0xdfa7ff, Art.Orbit => 0x68ecdc, Art.Mountain => 0xff995b, _ => 0xffcf7d
    };
    public static string Guide(Art a) => a switch
    {
        Art.Soul => "左键挂金纹，再按 E 或 R 引响魂钟",
        Art.Orbit => "用走位让环绕的铜钟擦过敌群",
        Art.Mountain => "按住右键蓄满，瞄准敌群松开",
        _ => ""
    };
    static readonly Dictionary<Art, ArtStep[]> Steps = new()
    {
        [Art.Soul] = [
            new("寄魂", "普通 E 或 R 引爆金纹时，目标变成魂钟，震伤周围敌人。"),
            new("传声", "震荡传给邻近敌人，未挂金纹也会接力敲响。"),
            new("丧钟", "魂钟响起时，阵亡的目标会再爆一次，波及更远的敌人。"),
            new("不绝", "连锁达到五响，自动追击全场一次。"),
            new("独鸣", "首领和精英额外连响两次，独自面对天王也能连爆。")
        ],
        [Art.Orbit] = [
            new("悬钟", "一口飞钟绕身运转，触碰敌人自动攻击。"),
            new("双星", "第二口飞钟从对侧加入，前后夹击。"),
            new("潮鸣", "飞钟每命中三次激起震荡，给波及的敌人挂金纹。"),
            new("疾轮", "闪避后飞钟加速，额外召来一口飞钟，持续两秒。"),
            new("星阵", "常驻三钟，潮鸣半径从 2.3 米扩至 3.22 米。")
        ],
        [Art.Mountain] = [
            new("巨铸", "右键蓄满后铜钟变大，砸地范围扩大，直击多 80 点。"),
            new("地动", "落地后沿石板震出第二圈余波。"),
            new("覆岳", "满蓄直击半径扩大到 5 米，地动再向外扩散。"),
            new("吞山", "松开满蓄时，先把周围的轻敌卷向落点。"),
            new("天坠", "满蓄砸地后，巨钟从天而降，再砸一次。")
        ]
    };
    public static ArtStep Step(Art a, int rank) => Steps[a][rank - 1];
    readonly int[] ranks = new int[4];
    public int this[Art a] => ranks[(int)a];
    public int Total { get; private set; }
    public Art Last { get; private set; }
    public bool Active => Total > 0;

    public void Learn(Art a)
    {
        if (a == Art.None || Total >= Limit) throw new InvalidOperationException("Invalid discipline rank");
        ranks[(int)a]++;
        Total++;
        Last = a;
    }
    public string Summary()
    {
        List<string> names = new();
        foreach (var school in Schools)
            if (this[school] > 0) names.Add($"{Name(school)} {this[school]}阶");
        return string.Join("   ·   ", names);
    }
}
