using Godot;

sealed class Controls
{
    // Replays feed the same event buffer without polling the user's desktop.
    public bool Replay { get; set; }
    bool dash, q, e, r, guardPressed, pressed, released, locked, drum;
    public void Reset()
    {
        drum = dash = q = e = r = guardPressed = pressed = released = false;
        locked = !Replay && Input.IsMouseButtonPressed(MouseButton.Left);
    }
    public void Read(InputEvent input)
    {
        if (input is InputEventMouseButton b)
        {
            if (b.ButtonIndex == MouseButton.Left) { pressed = b.Pressed || pressed; locked = false; }
            if (b.ButtonIndex == MouseButton.Right && !b.Pressed) released = true;
        }
        if (input is InputEventKey { Pressed: true, Echo: false } k)
        {
            switch (k.PhysicalKeycode)
            {
                case Key.Shift: case Key.Space: dash = true; break;
                case Key.F: guardPressed = true; break;
                case Key.G: drum = true; break;
                case Key.Q: q = true; break;
                case Key.E: e = true; break;
                case Key.R: r = true; break;
            }
        }
    }
    public Command Poll(Vector2 cursor)
    {
        int Down(Key k) => !Replay && Input.IsPhysicalKeyPressed(k) ? 1 : 0;
        Vector2 d = new(Down(Key.D) - Down(Key.A), Down(Key.S) - Down(Key.W));
        bool left = !Replay && Input.IsMouseButtonPressed(MouseButton.Left);
        if (!left) locked = false;
        var cmd = new Command(d, cursor, pressed || (!locked && left),
          !Replay && Input.IsMouseButtonPressed(MouseButton.Right), released, dash, Down(Key.F) > 0, q, e, r, guardPressed, drum);
        drum = dash = q = e = r = guardPressed = pressed = released = false;
        return cmd;
    }
}
