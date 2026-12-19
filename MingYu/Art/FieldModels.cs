using Godot;

// Cached prefabs for the new static props. Models live outside this class and
// are authored in Blender; the runtime simply instances them under each arena.
static class FieldModels
{
    static PackedScene crate, barrel, pillar, wall;
    public static Node3D Crate() => Make(ref crate, "res://Art/FieldProps/Crate.glb");
    public static Node3D Barrel() => Make(ref barrel, "res://Art/FieldProps/Barrel.glb");
    public static Node3D Pillar() => Make(ref pillar, "res://Art/FieldStructures/StonePillar.glb");
    public static Node3D Wall() => Make(ref wall, "res://Art/FieldStructures/StoneWall.glb");

    static Node3D Make(ref PackedScene cached, string path)
    {
        cached ??= ArtSource.Prefab(path);
        var node = cached.Instantiate<Node3D>();
        Tune(node);
        return node;
    }

    // The imported PBR models receive the scene's directional moon and custom
    // lit floor, but no environment reflection probe. A modest self-fill keeps
    // their south faces legible in the night palette without flattening them.
    static void Tune(Node node)
    {
        if (node is MeshInstance3D mesh && mesh.Mesh != null)
        {
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                if (mesh.Mesh.SurfaceGetMaterial(i) is not BaseMaterial3D mat) continue;
                var a = mat.AlbedoColor;
                mat.EmissionEnabled = true;
                mat.Emission = new Color(
                    0.36f + Mathf.Min(a.R, 1f) * 0.52f,
                    0.33f + Mathf.Min(a.G, 1f) * 0.52f,
                    0.30f + Mathf.Min(a.B, 1f) * 0.52f);
                if (mat.AlbedoTexture != null)
                {
                    mat.EmissionTexture = mat.AlbedoTexture;
                    mat.EmissionOperator = BaseMaterial3D.EmissionOperatorEnum.Multiply;
                    mat.EmissionEnergyMultiplier = .58f;
                }
                else mat.EmissionEnergyMultiplier = .46f;
                if (mat.Metallic > .2f) mat.Metallic *= .48f;
                mat.Roughness = Mathf.Clamp(mat.Roughness, .46f, .94f);
            }
        }
        foreach (Node child in node.GetChildren()) Tune(child);
    }
}
