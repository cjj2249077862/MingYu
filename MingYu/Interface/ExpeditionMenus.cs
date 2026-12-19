using Godot;
using System.Linq;
using static System.MathF;

partial class Hud
{
    static int RewardTint(ExpeditionReward reward) => reward.Kind switch
    {
        ExpeditionRewardKind.Heal => Jade,
        ExpeditionRewardKind.School => Disciplines.Tint(reward.Art),
        _ => Blessings.Book[reward.Gift].School switch
        {
            School.Thunder => Jade, School.Resonance => Gold, _ => 0xff876b
        }
    };

    void JourneyRewards()
    {
        var run = Game.Journey;
        if (run == null) return;
        var room = run.Current;
        Heading("择一而行", $"第 {room.Depth} / {ExpeditionRun.Floors} 房 · {room.KindName} · {room.Name}     /     本房只取一项，余下带往深处");
        for (int i = 0; i < run.Offers.Length; i++)
        {
            var offer = run.Offers[i];
            int tint = RewardTint(offer);
            string prize = offer.Kind switch
            {
                ExpeditionRewardKind.Heal => "取此一项 · 调息回血",
                ExpeditionRewardKind.Gift => "取此一项 · 技能钟印随行",
                _ => $"取此一项 · {Disciplines.Name(offer.Art)} {H.Arts[offer.Art] + 1} 阶"
            };
            Card(i, 200 + 410 * i, 349, 380, 308, offer.Name, offer.Label, offer.Text, prize, tint);
        }
        Label("点击卡片或按 1 / 2 / 3，只选一项 · 不再另叠流派或钟印选择", 800, 714, 20, Muted, 1);
        Label($"当前生命 {H.Life} / 900    ·    {H.Arts.Summary()}", 800, 753, 21, Cream, 1);
    }

    void JourneyMenu(bool win)
    {
        var run = Game.Journey;
        if (run == null) return;
        var room = B.JourneyRoom;
        Heading(win ? "长夜破晓" : "钟声未尽",
            win ? "无面天王已败 · 八房分岔之行至此圆满" : "最后一击来自  ·  " + B.Cause);
        Label($"{room.Name}     /     第 {room.Depth} 房 · {room.KindName}     /     斩敌 {B.Kills}     /     最高 {H.Best} 连击", 800, 400, 27, Cream, 1);
        Label($"{H.Arts.Summary()}     /     {(int)B.Time / 60:00} 分 {(int)B.Time % 60:00} 秒", 800, 452, 27, Gold, 1);
        Label(H.Gifts.Count == 0 ? "此次未取技能钟印" : string.Join("    ·    ", H.Gifts.Select(Blessings.Name)), 800, 500, 23, Gold, 1);
        string route = string.Join("  →  ", run.Visited.Select(r => r.Kind switch
        {
            ExpeditionRoomKind.Normal => "普通", ExpeditionRoomKind.Elite => "精英", _ => "首领"
        }));
        Label("此行  " + route, 800, 548, 20, Muted, 1);
        Button(Choice.Start, "再启一局    Enter", 479, 615, 310, 65, true);
        Button(Choice.Menu, "返回标题", 810, 615, 310, 65);
    }
}
