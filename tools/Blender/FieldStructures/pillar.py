"""StonePillar: a lantern-crowned Qing-stone pillar for the ghost market.

Blender coordinates: origin on the floor at (0, 0, 0), +Z up. The four carved
and lacquered bell cartouches face the cardinal directions, so the pillar
keeps its identity through any quarter-turn placement in the map.
"""
import math

from mathutils import Matrix

from forge import Builder
from materials import (
    AMBER, BLUE, BRONZE, BRONZE_DARK, CINNABAR, CYAN, DEEP, GOLD, HONEY,
    MIST, OXBLOOD,
)
from motifs import add_bell_emblem, add_diamond_stud, elongated_octagon

PHASE = math.pi / 8.0  # flat octagon faces on the +X/-X/+Y/-Y axes
EIGHTH = 2.0 * math.pi / 8.0


def chamfer_square(a, c):
    """Counter-clockwise chamfered-square outline in XY, facing +Z."""
    return [
        (a - c, -a), (a, -a + c), (a, a - c), (a - c, a),
        (-a + c, a), (-a, a - c), (-a, -a + c), (-a + c, -a),
    ]


def chamfer_square_ring(a, c, z):
    return [(x, y, z) for x, y in chamfer_square(a, c)]


def build_plaque():
    """One canonical cartouche, facing local -Y before rotation copies."""
    out = Builder()
    zc = 1.0

    # Carved cyan stone frame, aged-bronze bezel, gilt fillet, oxblood field.
    layers = [
        ("outer", 0.246, 0.335, 0.070, 0.088, CYAN, -0.431, -0.460),
        ("bezel", 0.216, 0.303, 0.060, 0.077, BRONZE, -0.458, -0.474),
        ("fillet", 0.201, 0.287, 0.055, 0.071, GOLD, -0.472, -0.482),
        ("field", 0.186, 0.272, 0.048, 0.062, OXBLOOD, -0.480, -0.491),
    ]
    for _, hw, hh, cx, cz, mat, y_in, y_out in layers:
        outline = elongated_octagon(0.0, zc, hw, hh, cx, cz)
        out.add_plate_xz(outline, y_in, y_out, mat)

    field_front = -0.491
    add_bell_emblem(out, 0.0, 0.985, field_front, scale=1.0, depth=0.020)

    # Four small gilt studs dress the corners of the red field.
    for sx in (-1, 1):
        for dz in (-0.202, 0.202):
            add_diamond_stud(out, sx * 0.132, zc + dz, 0.017, 0.024,
                             field_front + 0.001, field_front - 0.0105, GOLD)
    return out


def build_pillar():
    b = Builder()

    # 1. Stepped octagonal plinth: broad dark foot, cool cyan chamfer, upper tier.
    b.add_regular_loft(
        rings=[(0.000, 0.700), (0.104, 0.700), (0.158, 0.642)],
        sides=8, phase=PHASE, band_mats=[DEEP, BLUE],
        bottom_mat=DEEP, top_mat=CYAN)
    b.add_regular_loft(
        rings=[(0.148, 0.590), (0.245, 0.590), (0.300, 0.520)],
        sides=8, phase=PHASE, band_mats=[BLUE, CYAN],
        bottom_mat=DEEP, top_mat=MIST)

    # 2. Aged bronze and gilt collar around the foot of the shaft.
    b.add_regular_loft(
        rings=[
            (0.294, 0.475), (0.309, 0.548), (0.342, 0.548),
            (0.351, 0.556), (0.367, 0.556), (0.378, 0.526), (0.386, 0.480),
        ],
        sides=8, phase=PHASE,
        band_mats=[BRONZE_DARK, BRONZE, BRONZE, GOLD, BRONZE, BRONZE_DARK],
        bottom_mat=BRONZE_DARK, top_mat=BRONZE_DARK)

    # 3. Chamfered-square main shaft. Broad cardinal faces take the plaques;
    #    the diagonal facets are lighter and read as cut stone corners.
    a, c = 0.430, 0.095
    shaft_faces = [CYAN, BLUE, CYAN, BLUE, CYAN, BLUE, CYAN, BLUE]
    b.add_polygon_loft(
        [chamfer_square_ring(a, c, 0.385), chamfer_square_ring(a, c, 1.455)],
        band_mats=[shaft_faces], bottom_mat=DEEP, top_mat=DEEP)

    # 4. Matching bronze ferrules at the foot and neck of the shaft.
    foot_ferrule = [
        (0.420, 0.428, 0.095), (0.431, 0.448, 0.101),
        (0.475, 0.448, 0.101), (0.488, 0.424, 0.095),
    ]
    b.add_polygon_loft(
        [chamfer_square_ring(aa, cc, z) for z, aa, cc in foot_ferrule],
        band_mats=[BRONZE_DARK, BRONZE, GOLD],
        bottom_mat=BRONZE_DARK, top_mat=BRONZE_DARK)
    neck_ferrule = [
        (1.342, 0.426, 0.095), (1.353, 0.448, 0.101),
        (1.385, 0.448, 0.101), (1.397, 0.430, 0.097),
        (1.408, 0.405, 0.091),
    ]
    b.add_polygon_loft(
        [chamfer_square_ring(aa, cc, z) for z, aa, cc in neck_ferrule],
        band_mats=[BRONZE_DARK, BRONZE, BRONZE, GOLD],
        bottom_mat=BRONZE_DARK, top_mat=BRONZE_DARK)

    # 5. Four lacquered bell cartouches, one on each cardinal face.
    plaque = build_plaque()
    for k in range(4):
        b.merge(plaque, Matrix.Rotation(k * math.pi / 2.0, 4, "Z"))

    # 6. Carved stone cushion capital.
    b.add_regular_loft(
        rings=[
            (1.396, 0.402), (1.418, 0.454), (1.450, 0.522),
            (1.474, 0.560), (1.490, 0.528), (1.505, 0.475),
        ],
        sides=8, phase=PHASE,
        band_mats=[DEEP, BLUE, CYAN, CYAN, DEEP],
        bottom_mat=DEEP, top_mat=DEEP)

    # 7. Bronze lantern tray with a bright gilt lip.
    b.add_regular_loft(
        rings=[
            (1.493, 0.440), (1.512, 0.550), (1.537, 0.550),
            (1.547, 0.562), (1.559, 0.542), (1.568, 0.440),
        ],
        sides=8, phase=PHASE,
        band_mats=[BRONZE_DARK, BRONZE, GOLD, BRONZE_DARK, BRONZE_DARK],
        bottom_mat=BRONZE_DARK, top_mat=BRONZE_DARK)

    # 8. Glowing octagonal lantern body: deep honey rims and amber heart.
    b.add_regular_loft(
        rings=[
            (1.552, 0.392), (1.615, 0.432), (1.638, 0.438),
            (1.900, 0.430), (1.923, 0.415), (1.968, 0.355),
        ],
        sides=8, phase=PHASE,
        band_mats=[HONEY, HONEY, AMBER, AMBER, HONEY],
        bottom_mat=HONEY, top_mat=AMBER)

    # 9. Lantern cage: eight bronze corner posts, dark diagonal lattice and
    #    a narrow mid band with a gilt rhythm line.
    for k in range(8):
        angle = PHASE + k * EIGHTH
        cx, cy = 0.452 * math.cos(angle), 0.452 * math.sin(angle)
        b.add_regular_loft(
            rings=[(1.545, 0.0195), (1.966, 0.0195)],
            sides=6, phase=0.0, band_mats=[BRONZE], center=(cx, cy),
            bottom_mat=BRONZE_DARK, top_mat=BRONZE_DARK)

    b.add_regular_loft(
        rings=[(1.759, 0.451), (1.770, 0.467), (1.788, 0.467), (1.800, 0.451)],
        sides=8, phase=PHASE, band_mats=[BRONZE_DARK, GOLD, BRONZE_DARK],
        bottom_mat=BRONZE_DARK, top_mat=BRONZE_DARK)

    lattice_radius = 0.419
    for k in range(8):
        angle = k * EIGHTH
        normal = (math.cos(angle), math.sin(angle), 0.0)
        tangent = (-math.sin(angle), math.cos(angle), 0.0)
        cx, cy = normal[0] * lattice_radius, normal[1] * lattice_radius
        for sign in (-1.0, 1.0):
            p0 = (cx - sign * tangent[0] * 0.119, cy - sign * tangent[1] * 0.119, 1.639)
            p1 = (cx + sign * tangent[0] * 0.119, cy + sign * tangent[1] * 0.119, 1.899)
            b.add_bar(p0, p1, width=0.021, depth=0.040, mat=BRONZE_DARK,
                      normal_hint=normal)

    # 10. Lantern crown / flared octagonal roof with bronze underside, gold
    #     rolled lip, layered cyan-slate tiles, gilt collar and upper cap.
    roof = [
        (1.952, 0.345, BRONZE_DARK),
        (1.975, 0.490, BRONZE_DARK),
        (1.989, 0.554, BRONZE),
        (2.002, 0.598, BRONZE),
        (2.016, 0.607, GOLD),
        (2.033, 0.607, GOLD),
        (2.047, 0.584, CYAN),
        (2.073, 0.558, BLUE),
        (2.132, 0.488, BLUE),
        (2.190, 0.416, CYAN),
        (2.241, 0.338, CYAN),
        (2.260, 0.294, DEEP),
        (2.276, 0.294, BRONZE_DARK),
        (2.285, 0.332, BRONZE_DARK),
        (2.297, 0.370, GOLD),
        (2.312, 0.380, GOLD),
        (2.326, 0.350, BRONZE),
        (2.339, 0.286, BLUE),
        (2.360, 0.212, CYAN),
        (2.379, 0.142, CYAN),
        (2.389, 0.103, GOLD),
        (2.400, 0.080, None),
    ]
    b.add_regular_loft(
        rings=[(z, r) for z, r, _ in roof], sides=8, phase=PHASE,
        band_mats=[mat for _, _, mat in roof[:-1]],
        bottom_mat=BRONZE_DARK, top_mat=GOLD)

    # 11. Eight raised pale-stone tile ridges running down the roof corners,
    #     plus faceted gilt nail-heads on the eaves.
    for k in range(8):
        angle = PHASE + k * EIGHTH
        cs, sn = math.cos(angle), math.sin(angle)
        re, ze = 0.533, 2.093
        rr, zr = 0.345, 2.237
        p0 = (re * cs, re * sn, ze)
        p1 = (rr * cs, rr * sn, zr)
        normal_hint = (0.607 * cs, 0.607 * sn, 0.795)
        b.add_prism_between(p0, p1, radius=0.041, sides=5, mat=MIST,
                            normal_hint=normal_hint, phase=0.0, cap_mat=CYAN)
        b.add_octahedron((0.607 * cs, 0.607 * sn, 2.024),
                         rx=0.030, ry=0.030, rz_top=0.025, rz_bot=0.024, mat=GOLD)

    # 12. Gilt pearl finial with a cinnabar flame tip.
    finial = [
        (2.389, 0.064, GOLD), (2.399, 0.093, GOLD), (2.411, 0.110, GOLD),
        (2.423, 0.102, GOLD), (2.436, 0.074, CINNABAR),
        (2.451, 0.053, CINNABAR), (2.462, 0.024, CINNABAR),
        (2.470, 0.005, None),
    ]
    b.add_regular_loft(
        rings=[(z, r) for z, r, _ in finial], sides=8, phase=PHASE,
        band_mats=[mat for _, _, mat in finial[:-1]],
        bottom_mat=GOLD, top_mat=CINNABAR)
    return b
