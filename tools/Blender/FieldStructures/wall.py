"""StoneWall: a repeatable 4 m carved ashlar screen-wall segment.

Blender coordinates: origin at the centre of the footprint, bottom on z=0,
long axis along X. Every outer surface stays inside the 4.0 x 0.85 m footprint;
both end sections and the roof ridge are flush at x = +/-2.0 so segments tile.
"""
import math

from mathutils import Matrix

from forge import Builder
from materials import (
    BLUE, BRONZE, BRONZE_DARK, CINNABAR, CYAN, DEEP, GOLD, MIST, OXBLOOD,
)
from motifs import add_bell_emblem, add_diamond_stud

WALL_LENGTH = 4.0
WALL_THICKNESS = 0.85
BODY_HALF = 1.675

# Each course is z0, height and a list of (width, half-thickness, base, bevel, bevel size).
# Widths include the mortar gaps between blocks and fill the full body span.
COURSES = [
    (
        0.278, 0.185,
        [
            (0.800, 0.304, BLUE, MIST, 0.025),
            (0.950, 0.310, CYAN, MIST, 0.027),
            (0.860, 0.299, BLUE, MIST, 0.024),
            (0.692, 0.307, CYAN, MIST, 0.026),
        ],
    ),
    (
        0.477, 0.186,
        [
            (1.283, 0.311, CYAN, MIST, 0.029),
            (0.905, 0.300, BLUE, MIST, 0.025),
            (1.130, 0.309, CYAN, MIST, 0.028),
        ],
    ),
    (
        0.677, 0.186,
        [
            (0.550, 0.300, BLUE, CYAN, 0.023),
            (0.930, 0.311, CYAN, MIST, 0.028),
            (0.860, 0.306, BLUE, MIST, 0.026),
            (0.962, 0.298, CYAN, MIST, 0.024),
        ],
    ),
    (
        0.877, 0.215,
        [
            (0.860, 0.309, CYAN, MIST, 0.028),
            (0.720, 0.300, BLUE, MIST, 0.025),
            (0.880, 0.310, CYAN, MIST, 0.027),
            (0.842, 0.304, BLUE, MIST, 0.024),
        ],
    ),
]
MORTAR = 0.016


def build_medallion():
    """One canonical front medallion facing -Y; mirrored with a Z rotation."""
    out = Builder()
    zc = 0.724
    # Deep back edge sits safely inside the deepest ashlar block.
    layers = [
        (0.344, -0.285, -0.344, CYAN),
        (0.311, -0.342, -0.358, MIST),
        (0.288, -0.356, -0.372, BRONZE),
        (0.264, -0.370, -0.382, GOLD),
        (0.241, -0.380, -0.392, OXBLOOD),
    ]
    for radius, y_back, y_front, mat in layers:
        out.add_disc_xz(0.0, zc, radius, y_back, y_front, sides=16, mat=mat)

    add_bell_emblem(out, 0.0, zc, -0.392, scale=1.0, depth=0.020)

    for sx in (-1, 1):
        for sz in (-1, 1):
            add_diamond_stud(out, sx * 0.160, zc + sz * 0.128, 0.018, 0.024,
                             -0.391, -0.4025, GOLD)
    return out


def build_wall():
    b = Builder()

    # 1. Footed plinth: full 4.0 x 0.85 footprint, then a narrower cyan-edged tier.
    b.add_beveled_box(loc=(0.0, 0.0, 0.0725), size=(4.0, 0.850, 0.145),
                      bevel=0.032, mat=DEEP, bevel_mat=BLUE)
    b.add_beveled_box(loc=(0.0, 0.0, 0.201), size=(3.84, 0.755, 0.130),
                      bevel=0.034, mat=BLUE, bevel_mat=CYAN)

    # Dark recessed heart behind the mortar joints and the medallions.
    b.add_beveled_box(loc=(0.0, 0.0, 0.682), size=(3.39, 0.520, 0.840),
                      bevel=0.015, mat=DEEP, bevel_mat=DEEP)

    # 2. Staggered hand-dressed ashlar courses (four rows, 15 blocks).
    for z0, height, blocks in COURSES:
        x = -BODY_HALF
        for width, half_t, mat, bevel_mat, chamfer in blocks:
            b.add_beveled_box(
                loc=(x + width * 0.5, 0.0, z0 + height * 0.5),
                size=(width, half_t * 2.0, height),
                bevel=chamfer, mat=mat, bevel_mat=bevel_mat)
            x += width + MORTAR

    # 3. End piers: stepped stone feet, bronze-dressed shafts and gilt bosses.
    for side in (-1, 1):
        cx = side * 1.824
        b.add_beveled_box(loc=(cx, 0.0, 0.310), size=(0.348, 0.700, 0.115),
                          bevel=0.024, mat=DEEP, bevel_mat=CYAN)
        b.add_beveled_box(loc=(cx, 0.0, 0.392), size=(0.330, 0.675, 0.056),
                          bevel=0.012, mat=BRONZE, bevel_mat=GOLD)
        b.add_beveled_box(loc=(cx, 0.0, 0.752), size=(0.306, 0.640, 0.700),
                          bevel=0.038, mat=BLUE, bevel_mat=CYAN)
        b.add_beveled_box(loc=(cx, 0.0, 1.088), size=(0.330, 0.680, 0.060),
                          bevel=0.012, mat=BRONZE, bevel_mat=GOLD)
        for sy in (-1, 1):
            b.add_octahedron((cx, sy * 0.322, 0.755),
                             rx=0.030, ry=0.025, rz_top=0.045, rz_bot=0.045, mat=GOLD)

    # 4. Twin carved bell medallions, one on each broad face.
    medallion = build_medallion()
    b.merge(medallion)
    b.merge(medallion, Matrix.Rotation(math.pi, 4, "Z"))

    # 5. Cornice corbel, dark stone eave slab and bronze rail with gilt chamfers.
    b.add_beveled_box(loc=(0.0, 0.0, 1.105), size=(3.986, 0.665, 0.050),
                      bevel=0.014, mat=DEEP, bevel_mat=BLUE)
    b.add_beveled_box(loc=(0.0, 0.0, 1.160), size=(4.0, 0.810, 0.068),
                      bevel=0.022, mat=DEEP, bevel_mat=CYAN)
    for sy in (-1, 1):
        b.add_beveled_box(loc=(0.0, sy * 0.416, 1.211), size=(3.99, 0.016, 0.038),
                          bevel=0.0045, mat=BRONZE, bevel_mat=GOLD)

    # 6. Pitched coping block extruded the full length. The end sections are
    #    flush at x = +/-2.0, so a row of segments continues without a break.
    roof_profile = [
        (-0.402, 1.188), (0.000, 1.183), (0.402, 1.188),
        (0.414, 1.201), (0.414, 1.224), (0.390, 1.243),
        (0.265, 1.344), (0.118, 1.485), (0.118, 1.505), (0.000, 1.508),
        (-0.118, 1.505), (-0.118, 1.485), (-0.265, 1.344),
        (-0.390, 1.243), (-0.414, 1.224), (-0.414, 1.201),
    ]
    roof_mats = [
        DEEP, DEEP, DEEP, DEEP, CYAN, BLUE, CYAN, DEEP,
        DEEP, DEEP, DEEP, CYAN, BLUE, CYAN, DEEP, DEEP,
    ]
    b.add_extruded_profile_x(-2.0, 2.0, roof_profile, roof_mats, DEEP)

    # 7. Eleven pale tile ridges per slope and gilt tile-end roundels.
    rib_xs = [-1.70 + 0.34 * i for i in range(11)]
    for x in rib_xs:
        for sy in (-1, 1):
            p0 = (x, sy * 0.386, 1.254)
            p1 = (x, sy * 0.154, 1.4505)
            normal_hint = (0.0, sy * 0.646, 0.763)
            b.add_prism_between(p0, p1, radius=0.042, sides=5, mat=MIST,
                                normal_hint=normal_hint, phase=0.0, cap_mat=CYAN)
            b.add_disc_xz(x, 1.241, 0.037, sy * 0.398, sy * 0.424, sides=8,
                          mat=BRONZE, phase=math.radians(22.5),
                          side_mat=BRONZE, cap_mat=GOLD)

    # 8. Full-length carved stone ridge, lit by a gilt crown face and bronze trim.
    ridge_profile = [
        (-0.132, 1.451), (-0.172, 1.477), (-0.166, 1.508),
        (-0.110, 1.537), (-0.056, 1.549), (0.056, 1.549),
        (0.110, 1.537), (0.166, 1.508), (0.172, 1.477), (0.132, 1.451),
    ]
    ridge_mats = [
        BRONZE_DARK, BLUE, CYAN, CYAN, GOLD,
        CYAN, CYAN, BLUE, BRONZE_DARK, BRONZE_DARK,
    ]
    b.add_extruded_profile_x(-2.0, 2.0, ridge_profile, ridge_mats, BRONZE_DARK)

    # 9. Ridge furniture: six gilt studs and a five-leaf gold/cinnabar crest.
    for x in (-1.55, -1.05, -0.55, 0.55, 1.05, 1.55):
        b.add_octahedron((x, 0.0, 1.566), rx=0.034, ry=0.038,
                         rz_top=0.027, rz_bot=0.023, mat=GOLD)
    b.add_beveled_box(loc=(0.0, 0.0, 1.568), size=(0.520, 0.180, 0.044),
                      bevel=0.014, mat=BRONZE, bevel_mat=GOLD)
    b.add_octahedron((0.0, 0.0, 1.611), rx=0.076, ry=0.062,
                     rz_top=0.060, rz_bot=0.032, mat=GOLD)
    for sx in (-1, 1):
        b.add_octahedron((sx * 0.145, 0.0, 1.600), rx=0.043, ry=0.036,
                         rz_top=0.047, rz_bot=0.024, mat=CINNABAR)
        b.add_octahedron((sx * 0.222, 0.0, 1.584), rx=0.028, ry=0.026,
                         rz_top=0.030, rz_bot=0.018, mat=GOLD)
    return b
