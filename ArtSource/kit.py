"""Shared low-poly modelling kit. Everything in the game is built from these few shapes."""
import bpy, math, random
import numpy as np
from mathutils import Matrix, Vector, noise
from mathutils.geometry import tessellate_polygon

TAU = math.tau
def hexc(h): return tuple(int(h[i:i+2], 16)/255 for i in (0, 2, 4))
def T(x=0, y=0, z=0): return Matrix.Translation((x, y, z))
def R(deg, axis='Z'): return Matrix.Rotation(math.radians(deg), 4, axis)
def S(x, y=None, z=None):
    y = x if y is None else y; z = x if z is None else z
    return Matrix.Diagonal((x, y, z, 1))
def polar(r, deg, z=0, face=True):
    """Place at radius r and angle deg. The local -Y side faces the center."""
    a = math.radians(deg)
    return T(r*math.cos(a), r*math.sin(a), z) @ (R(deg-90) if face else Matrix())

# name: x, y, w, h on the sheet (y down), then meters across the bottom edge
CELLS = dict(T1=(0, 0, 512, 512, .5), T2=(512, 0, 512, 512, .5), SWARD=(1024, 0, 1024, 512, .9), MEADOW=(0, 512, 1024, 512, .9), LOW=(1024, 512, 1024, 512, .7), FERN=(0, 1024, 1024, 512, 1.0), WEED=(1024, 1024, 512, 512, .42), PERI=(1536, 1024, 512, 512, .5), MOSS=(0, 1536, 1024, 256, .22), B1=(1024, 1536, 512, 512, .5), B2=(1536, 1536, 512, 512, .5), TWIG=(0, 1792, 1024, 256, 1.35),
    FIR1=(2048, 0, 704, 2048, 6.62), FIR2=(2752, 0, 672, 2048, 6.2), FIR3=(3424, 0, 672, 2048, 6.6), BLOOM=(0, 2048, 1024, 1024, 1.1), BLOOM2=(1024, 2048, 1024, 1024, 1.1), IVY=(2048, 2048, 1024, 1024, 1.0), IVY2=(3072, 2048, 1024, 1024, 1.0), VINE=(0, 3072, 512, 1024, .42), SPIKE=(512, 3072, 512, 1024, .42), PETAL=(1024, 3072, 1024, 1024, 1.0), LITTER=(2048, 3072, 1024, 1024, 1.0), BOUGH=(3072, 3072, 1024, 1024, 2.4))
def cell(name): x, y, w, h, _ = CELLS[name]; return (x/4096, 1-(y+h)/4096, (x+w)/4096, 1-y/4096)
import json, os
_r = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'rocks.json'); ROCKS = json.load(open(_r)) if os.path.exists(_r) else []
class Kit:
    """Collects triangles per material. rgb is the surface tint, alpha a mask the shader reads
    (moss on stone, wind on plants, glow on far things)."""
    def __init__(self, seed=1):
        self.g = {}; self.rng = random.Random(seed)
    def add(self, mat, verts, faces, M=None, col=(1, 1, 1), mask=0.0, uv=None, uvs=0.5, vary=0.0, wind=None):
        g = self.g.setdefault(mat, dict(v=[], f=[], uv=[], c=[]))
        M = M or Matrix(); base = len(g['v']); k = 1+self.rng.uniform(-vary, vary)
        flip = M.to_3x3().determinant() < 0
        loc = [Vector(p) for p in verts]
        g['v'] += [tuple(M @ p) for p in loc]
        c3 = [min(1, x*k) for x in col]
        g['c'] += [(*c3, mask if wind is None else wind[i]) for i in range(len(verts))]
        off = (self.rng.random()*8, self.rng.random()*8) if uv is None else (0, 0)
        long = max(range(3), key=lambda i: max(p[i] for p in loc)-min(p[i] for p in loc))
        for f in faces:
            b = -1
            if uv is None:
                n = Vector((0, 0, 0))
                for i in range(1, len(f)-1): n += (loc[f[i]]-loc[f[0]]).cross(loc[f[i+1]]-loc[f[0]])
                ax = max(range(3), key=lambda i: abs(n[i]))
                a, b = ((1, 2), (0, 2), (0, 1))[ax]
                fu = [(loc[i][a]*uvs+off[0], loc[i][b]*uvs+off[1]) for i in f]
            else: fu = [uv[i] for i in f]
            if mat == 'Wood' and (uv is not None or b == long): fu = [(v, u) for u, v in fu]      # grain runs along the timber
            f = [base+i for i in f]
            if flip: f.reverse(); fu.reverse()
            g['f'].append(f); g['uv'].append(fu)

    # --- shapes -------------------------------------------------------------
    def box(self, mat, sx, sy, sz, M=None, ch=0.0, jit=0.0, **kw):
        """Box standing on z=0. ch cuts the edges so they catch light, jit makes it hand cut."""
        x, y = sx/2, sy/2; r = self.rng
        if ch <= 0:
            v = [(-x,-y,0),(x,-y,0),(x,y,0),(-x,y,0),(-x,-y,sz),(x,-y,sz),(x,y,sz),(-x,y,sz)]
            f = [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
        else:
            ring = lambda c, z: [(-x+c,-y,z),(x-c,-y,z),(x,-y+c,z),(x,y-c,z),(x-c,y,z),(-x+c,y,z),(-x,y-c,z),(-x,-y+c,z)]
            top = [(-x+ch,-y+ch,sz),(x-ch,-y+ch,sz),(x-ch,y-ch,sz),(-x+ch,y-ch,sz)]
            v = ring(ch, 0)+ring(ch, sz-ch)+top
            f = [tuple(range(7,-1,-1))]+[(i,(i+1)%8,8+(i+1)%8,8+i) for i in range(8)]
            f += [(8,9,17,16),(9,10,17),(10,11,18,17),(11,12,18),(12,13,19,18),(13,14,19),(14,15,16,19),(15,8,16),(16,17,18,19)]
        if jit: v = [(a+r.uniform(-jit,jit), b+r.uniform(-jit,jit), c+r.uniform(-jit,jit)) for a,b,c in v]
        self.add(mat, v, f, M, **kw)

    def loft(self, mat, rings, M=None, cap=(True, True), closed=True, uvs=0.5, **kw):
        """Skin a list of rings, each with the same number of points."""
        n = len(rings[0]); v = []; uv = []; h = 0
        m = n+1 if closed else n
        for j, rg in enumerate(rings):
            if j: h += (Vector(rg[0])-Vector(rings[j-1][0])).length
            pts = list(rg)+([rg[0]] if closed else [])
            per = 0
            for i, p in enumerate(pts):
                if i: per += (Vector(p)-Vector(pts[i-1])).length
                v.append(p); uv.append((per*uvs, h*uvs))
        f = [(j*m+i, j*m+i+1, (j+1)*m+i+1, (j+1)*m+i) for j in range(len(rings)-1) for i in range(m-1)]
        self.add(mat, v, f, M, uv=uv, **kw)
        if closed:
            for on, rg, rev in ((cap[0], rings[0], True), (cap[1], rings[-1], False)):
                if on:
                    c = sum((Vector(p) for p in rg), Vector())/n
                    ff = [(i, (i+1) % n, n) for i in range(n)]
                    if rev: ff = [tuple(reversed(t)) for t in ff]
                    self.add(mat, list(rg)+[tuple(c)], ff, M, uvs=uvs, **kw)

    def lathe(self, mat, prof, n=12, M=None, star=0, amp=0.0, cap=(True, True), **kw):
        """prof is [(radius, z)]. star/amp turn the circle into a cluster of shafts or cloth folds."""
        rings = []
        for p in prof:
            r, z = p[0], p[1]; a = p[2] if len(p) > 2 else amp
            rings.append([(r*(1+a*math.cos(star*TAU*i/n))*math.cos(TAU*i/n), r*(1+a*math.cos(star*TAU*i/n))*math.sin(TAU*i/n), z) for i in range(n)])
        self.loft(mat, rings, M, cap=cap, **kw)

    def tube(self, mat, pts, rad, n=6, M=None, cap=(True, True), **kw):
        pts = [Vector(p) for p in pts]; rings = []; up = Vector((0.31, 0.2, 0.93))
        for i, p in enumerate(pts):
            d = (pts[min(i+1, len(pts)-1)]-pts[max(i-1, 0)]).normalized()
            s = d.cross(up)
            if s.length < 0.05: s = d.cross(Vector((1, 0, 0)))
            s.normalize(); t = s.cross(d).normalized(); up = t
            r = rad(i/(len(pts)-1)) if callable(rad) else rad
            rings.append([tuple(p+(s*math.cos(TAU*k/n)-t*math.sin(TAU*k/n))*r) for k in range(n)])
    
        self.loft(mat, rings, M, cap=cap, **kw)

    def slab(self, mat, outline, holes=(), depth=0.6, M=None, back=True, **kw):
        """Upright plate in XZ, from y=-depth/2 to +depth/2, with openings."""
        def area(p): return sum(p[i][0]*p[(i+1) % len(p)][1]-p[(i+1) % len(p)][0]*p[i][1] for i in range(len(p)))/2
        loops = [outline if area(outline) > 0 else outline[::-1]]+[h if area(h) < 0 else h[::-1] for h in holes]
        flat = [p for l in loops for p in l]
        tris = tessellate_polygon([[Vector((a, b, 0)) for a, b in l] for l in loops])
        ft = []
        for t in tris:
            a, b, c = (flat[i] for i in t)
            s = (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
            if abs(s) > 1e-7: ft.append(tuple(t) if s > 0 else tuple(reversed(t)))
        y = depth/2; n = len(flat)
        self.rng.random()
        self.add(mat, [(a, -y, b) for a, b in flat], ft, M, **kw)
        if back: self.add(mat, [(a, y, b) for a, b in flat], [tuple(reversed(t)) for t in ft], M, **kw)
        for l in loops:
            v = []; f = []; uv = []; q = kw.get('uvs', .5); m = len(l)
            for i in range(m):
                a, b = l[i], l[(i+1) % m]; k = len(v)
                v += [(a[0],-y,a[1]),(b[0],-y,b[1]),(b[0],y,b[1]),(a[0],y,a[1])]
                up = abs(b[1]-a[1]) > abs(b[0]-a[0])     # keep brick rows level on wall ends
                uv += [(c*q, e*q) for c, e in (((-y, a[1]), (-y, b[1]), (y, b[1]), (y, a[1])) if up else ((a[0], -y), (b[0], -y), (b[0], y), (a[0], y)))]
                f.append((k+3, k+2, k+1, k))
            self.add(mat, v, f, M, uv=uv, **kw)

    def rock(self, mat, r, M=None, sub=1, rough=0.35, flat=1.0, **kw):
        import bmesh
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
        o = Vector((self.rng.uniform(-99, 99),)*3)
        v = []
        for p in bm.verts:
            d = 1+rough*noise.noise(p.co/r*1.1+o)*1.6
            v.append((p.co.x*d, p.co.y*d, p.co.z*d*flat))
        f = [tuple(q.index for q in t.verts) for t in bm.faces]; bm.free()
        self.add(mat, v, f, M, **kw)

    def scan(self, M, size, i=None, **kw):
        """A real scanned boulder, size meters across, standing on z=0."""
        n = len(ROCKS)//2; r = ROCKS[(self.rng.randrange(n) if i is None else i)+(n if size < 1.1 else 0)]; b = self.g.setdefault('Scan', dict(v=[], f=[], uv=[], c=[])); self.add('Scan', [[c*size for c in v] for v in r['v']], [], M, **kw); n = len(b['v'])-len(r['v']); b['f'] += [[n+q for q in f] for f in r['f']]; b['uv'] += [[tuple(q) for q in u] for u in r['uv']]

    # --- output -------------------------------------------------------------
    def tris(self): return {m: sum(len(f)-2 for f in g['f']) for m, g in self.g.items()}
    def build(self, name, angle=38, only=None, weld=True):
        """One Blender object, one material slot per surface."""
        V = []; F = []; U = []; C = []; MI = []; mats = [m for m in self.g if only is None or m in only]
        for mi, m in enumerate(mats):
            g = self.g[m]; b = len(V); V += g['v']; C += g['c']
            for f, u in zip(g['f'], g['uv']): F.append([b+i for i in f]); U += u; MI.append(mi)
        me = bpy.data.meshes.new(name); me.from_pydata(V, [], F)
        me.uv_layers.new(name='UVMap').data.foreach_set('uv', np.array(U, 'f').ravel())
        me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.array(C, 'f').ravel())
        for m in mats: me.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m))
        me.polygons.foreach_set('material_index', MI)
        ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
        if weld:
            import bmesh
            bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
            bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-5); bmesh.ops.triangulate(bm, faces=bm.faces)
            bm.to_mesh(me); bm.free()
        me.shade_smooth(); me.set_sharp_from_angle(angle=math.radians(angle)); me.update()
        return ob

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def unseen(ob, spots, extra=(), keep=()):
    """Remove faces no player can ever see: rays go from every place you can stand (spots, at several heights) to each face. Faces touching a visible one stay, so no holes open at the edges."""
    import bmesh; from mathutils.bvhtree import BVHTree
    bm = bmesh.new(); bm.from_mesh(ob.data); bm.transform(ob.matrix_world); bm.normal_update(); bm.faces.ensure_lookup_table(); tree = BVHTree.FromBMesh(bm); P = [Vector((x, y, z)) for x, y in spots for z in (.35, 1.2, 2.1)]+[Vector(q) for q in extra]; A = np.array(P, 'f'); n0 = len(bm.faces); skip = {i for i, m in enumerate(ob.data.materials) if m.name in keep}
    seen = set()
    for f in bm.faces:
        if f.material_index in skip: seen.add(f.index); continue
        c = f.calc_center_median(); d = (A-np.array(c, 'f')) @ np.array(f.normal, 'f'); order = np.argsort(((A-np.array(c, 'f'))**2).sum(1)); pts = [c]+[v.co.lerp(c, .12) for v in f.verts]
        for i in order:
            if d[i] <= 0: continue
            if any((lambda h: h[2] is None or h[2] == f.index or (h[0]-q).length < .02)(tree.ray_cast(P[i], (q-P[i]).normalized())) for q in pts): seen.add(f.index); break
    near_ = {v.index for i in seen for v in bm.faces[i].verts}; dead = [f.index for f in bm.faces if f.index not in seen and not any(v.index in near_ for v in f.verts)]; bm.free()
    bm = bmesh.new(); bm.from_mesh(ob.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.faces[i] for i in dead], context='FACES'); bm.to_mesh(ob.data); bm.free(); print('UNSEEN', ob.name, n0, '->', n0-len(dead)); return ob
YARD = [(r*math.cos(TAU*i/n), r*math.sin(TAU*i/n)) for r, n in ((0, 1), (4, 6), (8, 10), (10.8, 14)) for i in range(n)]; WARD = [(x, y) for y in range(-39, -13, 3) for x in (-5.5, -2.5, 0, 2.5, 5.5)]
def export(path, objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y',
        bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL', colors_type='LINEAR', mesh_smooth_type='OFF',
        use_tspace=False, bake_anim=False, path_mode='STRIP')

# --- movable things: one mesh, one material. The second UV picks the surface out of the Gear texture array.
SLICE = dict(Metal=0, Stone=1, Wood=2, Bark=3, Cloth=4, Leather=5, Crystal=0, Molten=0, Ember=0, Water=0); GLOWS = ('Crystal', 'Molten', 'Ember')
class Gear(Kit):
    """Remembers which bone each vertex belongs to. Set .bone before adding a piece, or pass a list, one name per vertex."""
    def __init__(self, seed=1): super().__init__(seed); self.bone = 'Root'
    def add(self, mat, verts, *a, **k):
        super().add(mat, verts, *a, **k); self.g[mat].setdefault('b', []).extend(self.bone if isinstance(self.bone, list) else [self.bone]*len(verts))
def gear(k, name, angle=40, bones=None, reach=.3, rays=28, lights=(), cold=()):
    """Build a Gear kit into one object. bones is {name: (head, tail, parent)}. Contact shade is baked into the vertex colors.
    lights and cold are (x, y, z, strength) fires whose light, with shadows, goes into the second UV: y warm, x fraction cold."""
    import bmesh; from mathutils.bvhtree import BVHTree
    V, F, U, U2, C, B = [], [], [], [], [], []
    for m, g in k.g.items():
        b = len(V); V += g['v']; B += g.get('b', ['Root']*len(g['v'])); C += [(*c[:3], c[3] if m in GLOWS else 0) for c in g['c']]
        for f, u in zip(g['f'], g['uv']): F.append([b+i for i in f]); U += u; U2 += [(SLICE[m], 0)]*len(f)
    me = bpy.data.meshes.new(name); me.from_pydata(V, [], F); ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    for n, d in (('UVMap', U), ('Slice', U2)): me.uv_layers.new(name=n).data.foreach_set('uv', np.array(d, 'f').ravel())
    me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.array(C, 'f').ravel()); me.materials.append(bpy.data.materials.get('Gear') or bpy.data.materials.new('Gear'))
    if bones:
        for n in bones: ob.vertex_groups.new(name=n)
        for n in set(B): ob.vertex_groups[n].add([i for i, q in enumerate(B) if q == n], 1, 'REPLACE')
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-6); bmesh.ops.triangulate(bm, faces=bm.faces); bm.normal_update()
    tree = BVHTree.FromBMesh(bm); lay = bm.verts.layers.float_color['Col']; r = random.Random(1); dirs = []
    while len(dirs) < rays:
        d = Vector((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1)))
        if .1 < d.length < 1: dirs.append(d.normalized())
    for v in bm.verts:
        w = h = 0
        for d in dirs:
            q = d.dot(v.normal); d = d if q > 0 else -d; q = abs(q); hit = tree.ray_cast(v.co+v.normal*reach*.015+d*reach*.01, d, reach); w += q; h += q*(1-hit[3]/reach) if hit[0] else 0
        a = v[lay]; s = 1 if a[3] > .3 else max(.22, 1-1.15*h/w)**.5; v[lay] = (a[0]*s, a[1]*s, a[2]*s, a[3])
    if lights or cold:
        uv = bm.loops.layers.uv['Slice']
        for v in bm.verts:
            e = [0, 0]
            for q, src in enumerate((lights, cold)):
                for x, y, z, k in src:
                    d = Vector((x, y, z))-v.co; L = d.length
                    if k and L < 14*k**.5:
                        l = max(0, (v.normal.dot(d/L)+.25)/1.25)*k/(.6+L*L*.22)
                        if l > .004 and not tree.ray_cast(v.co+v.normal*.02, d/L, L-.5)[0]: e[q] += l
            for p in v.link_loops: a = p[uv].uv; p[uv].uv = (a.x+min(.45, e[1]*.25), min(4, e[0]))
    bm.to_mesh(me); bm.free(); me.shade_smooth(); me.set_sharp_from_angle(angle=math.radians(angle)); me.update()
    if bones:
        ar = bpy.data.armatures.new(name+'Rig'); rig = bpy.data.objects.new(name+'Rig', ar); bpy.context.scene.collection.objects.link(rig); bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
        for n, (h, t, p) in bones.items(): e = ar.edit_bones.new(n); e.head, e.tail = h, t; e.parent = ar.edit_bones[p] if p else None
        bpy.ops.object.mode_set(mode='OBJECT'); ob.parent = rig; ob.modifiers.new('Rig', 'ARMATURE').object = rig
    return ob
def export_rig(path, ob):
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); ob.parent.select_set(True); bpy.context.view_layer.objects.active = ob.parent
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH', 'ARMATURE'}, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', colors_type='LINEAR', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
