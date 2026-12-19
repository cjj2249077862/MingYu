"""Reusable carved and gilt motifs shared by the pillar and screen wall."""
import math

from materials import CINNABAR, GOLD

# Right half of a stylised archaic bell, from the crown down to the mouth.
# The symmetrical outline is deliberately broad so it survives a half-top-down view.
_BELL_RIGHT = [
    (0.000, 0.162),
    (0.045, 0.155),
    (0.073, 0.123),
    (0.081, 0.070),
    (0.091, -0.025),
    (0.112, -0.102),
    (0.138, -0.143),
    (0.119, -0.158),
    (0.070, -0.151),
    (0.000, -0.136),
]


def bell_outline(scale=1.0):
    left = [(-x, z) for x, z in reversed(_BELL_RIGHT[1:-1])]
    return [(scale * x, scale * z) for x, z in (_BELL_RIGHT + left)]


def elongated_octagon(cx, cz, half_w, half_h, cut_x, cut_z):
    """Symmetrical chamfered cartouche outline in the XZ plane."""
    return [
        (cx - half_w + cut_x, cz - half_h),
        (cx + half_w - cut_x, cz - half_h),
        (cx + half_w, cz - half_h + cut_z),
        (cx + half_w, cz + half_h - cut_z),
        (cx + half_w - cut_x, cz + half_h),
        (cx - half_w + cut_x, cz + half_h),
        (cx - half_w, cz + half_h - cut_z),
        (cx - half_w, cz - half_h + cut_z),
    ]


def diamond(cx, cz, rx, rz):
    return [(cx, cz - rz), (cx + rx, cz), (cx, cz + rz), (cx - rx, cz)]


def add_bell_emblem(out, cx, cz, face_y, scale=1.0,
                    depth=0.020, gold=GOLD, gem_mat=CINNABAR):
    """Raised bells with suspension loop and cinnabar heart.

    Built for a front face looking toward -Y (`face_y` is the current front
    surface). Callers rotate sub-builders around Z for other faces.
    """
    bell_y_in = face_y + 0.001
    bell_y_front = face_y - depth
    outline = [(cx + x, cz + z) for x, z in bell_outline(scale)]
    out.add_plate_xz(outline, bell_y_in, bell_y_front, gold)

    # Small oxblood-red fired heart set into the gold bell.
    gem_y_front = bell_y_front - 0.0095
    out.add_plate_xz(
        diamond(cx, cz - 0.010 * scale, 0.029 * scale, 0.038 * scale),
        bell_y_front + 0.0005, gem_y_front, gem_mat)

    # Solid octagonal suspension eye above the bell.
    eye_z = cz + (0.162 + 0.024) * scale
    out.add_ring_xz(
        cx, eye_z,
        r_outer=0.034 * scale, r_inner=0.019 * scale,
        y0=bell_y_front + 0.001, y1=bell_y_front - 0.009,
        segments=8, mat=gold, phase=math.radians(22.5))


def add_diamond_stud(out, cx, cz, rx, rz, y_back, y_front, mat=GOLD):
    """Shallow raised lozenge, used as gilded rivets around the iconography."""
    out.add_plate_xz(diamond(cx, cz, rx, rz), y_back, y_front, mat)
