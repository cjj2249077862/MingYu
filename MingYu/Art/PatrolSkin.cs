using Godot;

// Animated bones and weapon sockets stay in the scene. Only the vertex
// transforms are applied in the shader. Recycle one palette per actor.
sealed class PatrolSkin
{
    static readonly Shader shade = GD.Load<Shader>("res://Art/Market/Patrol.gdshader");
    static readonly StringName Lamps="lamplight", Jade="jade", Wind="wind", Ember="ember",
        Flash="impact_flash", Matrices="palette";
    readonly ShaderMaterial paint = new() { Shader=shade };
    readonly PatrolMesh mesh;
    readonly Skeleton3D rig;
    readonly Vector4[] buffer = new Vector4[3*PatrolMesh.Capacity];

    public PatrolSkin(Skeleton3D rig, PatrolMesh mesh, MeshInstance3D[] parts)
    {
        this.rig = rig;
        this.mesh = mesh;
        mesh.Install(paint,parts);
    }

    public void Reset()
    {
        paint.SetShaderParameter(Lamps,StreetLight.Paint.GetShaderParameter(Lamps));
        paint.SetShaderParameter(Jade,StreetLight.Paint.GetShaderParameter(Jade));
    }

    public void Apply(bool flash)
    {
        for (int i=0; i<mesh.Joint.Length; i++)
        {
            Transform3D t = rig.GetBoneGlobalPose(mesh.Joint[i])*mesh.Bind[i];
            var b = t.Basis;
            buffer[i*3] = new(b.X.X,b.Y.X,b.Z.X,t.Origin.X);
            buffer[i*3+1] = new(b.X.Y,b.Y.Y,b.Z.Y,t.Origin.Y);
            buffer[i*3+2] = new(b.X.Z,b.Y.Z,b.Z.Z,t.Origin.Z);
        }
        paint.SetShaderParameter(Wind,StreetLight.Paint.GetShaderParameter(Wind));
        paint.SetShaderParameter(Ember,StreetLight.Paint.GetShaderParameter(Ember));
        paint.SetShaderParameter(Flash,flash ? .28f : 0);
        using Variant palette = buffer;
        paint.SetShaderParameter(Matrices,palette);
    }
}
