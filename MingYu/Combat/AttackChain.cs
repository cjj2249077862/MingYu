// Read-only description of a combo the enemy has already committed to.
// The two-hit mobs use Next for the opening and Strike.Follow for the return.
// The awakened King also carries its remaining FollowUps in BossMind, allowing
// the same warning to number a three-hit chain without changing its combat
// rules. Presentation only reads this state; it never decides a strike.
readonly record struct AttackChainState(int Total, int Hit, bool Handoff)
{
    public static readonly AttackChainState None = default;
    public bool Active => Total > 0;
    public bool IsFollowUp => Hit > 1;
}

static class EnemyAttackChain
{
    public static AttackChainState Read(Mob foe)
    {
        if (foe == null || !foe.Alive || foe.Lamp ||
            foe.Intent is not (Intent.Wind or Intent.Strike or Intent.Impact))
            return AttackChainState.None;
        if (foe.Boss && foe.Mind != null) return Awakened(foe, foe.Mind);
        // Once the opening hit resolves, only the committed follow-up
        // remains. Move the count on immediately so the warning stays live
        // through hit stop while the player decides to press E.
        if (foe.Intent == Intent.Impact)
            return foe.Next && foe.Attack != Strike.Follow ? new(2, 2, true) : AttackChainState.None;
        if (foe.Attack == Strike.Follow) return new(2, 2, false);
        return foe.Next ? new(2, 1, false) : AttackChainState.None;
    }

    static AttackChainState Awakened(Mob foe, BossMind mind)
    {
        int total, hit;
        switch (foe.Attack)
        {
            case Strike.Cleave:
                if (!foe.Next || mind.FollowUps <= 0) return AttackChainState.None;
                total = 1 + mind.FollowUps; hit = 1; break;
            case Strike.Follow:
                // Follow is the first return; FollowUps counts those still
                // owed after it (zero for Double, one for Triple).
                total = 2 + mind.FollowUps; hit = 2; break;
            case Strike.Verdict:
                total = hit = 3; break;
            default:
                return AttackChainState.None;
        }
        if (foe.Intent == Intent.Impact)
        {
            if (!foe.Next) return AttackChainState.None;
            hit++;
            if (hit > total) return AttackChainState.None;
            return new(total, hit, true);
        }
        return hit <= total ? new(total, hit, false) : AttackChainState.None;
    }
}
