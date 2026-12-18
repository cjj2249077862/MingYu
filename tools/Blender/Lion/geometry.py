"""Small solid modelling helpers for the bronze lion. Blender +Y forward, +X right, +Z up."""
from math import cos, sin, pi, tau
import bpy
from mathutils import Matrix, Vector as V

X, Y, Z = V((1, 0, 0)), V((0, 1, 0)), V((0, 0, 1))
ZERO = V((0, 0, 0))


def turn(axis, angle):
    return Matrix.Rotation(angle, 3, axis)


def unit(point):
    return V(point).normalized()


def ring(center, u, v, n, phase=0, shape=1):
    def power(t):
        return abs(t) ** shape * (1 if t >= 0 else -1)
    return [V(center) + V(u) * power(cos(a)) + V(v) * power(sin(a))
            for a in (phase + tau * j / n for j in range(n))]


def material():
    mat = bpy.data.materials.new('Vermilion • bronze • iron')
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = nodes.get('Principled BSDF')
    pigment = nodes.new('ShaderNodeVertexColor')
    pigment.layer_name = 'Enamel'
    pigment.location = (-530, 310)
    links.new(pigment.outputs['Color'], bsdf.inputs['Base Color'])
    meta = nodes.new('ShaderNodeTexCoord')
    meta.location = (-890, -120)
    split = nodes.new('ShaderNodeSeparateXYZ')
    split.location = (-680, -120)
    links.new(meta.outputs['UV'], split.inputs[0])
    # A shared finish code works in Eevee and the game's lantern shader.
    metal = nodes.new('ShaderNodeMath')
    metal.location = (-480, -120)
    metal.operation = 'COMPARE'
    metal.inputs[1].default_value = -14
    metal.inputs[2].default_value = .1
    links.new(split.outputs['X'], metal.inputs[0])
    for y, socket, factor, bias in [(50, 'Metallic', .56, .05), (-130, 'Roughness', -.34, .63)]:
        m = nodes.new('ShaderNodeMath')
        m.location = (-260, y)
        m.operation = 'MULTIPLY_ADD'
        m.inputs[1].default_value, m.inputs[2].default_value = factor, bias
        links.new(metal.outputs[0], m.inputs[0])
        links.new(m.outputs[0], bsdf.inputs[socket])
    return mat


def pigment(rgb, factor=1):
    # Color attributes use linear primaries. The finish travels in UV.x.
    def linear(c):
        c = min(1., c * factor / 255.)
        return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4
    return tuple(linear((rgb >> shift) & 255) for shift in (16, 8, 0)) + (1.,)


class Builder:
    def __init__(self):
        self.points, self.weights, self.faces, self.paint = [], [], [], []
        self.offset = ZERO
        self.axes = Matrix.Identity(3)

    def local(self, center=ZERO, axes=None):
        self.offset = V(center)
        self.axes = axes if axes is not None else Matrix.Identity(3)

    def surface(self, bone, rows, tint, finish=0, smooth=False, caps=True):
        n = len(rows[0])
        start = len(self.points)
        if isinstance(tint, int):
            tint = [tint] * (len(rows)-1)
        assert len(tint) == len(rows)-1 and n >= 3
        for i, row in enumerate(rows):
            assert len(row) == n
            for j, point in enumerate(row):
                self.points.append(self.offset + self.axes @ V(point))
                self.weights.append(bone(i, j) if callable(bone) else bone)

        def face(indices, color, sharp=False):
            self.faces.append(tuple(start + s for s in indices))
            self.paint.append((pigment(color), finish, smooth and not sharp))

        reverse = (rows[0][1]-rows[0][0]).cross(rows[0][2]-rows[0][1]).dot(
            sum(rows[-1], V()) - sum(rows[0], V())) < 0

        def orient(corners):
            return corners[::-1] if reverse else corners

        for i, color in enumerate(tint):
            k = i*n
            for j in range(n):
                u = k+j
                v = k+(j+1) % n
                face(orient((u, v, v+n, u+n)), color)
        if caps:
            k = (len(rows)-1)*n
            face(orient(list(reversed(range(n)))), tint[0], True)
            face(orient(list(range(k, k+n))), tint[-1], True)

    def lathe(self, bone, profile, tint, finish=0, n=16, *, shape=1, phase=0, smooth=False, caps=True):
        # Each ring is (height, half width, half depth [, offset y [, offset x]]).
        rows = []
        for z, width, depth, *rest in profile:
            y, x = (rest+[0, 0])[:2]
            rows.append(ring((x, y, z), X*width, Y*depth, n, phase, shape))
        self.surface(bone, rows, tint, finish, smooth, caps)

    def gem(self, bone, p, radii, tint, finish=0, n=10, bands=6, *, smooth=False, rot=None):
        size = Matrix.Diagonal(V(radii))
        m = (rot @ size) if rot is not None else size
        rows = []
        for i in range(bands+1):
            a = (i/bands-.5) * (pi-.15)
            rows.append(ring(V(p)+m @ Z*sin(a), m @ X*cos(a), m @ Y*cos(a), n))
        self.surface(bone, rows, tint, finish, smooth)

    def tube(self, bone, a, b, r, tint, finish=0, n=10, *, tip=None, smooth=False, edge=0):
        a, b = V(a), V(b)
        axis = (b-a).normalized()
        x = axis.cross(Z if abs(axis.z) < .9 else Y).normalized()
        y = axis.cross(x)
        q = tip if tip is not None else r
        seq = [(a, r), (b, q)]
        if edge:
            seq = [(a, r-edge), (a+edge*axis, r), (b-edge*axis, q), (b, q-edge)]
        self.surface(bone, [ring(o, x*s, y*s, n) for o, s in seq], tint, finish, smooth)

    def plaque(self, bone, boundary, direction, tint, finish=0, bevel=0):
        # Extrude an arbitrary outline. The top bevel catches the key light.
        p = [V(s) for s in boundary]
        q = [v+V(direction) for v in p]
        if bevel:
            center = sum(q, V()) / len(q)
            rows = [p, [a.lerp(b, .72) for a, b in zip(p, q)], [b.lerp(center, bevel) for b in q]]
        else:
            rows = [p, q]
        self.surface(bone, rows, tint, finish)

    def box(self, bone, center, size, tint, finish=0, bevel=.10, rot=None):
        a,b,c = [d/2 for d in size]
        m = rot if rot is not None else Matrix.Identity(3)
        rows = []
        step = min(a, b, c)*bevel
        for z, h in [(-c, step), (-c+step, 0), (c-step, 0), (c, step)]:
            u, v = a-h, b-h
            path = [(-u+step, -v), (u-step, -v), (u, -v+step), (u, v-step),
                    (u-step, v), (-u+step, v), (-u, v-step), (-u, -v+step)]
            rows.append([V(center)+m @ V((x, y, z)) for x, y in path])
        self.surface(bone, rows, tint, finish)

    def build(self, name, mat, collection, rig=None):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.points, [], self.faces)
        if mesh.validate(verbose=True):
            raise ValueError('Invalid geometry: '+name)
        mesh.materials.append(mat)
        obj = bpy.data.objects.new(name, mesh)
        collection.objects.link(obj)
        mesh.uv_layers.new(name='Finish')
        paint = mesh.color_attributes.new(name='Enamel', type='FLOAT_COLOR', domain='CORNER')
        colors, coords = [], []
        for poly, (rgba, code, smooth) in zip(mesh.polygons, self.paint):
            poly.use_smooth = smooth
            colors.extend(rgba*poly.loop_total)
            coords.extend((-float(code), 1.) * poly.loop_total)
        paint.data.foreach_set('color', colors)
        # Adding a corner color can reallocate Blender's loop data. Reacquire the UV layer.
        mesh.uv_layers['Finish'].data.foreach_set('uv', coords)
        mesh.color_attributes.active_color_index = 0
        if rig:
            groups = {}
            for i, weights in enumerate(self.weights):
                if isinstance(weights, str):
                    weights = {weights: 1}
                assert abs(sum(weights.values())-1) < .0001
                for joint, weight in weights.items():
                    if weight < .00001:
                        continue
                    assert joint in rig.data.bones, joint
                    groups.setdefault((joint, round(weight, 6)), []).append(i)
            for (joint, weight), indices in groups.items():
                g = obj.vertex_groups.get(joint) or obj.vertex_groups.new(name=joint)
                g.add(indices, weight, 'REPLACE')
            obj.parent = rig
            bind = obj.modifiers.new('Bronze lion • skin', 'ARMATURE')
            bind.object = rig
            bind.use_bone_envelopes = False
        mesh.update()
        return obj
