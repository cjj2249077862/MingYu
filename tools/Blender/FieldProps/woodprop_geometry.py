"""Low-poly construction kit for the sealed crate and wine cask.

Everything is built from closed bevelled boxes, clipped timber boards,
low-sided turned solids and six-sided rivet heads.  No modifiers remain
on the finished assets and all transforms live in the vertices, so both
the editable parts and the exported single meshes share the same space.
"""
from __future__ import annotations

import math
import random
from collections import OrderedDict
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

UV_TILE_U = 0.92
UV_TILE_V = 0.58
FONT_PATH = Path("C:/Windows/Fonts/simkai.ttf")


# ---------------------------------------------------------------------------
# UV helpers
# ---------------------------------------------------------------------------
def ensure_uv(mesh: bpy.types.Mesh) -> bpy.types.MeshUVLoopLayer:
    layer = mesh.uv_layers.get("UVMap")
    if layer is None:
        layer = mesh.uv_layers.new(name="UVMap")
    return layer


def assign_oriented_uv(obj, grain=(1.0, 0.0, 0.0), tile_u=UV_TILE_U, tile_v=UV_TILE_V,
                       offset=(0.0, 0.0)):
    """Meter-based projection along a chosen grain.  U always follows the grain."""
    mesh = obj.data
    uv_layer = ensure_uv(mesh)
    g = Vector(grain).normalized()
    for poly in mesh.polygons:
        n = Vector(poly.normal).normalized()
        across = n.cross(g)
        if across.length < 0.12:
            fallback = Vector((0.0, 1.0, 0.0)) if abs(g.y) < 0.8 else Vector((1.0, 0.0, 0.0))
            across = n.cross(fallback)
            if across.length < 0.12:
                across = Vector((1.0, 0.0, 0.0))
        across.normalize()
        for loop_index in poly.loop_indices:
            co = mesh.vertices[mesh.loops[loop_index].vertex_index].co
            uv_layer.data[loop_index].uv = (
                co.dot(g) / tile_u + offset[0],
                co.dot(across) / tile_v + offset[1],
            )


def assign_stave_uv(obj, stave_angle, reference_radius, tile_u=UV_TILE_U, tile_v=UV_TILE_V,
                    offset=(0.0, 0.0)):
    """Cylindrical unwrap for one stave: U runs up the stave, V around the belly."""
    mesh = obj.data
    uv_layer = ensure_uv(mesh)
    for poly in mesh.polygons:
        for loop_index in poly.loop_indices:
            co = mesh.vertices[mesh.loops[loop_index].vertex_index].co
            theta = math.atan2(co.y, co.x)
            delta = math.atan2(math.sin(theta - stave_angle), math.cos(theta - stave_angle))
            uv_layer.data[loop_index].uv = (
                co.z / tile_u + offset[0],
                delta * reference_radius / tile_v + offset[1],
            )


def zero_uv(mesh):
    layer = ensure_uv(mesh)
    for item in layer.data:
        item.uv = (0.0, 0.0)


def _recalc_closed(mesh):
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()


# ---------------------------------------------------------------------------
# Primitive builders
# ---------------------------------------------------------------------------
def create_box(name, center, size, material, collection, bevel=0.0, rotation=None,
               grain=(1.0, 0.0, 0.0), tile_u=UV_TILE_U, tile_v=UV_TILE_V,
               uv_offset=(0.0, 0.0), matrix=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts[:])
    if bevel > 0.0:
        bmesh.ops.bevel(
            bm, geom=list(bm.edges), offset=bevel, offset_type="OFFSET",
            segments=1, profile=0.5, affect="EDGES", clamp_overlap=True,
        )
    if rotation:
        rot = Euler(rotation, "XYZ").to_matrix().to_4x4()
        bmesh.ops.transform(bm, matrix=rot, verts=bm.verts[:])
    if matrix is not None:
        bmesh.ops.transform(bm, matrix=matrix, verts=bm.verts[:])
    bmesh.ops.translate(bm, vec=Vector(center), verts=bm.verts[:])
    bm.normal_update()
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    mesh.materials.append(material)
    assign_oriented_uv(obj, grain=grain, tile_u=tile_u, tile_v=tile_v, offset=uv_offset)
    return obj


def polygon_area(poly):
    return 0.5 * sum(poly[i][0] * poly[(i + 1) % len(poly)][1] - poly[(i + 1) % len(poly)][0] * poly[i][1]
                     for i in range(len(poly)))


def inset_convex_polygon(poly, distance):
    """Parallel inward offset of a convex CCW polygon (intersection of edge lines)."""
    poly = list(poly)
    n = len(poly)
    offsets = []
    directions = []
    for i in range(n):
        p = Vector(poly[i])
        q = Vector(poly[(i + 1) % n])
        edge = q - p
        edge.normalize()
        inward = Vector((-edge.y, edge.x))
        offsets.append(p + inward * distance)
        directions.append(edge)
    result = []
    for i in range(n):
        j = (i - 1) % n
        p, r = offsets[j], directions[j]
        q, s = offsets[i], directions[i]
        denom = r.x * s.y - r.y * s.x
        if abs(denom) < 1e-10:
            result.append((q.x, q.y))
        else:
            t = ((q.x - p.x) * s.y - (q.y - p.y) * s.x) / denom
            point = p + r * t
            result.append((point.x, point.y))
    return result


def create_slab_xy(name, poly, z_bottom, z_top, material, collection, chamfer=0.0,
                   grain=(1.0, 0.0, 0.0), tile_u=UV_TILE_U, tile_v=UV_TILE_V,
                   uv_offset=(0.0, 0.0)):
    """Convex plan-view board: vertical rim, tiny top chamfer and flat top."""
    if polygon_area(poly) < 0:
        poly = list(reversed(poly))
    n = len(poly)
    verts = []

    def add_ring(points, z):
        start = len(verts)
        verts.extend((float(x), float(y), float(z)) for x, y in points)
        return start

    bottom = add_ring(poly, z_bottom)
    rings = [bottom]
    if chamfer > 0.0:
        shoulder = add_ring(poly, z_top - chamfer)
        cap = add_ring(inset_convex_polygon(poly, chamfer), z_top)
        rings.extend([shoulder, cap])
    else:
        rings.append(add_ring(poly, z_top))
    faces = []
    for r in range(len(rings) - 1):
        a, b = rings[r], rings[r + 1]
        for i in range(n):
            j = (i + 1) % n
            faces.append((a + i, a + j, b + j, b + i))
    faces.append(tuple(bottom + i for i in reversed(range(n))))
    faces.append(tuple(rings[-1] + i for i in range(n)))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    _recalc_closed(mesh)
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    mesh.materials.append(material)
    assign_oriented_uv(obj, grain=grain, tile_u=tile_u, tile_v=tile_v, offset=uv_offset)
    return obj


def create_slab_xz(name, poly, y_back, y_front, material, collection, chamfer=0.0,
                   grain=(1.0, 0.0, 0.0), tile_u=UV_TILE_U, tile_v=UV_TILE_V,
                   uv_offset=(0.0, 0.0)):
    """Convex upright plaque in the XZ plane.  The finished face points toward -Y."""
    if polygon_area(poly) < 0:
        poly = list(reversed(poly))
    n = len(poly)
    verts = []

    def add_ring(points, y):
        start = len(verts)
        verts.extend((float(x), float(y), float(z)) for x, z in points)
        return start

    # y_front is more negative than y_back.
    back = add_ring(poly, y_back)
    rings = [back]
    if chamfer > 0.0:
        shoulder = add_ring(poly, y_front + chamfer)
        face = add_ring(inset_convex_polygon(poly, chamfer), y_front)
        rings.extend([shoulder, face])
    else:
        rings.append(add_ring(poly, y_front))
    faces = []
    for r in range(len(rings) - 1):
        a, b = rings[r], rings[r + 1]
        for i in range(n):
            j = (i + 1) % n
            faces.append((a + i, a + j, b + j, b + i))
    faces.append(tuple(back + i for i in range(n)))
    faces.append(tuple(rings[-1] + i for i in reversed(range(n))))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    _recalc_closed(mesh)
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    mesh.materials.append(material)
    assign_oriented_uv(obj, grain=grain, tile_u=tile_u, tile_v=tile_v, offset=uv_offset)
    return obj


def create_lathe_z(name, rows, sides, material, collection, angle_offset=0.0,
                   cap_top=False, cap_bottom=False, transform=None,
                   grain=(1.0, 0.0, 0.0), tile_u=UV_TILE_U, tile_v=UV_TILE_V,
                   uv_offset=(0.0, 0.0)):
    """Revolve a (radius, z) outer profile around local Z then optionally transform."""
    n = sides
    verts = []
    rids = []
    for radius, z in rows:
        rids.append(len(verts))
        for i in range(n):
            theta = angle_offset + 2.0 * math.pi * i / n
            verts.append((radius * math.cos(theta), radius * math.sin(theta), z))
    faces = []
    for r in range(len(rows) - 1):
        a, b = rids[r], rids[r + 1]
        for i in range(n):
            j = (i + 1) % n
            faces.append((a + i, a + j, b + j, b + i))
    if cap_top:
        faces.append(tuple(rids[-1] + i for i in range(n)))
    if cap_bottom:
        faces.append(tuple(rids[0] + i for i in reversed(range(n))))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    if transform is not None:
        mesh.transform(transform)
        mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    mesh.materials.append(material)
    assign_oriented_uv(obj, grain=grain, tile_u=tile_u, tile_v=tile_v, offset=uv_offset)
    return obj


def create_rivet(name, base_point, normal, radius, height, material, collection, sides=6,
                 shoulder_fraction=0.72, shoulder_radius=0.58):
    """Closed-looking faceted nail head: two rings plus apex, open at embedded base."""
    normal = Vector(normal).normalized()
    base_point = Vector(base_point)
    direction = Vector((0.0, 0.0, 1.0)).rotation_difference(normal).to_matrix().to_4x4()
    matrix = Matrix.Translation(base_point) @ direction
    verts = []
    for i in range(sides):
        theta = 2.0 * math.pi * i / sides
        verts.append((radius * math.cos(theta), radius * math.sin(theta), -0.0015))
    upper = len(verts)
    for i in range(sides):
        theta = 2.0 * math.pi * i / sides
        verts.append((radius * shoulder_radius * math.cos(theta),
                      radius * shoulder_radius * math.sin(theta),
                      height * shoulder_fraction))
    apex = len(verts)
    verts.append((0.0, 0.0, height))
    faces = []
    for i in range(sides):
        j = (i + 1) % sides
        faces.append((i, j, upper + j, upper + i))
        faces.append((upper + i, upper + j, apex))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    mesh.transform(matrix)
    mesh.update()
    zero_uv(mesh)
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    mesh.materials.append(material)
    return obj


def create_glyph(name, character, material, collection, target_height, thickness,
                 x, z, *, y_center=None, top_z=None, front_y=None, font_path=FONT_PATH,
                 weight_offset=0.003, embed=0.0015, resolution_u=1):
    """Convert one brush-style glyph to a shallow embossed mesh.

    Exactly one of (top_z, front_y) selects a lid stamp or an upright plaque.
    """
    if not Path(font_path).is_file():
        raise FileNotFoundError(f"Build-time CJK font not found: {font_path}")
    curve = bpy.data.curves.new(name + "_font", type="FONT")
    curve.body = character
    curve.font = bpy.data.fonts.load(str(font_path), check_existing=True)
    curve.size = 0.20
    curve.extrude = thickness * 0.5
    curve.offset = weight_offset
    curve.resolution_u = resolution_u
    curve.fill_mode = "BOTH"
    obj = bpy.data.objects.new(name + "_tmp", curve)
    collection.objects.link(obj)
    for other in list(bpy.context.selected_objects):
        other.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.convert(target="MESH")
    obj = bpy.context.view_layer.objects.active
    mesh = obj.data
    mesh.update()

    xs = [v.co.x for v in mesh.vertices]
    ys = [v.co.y for v in mesh.vertices]
    height_now = max(ys) - min(ys)
    scale = target_height / height_now
    mesh.transform(Matrix.Diagonal((scale, scale, scale, 1.0)))
    mesh.update()

    if top_z is not None:
        # Local XY of the glyph already runs right/away from a viewer at -Y.
        rot = Matrix.Identity(4)
        min_x = min(v.co.x for v in mesh.vertices); max_x = max(v.co.x for v in mesh.vertices)
        min_y = min(v.co.y for v in mesh.vertices); max_y = max(v.co.y for v in mesh.vertices)
        min_z = min(v.co.z for v in mesh.vertices)
        shift = Vector((x - 0.5 * (min_x + max_x), y_center - 0.5 * (min_y + max_y),
                        (top_z - embed) - min_z))
        mesh.transform(Matrix.Translation(shift))
    elif front_y is not None:
        # Rotate about X: local +Y (up) -> world +Z, local +Z (out of page) -> world -Y.
        mesh.transform(Matrix.Rotation(math.radians(90.0), 4, "X"))
        mesh.update()
        min_x = min(v.co.x for v in mesh.vertices); max_x = max(v.co.x for v in mesh.vertices)
        min_z = min(v.co.z for v in mesh.vertices); max_z = max(v.co.z for v in mesh.vertices)
        max_y = max(v.co.y for v in mesh.vertices)
        shift = Vector((x - 0.5 * (min_x + max_x), (front_y + embed) - max_y,
                        z - 0.5 * (min_z + max_z)))
        mesh.transform(Matrix.Translation(shift))
    else:
        raise ValueError("Glyph needs top_z or front_y")
    mesh.update()
    zero_uv(mesh)
    obj.name = name
    mesh.name = f"{name}_mesh"
    mesh.materials.clear()
    mesh.materials.append(material)
    # The temporary font datablock is not needed in the source file.
    for font in list(bpy.data.fonts):
        if font.users == 0:
            bpy.data.fonts.remove(font)
    return obj


# ---------------------------------------------------------------------------
# Plan-view helpers for the cask's clipped lid boards
# ---------------------------------------------------------------------------
def clipped_circle_band(radius, y_low, y_high, sides=40):
    poly = [(radius * math.cos(2.0 * math.pi * i / sides),
             radius * math.sin(2.0 * math.pi * i / sides)) for i in range(sides)]

    def clip(points, value, keep_greater):
        output = []
        for i, current in enumerate(points):
            previous = points[i - 1]
            cur_in = current[1] >= value if keep_greater else current[1] <= value
            prev_in = previous[1] >= value if keep_greater else previous[1] <= value
            if cur_in != prev_in:
                t = (value - previous[1]) / (current[1] - previous[1])
                output.append((previous[0] + t * (current[0] - previous[0]), value))
            if cur_in:
                output.append(current)
        return output

    poly = clip(poly, y_low, True)
    poly = clip(poly, y_high, False)
    cleaned = []
    for point in poly:
        if not cleaned or (abs(point[0] - cleaned[-1][0]) + abs(point[1] - cleaned[-1][1])) > 1e-7:
            cleaned.append(point)
    if len(cleaned) > 1 and abs(cleaned[0][0] - cleaned[-1][0]) + abs(cleaned[0][1] - cleaned[-1][1]) < 1e-7:
        cleaned.pop()
    return cleaned


# ---------------------------------------------------------------------------
# Asset builder: accumulates parts, normalizes once, then joins by finish group
# ---------------------------------------------------------------------------
class PropBuilder:
    def __init__(self, prefix, collection, seed):
        self.prefix = prefix
        self.collection = collection
        self.rng = random.Random(seed)
        self.groups: OrderedDict[str, list] = OrderedDict()
        self.notes = []
        self.bbox = None

    def uv_offset(self):
        return (round(self.rng.random(), 4), round(self.rng.random(), 4))

    def add(self, obj, group):
        self.groups.setdefault(group, []).append(obj)
        return obj

    def box(self, tag, center, size, material, group, bevel=0.0, rotation=None,
            grain=(1.0, 0.0, 0.0), tile_u=UV_TILE_U, tile_v=UV_TILE_V):
        obj = create_box(f"{self.prefix}_{tag}", center, size, material, self.collection,
                         bevel=bevel, rotation=rotation, grain=grain, tile_u=tile_u,
                         tile_v=tile_v, uv_offset=self.uv_offset())
        return self.add(obj, group)

    def _flatten(self):
        return [obj for objs in self.groups.values() for obj in objs]

    def normalize(self):
        objs = self._flatten()
        lo = Vector((1e9, 1e9, 1e9))
        hi = Vector((-1e9, -1e9, -1e9))
        for obj in objs:
            for vertex in obj.data.vertices:
                point = obj.matrix_world @ vertex.co
                for axis in range(3):
                    lo[axis] = min(lo[axis], point[axis])
                    hi[axis] = max(hi[axis], point[axis])
        shift = Vector((-(lo.x + hi.x) * 0.5, -(lo.y + hi.y) * 0.5, -lo.z))
        for obj in objs:
            obj.data.transform(Matrix.Translation(shift))
            obj.data.update()
        self.bbox = (tuple(lo + shift), tuple(hi + shift))
        return self.bbox

    def finalize(self):
        self.normalize()
        finished = []
        for group, objs in self.groups.items():
            for other in list(bpy.context.selected_objects):
                other.select_set(False)
            active = objs[0]
            for obj in objs:
                obj.select_set(True)
            bpy.context.view_layer.objects.active = active
            if len(objs) > 1:
                bpy.ops.object.join()
                active = bpy.context.view_layer.objects.active
            final_name = f"{self.prefix}_{group}"
            active.name = final_name
            active.data.name = f"{final_name}_mesh"
            if len(active.data.materials) > 1:
                bpy.ops.object.material_slot_remove_unused()
            active.data.update()
            active.data.calc_loop_triangles()
            tris = len(active.data.loop_triangles)
            self.notes.append((final_name, len(active.data.vertices), tris,
                               len(active.data.materials), [m.name for m in active.data.materials]))
            finished.append(active)
        for other in list(bpy.context.selected_objects):
            other.select_set(False)
        return finished
