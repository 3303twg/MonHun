"""blender -b --factory-startup --python-exit-code 1 --python Tools/Arena/forge.py"""
from math import cos, sin, tau, pi, atan2, sqrt
from pathlib import Path
from random import Random
import bpy
import bmesh
from mathutils import Vector

here = Path(__file__).resolve().parent
out = here.parents[1] / "Assets" / "Arena"
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
rng = Random(907)
parts = {}

# Combat bowl: open center, cover ring, raised terrace, colonnade, cliff.
ARENA_R = 22.0
PARAPET_IN = 22.15
PARAPET_OUT = 23.35
TERRACE_IN = 23.35
TERRACE_OUT = 38.4
OUTER_WALL_IN = 38.4
OUTER_WALL_OUT = 39.7
PILLAR_R = 42.2
CLIFF_R = 48.0
GATES = (0.0, pi * 0.5, pi, pi * 1.5)
GATE_HALF = 0.145
TILE = 1.62


def face(name, *points):
    vertices, faces = parts.setdefault(name, ([], []))
    faces.append(tuple(range(len(vertices), len(vertices) + len(points))))
    vertices.extend((-x, -z, y) for x, y, z in points)


def polar(r, a, h=0.0):
    return Vector((r * cos(a), h, r * sin(a)))


def angdiff(a, b):
    d = (a - b + pi) % tau - pi
    return d


def in_gate(a, extra=0.0):
    return any(abs(angdiff(a, g)) < GATE_HALF + extra for g in GATES)


def circle(name, r, w, origin=Vector(), start=0, length=tau, steps=180, y=None):
    h = origin.y if y is None else y
    o = Vector((origin.x, h, origin.z))
    for j in range(steps):
        a, b = start + length * j / steps, start + length * (j + 1) / steps
        face(name, o + polar(r - w / 2, a), o + polar(r + w / 2, a),
             o + polar(r + w / 2, b), o + polar(r - w / 2, b))


def diamond(name, p, d, s):
    face(name, p + d, p + s, p - d, p - s)


def lathe(name, rings, n=12, flutes=0):
    rows = []
    for x, y, z, rx, rz in rings:
        rows.append([
            Vector((x, y, z)) + Vector((rx * cos(tau * i / n), 0, rz * sin(tau * i / n)))
            * (1 + flutes * (-1) ** i)
            for i in range(n)
        ])
    for low, high in zip(rows, rows[1:]):
        for i in range(n):
            face(name, low[i - 1], low[i], high[i], high[i - 1])
    face(name, *rows[0])
    face(name, *reversed(rows[-1]))


def spindle(name, x, z, *profile, n=10):
    lathe(name, [(x, y, z, r, r) for y, r in profile], n)


def box(name, cx, cy, cz, sx, sy, sz, yaw=0.0):
    hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
    c, s = cos(yaw), sin(yaw)
    corners = []
    for ix, iy, iz in (
        (-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1),
        (-1, 1, -1), (1, 1, -1), (1, 1, 1), (-1, 1, 1),
    ):
        x, z = ix * hx, iz * hz
        corners.append(Vector((cx + x * c - z * s, cy + iy * hy, cz + x * s + z * c)))
    faces = (
        (0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1),
        (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0),
    )
    for ids in faces:
        face(name, *(corners[i] for i in ids))


def wedge_tile(name, r0, r1, a0, a1, y, thick=0.04, inset=0.03):
    gap0 = inset / max(r0, 0.4)
    gap1 = inset / max(r1, 0.4)
    top = [
        polar(r0 + inset, a0 + gap0, y),
        polar(r1 - inset, a0 + gap1, y),
        polar(r1 - inset, a1 - gap1, y),
        polar(r0 + inset, a1 - gap0, y),
    ]
    bot = [
        polar(r0, a0, y - thick),
        polar(r1, a0, y - thick),
        polar(r1, a1, y - thick),
        polar(r0, a1, y - thick),
    ]
    face(name, *top)
    for j in range(4):
        face(name, top[j], top[j - 1], bot[j - 1], bot[j])


def radial_floor(r_max, y, tile=TILE, skip_center=0.0):
    rows = max(1, int(r_max / tile))
    for row in range(rows):
        r0 = row * tile
        r1 = min(r_max, (row + 1) * tile)
        if r1 <= skip_center:
            continue
        mid = 0.5 * (r0 + r1)
        n = max(8, int(tau * max(mid, tile) / tile))
        for i in range(n):
            a0 = (i + 0.5 * (row % 2)) * tau / n
            a1 = a0 + tau / n
            tile_name = rng.choice(("Slate", "Slate", "Basalt"))
            wedge_tile(tile_name, r0, r1, a0, a1, y)


def ring_wall(name, r0, r1, y0, y1, segs=128, openings=True, extra=0.0):
    for i in range(segs):
        a0, a1 = tau * i / segs, tau * (i + 1) / segs
        mid = 0.5 * (a0 + a1)
        if openings and in_gate(mid, extra):
            continue
        p00, p10 = polar(r0, a0, y0), polar(r1, a0, y0)
        p01, p11 = polar(r0, a1, y0), polar(r1, a1, y0)
        q00, q10 = polar(r0, a0, y1), polar(r1, a0, y1)
        q01, q11 = polar(r0, a1, y1), polar(r1, a1, y1)
        face(name, q00, q10, q11, q01)
        face(name, p00, p01, p11, p10)
        face(name, p00, q00, q01, p01)
        face(name, p10, p11, q11, q10)
        prev_open = openings and in_gate(tau * (i - 1) / segs + 0.5 * tau / segs, extra)
        next_open = openings and in_gate(tau * (i + 1) / segs + 0.5 * tau / segs, extra)
        if prev_open or i == 0:
            face(name, p00, p10, q10, q00)
        if next_open:
            face(name, p01, q01, q11, p11)


def stairs(name, angle, r_start, steps, rise, run, width):
    half = width * 0.5
    for i in range(steps):
        r = r_start + (i + 0.5) * run
        y = (i + 0.5) * rise
        x, _, z = polar(r, angle)
        box(name, x, y, z, run + 0.16, rise, width, yaw=angle)
        box("Inlay", x, y + rise * 0.5 + 0.02, z, run * 0.72, 0.04, width * 0.9, yaw=angle)
        for side in (-1, 1):
            sx = x + cos(angle + pi / 2) * side * (half + 0.2)
            sz = z + sin(angle + pi / 2) * side * (half + 0.2)
            box("Basalt", sx, y + 0.16, sz, run + 0.08, rise + 0.36, 0.32, yaw=angle)


def pillar(x, z, height, broken=False):
    h = height * (0.42 if broken else 1.0)
    spindle("Pillars", x, z, (-0.55, 0.78), (0.28, 0.72), (0.55, 0.5), (h, 0.34), n=6)
    if not broken:
        spindle("Pillars", x, z, (h, 0.34), (h + 0.9, 0.03), n=6)
    for y, rad in ((0.62, 0.54), (0.8, 0.54), (h - 0.22, 0.4), (h - 0.04, 0.4)):
        if y < h:
            spindle("Inlay", x, z, (y, rad), (y + 0.07, rad), n=6)
    if not broken:
        spindle("Beacon", x, z - 0.48, (1.05, 0.012), (1.85, 0.078), (h - 0.42, 0.012), n=4)
    else:
        box("Rubble", x + 0.7, 0.22, z + 0.35, 0.9, 0.44, 0.55, yaw=rng.uniform(0, tau))
        box("Rubble", x - 0.55, 0.16, z - 0.4, 0.7, 0.32, 0.48, yaw=rng.uniform(0, tau))


def arch(angle, radius, width=7.2, height=6.4, y0=1.6):
    radial = Vector((cos(angle), 0, sin(angle)))
    tangent = Vector((-sin(angle), 0, cos(angle)))
    origin = polar(radius, angle)
    pier_h = height - 1.7
    for side in (-1, 1):
        p = origin + tangent * (side * width * 0.5)
        box("Pillars", p.x, y0 + pier_h * 0.5, p.z, 0.95, pier_h, 0.95, yaw=angle)
        box("Inlay", p.x, y0 + 0.18, p.z, 1.12, 0.16, 1.12, yaw=angle)
        box("Inlay", p.x, y0 + pier_h - 0.12, p.z, 1.08, 0.14, 1.08, yaw=angle)
        box("Basalt", p.x, y0 + pier_h + 0.12, p.z, 1.2, 0.28, 1.2, yaw=angle)
    steps = 11
    inner_r = width * 0.5 - 0.42
    outer_r = width * 0.5 + 0.38
    spring = y0 + pier_h
    for i in range(steps):
        t0, t1 = i / steps, (i + 1) / steps
        a0, a1 = pi * (1 - t0), pi * (1 - t1)

        def ring(a, rad, depth):
            c = origin + tangent * (cos(a) * rad) + Vector((0, spring + sin(a) * rad, 0))
            return c + radial * depth

        for depth0, depth1 in ((-0.42, 0.42),):
            face("Basalt", ring(a0, inner_r, depth0), ring(a1, inner_r, depth0),
                 ring(a1, inner_r, depth1), ring(a0, inner_r, depth1))
            face("Basalt", ring(a0, outer_r, depth1), ring(a1, outer_r, depth1),
                 ring(a1, outer_r, depth0), ring(a0, outer_r, depth0))
            face("Basalt", ring(a0, inner_r, depth0), ring(a0, outer_r, depth0),
                 ring(a1, outer_r, depth0), ring(a1, inner_r, depth0))
            face("Basalt", ring(a0, inner_r, depth1), ring(a1, inner_r, depth1),
                 ring(a1, outer_r, depth1), ring(a0, outer_r, depth1))
        if i in (0, steps - 1):
            face("Basalt", ring(a0, inner_r, -0.42), ring(a0, inner_r, 0.42),
                 ring(a0, outer_r, 0.42), ring(a0, outer_r, -0.42))
    key = origin + Vector((0, spring + outer_r + 0.18, 0))
    box("Inlay", key.x, key.y, key.z, 0.55, 0.7, 0.95, yaw=angle)
    box("Basalt", origin.x, spring + outer_r + 0.55, origin.z, 0.7, 0.28, width + 1.1, yaw=angle + pi / 2)


def cover_block(x, z, yaw, w, d, h):
    box("Basalt", x, h * 0.5, z, w, h, d, yaw=yaw)
    box("Inlay", x, h + 0.03, z, w * 0.92, 0.06, d * 0.92, yaw=yaw)


def rubble_pile(x, z, n=5):
    for _ in range(n):
        box(
            "Rubble",
            x + rng.uniform(-1.1, 1.1),
            rng.uniform(0.12, 0.38),
            z + rng.uniform(-1.1, 1.1),
            rng.uniform(0.45, 1.2),
            rng.uniform(0.22, 0.7),
            rng.uniform(0.4, 1.0),
            yaw=rng.uniform(0, tau),
        )


# --- Floors ---
radial_floor(ARENA_R, 0.0)
# Terrace deck
rows = int((TERRACE_OUT - TERRACE_IN) / 1.7) + 1
for row in range(rows):
    r0 = TERRACE_IN + row * 1.7
    r1 = min(TERRACE_OUT, r0 + 1.7)
    mid = 0.5 * (r0 + r1)
    n = max(24, int(tau * mid / 1.7))
    for i in range(n):
        a0 = (i + 0.5 * (row % 2)) * tau / n
        a1 = a0 + tau / n
        wedge_tile(rng.choice(("Slate", "Basalt", "Slate")), r0, r1, a0, a1, 1.6, thick=0.08)

# Outer ruin shelf
for row in range(6):
    r0 = OUTER_WALL_OUT + row * 1.55
    r1 = r0 + 1.55
    n = max(28, int(tau * r0 / 1.7))
    for i in range(n):
        a0 = i * tau / n
        a1 = a0 + tau / n
        y = -0.08 - row * 0.18
        wedge_tile("Basalt", r0, r1, a0, a1, y, thick=0.12, inset=0.05)

# Mortar underlay: arena disc, terrace ring, outer shelf. Never cover the pit.
for i in range(96):
    a0, a1 = tau * i / 96, tau * (i + 1) / 96
    face("Ground", Vector((0, -0.06, 0)), polar(ARENA_R + 0.2, a0, -0.06), polar(ARENA_R + 0.2, a1, -0.06))
    face("Ground", polar(TERRACE_IN - 0.05, a0, 1.5), polar(TERRACE_OUT, a0, 1.5),
         polar(TERRACE_OUT, a1, 1.5), polar(TERRACE_IN - 0.05, a1, 1.5))
    face("Ground", polar(OUTER_WALL_OUT, a0, -1.4), polar(CLIFF_R + 8, a0, -1.4),
         polar(CLIFF_R + 8, a1, -1.4), polar(OUTER_WALL_OUT, a1, -1.4))

# Cliff skirt
for i in range(80):
    a0, a1 = tau * i / 80, tau * (i + 1) / 80
    jag = rng.uniform(-1.4, 1.8)
    top0, top1 = polar(CLIFF_R + jag, a0, -0.9), polar(CLIFF_R + jag, a1, -0.9)
    bot0 = polar(CLIFF_R + 10 + rng.uniform(-1, 2), a0, -11.5)
    bot1 = polar(CLIFF_R + 10 + rng.uniform(-1, 2), a1, -11.5)
    face("Ground", top0, top1, bot1, bot0)
    if rng.random() > 0.45:
        rx, _, rz = polar(CLIFF_R + rng.uniform(1.5, 6), 0.5 * (a0 + a1))
        box("Rubble", rx, -1.6, rz, rng.uniform(1.4, 3.2), rng.uniform(1.2, 2.8),
            rng.uniform(1.2, 2.6), yaw=rng.uniform(0, tau))

# --- Inlay ---
for radius, width, y in (
    (5.9, 0.05, 0.012), (6.15, 0.028, 0.012),
    (11.8, 0.04, 0.012), (17.6, 0.045, 0.012),
    (21.4, 0.05, 0.012), (25.6, 0.04, 1.612),
    (31.8, 0.035, 1.612), (37.6, 0.05, 1.612),
):
    circle("Inlay", radius, width, Vector((0, y, 0)), steps=220)
for i in range(48):
    a = i * tau / 48
    diamond("Inlay", polar(6.15, a, 0.016), polar(0.22, a), polar(0.06, a + pi / 2))
for i in range(32):
    a = i * tau / 32
    diamond("Inlay", polar(17.6, a, 0.016), polar(0.28, a), polar(0.07, a + pi / 2))
# Center seal
circle("Inlay", 2.4, 0.04, Vector((0, 0.014, 0)), steps=80)
circle("Inlay", 1.15, 0.03, Vector((0, 0.014, 0)), steps=64)
for i in range(8):
    a = i * tau / 8
    diamond("Inlay", polar(1.8, a, 0.016), polar(0.34, a), polar(0.1, a + pi / 2))

# --- Walls, stairs, gates ---
ring_wall("Basalt", PARAPET_IN, PARAPET_OUT, 0.0, 1.15, segs=140)
ring_wall("Basalt", OUTER_WALL_IN, OUTER_WALL_OUT, 1.6, 2.55, segs=160, extra=0.02)
# Terrace riser
ring_wall("Basalt", TERRACE_IN - 0.08, TERRACE_IN + 0.12, 0.0, 1.6, segs=140, extra=-0.01)

for gate in GATES:
    stairs("Basalt", gate, PARAPET_IN - 0.55, 6, 0.266, 0.5, 6.8)
    lx, _, lz = polar(TERRACE_IN + 1.7, gate)
    box("Basalt", lx, 1.52, lz, 3.6, 0.16, 7.4, yaw=gate)
    box("Slate", lx, 1.62, lz, 3.4, 0.08, 7.1, yaw=gate)
    arch(gate, TERRACE_IN + 1.55, width=7.4, height=6.6, y0=1.6)

# --- Colonnade ---
for i in range(20):
    a = tau * i / 20 + 0.08
    if in_gate(a, extra=0.08):
        continue
    x, _, z = polar(PILLAR_R, a)
    h = rng.uniform(6.4, 8.6)
    broken = rng.random() < 0.18
    pillar(x, z, h, broken=broken)

# Extra inner shrine pillars near north observatory
for side in (-1, 1):
    x, _, z = polar(33.2, pi * 0.5 + side * 0.16)
    pillar(x, z, 5.4)

# --- Cover in the mid ring: keep the center open ---
cover_specs = [
    (16.2, 0.38, 0.42, 3.6, 1.2, 1.28),
    (17.0, 0.78, 0.82, 2.5, 2.3, 0.95),
    (16.6, 1.18, 1.22, 3.1, 1.1, 1.18),
    (17.4, 1.95, 2.0, 3.8, 1.22, 1.38),
    (16.4, 2.38, 2.42, 2.7, 2.1, 0.9),
    (16.9, 2.78, 2.84, 3.3, 1.15, 1.22),
    (17.1, 3.55, 3.6, 3.5, 1.18, 1.3),
    (16.5, 3.98, 4.02, 2.6, 2.2, 0.92),
    (17.3, 4.38, 4.44, 3.2, 1.12, 1.2),
    (16.7, 5.15, 5.2, 3.7, 1.2, 1.34),
    (17.0, 5.58, 5.62, 2.8, 2.0, 0.88),
    (16.3, 5.95, 6.0, 3.0, 1.08, 1.16),
]
for r, a, yaw, w, d, h in cover_specs:
    if in_gate(a, extra=0.14):
        continue
    x, _, z = polar(r, a)
    cover_block(x, z, yaw, w, d, h)
    if rng.random() > 0.45:
        rubble_pile(x + rng.uniform(-1.4, 1.4), z + rng.uniform(-1.4, 1.4), n=3)

# Broken columns as mid-field cover
for a, r, broken in (
    (0.58, 14.6, True), (1.12, 18.8, True), (2.28, 14.9, True),
    (2.72, 19.2, False), (3.85, 14.5, True), (4.32, 18.6, True),
    (5.42, 15.1, True), (5.88, 19.0, False),
):
    if in_gate(a, extra=0.12):
        continue
    x, _, z = polar(r, a)
    pillar(x, z, 4.8, broken=broken)

# Altars
for a in (0.95, 2.55, 4.15, 5.75):
    x, _, z = polar(12.4, a)
    box("Basalt", x, 0.48, z, 2.4, 0.96, 1.5, yaw=a)
    box("Inlay", x, 0.99, z, 2.05, 0.08, 1.22, yaw=a)
    spindle("Beacon", x, z, (1.04, 0.02), (1.52, 0.1), (1.95, 0.02), n=4)

# Ruined terrace walls for flanking cover
for a, r, yaw, w in (
    (0.7, 30.4, 0.7, 6.2), (1.9, 31.2, 1.95, 5.4),
    (2.6, 29.8, 2.55, 6.6), (3.9, 30.8, 3.85, 5.8),
    (4.6, 31.0, 4.55, 6.0), (5.7, 30.2, 5.75, 5.5),
):
    x, _, z = polar(r, a)
    box("Basalt", x, 2.35, z, w, 1.5, 0.7, yaw=yaw)
    box("Inlay", x, 3.14, z, w * 0.92, 0.08, 0.78, yaw=yaw)
    if rng.random() > 0.4:
        box("Basalt", x + cos(yaw) * w * 0.42, 2.7, z + sin(yaw) * w * 0.42, 0.7, 2.2, 0.7, yaw=yaw)

# --- North observatory ---
ox, _, oz = polar(32.6, pi * 0.5)
box("Basalt", ox, 2.15, oz, 9.2, 1.1, 7.4, yaw=0)
box("Slate", ox, 2.74, oz, 8.6, 0.12, 6.8, yaw=0)
circle("Inlay", 2.3, 0.04, Vector((ox, 2.82, oz)), steps=72)
# Observatory stairs from terrace
for i in range(4):
    box("Basalt", ox, 1.6 + (i + 0.5) * 0.28, oz - 4.3 - i * 0.42, 4.4, 0.28, 0.46)
# Small shrine
box("Basalt", ox, 3.35, oz + 1.6, 2.4, 1.1, 1.6)
spindle("Beacon", ox, oz + 1.6, (3.95, 0.02), (4.7, 0.12), (5.4, 0.02), n=5)
for side in (-1, 1):
    spindle("Pillars", ox + side * 3.4, oz + 2.4, (2.8, 0.38), (6.4, 0.28), (7.1, 0.03), n=6)
    spindle("Beacon", ox + side * 3.4, oz + 2.05, (3.4, 0.01), (4.3, 0.06), (6.1, 0.01), n=4)

# Side terrace platforms east/west
for gate, sign in ((0.0, 1), (pi, -1)):
    px, _, pz = polar(32.0, gate)
    box("Basalt", px, 2.05, pz, 6.4, 0.9, 5.2, yaw=gate)
    box("Slate", px, 2.54, pz, 5.9, 0.1, 4.7, yaw=gate)
    for i in range(3):
        box("Basalt", px - sign * (3.4 + i * 0.4), 1.6 + (i + 0.5) * 0.3, pz, 0.44, 0.3, 3.6, yaw=gate)

# Rubble around ruins
for a in (0.4, 1.2, 2.0, 2.8, 3.6, 4.4, 5.2, 5.9):
    x, _, z = polar(rng.uniform(40.5, 46.5), a)
    rubble_pile(x, z, n=rng.randint(4, 7))

# Fallen pillar segments
for a, r in ((0.5, 44.8), (2.2, 45.4), (3.7, 44.2), (5.1, 45.8)):
    x, _, z = polar(r, a)
    box("Pillars", x, 0.38, z, 3.4, 0.7, 0.7, yaw=a + 0.6)

# Parapet caps
for i in range(140):
    a = tau * (i + 0.5) / 140
    if in_gate(a):
        continue
    x, _, z = polar(0.5 * (PARAPET_IN + PARAPET_OUT), a)
    box("Inlay", x, 1.18, z, 0.42, 0.06, 0.7, yaw=a)

flat = {"Inlay"}
for name, (vertices, faces) in parts.items():
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=0.0001)
    if name not in flat:
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    if name == "Beacon":
        obj.color = (0.04, 0.68, 1, 1)
    elif name == "Inlay":
        obj.color = (0.49, 0.32, 0.14, 1)
    elif name == "Ground":
        obj.color = (0.03, 0.05, 0.08, 1)
    else:
        obj.color = (0.08, 0.11, 0.16, 1)

bpy.ops.export_scene.fbx(
    filepath=str(out / "Arena.fbx"),
    object_types={"MESH"},
    bake_space_transform=True,
    bake_anim=False,
    use_triangles=True,
    apply_scale_options="FBX_SCALE_ALL",
)
bpy.ops.wm.save_as_mainfile(filepath=str(here / "Arena.blend"), compress=True)
print("Arena exported", out / "Arena.fbx")
print("Meshes:", ", ".join(sorted(parts)))
for name, (vertices, faces) in parts.items():
    print(f"  {name}: {len(vertices)} verts, {len(faces)} faces")
