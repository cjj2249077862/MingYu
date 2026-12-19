using Godot;
using System;
using System.Collections.Generic;

// The centre guides movement. An optional wing places a small detachment in
// an adjoining hall without requiring the player to clear a dead end.
readonly record struct Encounter(Vector2 Center, Vector2? Wing = null);

sealed class ExpeditionLayout
{
    public readonly Vector2 Entry, Forward;
    public readonly Vector2[] Gates;
    public readonly Encounter[] Stations;
    public Vector2 Face => Stations[0].Center - Entry;
    public Vector2 BossPoint => Stations[0].Center;
    public float Progress(Vector2 point) => (point - Entry).Dot(Forward);

    public ExpeditionLayout(Vector2 entry, Vector2 exit, params Encounter[] approach)
    {
        Entry = entry;
        Forward = (exit - entry).Normalized();
        Gates = [exit + Vector2.Left * 4, exit, exit + Vector2.Right * 4];
        Stations = [.. approach, new(exit - Forward * 2.5f)];
    }

    // Keep the original head-on arena and spawn distance for the three duels.
    public ExpeditionLayout(Vector2 entry, Vector2 boss)
    {
        Entry = entry;
        Forward = (boss - entry).Normalized();
        Gates = [];
        Stations = [new(boss)];
    }

    public Vector2 Gate(int count, int slot)
    {
        if (count <= 0 || slot < 0 || slot >= count) throw new ArgumentOutOfRangeException(nameof(slot));
        if (count == 1) return Gates[1];
        return count == 2 ? Gates[slot == 0 ? 0 : 2] : Gates[slot];
    }
}

static class ExpeditionPaths
{
    static Vector2 P(float x, float y) => new(x, y);
    static Encounter At(float x, float y) => new(P(x, y));
    static Encounter Split(float x, float y, float wx, float wy) => new(P(x, y), P(wx, wy));

    static ExpeditionLayout Court(int s) => new(P(s * 24, 8), P(0, -16.5f),
        At(s * 17, 5), Split(s * 9, 0, s * 13, -6), At(s * 3, -8));
    static ExpeditionLayout Bridge(int s) => new(P(s * 10, 24), P(-s * 5, -24),
        At(s * 6, 18), At(0, 10), Split(-s * 5, 3, -s * 12, 1),
        Split(0, -5, s * 9, -6), At(-s * 2, -14));
    static ExpeditionLayout Shrines(int s) => new(P(s * 18, 15), P(0, -23),
        At(s * 17, 8), At(s * 17, -1), Split(s * 10, -10, s * 5, -6), At(s * 2, -14));
    static ExpeditionLayout Stage(int s) => new(P(s * 23, 6), P(-s * 3, -14),
        At(s * 16, 5), Split(s * 9, 4, s * 6, 9), At(s * 4, 0), At(s * 2, -7));
    static ExpeditionLayout Steps(int s) => new(P(s * 27, 17), P(-s * 16, -16.5f),
        At(s * 21, 17), At(s * 13, 12), Split(s * 6, 7, s * 1, 10),
        At(-s * 1, -3), Split(-s * 9, -10, -s * 15, -9));
    static ExpeditionLayout Temple(int s) => new(P(s * 25, 0), P(0, -20),
        At(s * 18, 2), Split(s * 10, 0, s * 6, 4), At(s * 3, -8));

    // Symmetric arenas use the opposite wing for the elite visit. The four
    // irregular streets need independent approaches around their corners.
    static readonly Dictionary<Site, (ExpeditionLayout normal, ExpeditionLayout elite)> Routes = new()
    {
        [Site.Crossroads] = (
            new(P(-23, 16), P(5, -21), At(-18, 10), Split(-10, 4, -19, 1), At(-1, -2), At(3, -10)),
            new(P(27, 0), P(-2, -21), At(20, -3), At(12, -2), Split(5, -6, 8, -11), At(0, -13))),
        [Site.LanternRow] = (
            new(P(20, 19), P(-24, -12), At(13, 17), At(5, 13), At(0, 5),
                Split(-7, -2, -3, -8), At(-15, -6)),
            new(P(30, 4), P(-2, -20), At(23, 1), At(15, 2), Split(6, -1, 8, -7), At(1, -10))),
        [Site.SealedCourt] = (Court(-1), Court(1)),
        [Site.Bridgehead] = (Bridge(-1), Bridge(1)),
        [Site.Causeway] = (
            new(P(19, 17), P(-4, -23), At(13, 14), At(6, 9), At(0, 4),
                Split(-6, -3, -12, -4), At(-3, -12)),
            new(P(-22, 18), P(5, -22), At(-16, 13), Split(-12, 5, -6, 8), At(-4, -1),
                At(1, -8), At(6, -15))),
        [Site.AgainstFlow] = (
            new(P(26, 12), P(-13, -20), At(23, 5), At(14, 0), Split(6, 2, 2, 7),
                At(-2, -2), At(-9, -11)),
            new(P(-26, 5), P(10, -18), At(-18, 1), At(-11, -3), Split(-2, -5, -5, -11), At(4, -10))),
        [Site.SpiritMarket] = (Shrines(1), Shrines(-1)),
        [Site.Playhouse] = (Stage(-1), Stage(1)),
        [Site.Stairway] = (Steps(-1), Steps(1)),
        [Site.Sanctuary] = (Temple(1), Temple(-1))
    };

    static readonly Dictionary<Site, ExpeditionLayout> Duels = new()
    {
        [Site.Sanctuary] = new(P(0, 19), P(0, -3)),
        [Site.Playhouse] = new(P(0, 20), P(3, -2)),
        [Site.Stairway] = new(P(0, 25), P(0, 2))
    };

    public static ExpeditionLayout For(Site site, ExpeditionRoomKind kind) => kind switch
    {
        ExpeditionRoomKind.Normal => Routes[site].normal,
        ExpeditionRoomKind.Elite => Routes[site].elite,
        _ => Duels[site]
    };
}
