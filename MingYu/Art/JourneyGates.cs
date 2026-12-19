using Godot;
using System.Collections.Generic;

// Physical far-end gateway frames for branching rooms. They start as dim
// stone stations during the fight, remain dim while the exit symbols fly out
// of the last corpse, take the reward's colour when those symbols land, and
// pulse brighter once the single reward has been taken.
// A HUD overlay projects the floor sigil, beam and labels at the same point.
sealed class JourneyGates
{
    sealed class Gate
    {
        public readonly Node3D Root = new();
        public readonly List<MeshInstance3D> Stones = new(), Trims = new();
        public readonly StandardMaterial3D StoneMat, TrimMat, PortalMat;
        public readonly MeshInstance3D Portal;
        public Gate(Node3D parent)
        {
            StoneMat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
            TrimMat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
            PortalMat = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BlendMode = BaseMaterial3D.BlendModeEnum.Add,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled
            };
            parent.AddChild(Root);
            Add(-1.06f, 1.25f, 0, new Vector3(.22f, 2.5f, .32f), StoneMat);
            Add(1.06f, 1.25f, 0, new Vector3(.22f, 2.5f, .32f), StoneMat);
            Add(-1.06f, .22f, 0, new Vector3(.52f, .44f, .54f), StoneMat);
            Add(1.06f, .22f, 0, new Vector3(.52f, .44f, .54f), StoneMat);
            Add(0, 2.57f, 0, new Vector3(2.82f, .26f, .42f), StoneMat);
            Add(0, 2.78f, 0, new Vector3(3.28f, .13f, .55f), TrimMat);
            Add(0, 2.62f, .22f, new Vector3(1.72f, .055f, .035f), TrimMat);
            Add(-.86f, 1.25f, .18f, new Vector3(.06f, 1.82f, .055f), TrimMat);
            Add(.86f, 1.25f, .18f, new Vector3(.06f, 1.82f, .055f), TrimMat);
            // Small diamond crest above the lintel.
            var crest = Add(0, 3.02f, 0, new Vector3(.24f, .24f, .075f), TrimMat);
            crest.Rotation = new Vector3(0, 0, Mathf.Pi / 4);
            Portal = Add(0, 1.25f, .04f, new Vector3(1.62f, 2.12f, .035f), PortalMat);
            Portal.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            Root.Visible = false;
        }
        MeshInstance3D Add(float x, float y, float z, Vector3 size, Material material)
        {
            var mesh = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = size },
                MaterialOverride = material,
                Position = new Vector3(x, y, z),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            Root.AddChild(mesh);
            if (material == StoneMat) Stones.Add(mesh);
            else if (material == TrimMat) Trims.Add(mesh);
            return mesh;
        }
    }
    readonly Gate[] gates = new Gate[3];
    public JourneyGates(Node3D parent)
    {
        for (int i = 0; i < gates.Length; i++) gates[i] = new Gate(parent);
    }

    public void Clear()
    {
        foreach (var gate in gates) gate.Root.Visible = false;
    }

    public void Draw(Battle battle)
    {
        int count = battle.InExpedition ? battle.JourneyExits.Length : 0;
        bool awake = battle.InExpedition && battle.RoomClear.Triggered &&
            (battle.Cleared || battle.RoomClear.Elapsed >= RoomClearBeat.Arrival);
        bool active = awake && battle.Cleared && !battle.RoomClear.Active;
        for (int i = 0; i < gates.Length; i++)
        {
            var view = gates[i];
            bool visible = i < count && battle.JourneyRoom != null;
            view.Root.Visible = visible;
            if (!visible) continue;
            Vector2 point = battle.JourneyRoom.Layout.Gate(count, i);
            view.Root.Position = new Vector3(point.X, 0, point.Y);
            int tint = ExpeditionCatalog.Tint(battle.JourneyExits[i].Kind);
            Color bright = Shapes.C(tint);
            float pulse = .5f + .5f * Mathf.Sin((float)battle.WorldClock * 5.2f + i * .8f);
            if (!awake)
            {
                // Dormant: dark oiled bronze frame, faint cold glass. It is
                // visibly a station, but not yet an available choice.
                view.StoneMat.AlbedoColor = Shapes.C(0x283643);
                view.TrimMat.AlbedoColor = Shapes.C(0x385366);
                view.PortalMat.AlbedoColor = new Color(.24f, .39f, .46f, .10f);
                view.Portal.Scale = Vector3.One;
                continue;
            }
            float glow = active ? .99f + .1f * pulse : .77f + .16f * pulse;
            view.StoneMat.AlbedoColor = Shapes.C(0x26333f).Lerp(bright * .38f, .22f);
            view.TrimMat.AlbedoColor = new Color(
                Mathf.Clamp(bright.R * glow + .12f, 0, 1),
                Mathf.Clamp(bright.G * glow + .09f, 0, 1),
                Mathf.Clamp(bright.B * glow + .05f, 0, 1));
            view.PortalMat.AlbedoColor = new Color(bright.R, bright.G, bright.B,
                (active ? .34f : .16f) + .08f * pulse);
            view.Portal.Scale = new Vector3(1, .95f + .05f * pulse, 1);
        }
    }
}
