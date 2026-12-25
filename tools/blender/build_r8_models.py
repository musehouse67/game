#!/usr/bin/env python3
# r8-model: authored Blender meshes for the Snow Village art sample.
# pingu r7 verdict: style much improved but still geometric-primitive
# assembly. This script builds real modeled assets (irregular displaced
# walls, thick sagging roof, recessed door/windows, bent-trunk pines with
# volumetric foliage, sculpted snow drifts, modeled props) and exports
# FBX into the Unity project. Textures stay the registered Poly Haven
# CC0 PBR set; Unity assigns materials by MAT_* name. UVs are box-projected
# at world scale so texel density matches the r7 procedural geometry.
#
# Run: blender --background --python tools/blender/build_r8_models.py
# Optional: -- --render /tmp/r8_preview.png  (contact-sheet render)
import bpy, bmesh, math, os, random, sys
from mathutils import Vector, Euler

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "SnowVillage/Assets/_Snow/Resources/ArtSample/Models")
os.makedirs(OUT, exist_ok=True)

TILES = {"woodWall":1.0,"woodDark":1.2,"stone":1.5,"roof":1.5,"snowCap":2.0,
         "snowDrift":2.0,"trim":1.0,"trunk":1.0,"bark":1.0,"iron":1.0,
         "glassWarm":1.0,"glassDark":1.0,"curtain":1.0,"foliageVol":0.55,
         "logEnd":0.5}
MATS = {}
def mat(name):
    if name not in MATS:
        m = bpy.data.materials.new("MAT_" + name)
        m.use_nodes = True
        MATS[name] = m
    return MATS[name]

def clear():
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete()
    for coll in (bpy.data.meshes, bpy.data.curves):
        for x in list(coll):
            if x.users == 0: coll.remove(x)

def rng(seed): return random.Random(seed)

def box_uv(obj, tile):
    me = obj.data
    if not me.uv_layers: me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active.data
    mw = obj.matrix_world
    for poly in me.polygons:
        n = (mw.to_3x3() @ poly.normal)
        ax = max(range(3), key=lambda i: abs(n[i]))
        others = [i for i in range(3) if i != ax]
        for li in poly.loop_indices:
            v = mw @ me.vertices[me.loops[li].vertex_index].co
            uv[li].uv = (v[others[0]] / tile, v[others[1]] / tile)

def finish(obj, material, tile=None, smooth=False, bevel=0.0, noise=0.0,
           seed=1, subdiv=0, flat_bottom=None):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    if subdiv:
        bm = bmesh.new(); bm.from_mesh(obj.data)
        bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=subdiv,
                                  use_grid_fill=True)
        bm.to_mesh(obj.data); bm.free()
    if noise:
        r = rng(seed)
        me = obj.data
        me.calc_loop_triangles()
        # vertex normals via polygons
        norms = [Vector((0,0,0)) for _ in me.vertices]
        for p in me.polygons:
            for vi in p.vertices: norms[vi] += p.normal
        mw = obj.matrix_world
        inv = mw.inverted()
        for i, v in enumerate(me.vertices):
            w = mw @ v.co
            if flat_bottom is not None and w.z < flat_bottom + 0.02:
                continue
            n = norms[i]
            if n.length == 0: continue
            n.normalize()
            amt = noise * (r.random() * 2 - 1)
            w2 = w + (mw.to_3x3() @ n) * amt
            v.co = inv @ w2
    if bevel and bevel >= 0.02:
        mod = obj.modifiers.new("bev", 'BEVEL')
        mod.width = bevel; mod.segments = 1
        mod.limit_method = 'ANGLE'
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if smooth:
        for p in obj.data.polygons: p.use_smooth = True
    obj.data.materials.clear()
    obj.data.materials.append(mat(material))
    box_uv(obj, tile or TILES.get(material, 1.0))
    obj.select_set(False)
    return obj

def cube(loc, dims, material, rot=(0,0,0), **kw):
    bpy.ops.mesh.primitive_cube_add(location=loc)
    o = bpy.context.object
    o.dimensions = dims
    o.rotation_euler = Euler(rot)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(o, material, **kw)

def cyl(loc, r, h, material, rot=(0,0,0), verts=14, r2=None, **kw):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r,
        radius2=r if r2 is None else r2, depth=h, location=loc)
    o = bpy.context.object
    o.rotation_euler = Euler(rot)
    return finish(o, material, smooth=True, **kw)

def blob(loc, scale, material, seed=1, noise=0.16, subdiv=1, rot=(0,0,0), **kw):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdiv, radius=1.0,
                                          location=loc)
    o = bpy.context.object
    o.scale = scale
    o.rotation_euler = Euler(rot)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    # radial noise in local space
    for v in o.data.vertices:
        d = v.co.normalized()
        w = (math.sin(d.x*4.1 + seed*1.7) * 0.55
             + math.sin(d.y*5.3 + seed*0.9) * 0.30
             + math.sin(d.z*6.1 + seed*2.3) * 0.35)
        v.co += d * noise * w * min(scale)
    return finish(o, material, smooth=True, **kw)

def tube(points, r0, r1, material, seg=7, seed=1, **kw):
    pts = [Vector(p) for p in points]
    verts, faces = [], []
    for i, p in enumerate(pts):
        t = i / max(1, len(pts) - 1)
        rad = r0 + (r1 - r0) * t
        if i == 0: tang = (pts[1] - pts[0]).normalized()
        elif i == len(pts) - 1: tang = (pts[-1] - pts[-2]).normalized()
        else: tang = (pts[i+1] - pts[i-1]).normalized()
        up = Vector((0,0,1)) if abs(tang.z) < 0.9 else Vector((1,0,0))
        side = tang.cross(up).normalized()
        up2 = side.cross(tang).normalized()
        for j in range(seg):
            a = j / seg * math.tau
            verts.append(tuple(p + (side * math.cos(a) + up2 * math.sin(a)) * rad))
    for i in range(len(pts) - 1):
        for j in range(seg):
            a = i*seg+j; b = i*seg+(j+1)%seg; c = a+seg; d = b+seg
            faces.append((a, c, d, b))
    faces.append(tuple(range(seg-1, -1, -1)))
    base = (len(pts)-1)*seg
    faces.append(tuple(base+j for j in range(seg)))
    me = bpy.data.meshes.new("tube")
    me.from_pydata(verts, [], faces); me.update()
    o = bpy.data.objects.new("tube", me)
    bpy.context.collection.objects.link(o)
    return finish(o, material, smooth=True, **kw)

def sheet(verts, faces, material, thick=0.08, **kw):
    me = bpy.data.meshes.new("sheet")
    me.from_pydata(verts, [], faces); me.update()
    o = bpy.data.objects.new("sheet", me)
    bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    mod = o.modifiers.new("sol", 'SOLIDIFY'); mod.thickness = thick
    bpy.ops.object.modifier_apply(modifier=mod.name)
    o.select_set(False)
    return finish(o, material, smooth=True, **kw)

def deform_world(obj, fn):
    mw = obj.matrix_world.copy()
    inv = mw.inverted()
    for v in obj.data.vertices:
        w = mw @ v.co
        v.co = inv @ fn(w)
    obj.data.update()

def join_by_material():
    groups = {}
    for o in list(bpy.context.scene.objects):
        if o.type != 'MESH': continue
        m = o.data.materials[0].name if o.data.materials else "MAT_none"
        groups.setdefault(m, []).append(o)
    for m, objs in groups.items():
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs: o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        if len(objs) > 1: bpy.ops.object.join()
        objs[0].name = m
    bpy.ops.object.select_all(action='SELECT')

def tri_count():
    total = 0
    for o in bpy.context.scene.objects:
        if o.type == 'MESH':
            o.data.calc_loop_triangles()
            total += len(o.data.loop_triangles)
    return total

def export(name):
    join_by_material()
    tris = tri_count()
    path = os.path.join(OUT, name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True,
        axis_forward='-Z', axis_up='Y', apply_unit_scale=True,
        bake_space_transform=True, mesh_smooth_type='FACE',
        use_mesh_modifiers=True, add_leaf_bones=False)
    print(f"MODEL {name} tris={tris} bytes={os.path.getsize(path)}")
    return tris

# ---------------------------------------------------------------- house
# Blender coords: x width, y depth (front = -y), z up. Matches r7 dims:
# w 7.2, d 5.6, foundation 0.6, walls to 4.2, ridge ~6.55.
def wall_rect(x0, x1, z0, z1, y, material="woodWall", seed=1, thick=0.24):
    return cube(((x0+x1)/2, y, (z0+z1)/2), (x1-x0, thick, z1-z0), material,
                bevel=0.015, noise=0.012, subdiv=1, seed=seed)

def window_unit(cx, cz, y, w=1.15, h=1.35, lit=True, seed=1, facing=-1):
    """Recessed window on a wall at depth y; facing -1 = front (-y out)."""
    r = rng(seed)
    out = facing  # outward direction sign in y
    glass_y = y - out * 0.10          # recessed behind wall face
    frame_y = y + out * 0.03
    # reveal lining (the recess walls)
    for sx in (-1, 1):
        cube((cx + sx*(w/2+0.03), y - out*0.02, cz), (0.07, 0.30, h+0.10),
             "trim", bevel=0.012, seed=seed+sx)
    cube((cx, y - out*0.02, cz + h/2 + 0.03), (w+0.12, 0.30, 0.07),
         "trim", bevel=0.012, seed=seed+3)
    # glass + curtains
    cube((cx, glass_y, cz), (w, 0.04, h),
         "glassWarm" if lit else "glassDark", bevel=0.008, seed=seed+4)
    for sx in (-1, 1):
        cw = w * (0.20 + 0.08 * r.random())
        cube((cx + sx*(w/2 - cw/2), glass_y + out*0.035, cz),
             (cw, 0.025, h*0.94), "curtain", bevel=0.01, noise=0.008,
             subdiv=2, seed=seed+5+sx)
    # frame + mullions proud of glass, behind wall face plane
    for sx in (-1, 1):
        cube((cx + sx*(w/2+0.055), frame_y, cz), (0.11, 0.10, h+0.22),
             "trim", bevel=0.018, seed=seed+7+sx)
    cube((cx, frame_y, cz + h/2 + 0.055), (w+0.22, 0.10, 0.11),
         "trim", bevel=0.018, seed=seed+9)
    cube((cx, glass_y + out*0.05, cz), (0.055, 0.05, h), "trim",
         bevel=0.01, seed=seed+10)
    cube((cx, glass_y + out*0.05, cz), (w, 0.05, 0.055), "trim",
         bevel=0.01, seed=seed+11)
    # sill with sculpted snow + header beam
    cube((cx, y + out*0.10, cz - h/2 - 0.10), (w+0.38, 0.34, 0.10),
         "trim", bevel=0.02, rot=(out*0.05, 0, 0.01), seed=seed+12)
    blob((cx, y + out*0.12, cz - h/2 - 0.02), (w*0.52, 0.17, 0.055),
         "snowCap", seed=seed+13, noise=0.35)
    cube((cx, y + out*0.06, cz + h/2 + 0.20), (w+0.42, 0.16, 0.14),
         "woodDark", bevel=0.02, rot=(0, 0, 0.008), seed=seed+14)
    # shutters: planked, one ajar, snow on top
    for sx in (-1, 1):
        ajar = 0.30 if (sx > 0 and cx > 0) else 0.03 * r.random()
        sh = cube((cx + sx*(w/2+0.36), y + out*0.05, cz),
                  (0.46, 0.05, h+0.12), "woodDark", bevel=0.015,
                  noise=0.008, subdiv=1, seed=seed+15+sx,
                  rot=(0, 0, 0))
        # rotate around its hinge edge approximately
        sh.rotation_euler = Euler((0, 0, 0))
        deform_world(sh, lambda p, sx=sx, ajar=ajar, cx=cx, y=y, out=out:
            Vector((p.x, p.y + out * ajar * max(0.0, sx*(p.x-cx) - 0.55), p.z)))
        for bz in (-0.38, 0.38):
            cube((cx + sx*(w/2+0.36), y + out*0.085, cz + bz*h),
                 (0.44, 0.035, 0.10), "woodDark", bevel=0.01, seed=seed+17)
        blob((cx + sx*(w/2+0.36), y + out*0.06, cz + h/2 + 0.10),
             (0.24, 0.07, 0.045), "snowCap", seed=seed+18+sx, noise=0.4)

def build_house():
    clear()
    W, D, F, WT = 7.2, 5.6, 0.6, 4.2
    front, back = -D/2, D/2
    # foundation: displaced stone block + protruding boulders
    cube((0, 0, F/2), (W+0.18, D+0.18, F+0.1), "stone", bevel=0.05,
         noise=0.035, subdiv=2, seed=101, flat_bottom=-0.05)
    r = rng(102)
    for i in range(26):
        side = i % 4
        t = r.uniform(-0.92, 0.92)
        if side == 0: p = (t*W/2, front-0.10, r.uniform(0.08, 0.42))
        elif side == 1: p = (t*W/2, back+0.10, r.uniform(0.08, 0.42))
        elif side == 2: p = (-W/2-0.10, t*D/2, r.uniform(0.08, 0.42))
        else: p = (W/2+0.10, t*D/2, r.uniform(0.08, 0.42))
        s = r.uniform(0.13, 0.30)
        blob(p, (s, s*0.75, s*0.7), "stone", seed=200+i, noise=0.30,
             rot=(r.random(), r.random(), r.random()*3))
    # front wall with real door/window openings
    fy = front + 0.12
    for (x0, x1, z0, z1) in [
            (-3.6,-2.925,F,WT), (-1.775,-0.55,F,WT),
            (-2.925,-1.775,F,1.875), (-2.925,-1.775,3.225,WT),
            (0.55,1.775,F,WT), (2.925,3.6,F,WT),
            (1.775,2.925,F,1.875), (1.775,2.925,3.225,WT),
            (-0.55,0.55,2.80,WT)]:
        wall_rect(x0, x1, z0, z1, fy, seed=int((x0+4)*10+z0*3))
    # back wall solid segments (door/window applied recessed frames)
    by = back - 0.12
    wall_rect(-3.6, 3.6, F, WT, by, seed=301)
    # side walls with window opening on +x, vent side solid
    for sx in (-1, 1):
        x = sx * (W/2 - 0.12)
        if sx > 0:  # window hole y -1.2..-0.05 (Unity z 0.6 mirrored)
            for (y0, y1, z0, z1) in [(-2.8,-1.2,F,WT), (-0.05,2.8,F,WT),
                    (-1.2,-0.05,F,1.875), (-1.2,-0.05,3.225,WT)]:
                cube((x, (y0+y1)/2, (z0+z1)/2), (0.24, y1-y0, z1-z0),
                     "woodWall", bevel=0.015, noise=0.012, subdiv=2,
                     seed=int(y0*7+z0*3)+400)
        else:
            cube((x, 0, (F+WT)/2), (0.24, D, WT-F), "woodWall",
                 bevel=0.015, noise=0.012, subdiv=2, seed=401)
    # interior dark core so openings never see through the house
    cube((0, 0.25, 2.3), (W-0.7, D-0.9, 3.6), "woodDark", seed=402)
    # corner posts: tapered, slightly leaning cylinders
    for sx in (-1, 1):
        for sy in (-1, 1):
            tube([(sx*(W/2-0.02), sy*(D/2-0.02), F-0.05),
                  (sx*(W/2+0.015), sy*(D/2+0.01), 2.4),
                  (sx*(W/2-0.03), sy*(D/2-0.015), WT+0.05)],
                 0.155, 0.135, "woodDark", seg=9, seed=410)
    # horizontal beams with sag, all four faces
    for (loc, dims, rot) in [
            ((0, front-0.03, WT-0.14), (W+0.24, 0.16, 0.26), 0),
            ((0, front-0.03, F+0.13), (W+0.24, 0.16, 0.22), 0),
            ((0, back+0.03, WT-0.14), (W+0.24, 0.16, 0.26), 0),
            ((0, back+0.03, F+0.13), (W+0.24, 0.16, 0.22), 0),
            ((0, back+0.02, 2.45), (W+0.10, 0.12, 0.13), 0)]:
        b = cube(loc, dims, "woodDark", bevel=0.025, noise=0.01,
                 subdiv=2, seed=int(loc[2]*10)+420)
        deform_world(b, lambda p: Vector((p.x, p.y,
            p.z - 0.035 * max(0.0, 1 - (p.x/3.7)**2))))
    for sx in (-1, 1):
        for z in (WT-0.14, 2.45):
            cube((sx*(W/2+0.03), 0, z), (0.16, D+0.2, 0.24 if z > 3 else 0.13),
                 "woodDark", bevel=0.025, noise=0.01, subdiv=2, seed=430+sx)
    # gables: subdivided prism, displaced
    for sy in (-1, 1):
        y0 = sy*(D/2-0.24); y1 = sy*(D/2-0.02)
        verts = [(-W/2, y0, WT), (W/2, y0, WT), (0, y0, WT+1.62),
                 (-W/2, y1, WT), (W/2, y1, WT), (0, y1, WT+1.62)]
        faces = [(0,1,2), (5,4,3), (0,3,4,1), (1,4,5,2), (2,5,3,0)]
        me = bpy.data.meshes.new("gable"); me.from_pydata(verts, [], faces)
        me.update()
        o = bpy.data.objects.new("gable", me)
        bpy.context.collection.objects.link(o)
        finish(o, "woodWall", bevel=0.02, noise=0.012, subdiv=1, seed=440+sy)
    # roof: thick slabs, sagging along depth, irregular eave edge
    for s in (-1, 1):
        roof = cube((s*1.92, 0, 5.18), (4.95, D+1.15, 0.17), "roof",
                    rot=(0, s*math.radians(36.5), 0), bevel=0.03,
                    noise=0.008, subdiv=2, seed=450+s)
        def sag(p, s=s):
            dip = 0.07 * max(0.0, 1 - (p.y/3.4)**2)
            edge = 0.05 * math.sin(p.y*4.1 + s) if s*p.x > 3.55 else 0.0
            return Vector((p.x, p.y, p.z - dip + edge))
        deform_world(roof, sag)
        # fascia beam under eave
        cube((s*(W/2+0.44), 0, 3.86), (0.13, D+1.15, 0.34), "woodDark",
             bevel=0.025, noise=0.01, subdiv=2, seed=455+s)
        # rafter tails under eave
        for i in range(9):
            y = -3.0 + i * 0.75
            cube((s*(W/2+0.28), y, 4.02), (0.62, 0.11, 0.13), "woodDark",
                 rot=(0, s*math.radians(36.5), 0), bevel=0.02, seed=460+i)
        # sculpted snow cap sheet on upper slope, wavy stopping edge
        verts, faces = [], []
        rows, cols = 7, 26
        rr = rng(470+s)
        wave = [rr.uniform(0.42, 0.66) for _ in range(cols+1)]
        for j in range(cols+1):
            y = -3.32 + j * (6.64/cols)
            for i in range(rows+1):
                t = i / rows * wave[j]     # 0 ridge -> wavy edge
                x = s * (0.06 + t * 3.95)
                z = 6.62 - t * 2.62 + 0.10 + 0.05*math.sin(y*2.3+i) \
                    + rr.uniform(-0.015, 0.03)
                verts.append((x, y, z))
        for j in range(cols):
            for i in range(rows):
                a = j*(rows+1)+i; b = a+rows+1
                faces.append((a, b, b+1, a+1) if s > 0 else (a, a+1, b+1, b))
        sheet(verts, faces, "snowCap", thick=0.10, seed=471+s)
        # icicles under eave
        for i in range(24):
            if rr.random() < 0.35: continue
            y = -3.2 + i * 0.28 + rr.uniform(-0.05, 0.05)
            ln = rr.uniform(0.14, 0.55)
            cyl((s*(W/2+0.42), y, 3.70-ln/2), 0.001, ln, "glassDark",
                verts=6, r2=0.030, seed=480+i)
    # ridge snow: wavy tube
    pts = [(rr2, -3.35 + i*0.84, 6.66 + 0.04*math.sin(i*1.7))
           for i, rr2 in enumerate([0.02,-0.03,0.04,0.0,-0.04,0.03,-0.02,0.02,0.0])]
    tube(pts, 0.20, 0.20, "snowCap", seg=9, seed=490)
    # chimney: tapered, displaced, cap + snow + dark flue
    ch = cube((1.9, 0.8, 6.45), (0.66, 0.66, 2.7), "stone", bevel=0.04,
              noise=0.03, subdiv=2, seed=500)
    deform_world(ch, lambda p: Vector((
        1.9 + (p.x-1.9) * (1 - 0.16*max(0.0, (p.z-5.1)/2.1)) + 0.03*max(0.0,(p.z-5.1)/2.1),
        0.8 + (p.y-0.8) * (1 - 0.16*max(0.0, (p.z-5.1)/2.1)), p.z)))
    cube((1.93, 0.8, 7.86), (0.92, 0.92, 0.17), "stone", bevel=0.04,
         noise=0.02, subdiv=2, seed=501)
    cube((1.93, 0.8, 7.98), (0.46, 0.46, 0.10), "iron", bevel=0.02, seed=502)
    blob((1.72, 0.62, 7.98), (0.30, 0.28, 0.07), "snowCap", seed=503, noise=0.4)
    blob((2.16, 0.98, 7.97), (0.24, 0.22, 0.06), "snowCap", seed=504, noise=0.4)
    # door: recessed plank door, frame, glass, handle, steps, porch
    cube((0, front+0.16, F+1.10), (1.04, 0.09, 2.20), "woodDark",
         bevel=0.02, noise=0.01, subdiv=2, seed=510)
    for i in range(4):  # plank grooves
        cube((-0.39+i*0.26, front+0.105, F+1.10), (0.035, 0.03, 2.14),
             "iron", seed=511+i)
    for bz in (0.45, 1.75):  # ledges
        cube((0, front+0.10, F+bz), (0.98, 0.05, 0.14), "woodDark",
             bevel=0.015, seed=515)
    cube((0, front+0.10, F+1.82), (0.60, 0.05, 0.54), "glassWarm",
         bevel=0.01, seed=516)
    for sx in (-1, 1):
        cube((sx*0.60, front-0.02, F+1.12), (0.14, 0.20, 2.36), "trim",
             bevel=0.025, seed=517+sx)
    cube((0, front-0.02, F+2.34), (1.34, 0.20, 0.16), "trim",
         bevel=0.025, seed=519)
    blob((0.38, front-0.06, F+1.05), (0.05, 0.05, 0.05), "iron",
         seed=520, noise=0.1)
    cube((0, front-0.55, 0.17), (1.75, 1.05, 0.34), "stone", bevel=0.05,
         noise=0.03, subdiv=2, seed=521)
    cube((0, front-0.95, 0.07), (1.9, 0.55, 0.16), "stone", bevel=0.04,
         noise=0.03, subdiv=2, seed=522)
    blob((-0.45, front-0.55, 0.38), (0.55, 0.42, 0.07), "snowCap",
         seed=523, noise=0.4)
    blob((0.52, front-0.62, 0.37), (0.42, 0.36, 0.06), "snowCap",
         seed=524, noise=0.4)
    # porch roof: bent slab + brackets + snow
    pr = cube((0, front-0.58, F+2.66), (2.05, 1.30, 0.11), "roof",
              rot=(math.radians(-17), 0, 0.01), bevel=0.03, noise=0.008,
              subdiv=2, seed=530)
    cube((0, front-1.16, F+2.48), (2.10, 0.10, 0.22), "woodDark",
         bevel=0.02, seed=531)
    for sx in (-1, 1):
        tube([(sx*0.84, front+0.02, F+1.85), (sx*0.84, front-0.55, F+2.30),
              (sx*0.84, front-1.02, F+2.50)], 0.055, 0.045, "woodDark",
             seg=7, seed=532+sx)
    blob((0, front-0.55, F+2.82), (0.95, 0.55, 0.10), "snowCap",
         seed=534, noise=0.35, rot=(math.radians(-17), 0, 0))
    # wall lamp geometry
    tube([(0.95, front+0.02, F+2.42), (0.95, front-0.30, F+2.48)],
         0.03, 0.025, "iron", seg=6, seed=540)
    cube((0.95, front-0.36, F+2.24), (0.24, 0.24, 0.34), "glassWarm",
         bevel=0.02, seed=541)
    cyl((0.95, front-0.34, F+2.44), 0.17, 0.09, "iron", verts=4,
        r2=0.05, seed=542)
    blob((0.95, front-0.34, F+2.52), (0.15, 0.15, 0.045), "snowCap",
         seed=543, noise=0.4)
    # windows front / gable / side / back
    window_unit(-2.35, 2.55, front, lit=True, seed=550)
    window_unit(2.35, 2.55, front, lit=True, seed=570)
    window_unit(0, WT+0.82, front+0.02, w=0.72, h=0.72, lit=True, seed=590)
    # side window (+x): reuse unit rotated via temporary transform trick:
    # build at front then rotate whole new objects around house centre
    for sgn, sd in ((90, 610), (-90, 620)):
        before = set(bpy.context.scene.objects)
        window_unit(0.62, 2.55, front - 0.82, lit=False, seed=sd)
        for o in set(bpy.context.scene.objects) - before:
            mw = o.matrix_world.copy()
            rot = Euler((0, 0, math.radians(sgn))).to_matrix().to_4x4()
            o.matrix_world = rot @ mw
    # back door + window (applied, frames proud, slab recessed look)
    cube((1.55, back+0.06, F+1.06), (0.96, 0.10, 2.12), "woodDark",
         bevel=0.02, noise=0.01, subdiv=2, seed=630)
    for sx in (-1, 1):
        cube((1.55+sx*0.55, back+0.05, F+1.10), (0.13, 0.16, 2.30),
             "trim", bevel=0.02, seed=631+sx)
    cube((1.55, back+0.12, F+1.78), (0.52, 0.05, 0.46), "glassDark",
         bevel=0.01, seed=633)
    cube((1.55, back+0.55, 0.30), (1.5, 0.95, 0.62), "stone", bevel=0.05,
         noise=0.03, subdiv=2, seed=634)
    cube((1.55, back+1.05, 0.10), (1.65, 0.70, 0.22), "stone", bevel=0.04,
         noise=0.03, subdiv=2, seed=635)
    before = set(bpy.context.scene.objects)
    window_unit(1.7, 2.55, front, lit=False, seed=640)
    for o in set(bpy.context.scene.objects) - before:
        mw = o.matrix_world.copy()
        rot = Euler((0, 0, math.radians(180))).to_matrix().to_4x4()
        o.matrix_world = rot @ mw
    # vents + downspouts
    for (vx, vy, rotz) in [(2.2, back+0.04, 0), (-W/2-0.04, -1.5, math.radians(90))]:
        cube((vx, vy, WT-0.55), (0.54, 0.10, 0.44), "woodDark",
             rot=(0, 0, rotz), bevel=0.02, seed=650)
        for i in range(4):
            cube((vx, vy + (0.07 if rotz == 0 else 0), WT-0.68+i*0.09),
                 (0.46, 0.04, 0.045), "trim", rot=(0.4, 0, rotz), seed=651+i)
    tube([(-W/2-0.30, 2.45, WT-0.2), (-W/2-0.32, 2.45, 2.0),
          (-W/2-0.38, 2.45, 0.45), (-W/2-0.62, 2.45, 0.16)],
         0.055, 0.055, "iron", seg=8, seed=660)
    tube([(W/2-0.35, back+0.24, WT-0.2), (W/2-0.35, back+0.26, 1.6),
          (W/2-0.35, back+0.48, 0.30)], 0.055, 0.055, "iron", seg=8, seed=661)
    return export("house")

# ---------------------------------------------------------------- pine
def build_pine(name, seed, lean=0.12, height=6.6):
    clear()
    r = rng(seed)
    # bent tapered trunk with root flare
    pts = []
    for i in range(6):
        t = i / 5
        pts.append((lean * t * t + 0.05*math.sin(t*5+seed), 0.04*math.cos(t*4),
                    t * height * 0.92))
    tube(pts, 0.20, 0.045, "trunk", seg=9, seed=seed)
    for i in range(5):
        a = i / 5 * math.tau + r.random()
        tube([(0, 0, 0.28), (math.cos(a)*0.34, math.sin(a)*0.34, 0.10),
              (math.cos(a)*0.58, math.sin(a)*0.58, -0.04)],
             0.085, 0.03, "trunk", seg=6, seed=seed+i)
    # branches: drooping tubes + volumetric foliage blobs + snow blobs
    layers = 10
    for li in range(layers):
        t = li / (layers - 1)
        y0 = 1.15 + t * (height - 1.7)
        n = 5 if li % 2 == 0 else 4
        for bi in range(n):
            a = bi / n * math.tau + li * 0.85 + r.uniform(-0.25, 0.25)
            length = (2.35 * (1 - t*0.78) + 0.3) * r.uniform(0.85, 1.12)
            droop = 0.55 - t * 0.30 + r.uniform(-0.08, 0.08)
            bx = lean * (y0/height)**2
            base = (bx, 0, y0)
            mid = (bx + math.cos(a)*length*0.55, math.sin(a)*length*0.55,
                   y0 - length*droop*0.45)
            tip = (bx + math.cos(a)*length, math.sin(a)*length,
                   y0 - length*droop + length*0.10)
            tube([base, mid, tip], 0.045*(1-t*0.5), 0.012, "bark",
                 seg=5, seed=seed+li*10+bi)
            # foliage volume: 3 displaced flattened blobs along branch
            for k, tt in enumerate((0.38, 0.68, 0.95)):
                px = base[0] + (tip[0]-base[0])*tt
                py = base[1] + (tip[1]-base[1])*tt
                pz = base[2] + (tip[2]-base[2])*tt + 0.06
                s = length * (0.27 - k*0.04) * r.uniform(0.85, 1.15)
                blob((px, py, pz), (s, s*0.92, s*0.60), "foliageVol",
                     seed=seed+li*31+bi*7+k, noise=0.34,
                     rot=(r.uniform(-0.3,0.3), r.uniform(-0.3,0.3), a))
                if r.random() < 0.55:  # snow resting on top
                    blob((px, py, pz + s*0.34), (s*0.72, s*0.62, s*0.16),
                         "snowCap", seed=seed+li*41+bi*7+k, noise=0.38,
                         rot=(0, 0, a))
    # crown tip cluster
    blob((lean, 0, height-0.15), (0.34, 0.34, 0.55), "foliageVol",
         seed=seed+99, noise=0.34)
    blob((lean, 0, height+0.28), (0.20, 0.20, 0.16), "snowCap",
         seed=seed+100, noise=0.4)
    return export(name)

# ---------------------------------------------------------------- drift
def build_drift(name, seed, lump=0.16):
    clear()
    r = rng(seed)
    rings, seg = 7, 30
    verts, faces = [], []
    bumps = [(r.uniform(-0.55,0.55), r.uniform(-0.55,0.55),
              r.uniform(0.10,0.30), r.uniform(0.25,0.5)) for _ in range(7)]
    for i in range(rings+1):
        rad = i / rings
        for j in range(seg):
            a = j / seg * math.tau
            edge = 1 + 0.13*math.sin(a*3+seed) + 0.08*math.sin(a*7+seed*2)
            x = math.cos(a) * rad * edge
            y = math.sin(a) * rad * edge
            z = max(0.0, (1 - rad*rad))**0.72
            for (bx, by, bh, bw) in bumps:
                d2 = (x-bx)**2 + (y-by)**2
                z += bh * math.exp(-d2/(bw*bw)) * (1-rad*0.6)
            z *= lump / 0.16 * 0.16 + 0.84
            if i == rings: z = -0.06
            verts.append((x, y, z))
    for i in range(rings):
        for j in range(seg):
            a = i*seg+j; b = i*seg+(j+1)%seg; c = a+seg; d = b+seg
            faces.append((a, c, d, b))
    # bottom cap fan
    ci = len(verts); verts.append((0, 0, -0.08))
    base = rings*seg
    for j in range(seg):
        faces.append((base+j, ci, base+(j+1)%seg))
    me = bpy.data.meshes.new("drift"); me.from_pydata(verts, [], faces)
    me.update()
    o = bpy.data.objects.new("drift", me)
    bpy.context.collection.objects.link(o)
    finish(o, "snowDrift", smooth=True, seed=seed)
    return export(name)

# ---------------------------------------------------------------- props
def build_fence():
    clear()
    r = rng(700)
    for px in (-1.3, 1.3):
        lean = r.uniform(-0.035, 0.035)
        p = cube((px, 0, 0.50), (0.15, 0.15, 1.08), "woodDark",
                 rot=(lean, r.uniform(-0.03,0.03), r.uniform(-0.04,0.04)),
                 bevel=0.025, noise=0.012, subdiv=1, seed=701)
        # pointed-ish worn top
        deform_world(p, lambda q, px=px: Vector((q.x, q.y,
            q.z - (0.10*abs(q.x-px)/0.075 if q.z > 0.98 else 0))))
        blob((px, 0, 1.06), (0.11, 0.11, 0.05), "snowCap", seed=702, noise=0.4)
    for (z, sag) in [(0.82, 0.045), (0.46, 0.03)]:
        rail = cube((0, 0.02, z), (2.72, 0.075, 0.13), "woodDark",
                    bevel=0.02, noise=0.01, subdiv=2, seed=703)
        deform_world(rail, lambda q, sag=sag: Vector((q.x, q.y,
            q.z - sag*max(0.0, 1-(q.x/1.36)**2))))
    snowrail = cube((0, 0.02, 0.92), (2.66, 0.13, 0.055), "snowCap",
                    bevel=0.025, noise=0.02, subdiv=2, seed=704)
    deform_world(snowrail, lambda q: Vector((q.x, q.y,
        q.z - 0.045*max(0.0, 1-(q.x/1.36)**2)
        + 0.018*math.sin(q.x*5.3))))
    return export("fence_bay")

def build_barrel():
    clear()
    # lathe profile with bulge
    prof = [(0.001,0.0),(0.27,0.0),(0.315,0.10),(0.345,0.32),(0.355,0.45),
            (0.345,0.60),(0.315,0.80),(0.285,0.88),(0.27,0.90),(0.001,0.90)]
    seg = 22; verts, faces = [], []
    r = rng(710)
    stave = [r.uniform(-0.006, 0.006) for _ in range(seg)]
    for (rad, z) in prof:
        for j in range(seg):
            a = j/seg*math.tau
            rr = rad + (stave[j] if rad > 0.05 else 0)
            verts.append((math.cos(a)*rr, math.sin(a)*rr, z))
    for i in range(len(prof)-1):
        for j in range(seg):
            a=i*seg+j; b=i*seg+(j+1)%seg; c=a+seg; d=b+seg
            faces.append((a,b,d,c))
    me = bpy.data.meshes.new("barrel"); me.from_pydata(verts, [], faces)
    me.update()
    o = bpy.data.objects.new("barrel", me)
    bpy.context.collection.objects.link(o)
    finish(o, "woodDark", smooth=True, seed=711)
    for z, rad in [(0.16,0.335),(0.45,0.362),(0.74,0.335)]:
        bpy.ops.mesh.primitive_torus_add(major_radius=rad, minor_radius=0.022,
            major_segments=26, minor_segments=6, location=(0,0,z))
        finish(bpy.context.object, "iron", smooth=True, seed=712)
    blob((0.05, -0.03, 0.93), (0.27, 0.25, 0.06), "snowCap",
         seed=713, noise=0.38)
    return export("barrel")

def build_crate():
    clear()
    cube((0,0,0.31), (0.62,0.62,0.62), "woodWall", bevel=0.03,
         noise=0.012, subdiv=2, seed=720)
    for sx in (-1,1):
        for sy in (-1,1):
            cube((sx*0.29, sy*0.29, 0.31), (0.09,0.09,0.66), "woodDark",
                 bevel=0.018, seed=721)
    for z in (0.06, 0.56):
        for sy in (-1,1):
            cube((0, sy*0.315, z), (0.66,0.05,0.11), "woodDark",
                 bevel=0.015, seed=722)
        for sx in (-1,1):
            cube((sx*0.315, 0, z), (0.05,0.66,0.11), "woodDark",
                 bevel=0.015, seed=723)
    cube((0, -0.325, 0.31), (0.78,0.04,0.12), "woodDark",
         rot=(0,0,math.radians(38)), bevel=0.015, seed=724)
    blob((0.03,-0.02,0.66), (0.30,0.28,0.06), "snowCap", seed=725, noise=0.38)
    return export("crate")

def build_lamppost():
    clear()
    blob((0,0,0.16), (0.30,0.30,0.24), "stone", seed=730, noise=0.30)
    cyl((0,0,0.42), 0.16, 0.34, "stone", verts=10, r2=0.12, seed=731)
    tube([(0,0,0.4),(0.015,0,2.0),(0.0,0,3.55),(-0.10,0,3.95),
          (-0.42,0,4.12),(-0.78,0,4.10),(-0.92,0,3.94)],
         0.052, 0.034, "iron", seg=9, seed=732)
    cyl((0,0,1.15), 0.085, 0.18, "iron", verts=10, seed=733)
    cyl((0,0,2.9), 0.07, 0.13, "iron", verts=10, seed=734)
    # hanging lantern at (-0.92, 0, ~3.6)
    tube([(-0.92,0,3.94),(-0.92,0,3.82)], 0.018, 0.018, "iron", seg=6, seed=735)
    cube((-0.92,0,3.60), (0.21,0.21,0.32), "glassWarm", bevel=0.02, seed=736)
    cyl((-0.92,0,3.82), 0.24, 0.12, "iron", verts=4, r2=0.06, seed=737)
    cube((-0.92,0,3.42), (0.27,0.27,0.05), "iron", bevel=0.015, seed=738)
    for cx in (-0.115,0.115):
        for cy in (-0.115,0.115):
            cube((-0.92+cx, cy, 3.60), (0.035,0.035,0.40), "iron",
                 bevel=0.01, seed=739)
    blob((-0.92,0,3.92), (0.20,0.20,0.06), "snowCap", seed=740, noise=0.4)
    return export("lamppost")

def build_woodpile():
    clear()
    r = rng(750)
    for row in range(4):
        n = 7 - (2 if row == 3 else 0)
        for i in range(n):
            x = -0.85 + i*0.29 + (row%2)*0.12 + r.uniform(-0.025,0.025)
            z = 0.17 + row*0.27 + r.uniform(-0.018,0.018)
            rad = r.uniform(0.115, 0.16)
            ln = r.uniform(0.88, 1.04)
            y0 = r.uniform(-0.05, 0.05)
            tube([(x, y0-ln/2, z), (x+r.uniform(-0.02,0.02), y0, z+0.01),
                  (x, y0+ln/2, z)], rad, rad*0.94, "bark", seg=7,
                 seed=750+row*10+i)
            cyl((x, y0-ln/2-0.012, z), rad*0.92, 0.025, "logEnd",
                rot=(math.radians(90),0,0), verts=10, seed=760+row*10+i)
    blob((0, 0, 1.13), (0.95, 0.48, 0.10), "snowCap", seed=770, noise=0.32)
    return export("woodpile")

def build_pine_low():
    clear()
    r = rng(123)
    tube([(0,0,0),(0.06,0,2.2),(0.16,0,4.4),(0.22,0,6.0)], 0.19, 0.04,
         "trunk", seg=7, seed=124)
    for li in range(7):
        t = li/6; y0 = 1.3 + t*4.6; n = 4
        for bi in range(n):
            a = bi/n*math.tau + li*0.9 + r.uniform(-0.2,0.2)
            length = (2.2*(1-t*0.75)+0.3)
            tip = (math.cos(a)*length, math.sin(a)*length,
                   y0 - length*(0.5-t*0.25))
            tube([(0.1*t,0,y0), ((tip[0])*0.55, tip[1]*0.55, y0-0.25), tip],
                 0.04, 0.012, "bark", seg=5, seed=125+li*10+bi)
            for tt in (0.55, 0.92):
                px, py = tip[0]*tt, tip[1]*tt
                pz = y0 + (tip[2]-y0)*tt + 0.08
                ss = length*0.30
                blob((px,py,pz),(ss,ss*0.92,ss*0.60),"foliageVol",
                     seed=130+li*10+bi, noise=0.34, rot=(0,0,a))
                if r.random() < 0.5:
                    blob((px,py,pz+ss*0.34),(ss*0.7,ss*0.6,ss*0.15),
                         "snowCap", seed=140+li*10+bi, noise=0.38)
    blob((0.22,0,6.15),(0.32,0.32,0.5),"foliageVol",seed=150,noise=0.34)
    return export("pine_low")

def build_rock(name, seed, scale=(0.5,0.42,0.36)):
    clear()
    o = blob((0,0,scale[2]*0.55), scale, "stone", seed=seed, noise=0.42,
             subdiv=2)
    deform_world(o, lambda p: Vector((p.x, p.y, max(p.z, -0.03))))
    blob((0.05,0,scale[2]*1.02), (scale[0]*0.62, scale[1]*0.6, 0.07),
         "snowCap", seed=seed+1, noise=0.4)
    return export(name)

def build_sled():
    clear()
    for sx in (-0.24, 0.24):
        tube([(sx,-0.62,0.10),(sx,-0.2,0.045),(sx,0.35,0.045),
              (sx,0.62,0.16),(sx,0.70,0.34)], 0.028, 0.024, "woodDark",
             seg=7, seed=780)
        for y in (-0.42, 0.30):
            cube((sx, y, 0.14), (0.05,0.05,0.20), "woodDark",
                 bevel=0.012, seed=781)
    for i in range(5):
        cube((0, -0.48+i*0.24, 0.26), (0.60,0.17,0.035), "woodWall",
             bevel=0.014, noise=0.008, subdiv=1, seed=782+i,
             rot=(0,0,0.01*(i-2)))
    blob((0,0.05,0.31), (0.26,0.42,0.045), "snowCap", seed=788, noise=0.4)
    return export("sled")

def main():
    counts = {}
    counts["house"] = build_house()
    counts["pine_a"] = build_pine("pine_a", 11, lean=0.14, height=6.6)
    counts["pine_b"] = build_pine("pine_b", 23, lean=-0.20, height=6.1)
    counts["pine_c"] = build_pine("pine_c", 37, lean=0.05, height=7.1)
    counts["drift_a"] = build_drift("drift_a", 51, lump=0.18)
    counts["drift_b"] = build_drift("drift_b", 67, lump=0.12)
    counts["drift_c"] = build_drift("drift_c", 83, lump=0.24)
    counts["fence_bay"] = build_fence()
    counts["barrel"] = build_barrel()
    counts["crate"] = build_crate()
    counts["lamppost"] = build_lamppost()
    counts["woodpile"] = build_woodpile()
    counts["rock_a"] = build_rock("rock_a", 91)
    counts["rock_b"] = build_rock("rock_b", 97, scale=(0.38,0.5,0.30))
    counts["sled"] = build_sled()
    counts["pine_low"] = build_pine_low()
    with open(os.path.join(ROOT, "docs", "model-tris-r8.txt"), "w") as f:
        for k, v in counts.items(): f.write(f"{k} {v}\n")
    print("R8_MODELS_OK", counts)
    if "--render" in sys.argv:
        render_preview(sys.argv[sys.argv.index("--render")+1])

def render_preview(path):
    # contact sheet: import the FBXs in a row, eevee render
    clear()
    names = ["house","pine_a","pine_b","drift_a","fence_bay","barrel",
             "crate","lamppost","woodpile","rock_a","sled"]
    x = -16
    for n in names:
        before = set(bpy.context.scene.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, n+".fbx"))
        new = [o for o in bpy.context.scene.objects if o not in before]
        w = 8.5 if n == "house" else 3.2
        for o in new:
            if o.parent is None: o.location.x += x + w/2
        x += w + 0.6
    bpy.ops.mesh.primitive_plane_add(size=80, location=(0,0,-0.02))
    bpy.ops.object.camera_add(location=(2,-26,7))
    cam = bpy.context.object
    cam.rotation_euler = Euler((math.radians(72),0,math.radians(2)))
    bpy.context.scene.camera = cam
    bpy.ops.object.light_add(type='SUN', location=(6,-8,14))
    bpy.context.object.data.energy = 4
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = 24
    sc.cycles.device = 'CPU'
    sc.render.resolution_x = 1920; sc.render.resolution_y = 800
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("R8_PREVIEW_OK", path)

main()
