"""Low-poly mesh construction helpers for the field structures.

All parts are closed manifold islands. Geometry is assembled from explicit
vertices and faces, normals are recalculated per island, and the final mesh
is triangulated so the Blender source and GLB counts agree exactly.
"""
import math

import bmesh
import bpy
from mathutils import Matrix, Vector

from materials import PALETTE, get_material


def _vec(value):
    return Vector(tuple(value))


def _face_indices(face):
    return tuple(vertex.index for vertex in face.verts)


class Builder:
    """Accumulates named-material polygon islands into one static mesh."""

    def __init__(self):
        self.verts = []
        self.faces = []
        self.mats = []

    def add(self, verts, faces, mats):
        base = len(self.verts)
        self.verts.extend((float(x), float(y), float(z)) for x, y, z in verts)
        clean_faces = []
        for face in faces:
            indices = tuple(base + int(i) for i in face)
            if len(set(indices)) != len(indices):
                raise ValueError(f"Degenerate face with repeated vertex: {indices}")
            clean_faces.append(indices)
        if isinstance(mats, str):
            mats = [mats] * len(clean_faces)
        if len(mats) != len(clean_faces):
            raise ValueError("Every face needs exactly one material")
        for name in mats:
            if name not in PALETTE:
                raise KeyError(f"Unknown runtime material: {name}")
        self.faces.extend(clean_faces)
        self.mats.extend(mats)

    def merge(self, other, matrix: Matrix | None = None):
        if matrix is None:
            self.verts.extend(other.verts)
        else:
            self.verts.extend(tuple(matrix @ Vector(v)) for v in other.verts)
        base = len(self.verts) - len(other.verts)
        self.faces.extend(tuple(base + i for i in face) for face in other.faces)
        self.mats.extend(other.mats)

    @property
    def triangles(self):
        return sum(len(face) - 2 for face in self.faces)

    # ------------------------------------------------------------------ lofts
    def add_polygon_loft(self, profiles, band_mats, bottom_mat=None, top_mat=None):
        """Connect equal-length closed profiles into a faceted solid."""
        if len(profiles) < 2:
            raise ValueError("A loft needs at least two profiles")
        n = len(profiles[0])
        if any(len(profile) != n for profile in profiles):
            raise ValueError("All loft profiles must have the same vertex count")
        bands = len(profiles) - 1
        if len(band_mats) != bands:
            raise ValueError(f"Expected {bands} band materials, got {len(band_mats)}")
        verts = [point for profile in profiles for point in profile]
        faces = []
        mats = []
        for level in range(bands):
            band = band_mats[level]
            names = [band] * n if isinstance(band, str) else list(band)
            if len(names) != n:
                raise ValueError("Per-edge material list does not match profile size")
            for k in range(n):
                nk = (k + 1) % n
                faces.append((level * n + k, level * n + nk,
                              (level + 1) * n + nk, (level + 1) * n + k))
                mats.append(names[k])
        if bottom_mat is not None:
            faces.append(tuple(reversed(range(n))))
            mats.append(bottom_mat)
        if top_mat is not None:
            faces.append(tuple(bands * n + k for k in range(n)))
            mats.append(top_mat)
        self.add(verts, faces, mats)

    def add_regular_loft(self, rings, sides, phase, band_mats,
                         bottom_mat=None, top_mat=None, center=(0.0, 0.0)):
        """Loft regular polygons. `rings` is a list of (z, circumradius)."""
        cx, cy = center
        profiles = []
        for z, radius in rings:
            profiles.append([
                (cx + radius * math.cos(phase + 2.0 * math.pi * k / sides),
                 cy + radius * math.sin(phase + 2.0 * math.pi * k / sides), z)
                for k in range(sides)
            ])
        self.add_polygon_loft(profiles, band_mats, bottom_mat, top_mat)

    # ---------------------------------------------------------- plates, discs
    def add_disc_xz(self, cx, cz, radius, y0, y1, sides, mat,
                    phase=0.0, side_mat=None, cap_mat=None):
        rings = []
        for y in (y0, y1):
            rings.append([
                (cx + radius * math.cos(phase + 2.0 * math.pi * k / sides), y,
                 cz + radius * math.sin(phase + 2.0 * math.pi * k / sides))
                for k in range(sides)
            ])
        self.add_polygon_loft(rings, [side_mat or mat],
                              bottom_mat=cap_mat or mat, top_mat=cap_mat or mat)

    def add_plate_xz(self, points, y0, y1, mat, side_mat=None, cap_mat=None):
        profiles = [[(x, y0, z) for x, z in points], [(x, y1, z) for x, z in points]]
        self.add_polygon_loft(profiles, [side_mat or mat],
                              bottom_mat=cap_mat or mat, top_mat=cap_mat or mat)

    def add_ring_xz(self, cx, cz, r_outer, r_inner, y0, y1, segments, mat,
                    phase=0.0, side_mat=None, cap_mat=None):
        if r_inner <= 0 or r_outer <= r_inner:
            raise ValueError("Annulus radii must satisfy r_outer > r_inner > 0")
        n = segments
        verts = []
        for y in (y0, y1):
            for radius in (r_outer, r_inner):
                for k in range(n):
                    angle = phase + 2.0 * math.pi * k / n
                    verts.append((cx + radius * math.cos(angle), y,
                                  cz + radius * math.sin(angle)))

        def idx(layer, loop, k):
            return layer * 2 * n + loop * n + (k % n)

        faces = []
        mats = []
        for layer in (0, 1):
            for k in range(n):
                faces.append((idx(layer, 0, k), idx(layer, 0, k + 1),
                              idx(layer, 1, k + 1), idx(layer, 1, k)))
                mats.append(cap_mat or mat)
        for k in range(n):
            faces.append((idx(0, 0, k), idx(0, 0, k + 1),
                          idx(1, 0, k + 1), idx(1, 0, k)))
            mats.append(side_mat or mat)
            faces.append((idx(0, 1, k), idx(0, 1, k + 1),
                          idx(1, 1, k + 1), idx(1, 1, k)))
            mats.append(side_mat or mat)
        self.add(verts, faces, mats)

    # ----------------------------------------------------------- beveled boxes
    def add_beveled_box(self, loc, size, bevel, mat, bevel_mat=None, rot_z=0.0):
        """Axis-aligned box with a single-segment chamfer on every edge."""
        sx, sy, sz = (float(v) for v in size)
        if min(sx, sy, sz) <= 0:
            raise ValueError("Box dimensions must be positive")
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        rot = Matrix.Rotation(rot_z, 4, "Z")
        center = Vector(loc)
        for v in bm.verts:
            co = Vector((v.co.x * sx, v.co.y * sy, v.co.z * sz))
            v.co = rot @ co + center
        for f in bm.faces:
            f.material_index = 0
        if bevel > 0:
            if bevel > min(sx, sy, sz) * 0.45:
                raise ValueError("Bevel is too large for the box")
            result = bmesh.ops.bevel(
                bm, geom=list(bm.edges), offset=float(bevel), offset_type="OFFSET",
                segments=1, profile=0.5, affect="EDGES", clamp_overlap=True,
                loop_slide=True)
            for f in result["faces"]:
                f.material_index = 1 if bevel_mat else 0
        bm.verts.index_update()
        bm.faces.index_update()
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        verts = [tuple(v.co) for v in bm.verts]
        faces = [_face_indices(f) for f in bm.faces]
        mats = [bevel_mat if (bevel_mat and f.material_index == 1) else mat for f in bm.faces]
        bm.free()
        self.add(verts, faces, mats)

    # -------------------------------------------------------- bars and prisms
    def add_bar(self, p0, p1, width, depth, mat, normal_hint):
        """Closed rectangular bar from p0 to p1."""
        p0 = _vec(p0)
        p1 = _vec(p1)
        axis_vec = p1 - p0
        length = axis_vec.length
        if length <= 0:
            raise ValueError("Zero-length bar")
        u = axis_vec / length
        hint = _vec(normal_hint)
        normal = hint - u * hint.dot(u)
        if normal.length < 1e-7:
            raise ValueError("normal_hint is parallel to the bar")
        n = normal.normalized()
        w = n.cross(u).normalized()
        center = (p0 + p1) * 0.5
        hl, hw, hd = length * 0.5, width * 0.5, depth * 0.5

        def vert(su, sw, sn):
            return center + u * (hl * su) + w * (hw * sw) + n * (hd * sn)

        def vid(su, sw, sn):
            return (4 if su > 0 else 0) + (2 if sw > 0 else 0) + (1 if sn > 0 else 0)

        verts = [tuple(vert(su, sw, sn)) for su in (-1, 1) for sw in (-1, 1) for sn in (-1, 1)]
        faces = []
        for su in (-1, 1):
            faces.append((vid(su, -1, -1), vid(su, 1, -1), vid(su, 1, 1), vid(su, -1, 1)))
        for sw in (-1, 1):
            faces.append((vid(-1, sw, -1), vid(-1, sw, 1), vid(1, sw, 1), vid(1, sw, -1)))
        for sn in (-1, 1):
            faces.append((vid(-1, -1, sn), vid(1, -1, sn), vid(1, 1, sn), vid(-1, 1, sn)))
        self.add(verts, faces, mat)

    def add_prism_between(self, p0, p1, radius, sides, mat, normal_hint, phase=0.0,
                          cap_mat=None):
        """Faceted polygon prism; used for raised tile ridges on the wall roof."""
        p0 = _vec(p0)
        p1 = _vec(p1)
        axis_vec = p1 - p0
        length = axis_vec.length
        if length <= 0:
            raise ValueError("Zero-length prism")
        u = axis_vec / length
        hint = _vec(normal_hint)
        normal = hint - u * hint.dot(u)
        if normal.length < 1e-7:
            raise ValueError("normal_hint is parallel to the prism")
        n = normal.normalized()
        b = u.cross(n).normalized()
        rings = []
        for center in (p0, p1):
            rings.append([
                tuple(center + radius * (math.cos(phase + 2.0 * math.pi * k / sides) * n
                                         + math.sin(phase + 2.0 * math.pi * k / sides) * b))
                for k in range(sides)
            ])
        self.add_polygon_loft(rings, [mat], cap_mat or mat, cap_mat or mat)

    # --------------------------------------------------------- special solids
    def add_octahedron(self, center, rx, ry, rz_top, rz_bot, mat):
        cx, cy, cz = center
        verts = [
            (cx, cy, cz + rz_top),
            (cx + rx, cy, cz),
            (cx, cy + ry, cz),
            (cx - rx, cy, cz),
            (cx, cy - ry, cz),
            (cx, cy, cz - rz_bot),
        ]
        faces = []
        ring = [1, 2, 3, 4]
        for k in range(4):
            faces.append((0, ring[k], ring[(k + 1) % 4]))
            faces.append((5, ring[(k + 1) % 4], ring[k]))
        self.add(verts, faces, mat)

    def add_extruded_profile_x(self, x0, x1, profile_yz, edge_mats,
                               cap_start_mat, cap_end_mat=None):
        """Extrude a simple closed (y,z) profile along local X."""
        n = len(profile_yz)
        if len(edge_mats) != n:
            raise ValueError(f"Expected {n} edge materials, got {len(edge_mats)}")
        verts = [(x0, y, z) for y, z in profile_yz] + [(x1, y, z) for y, z in profile_yz]
        faces = []
        mats = []
        for k in range(n):
            nk = (k + 1) % n
            faces.append((k, nk, n + nk, n + k))
            mats.append(edge_mats[k])
        faces.append(tuple(reversed(range(n))))
        mats.append(cap_start_mat)
        faces.append(tuple(n + k for k in range(n)))
        mats.append(cap_end_mat or cap_start_mat)
        self.add(verts, faces, mats)

    # --------------------------------------------------------------- finalise
    def to_object(self, name, collection, metadata=None):
        if not self.faces:
            raise ValueError(f"{name} has no geometry")
        mesh = bpy.data.meshes.new(f"{name}Mesh")
        mesh.from_pydata(self.verts, [], self.faces)
        mesh.update(calc_edges=True)
        used = []
        for mat_name in self.mats:
            if mat_name not in used:
                used.append(mat_name)
        for mat_name in used:
            mesh.materials.append(get_material(mat_name))
        lookup = {mat_name: i for i, mat_name in enumerate(used)}
        for poly, mat_name in zip(mesh.polygons, self.mats):
            poly.material_index = lookup[mat_name]
            poly.use_smooth = False

        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bmesh.ops.triangulate(bm, faces=list(bm.faces), quad_method="BEAUTY", ngon_method="BEAUTY")
        bm.faces.ensure_lookup_table()
        bm.edges.ensure_lookup_table()
        bm.verts.ensure_lookup_table()
        bad_edges = [e for e in bm.edges if not e.is_manifold]
        if bad_edges:
            raise RuntimeError(f"{name}: {len(bad_edges)} non-manifold edges")
        unwelded = [e for e in bm.edges if not e.is_contiguous]
        if unwelded:
            raise RuntimeError(f"{name}: {len(unwelded)} edges with inconsistent normals")
        volume = bm.calc_volume(signed=True)
        if volume <= 1e-8:
            raise RuntimeError(f"{name}: signed volume is not outward ({volume})")
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()
        for poly in mesh.polygons:
            poly.use_smooth = False
        obj = bpy.data.objects.new(name, mesh)
        collection.objects.link(obj)
        obj.location = (0.0, 0.0, 0.0)
        obj.rotation_euler = (0.0, 0.0, 0.0)
        obj.scale = (1.0, 1.0, 1.0)
        if metadata:
            for key, value in metadata.items():
                obj[key] = value
        return obj


def bounds(mesh):
    xs = [v.co.x for v in mesh.vertices]
    ys = [v.co.y for v in mesh.vertices]
    zs = [v.co.z for v in mesh.vertices]
    return (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs))
