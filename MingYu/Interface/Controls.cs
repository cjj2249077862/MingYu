using Godot;

sealed class Controls
{
    bool dash, q, e, r, guardPressed, pressed, released, locked;
    public void Reset()
    {
        dash = q = e = r = guardPressed = pressed = released = false;
        locked = Input.IsMouseButtonPressed(MouseButton.Left);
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
                case Key.Q: q = true; break;
                case Key.E: e = true; break;
                case Key.R: r = true; break;
            }
        }
    }
    public Command Poll(Vector2 cursor)
    {
        int Down(Key k) => Input.IsPhysicalKeyPressed(k) ? 1 : 0;
        Vector2 d = new(Down(Key.D) - Down(Key.A), Down(Key.S) - Down(Key.W));
        if (!Input.IsMouseButtonPressed(MouseButton.Left)) locked = false;
        var cmd = new Command(d, cursor, pressed || (!locked && Input.IsMouseButtonPressed(MouseButton.Left)),
          Input.IsMouseButtonPressed(MouseButton.Right), released, dash, Down(Key.F) > 0, q, e, r, guardPressed);
        dash = q = e = r = guardPressed = pressed = released = false;
        return cmd;
    }
}
