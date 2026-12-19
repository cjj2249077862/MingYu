using System;
using System.Collections.Generic;
using System.Linq;

enum ExpeditionRewardKind { Heal, Gift, School }
sealed record ExpeditionReward(ExpeditionRewardKind Kind, string Label, string Name, string Text,
    int Amount = 0, Gift Gift = Gift.Lightning, Art Art = Art.None);

// One run owns the room chain, the current set of doors and the single reward
// offer for the room just cleared. A room never exposes a second selection.
sealed class ExpeditionRun
{
    public const int Floors = ExpeditionCatalog.Floors;
    public const int RestHeal = 320;
    public Art BaseSchool { get; }
    public ExpeditionRoom Current { get; private set; }
    public ExpeditionRoom[] Exits { get; private set; } = [];
    public ExpeditionReward[] Offers { get; private set; } = [];
    public bool RewardPending { get; private set; }
    public bool Finished { get; private set; }
    public int ClearedRooms { get; private set; }
    public IReadOnlyList<ExpeditionRoom> Visited => visited;
    readonly List<ExpeditionRoom> visited = new();
    readonly Random rng;

    public ExpeditionRun(Art school, int seed)
    {
        if (!Disciplines.Schools.Contains(school)) throw new ArgumentOutOfRangeException(nameof(school));
        BaseSchool = school;
        rng = new Random(seed);
        Current = ExpeditionCatalog.Opening();
        visited.Add(Current);
        Exits = ExpeditionCatalog.MakeExits(Current, visited, rng);
    }

    public bool PrepareReward(Fighter hero)
    {
        if (Finished || RewardPending || Current.Kind == ExpeditionRoomKind.Boss || Offers.Length > 0) return false;
        var pool = new List<ExpeditionReward>();
        // Elites use the existing three schools and their five authored ranks.
        // Once all five ranks are owned, the elite gives the normal reward
        // instead of an illegal sixth rank.
        if (Current.Kind == ExpeditionRoomKind.Elite && hero.Arts.Total < Disciplines.Limit)
        {
            foreach (var art in Disciplines.Schools) pool.Add(SchoolReward(hero, art));
        }
        else
        {
            pool.Add(new(ExpeditionRewardKind.Heal, "调息", "收势还阳",
                $"回复 {RestHeal} 点生命。当前 {hero.Life} / 900，战后气血带入下一房。", RestHeal));
            var deal = Blessings.Deal(hero.Gifts, rng);
            foreach (var gift in deal.Take(2)) pool.Add(GiftReward(gift));
        }
        Offers = pool.ToArray();
        Shuffle(Offers, rng);
        RewardPending = true;
        return true;
    }

    public bool TakeReward(int slot, Fighter hero)
    {
        if (!RewardPending || slot < 0 || slot >= Offers.Length) return false;
        var offer = Offers[slot];
        if (offer.Kind == ExpeditionRewardKind.Gift && hero.Gifts.Contains(offer.Gift)) return false;
        if (offer.Kind == ExpeditionRewardKind.School && hero.Arts.Total >= Disciplines.Limit) return false;
        switch (offer.Kind)
        {
            case ExpeditionRewardKind.Heal:
                hero.Life = Math.Min(900, hero.Life + offer.Amount);
                break;
            case ExpeditionRewardKind.Gift:
                hero.Gifts.Add(offer.Gift);
                break;
            case ExpeditionRewardKind.School:
                hero.Arts.Learn(offer.Art);
                break;
        }
        RewardPending = false;
        ClearedRooms++;
        return true;
    }

    public bool Advance(int slot)
    {
        if (Finished || RewardPending || slot < 0 || slot >= Exits.Length) return false;
        Current = Exits[slot];
        visited.Add(Current);
        Offers = [];
        Exits = ExpeditionCatalog.MakeExits(Current, visited, rng);
        return true;
    }

    public bool DefeatBoss(Fighter hero)
    {
        if (Finished || Current.Kind != ExpeditionRoomKind.Boss) return false;
        Finished = true;
        RewardPending = false;
        Offers = [];
        Exits = [];
        ClearedRooms = Floors;
        return true;
    }

    static ExpeditionReward GiftReward(Gift gift)
    {
        var info = Blessings.Book[gift];
        string family = info.School switch { School.Thunder => "雷霆", School.Resonance => "震荡", _ => "反击" };
        return new(ExpeditionRewardKind.Gift, $"{family} · 技能钟印", info.Name, info.Text, Gift: gift);
    }
    static ExpeditionReward SchoolReward(Fighter hero, Art art)
    {
        int rank = hero.Arts[art] + 1;
        var step = Disciplines.Step(art, rank);
        string label = hero.Arts[art] == 0 ? $"新流派 · {Disciplines.Name(art)}" : $"流派精进 · {Disciplines.Name(art)} {rank}阶";
        return new(ExpeditionRewardKind.School, label, step.Name, step.Text, Art: art);
    }
    static void Shuffle<T>(T[] items, Random random)
    {
        for (int i = items.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
