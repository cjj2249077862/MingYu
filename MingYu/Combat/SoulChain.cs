using Godot;
using System.Collections.Generic;

sealed partial class Battle
{
    // A wave owns one queue. Claim targets at enqueue time so simultaneous
    // neighbours cannot schedule the same soul twice, even after it dies.
    sealed class Song(int rank)
    {
        public readonly int Rank = rank;
        public readonly HashSet<int> Seen = new();
        public readonly Queue<(Mob host, Vector2 point)> Notes = new();
        public readonly List<(Vector2 point, float delay, bool repeat)> Echoes = new();
        public readonly List<(Mob host, Vector2 point, float left)> Ringing = new();
        public float Wait = .06f;
        public int Count;
        public bool Enqueue(Mob e)
        {
            if (Seen.Count >= 18 || !Seen.Add(e.Id)) return false;
            Notes.Enqueue((e, e.Pos));
            return true;
        }
    }

    readonly List<Song> songs = new();
    public int LastChain { get; private set; }
    public float ChainTime { get; private set; }

    void StartSong(Song song)
    {
        songs.Add(song);
        LastChain = 0; ChainTime = 0;
        foreach (var (_, at) in song.Notes)
            Fx(Effect.SoulPath, Player.Pos, 1, .23f, 0xda90ff, end: at);
    }

    void Sing(float dt)
    {
        for (int i = songs.Count - 1; i >= 0; i--)
        {
            var s = songs[i];
            for (int j = s.Echoes.Count - 1; j >= 0; j--)
            {
                var (at, delay, repeat) = s.Echoes[j];
                if (delay > dt) { s.Echoes[j] = (at, delay - dt, repeat); continue; }
                s.Echoes.RemoveAt(j);
                BurstAt(at, repeat ? 2.54f : 3.74f, repeat ? 154 : 88, Effect.SoulFall, 0xff9bdc);
                if (repeat) Accent(Sound.SoulHigh);
            }
            s.Wait -= dt;
            if (s.Wait <= .00001f && s.Notes.Count > 0)
            {
                var (host, at) = s.Notes.Dequeue();
                // Freeze the source position on impact. A lethal direct E
                // removes the actor from Foes before its soul can ring.
                s.Count++; s.Wait = .104f;
                LastChain = s.Count; ChainTime = 1.05f;
                RingSoul(s, host, at);
            }
            // A neighbour may kill a host one beat after its own note.
            // Each visible bell can produce at most one death echo.
            for (int j = s.Ringing.Count - 1; j >= 0; j--)
            {
                var (host, point, left) = s.Ringing[j];
                if (!host.Alive) s.Echoes.Add((point, .164f, false));
                else if (left > dt) { s.Ringing[j] = (host, point, left - dt); continue; }
                s.Ringing.RemoveAt(j);
            }
            if (s.Notes.Count == 0 && s.Echoes.Count == 0 && s.Ringing.Count == 0) songs.RemoveAt(i);
        }
    }

    void RingSoul(Song s, Mob host, Vector2 at)
    {
        const float radius = 3.12f;
        int group = --secondary;
        Fx(Effect.SoulRing, at, radius, .39f, 0xd996ff);
        Accent((s.Count % 3) switch { 1 => Sound.SoulLow, 2 => Sound.SoulMid, _ => Sound.SoulHigh }, .085f);
        foreach (var e in Foes)
        {
            if (!e.Alive || e.SpawnTime > 0) continue;
            bool source = e == host;
            if (!source && e.Pos.DistanceTo(at) > radius + e.Radius * .32f) continue;
            if (!source && s.Rank >= 2 && s.Enqueue(e))
                Fx(Effect.SoulPath, at, 1, .245f, 0xdfadff, end: e.Pos);
            SecondaryHit(e, source ? 134 : 108, at, group, .94f);
        }
        if (s.Rank >= 3) s.Ringing.Add((host, at, .39f));
        if (s.Rank >= 4 && s.Count == 5)
        {
            SoundAt(Sound.Chorus);
            Fx(Effect.Choir, at, 7, .62f, 0xf4c1ff);
            int choir = --secondary;
            foreach (var e in Foes)
            {
                if (!e.Alive || e.SpawnTime > 0) continue;
                Fx(Effect.SoulPath, at, 1.25f, .34f, 0xffdae8, end: e.Pos);
                SecondaryHit(e, 162, at, choir, 1.14f);
            }
        }
        if (s.Rank >= 5 && host.Tough)
        {
            s.Echoes.Add((at, .17f, true));
            s.Echoes.Add((at, .34f, true));
        }
    }
}
