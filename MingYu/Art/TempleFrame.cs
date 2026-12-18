using Godot;
using static System.MathF;

// The drill always keeps a still frame. The campaign temple has room for
// both actors to run, so reserve the space above the king as he approaches
// the upper edge. Only their feet drive this frame, never the moving blade.
static class TempleFrame
{
    public static readonly Vector2 Drill = new(0, -2.04f);

    static float Excess(float distance)
    {
        float d = Max(distance, 0);
        return d < .8f ? d*d/1.6f : d-.4f;
    }

    public static Vector2 Focus(Vector2 center, Vector2 previous, Vector2 hero, Vector2 king, float dt)
    {
        var delta = king - center;
        // The side rails leave about 6 m between the king and the center.
        // At the back rail the outstretched arm needs more vertical room.
        float dx = CopySign(Excess(Abs(delta.X) - 5.6f), delta.X);
        float dz = Excess(delta.Y - 3.92f) - Excess(-delta.Y - .8f);
        var target = center + new Vector2(dx,dz);
        target.X = Mathf.Clamp(target.X, hero.X - 10.7f, hero.X + 10.7f);
        target.Y = Mathf.Clamp(target.Y, hero.Y - 7.42f, hero.Y + 5.8f);
        return previous.MoveToward(target, dt * 11.2f);
    }
}
