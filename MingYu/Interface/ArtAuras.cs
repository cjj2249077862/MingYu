using Godot;
using static System.MathF;

partial class Hud
{
    int ArtStatus()
    {
        int row = 0;
        foreach (var school in Disciplines.Schools)
        {
            int rank = H.Arts[school];
            if (rank == 0) continue;
            int tint = Disciplines.Tint(school);
            int y = 140 + row++ * 30;
            Box(24, y - 14, 253, 28, Black, .81f);
            Box(24, y - 14, 3, 28, tint);
            Label($"{Disciplines.Name(school)}  {rank}阶", 37, y, 18, tint);
            for (int j = 0; j < Disciplines.Limit; j++)
                Diamond(130 + 13 * j, y, 4.8f, j < rank ? tint : 0x415565);
            Label(Disciplines.Step(school, rank).Name, 263, y, 17, Cream, 2);
        }
        if (B.ChainTime > 0 && B.LastChain >= 2)
        {
            float fade = Clamp(B.ChainTime * 3.5f);
            int tint = Disciplines.Tint(Art.Soul);
            Label($"共鸣  ×{B.LastChain}", 1544, 251, 30, tint, 2, true, fade);
            Line(1414, 275, 1414 + 124 * Clamp(B.ChainTime), 275, tint, 2, fade);
        }
        return row + 1;
    }

    void ArtAuras()
    {
        if (!H.Arts.Active) return;
        var wheel = B.Orbit;
        if (wheel.Count > 0)
        {
            bool rushing = wheel.Rush > 0;
            int color = rushing ? 0xaefff1 : 0x4edbc8;
            Ellipse(H.Pos, OrbitState.Radius, color, .34f, 1.7f);
            for (int i = 0; i < wheel.Count; i++)
            {
                float end = wheel.Phase + i * Tau / wheel.Count;
                float trail = rushing ? 1.31f : 1.03f;
                var ground = P(wheel.Points[i], .03f);
                Dot(ground.X, ground.Y, 9, Ink, .38f);
                for (int j = 0; j < 4; j++)
                {
                    float a = end - j * trail * .241f;
                    float h = 1 + .13f * Sin(a * 2);
                    Ellipse(H.Pos, OrbitState.Radius, color, .33f - j * .072f, 10 - j * 2, a - .26f * trail, a, h);
                    Ellipse(H.Pos, OrbitState.Radius + .173f, 0xd6fff7, .82f - j * .17f, 2, a - .26f * trail, a, h);
                }
            }
        }
        int rank = H.Arts[Art.Mountain];
        if (rank > 0 && (H.Action == Move.Charge && H.Full || H.Action == Move.Heavy && H.Full && !H.Connected))
        {
            var at = H.Pos + (H.Action == Move.Charge ? H.Face : H.Locked) * 1.64f;
            float r = MountainState.Radius(rank);
            for (int j = 0; j < 12; j++)
            {
                float a = H.Face.Angle() + j * PI / 6;
                Ellipse(at, r, 0xffb55a, .77f, 2.8f, a - .16f, a + .16f);
                var v = Vector2.FromAngle(a);
                Ray(P(at + v * r), P(at + v * (r - .27f)), 4.5f, 0xffce86, .85f);
            }
        }
        var m = B.Mountain;
        if (m.Rank == 5 && m.Age > .22f && m.Age < MountainState.Landing)
        {
            float t = (m.Age - .22f) / (MountainState.Landing - .22f);
            Ellipse(m.Site, 1.6f + (1 - t) * 2.8f, 0xffb75e, t * .89f, 5);
            for (int i = 0; i < 8; i++)
            {
                var d = Vector2.FromAngle(i * PI / 4);
                var from = P(m.Site + d * 1.58f, 5.3f * (1 - t * t));
                Ray(from, from + Vector2.Up * (42 + 115 * t), 3.18f, Gold, t * .82f);
            }
        }
    }
}
