"""blender -b --factory-startup --python-exit-code 1 --python Tools/Starfall/forge.py"""
from math import cos, sin, tau, pi
from pathlib import Path
from random import Random
import bpy
import bmesh
from mathutils import Vector

here = Path(__file__).resolve().parent
out = here.parents[1] / "Assets" / "Starfall"
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
rng = Random(184)
parts = {}


def face(name, *points):
    vertices, faces = parts.setdefault(name, ([], []))
    faces.append(tuple(range(len(vertices), len(vertices) + len(points))))
    vertices.extend((-x, -z, y) for x, y, z in points)


def polar(r, a, h=0):
    return Vector((r*cos(a), h, r*sin(a)))


def stroke(name, p, q, w, end=None):
    d = q-p
    side = Vector((-d.z, 0, d.x)).normalized() * .5
    t = w if end is None else end
    face(name, p-side*w, p+side*w, q+side*t, q-side*t)


def circle(name, r, w, origin=Vector(), start=0, length=tau, steps=160):
    for j in range(steps):
        a, b = start+length*j/steps, start+length*(j+1)/steps
        face(name, origin+polar(r-w/2, a), origin+polar(r+w/2, a),
             origin+polar(r+w/2, b), origin+polar(r-w/2, b))


def diamond(name, p, d, s):
    face(name, p+d, p+s, p-d, p-s)


# Engraved outer dial, separate rotating star and floating cylindrical alphabet.
outer, inner, band = "Zodiac", "Orrery", "Incantation"
for radius, width in [(2.19, .013), (2.14, .031), (1.86, .014), (1.82, .009)]:
    circle(outer, radius, width)
for i in range(144):
    a = tau*i/144
    stroke(outer, polar(2.21, a), polar(2.31 if i%3 == 0 else 2.25, a), .018, .004)
for i in range(12):
    a = tau*i/12
    circle(outer, 2.36, .012, start=a+.055, length=pi/6-.11, steps=14)
    diamond(outer, polar(2.35, a), polar(.21, a), polar(.071, a+pi/2))
    circle(inner, .154, .019, polar(1.55, a), steps=36)
    diamond(inner, polar(1.55, a), polar(.105, a), polar(.043, a+pi/2))
    stroke(inner, polar(1.55, a+.094), polar(1.55, a+pi/3-.094), .014)
    stroke(inner, polar(1.55, a+.094), polar(1.55, a+2*pi/3-.094), .024)
    for side in [-1, 1]:
        stroke(inner, polar(.73, a+side*.20), polar(1.35, a), .009, .022)
for r, w in [(1.76, .016), (1.31, .012), (.765, .022), (.68, .009), (.52, .012)]:
    circle(inner, r, w)
for i in range(48):
    a = tau*i/48
    # Glyphs share a stem but vary in hooks, crossbars and diamonds.
    edges = [(1, 7), (0, 4), (4, 2), (3, 7), (7, 5), (0, 2), (3, 5), (6, 4), (4, 8)]
    for j, (s, e) in enumerate(edges):
        if j and rng.random() > .43:
            continue
        def node(k):
            return polar(2 + (k//3-1)*.088, a + (k%3-1)*.033)
        stroke(outer, node(s), node(e), .018)
        def floating(k, offset):
            return polar(1.58, a+(k%3-1)*.033+offset, .17+(k//3-1)*.093)
        u = Vector((e%3-s%3, e//3-s//3)).normalized()
        def point(k, sign):
            p = floating(k, sign*.006*u.y)
            p.y -= sign*.01*u.x
            return p
        face(band, point(s, 1), point(s, -1), point(e, -1), point(e, 1))
for h in [.025, .315]:
    for i in range(144):
        a, b = tau*i/144, tau*(i+1)/144
        face(band, polar(1.58, a, h), polar(1.58, b, h),
             polar(1.58, b, h+.009), polar(1.58, a, h+.009))
for i in range(6):
    for j in range(60):
        t = j/60
        a = tau*i/6 + t*2.7
        def spiral(x, edge):
            return polar(1.85-x*.73, a+(x-t)*2.7, x*x*2.4+edge*.054*sin(pi*x))
        face("Ascension", spiral(t, 0), spiral(t, 1), spiral(t+1/60, 1), spiral(t+1/60, 0))

# Continuous surface for the telegraph, moving shock fronts and their soft outer halos.
for i in range(128):
    face("Wave", Vector(), polar(1.16, tau*i/128), polar(1.16, tau*(i+1)/128))
for i in range(16):
    a = i*tau/16
    p = Vector()
    for step in range(1, 10):
        a += rng.uniform(-.18, .18)
        q = polar(step*rng.uniform(.29, .32), a)
        stroke("Fissures", p, q, .013*(10-step), .008*(10-step))
        if step in (3, 5, 7):
            stroke("Fissures", q, q+polar(.57, a+rng.choice([-1, 1])*.96), .045, .001)
        p = q


def lathe(name, rings, n=12, flutes=0):
    rows = []
    for x, y, z, rx, rz in rings:
        rows.append([Vector((x, y, z))+Vector((rx*cos(tau*i/n), 0, rz*sin(tau*i/n))) *
                     (1+flutes*(-1)**i) for i in range(n)])
    for low, high in zip(rows, rows[1:]):
        for i in range(n):
            face(name, low[i-1], low[i], high[i], high[i-1])
    face(name, *rows[0])
    face(name, *reversed(rows[-1]))


def spindle(name, x, z, *profile, n=10):
    lathe(name, [(x, y, z, r, r) for y, r in profile], n)


# Hooded astronomer, in a casting pose. All pieces share a foot pivot.
cloth, trim, shade, gem = "Mantle", "Brass", "Shadow", "Sapphire"
for i in [-1, 1]:
    spindle(shade, i*.15, -.045, (0, .114), (.17, .102), (.56, .086))
    lathe(cloth, [(i*.19, 1.29, 0, .16, .184), (i*.32, 1.18, 0, .145, .148),
                  (i*.48, 1.13, -.08, .118, .13), (i*.63, 1.27, -.15, .14, .145)])
    spindle(trim, i*.63, -.15, (1.26, .15), (1.31, .142))
    spindle(shade, i*.65, -.15, (1.30, .076), (1.42, .083), (1.46, .051))
    spindle(trim, i*.255, 0, (1.234, .17), (1.34, .146), (1.43, .02), n=6)
lathe(cloth, [(0, .19, .12, .49, .41), (0, .56, .04, .35, .29), (0, 1, 0, .188, .155),
              (0, 1.32, 0, .29, .18), (0, 1.4, 0, .17, .143)], 24, .09)
lathe(trim, [(0, .21, .12, .5, .42), (0, .255, .11, .485, .411)], 24, .09)
spindle(trim, 0, 0, (.94, .228), (1.034, .219))
spindle(cloth, 0, 0, (1.33, .246), (1.55, .267), (1.78, .193), (1.93, .04))
lathe(shade, [(0, 1.36, -.16, .09, .075), (0, 1.54, -.193, .205, .116),
              (0, 1.74, -.156, .034, .057)])
for i in [-1, 1]:
    spindle(gem, i*.068, -.301, (1.518, .003), (1.565, .024), (1.601, .002), n=4)
spindle(gem, 0, -.216, (1.13, .006), (1.26, .076), (1.355, .005), n=5)
spindle(trim, .65, -.15, (.09, .006), (.26, .034), (1.68, .027), (1.81, .09), (1.87, .024))
spindle(gem, .65, -.15, (1.9, .002), (2.10, .11), (2.34, .002), n=5)
for i in [-1, 1]:
    lathe(trim, [(.65, 1.76, -.15, .046, .035), (.65+i*.18, 1.97, -.15, .038, .023),
                 (.65+i*.161, 2.19, -.15, .003, .003)], 5)

# A cracked shell: offset and shrink each triangular plate over the hot core.
bm = bmesh.new()
bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1)
for v in bm.verts:
    v.co *= rng.uniform(.94, 1.055)
for f in bm.faces:
    vs = [v.co.copy() for v in f.verts]
    face("Magma", *[p*1.012 for p in vs])
    c = sum(vs, Vector())/3
    scale = rng.uniform(1.035, 1.14)
    inset = .16+.079*sin(c.x*35+c.y*7+c.z*15)
    top = [p.lerp(c, inset)*scale for p in vs]
    base = [p.lerp(c, inset*.6)*.976 for p in vs]
    face("Crust", *top)
    for j in range(3):
        face("Crust", top[j-1], top[j], base[j], base[j-1])
bm.free()
spindle("Shard", 0, 0, (-.87, .18), (-.25, .68), (.53, .55), (.93, .087), n=5)

# Concentric cut-stone terrace with chamfered joints and bronze inlay.
for row in range(11):
    n = 8+row*5
    for i in range(n):
        r = .04+row*1.14
        a = (i+.5*(row%2))*tau/n
        tile = rng.choice(["Slate", "Slate", "Basalt"])
        def corners(inset, y):
            gap = (.009+inset)/(r+.56)
            return [polar(rad, angle, y) for rad, angle in (
                (r+inset, a+gap), (r+1.12-inset, a+gap),
                (r+1.12-inset, a+tau/n-gap), (r+inset, a+tau/n-gap))]
        top, bottom = corners(.025, 0), corners(0, -.035)
        face(tile, *top)
        for j in range(4):
            face(tile, top[j], top[j-1], bottom[j-1], bottom[j])
for radius in [4.73, 4.81, 7.25, 7.42, 9.95]:
    circle("Inlay", radius, .026, Vector((0, .003, 0)), steps=240)
for i in range(64):
    a = i*tau/64
    diamond("Inlay", polar(4.81, a, .005), polar(.19, a), polar(.05, a+pi/2))
for i in range(22):
    a = tau*i/22
    x, _, z = polar(10.7, a)
    if z < -2:
        continue
    h = rng.uniform(2.8, 6)
    spindle("Pillars", x, z, (-.5, .71), (.3, .67), (.52, .47), (h, .32), (h+.84, .02), n=6)
    for y in [.6, .76, h-.2, h-.04]:
        spindle("Inlay", x, z, (y, .49 if y < 1 else .36), (y+.063, .49 if y < 1 else .36), n=6)
    spindle("Beacon", x, z-.44, (1, .01), (1.67, .069), (h-.39, .01), n=4)

flat = {outer, inner, band, "Wave", "Fissures", "Ascension", "Inlay"}
for name, (vertices, faces) in parts.items():
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=.00001)
    if name not in flat:
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    if name in flat or name in {gem, "Magma", "Beacon"}:
        obj.color = (1, .22, .035, 1) if name in {"Magma", "Fissures"} else (.04, .68, 1, 1)
    else:
        obj.color = (.33, .21, .08, 1) if name == trim else (.053, .085, .14, 1)

bpy.ops.export_scene.fbx(filepath=str(out/"Starfall.fbx"), object_types={'MESH'},
                         bake_space_transform=True, bake_anim=False, use_triangles=True,
                         apply_scale_options='FBX_SCALE_ALL')
# Spread the parts out in the source file only, for easy inspection.
for ob in bpy.context.scene.objects:
    if ob.name in {outer, inner, band, "Ascension"}:
        ob.location = (3, 0, .05)
    elif ob.name in {"Crust", "Magma"}:
        ob.location = (-3, 0, 2.5)
    elif ob.name == "Wave":
        ob.location = (-6.8, 0, .06)
    elif ob.name in {"Fissures", "Shard"}:
        ob.location = (-3, 0, .06)
    elif ob.name in {cloth, shade, gem, trim}:
        ob.location = (3, 0, 0)
for area in bpy.context.screen.areas:
    if area.type == 'VIEW_3D':
        area.spaces.active.shading.color_type = 'OBJECT'
bpy.ops.wm.save_as_mainfile(filepath=str(here/"Starfall.blend"), compress=True)
