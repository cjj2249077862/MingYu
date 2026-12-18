using System.Collections.Generic;
using Godot;
using static System.MathF;

// Keep damage from the same stroke together. A gold detonation and a plain
// hit, or a later swing with the same damage, still get separate readouts.
partial class Hud
{
    sealed class StrikeNumber(Notice n)
    {
        public readonly Notice First = n;
        public int Count = 1;
        public Vector2 Anchor = n.At;
        public float Age;
        public Vector2 Pixel;
    }
    readonly List<StrikeNumber> numbers = new();

    void CountHit(Notice n)
    {
        foreach (var entry in numbers)
        {
            var old = entry.First;
            if (old.Text != n.Text || old.Tint != n.Tint) continue;
            if (old.StrikeId != n.StrikeId)
            {
                // Only nearby passive procs can share a label. Keep the
                // original strike IDs and feedback for all player attacks.
                if (old.StrikeId >= 0 || n.StrikeId >= 0 || entry.Age > .24f ||
                    n.At.DistanceSquaredTo(entry.Anchor) > 18) continue;
            }
            entry.Count++;
            entry.Anchor.X += (n.At.X - entry.Anchor.X) / entry.Count;
            entry.Anchor.Y = Min(entry.Anchor.Y, n.At.Y);
            entry.Age = Min(entry.Age, .18f);
            return;
        }
        numbers.Add(new(n));
    }

    void TickNumbers(float dt)
    {
        for (int i = numbers.Count - 1; i >= 0; i--)
        {
            numbers[i].Age += dt;
            if (numbers[i].Age >= .49f) numbers.RemoveAt(i);
        }
    }

    void DrawNumbers()
    {
        if (!Settings.Numbers) return;
        for (int i = numbers.Count - 1; i >= 0; i--)
        {
            var entry = numbers[i];
            var n = entry.First;
            float fade = Clamp((.49f - entry.Age) / .21f);
            float punch = Clamp(1 - entry.Age / .138f);
            var pos = P(entry.Anchor, 4.26f + entry.Age * 1.45f);
            if (n.StrikeId < 0) pos.Y -= 24;
            for (int j = numbers.Count - 1; j > i; j--)
            {
                var newer = numbers[j].Pixel;
                if (Abs(pos.X - newer.X) < 132 && Abs(pos.Y - newer.Y) < 37) pos.Y = newer.Y - 37;
            }
            entry.Pixel = pos;
            string value = entry.Count == 1 ? n.Text : $"{n.Text} ×{entry.Count}";
            Label(value, pos.X, pos.Y, (int)((n.StrikeId < 0 ? 22 : 25) * n.Radius + 5 * punch), n.Tint, 1, a: fade);
        }
    }
}
