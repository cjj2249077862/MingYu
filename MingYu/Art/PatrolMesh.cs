using Godot;
using System;
using System.Collections.Generic;

// Most of each ghost soldier is rigid. UV2 holds a bind index plus one
// optional neighbour; only seams and the hem need a second influence.
sealed class PatrolMesh
{
    public const int Capacity = 26;
    public readonly Transform3D[] Bind;
    public readonly int[] Joint;
    readonly Dictionary<Mesh,ArrayMesh> surfaces = new();

    public PatrolMesh(Skeleton3D rig,MeshInstance3D[] parts)
    {
        Skin skeleton = parts[0].Skin;
        int n = skeleton.GetBindCount();
        if (n == 0 || n > Capacity) throw new InvalidOperationException("Guard exceeds palette capacity");
        Bind = new Transform3D[n];
        Joint = new int[n];
        for (int i=0; i<n; i++)
        {
            Bind[i] = skeleton.GetBindPose(i);
            using var name = skeleton.GetBindName(i);
            Joint[i] = name.IsEmpty ? skeleton.GetBindBone(i) : rig.FindBone(name);
            if (Joint[i]<0) throw new InvalidOperationException($"Missing guard bone {name}");
        }
        foreach (var part in parts)
        {
            if (part.Skin != skeleton || !part.Transform.IsEqualApprox(Transform3D.Identity))
                throw new InvalidOperationException("Body and weapon must share one bind space");
            surfaces[part.Mesh] = Prepare(part.Mesh,n);
        }
    }

    static ArrayMesh Prepare(Mesh source,int n)
    {
        var baked = new ArrayMesh();
        for (int j=0; j<source.GetSurfaceCount(); j++)
        {
            using var arrays = source.SurfaceGetArrays(j);
            int[] bones = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
            float[] weights = arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();
            int count = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
            if (bones.Length!=count*4 || weights.Length!=bones.Length)
                throw new InvalidOperationException($"Missing skin data in {source.ResourceName}");
            var binding = new Vector2[count];
            for (int i=0; i<count; i++)
            {
                int a=i*4, b=a+1;
                if (weights[a]<weights[b]) (b,a)=(a,b);
                float total=weights[a]+weights[b];
                if (total<.9998f || (uint)bones[a]>=n || (uint)bones[b]>=n)
                    throw new InvalidOperationException($"Invalid patrol weights in {source.ResourceName} at {i}");
                // Store the smaller weight (<1) in the fraction of the second joint.
                binding[i] = new(bones[a],weights[b]>0 ? bones[b]+weights[b]/total : 0);
            }
            arrays[(int)Mesh.ArrayType.TexUV2] = binding;
            arrays[(int)Mesh.ArrayType.Bones] = default(Variant);
            arrays[(int)Mesh.ArrayType.Weights] = default(Variant);
            baked.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        }
        return baked;
    }

    public void Install(ShaderMaterial material,MeshInstance3D[] parts)
    {
        foreach (var part in parts)
        {
            // The compact surface has the original vertices, normals and faces.
            // Avoid also asking the compatibility renderer to deform it.
            part.Skeleton = new NodePath("");
            part.Skin = null;
            part.Mesh = surfaces[part.Mesh];
            part.MaterialOverride = material;
        }
    }
}
