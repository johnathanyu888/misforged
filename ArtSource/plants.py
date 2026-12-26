"""Photographs real scanned plants into one 4096 sheet: Leaf.png (color, cutout) and Leaf_n.png (RG surface direction, B depth shade).
Run: blender -b --factory-startup -P plants.py -- <scans> <leaf textures> <Assets/Art/Textures> [cell names]. Finished cells are kept in <scans>/cells."""
import bpy, sys, os, math, random, numpy as np
from mathutils import Vector, Matrix, Euler
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from kit import CELLS
SRC, TEX, OUT, *ONLY = sys.argv[sys.argv.index('--')+1:]; CELL = SRC+'/cells'; os.makedirs(CELL, exist_ok=True); SZ = 4096
rg = random.Random(4)
def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'CUDA'; p.get_devices()
    for d in p.devices: d.use = d.type == 'CUDA'
    s.cycles.device = 'GPU'; s.cycles.samples = 48; s.cycles.use_denoising = False; s.cycles.transparent_max_bounces = 48; s.render.film_transparent = True; s.view_settings.view_transform = 'Raw'; s.render.use_persistent_data = False
    v = s.view_layers[0]; v.use_pass_diffuse_color = v.use_pass_normal = v.use_pass_ambient_occlusion = True; w = bpy.data.worlds.new('w'); s.world = w; w.light_settings.distance = .25; return s
def mat(img, alpha=None, name='m', tint=None):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); o = t.nodes.new('ShaderNodeOutputMaterial'); d = t.nodes.new('ShaderNodeBsdfDiffuse'); t.links.new(d.outputs[0], o.inputs[0])
    if isinstance(img, tuple): v = t.nodes.new('ShaderNodeVertexColor'); v.layer_name = 'Col'; t.links.new(v.outputs[0], d.inputs[0])
    else: i = t.nodes.new('ShaderNodeTexImage'); i.image = img; t.links.new(i.outputs[0], d.inputs[0])
    if alpha:
        a = t.nodes.new('ShaderNodeTexImage'); a.image = alpha; alpha.colorspace_settings.name = 'Non-Color'; x = t.nodes.new('ShaderNodeBsdfTransparent'); k = t.nodes.new('ShaderNodeMixShader'); t.links.new(a.outputs[0], k.inputs[0]); t.links.new(x.outputs[0], k.inputs[1]); t.links.new(d.outputs[0], k.inputs[2]); t.links.new(k.outputs[0], o.inputs[0])
    return m
def scans(asset, want, lod='LOD0'):
    """Meshes from one scan, with plain materials built from its own pictures."""
    with bpy.data.libraries.load(f'{SRC}/{asset}/{asset}.blend') as (a, b): b.objects = [n for n in a.objects if want(n) and not n.endswith(('_nodes', '_sphere', '_geometry_nodes')) and (lod in n or 'LOD' not in n)]
    out = [o for o in b.objects if o and o.type == 'MESH']; done = {}
    for o in out:
        o.modifiers.clear(); o.parent = None; o.matrix_world = Matrix()
        for i, m in enumerate(o.data.materials):
            if not m: continue
            if m.name not in done:
                im = {}
                for n in (m.node_tree.nodes if m.node_tree else ()):
                    if n.type == 'TEX_IMAGE' and n.image:
                        f = n.image.name.lower()
                        if ('diff' in f or 'col' in f) and '_dry_diff' not in f: im.setdefault('d', n.image)
                        if 'alpha' in f or 'opacity' in f: im.setdefault('a', n.image)
                if 'd' not in im: print('NO COLOR', m.name, [n.image.name for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image])
                done[m.name] = mat(im['d'], im.get('a')) if 'd' in im else m
            o.data.materials[i] = done[m.name]
    return sorted((o for o in out if not any(m and 'sphere' in m.name for m in o.data.materials)), key=lambda o: o.name)
def put(o, x, y, z=0, turn=0, k=1, lean=(0, 0), col=None):
    c = o.copy(); c.matrix_world = Matrix.Translation((x, y, z)) @ Euler((lean[0], lean[1], turn)).to_matrix().to_4x4() @ Matrix.Scale(k, 4); bpy.context.scene.collection.objects.link(c); return c
def leaf_mesh(name, rows, w, L, cup, curl, cols):
    """A curved petal or leaf: w(t) half-width, cup across, curl along."""
    v = []; f = []; c = []
    for j in range(rows+1):
        t = j/rows; a = curl*t*t
        for i in (-1, -.5, 0, .5, 1): x = i*w(t)*L; v.append((x, L*t*math.cos(a), L*t*math.sin(a)+cup*L*i*i*w(t)*2)); k = min(1, t*1.25); c.append(tuple(cols[0][q]*(1-k)**2+cols[1][q]*2*k*(1-k)+cols[2][q]*k*k for q in range(3))+(1,))
    for j in range(rows):
        for i in range(4): f.append((j*5+i, j*5+i+1, j*5+i+6, j*5+i+5))
    return v, f, c
def join(parts, name, m):
    V = []; F = []; C = []
    for (v, f, c), M in parts: b = len(V); V += [tuple(M @ Vector(p)) for p in v]; F += [[b+i for i in q] for q in f]; C += c
    me = bpy.data.meshes.new(name); me.from_pydata(V, [], F); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', [x for q in C for x in q]); me.materials.append(m); me.shade_smooth(); return bpy.data.objects.new(name, me)
lin = lambda h: tuple((int(h[i:i+2], 16)/255)**2.2 for i in (0, 2, 4))
def flower(m, n, L, cols, open_=.55, heart='E8B84A', seed=0, wide=.36):
    """Open flower with layered, slightly crumpled petals and fine stamens."""
    q = random.Random(seed); parts = []
    for i in range(n):
        pet = leaf_mesh('p', 5, lambda t: wide*(math.sin(math.pi*min(1, .08+t*.98)**.8)**.75)*(1-.16*(t > .95)), L*q.uniform(.92, 1.06), .22, q.uniform(.2, .7), [lin(c) for c in cols]); parts.append((pet, Matrix.Rotation(math.tau*i/n+q.uniform(-.1, .1), 4, 'Z') @ Matrix.Rotation(open_+q.uniform(-.14, .14), 4, 'X') @ Matrix.Translation((0, L*.05, 0))))
    for i in range(14):
        a, e = q.uniform(0, math.tau), q.uniform(.55, 1.25); d = Vector((math.cos(a)*math.cos(e), math.sin(a)*math.cos(e), math.sin(e)))*L*q.uniform(.3, .5); s = Vector((-math.sin(a), math.cos(a), 0))*L*.012; r = L*.035; h = lin(heart)+(1,); b = lin('F6D8DC')+(1,)
        parts.append((([tuple(-s), tuple(s), tuple(d+s), tuple(d-s)], [(0, 1, 2, 3)], [b]*4), Matrix())); parts.append((([tuple(d+Vector(p)*r) for p in ((1, 0, 0), (0, 1, 0), (-1, 0, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (1, 0, 5), (2, 1, 5), (3, 2, 5), (0, 3, 5)], [h]*6), Matrix()))
    return join(parts, 'flower', m)
def stick(m, pts, r0, r1, col):
    v = []; f = []; n = 7; c = lin(col)
    for i, p in enumerate(pts):
        t = i/(len(pts)-1); d = (pts[min(i+1, len(pts)-1)]-pts[max(0, i-1)]).normalized(); a = d.orthogonal().normalized(); b = d.cross(a); r = r0+(r1-r0)*t; r *= 1+.25*(i % 3 == 0)
        v += [tuple(p+(a*math.cos(math.tau*k/n)+b*math.sin(math.tau*k/n))*r) for k in range(n)]
    for i in range(len(pts)-1): f += [(i*n+k, i*n+(k+1) % n, (i+1)*n+(k+1) % n, (i+1)*n+k) for k in range(n)]
    o = join([((v, f, [tuple(x*rg.uniform(.7, 1.25) for x in c)+(1,) for _ in v]), Matrix())], 'stick', m); bpy.context.scene.collection.objects.link(o)
def grow(m, p, d, L, r, depth, col, wob=.13, up=.0, step=.045):
    pts = [p]; out = []
    for i in range(max(2, int(L/step))): d = (d+Vector((rg.gauss(0, wob), rg.gauss(0, wob), rg.gauss(up, wob)))).normalized(); p = p+d*step; pts.append(p)
    stick(m, pts, r, r*.45, col); n = len(pts)
    for i in range(1, n):
        out.append((pts[i], (pts[i]-pts[i-1]).normalized(), i/n))
        if depth and i % 3 == 1:
            s = 1 if (i//3) % 2 else -1; out += grow(m, pts[i], (d*.6+Vector((s*rg.uniform(.5, .9), rg.uniform(-.5, .5), rg.uniform(-.1, .4)))).normalized(), L*rg.uniform(.35, .55)*(1.1-.5*i/n), r*.6, depth-1, col, wob, up, step)
    return out
# --- one builder for each cell; every plant stands on z = 0 and faces the camera at -y
def scatter(objs, n, w, k=(.8, 1.2), depth=.2, lean=.12, turn=True):
    for i in range(n): u = (i+rg.random())/n*2-1; put(rg.choice(objs), (u*abs(u)**.25)*w/2*.88, rg.uniform(-depth, depth), 0, rg.uniform(0, 6.28) if turn else 0, rg.uniform(*k)*(1-.55*abs(u)**2.5), (rg.gauss(0, lean), rg.gauss(0, lean)-u*-.10))
def b_GRASS(w): g = scans('grass_medium_01', lambda n: 'large' in n or 'tall' in n or 'medium' in n and 'geo' in n); scatter([o for o in g if .1 < o.dimensions.z], 60, w, (1.0, 2.1), .22)
def b_GRASS2(w): g = scans('grass_medium_01', lambda n: 'geo' in n); scatter([o for o in g if .07 < o.dimensions.z], 50, w, (1.1, 2.5), .2, .2)
def tuft(n, k, flowers=0):
    """One plant: every blade starts at the same root and arches outward."""
    g = [o for o in scans('grass_medium_01', lambda n: 'geo' in n) if o.dimensions.z > .07]
    for i in range(n): a = rg.uniform(0, 6.28); r = abs(rg.gauss(0, .022)); put(rg.choice(g), r*math.cos(a), r*math.sin(a), -.012, rg.uniform(0, 6.28), rg.uniform(*k), (rg.uniform(-.1, .62), rg.gauss(0, .12)))
    if flowers: f = [o for o in scans('flower_heliophila', lambda n: 'large' not in n)]; [put(rg.choice(f), rg.gauss(0, .05), rg.gauss(0, .04), 0, rg.uniform(0, 6), rg.uniform(.5, .8)) for _ in range(flowers)]
b_T1 = lambda w: tuft(11, (1.0, 1.9)); b_T2 = lambda w: tuft(15, (.8, 1.6)); b_B1 = lambda w: tuft(8, (.9, 1.5), 2); b_B2 = lambda w: tuft(6, (.9, 1.6), 3)
def b_SWARD(w):
    """A closed stand of grass, edge to edge, blades leaning every way: overlapped in rows it becomes one meadow."""
    g = [o for o in scans('grass_medium_01', lambda n: 'geo' in n) if o.dimensions.z > .07]
    for i in range(150): x = rg.uniform(-.47, .47)*w; put(rg.choice(g), x, rg.uniform(-.16, .16), -.015, rg.uniform(0, 6.28), rg.uniform(1.0, 2.0)*(1-.35*abs(2*x/w)**4), (rg.uniform(-.25, .45), rg.gauss(0, .22)))
def b_MEADOW(w): b_SWARD(w); c = scans('celandine_01', lambda n: True); scatter(c, 9, w, (.8, 1.25), .2); f = scans('flower_heliophila', lambda n: 'small' in n or 'medium' in n, 'LOD0'); scatter(f, 4, w, (.7, .95), .15, .05)
def b_LOW(w): g = scans('grass_bermuda_01', lambda n: 'geometry' not in n); scatter(g, 300, w, (.9, 1.7), .15, .2); d = scans('dandelion_01', lambda n: True); scatter(d, 4, w, (.8, 1.1), .12, .05)
def b_FERN(w): f = scans('fern_02', lambda n: True); put(f[1], -.05, 0, 0, .6, .98); put(f[0], .22, -.1, 0, 2, .8)
def b_WEED(w): scatter([o for o in scans('nettle_plant', lambda n: True) if o.dimensions.z > .12], 9, w, (.9, 1.3), .1, .08)
def b_PERI(w): scatter(scans('periwinkle_plant', lambda n: True), 4, w, (.8, 1.0), .06, .05)
def b_BLUE(w): scatter([o for o in scans('flower_heliophila', lambda n: 'large' not in n)], 9, w, (.75, 1.1), .2, .06); g = scans('grass_medium_01', lambda n: 'geo' in n); scatter([o for o in g if .07 < o.dimensions.z], 22, w, (.9, 1.7), .2, .2)
def b_MOSS(w): scatter(scans('moss_01', lambda n: True), 900, w, (.8, 1.7), .05, .35)
def b_TWIG(w): [put(o, -.95*sum(v[1] for v in o.bound_box)/8, 0, .1+.06*i, -1.57, .95) for i, o in enumerate(scans('dry_branches_medium_01', lambda n: True)[:2])]
def fir(i): o = scans('fir_tree_01', lambda n: f'_{"abc"[i]}_' in n)[0]; put(o, 0, 0, 0, .7*i)
b_FIR1 = lambda w: fir(0); b_FIR2 = lambda w: fir(1); b_FIR3 = lambda w: fir(2)
def b_BOUGH(w):
    o = scans('fir_sapling_medium', lambda n: '_a_' in n)[0]; put(o, 0, 1.2, -5.2, .4, 1)
PINK = [('C86A84', 'F8C4D2', 'FFF2F5'), ('B85A74', 'FAD0DA', 'FFFAFB'), ('CC7088', 'F6B8CA', 'FFE8EE')]
def bloom(w, seed):
    rg.seed(seed); m = mat((1,)); fl = [flower(m, 5, .034, c, o, seed=i) for i, (c, o) in enumerate((c, o) for c in PINK for o in (.25, .6, 1.05))]+[flower(m, 10, .036, PINK[1], .5, seed=20), flower(m, 10, .036, PINK[2], .75, seed=21)]
    lf = [join([(leaf_mesh('l', 6, lambda t: .24*math.sin(math.pi*t**.8), .05, .3, .9, [lin(c) for c in q]), Matrix())], 'leaf', m) for q in (('5A3A2A', '8A5A3E', 'A87A4E'), ('4A5A34', '6E7E48', '9A9A5A'))]
    c0 = Vector((0, 0, w/2)); blobs = [(Vector((rg.gauss(0, .17), rg.gauss(0, .10), rg.gauss(0, .15)))*w, rg.uniform(.13, .22)*w) for _ in range(11)]          # a full cloud of blossom, no bare stems
    for b, r in blobs: stick(m, [c0*.9, c0+b*.5, c0+b], .008*w, .003*w, '4A342C')
    for i in range(620):
        b, r = rg.choice(blobs); n = Vector((rg.gauss(0, 1), rg.gauss(-.45, .9), rg.gauss(.25, .9))).normalized(); p = c0+b+n*r*rg.uniform(.75, 1.08)
        if (p-c0).length > .47*w: continue
        c = rg.choice(fl).copy(); c.matrix_world = Matrix.Translation(p) @ (n+Vector((rg.gauss(0, .3), rg.gauss(0, .3), rg.gauss(0, .3)))).to_track_quat('Z', 'Y').to_matrix().to_4x4() @ Matrix.Rotation(rg.uniform(0, 6), 4, 'Z') @ Matrix.Scale(rg.uniform(.72, 1.15)*w, 4); bpy.context.scene.collection.objects.link(c)
        if rg.random() < .05: put(rg.choice(lf), *p, rg.uniform(0, 6), rg.uniform(.5, .9), (rg.uniform(-.5, .9), rg.uniform(-.5, .5)))
b_BLOOM = lambda w: bloom(w, 5); b_BLOOM2 = lambda w: bloom(w, 11)
def leaves():
    c = bpy.data.images.load(f'{TEX}/z_LeafSet009/LeafSet009_1K-JPG_Color.jpg'); a = bpy.data.images.load(f'{TEX}/z_LeafSet009/LeafSet009_1K-JPG_Opacity.jpg'); m = mat(c, a); out = []; W, H = a.size; px = np.empty(W*H*4, 'f4'); a.pixels.foreach_get(px); px = px.reshape(H, W, 4)[..., 0] > .35
    for j in range(2):                                 # real photographed leaves, bent along the midrib
        for i in range(3):
            x0, x1, y0, y1 = W*i//3, W*(i+1)//3, H*j//2, H*(j+1)//2; q = px[y0:y1, x0:x1]; ys, xs = np.where(q); u0, u1, v0, v1 = (x0+xs.min())/W, (x0+xs.max())/W, (y0+ys.min())/H, (y0+ys.max())/H; asp = (u1-u0)*W/((v1-v0)*H); me = bpy.data.meshes.new('leaf'); v = []; uv = []; f = []; n = 5
            for r in range(n+1):
                for s in range(5): b = s/4*2-1; t = r/n; v.append((b*asp*.5, t, .07*abs(b)*asp-t*t*.14)); uv.append((u0+(u1-u0)*s/4, v0+(v1-v0)*t))
            for r in range(n): f += [(r*5+s, r*5+s+1, r*5+s+6, r*5+s+5) for s in range(4)]
            me.from_pydata(v, [], f); l = me.uv_layers.new(); [setattr(l.data[k], 'uv', uv[me.loops[k].vertex_index]) for k in range(len(me.loops))]; me.materials.append(m); me.shade_smooth(); out.append(bpy.data.objects.new('leaf', me))
    return out
def ivy(w, seed):
    rg.seed(seed); L = leaves(); m = mat((1,))
    for p, d, t in grow(m, Vector((0, 0, 0)), Vector((0, 0, 1)), .92, .007, 2, '4A4034', .10, .02, .04):
        for s in (-1, 1):
            if rg.random() < .8: k = rg.uniform(.05, .115)*(1.1-.45*t); o = rg.choice(L).copy(); a = rg.uniform(-2.6, 2.6); o.matrix_world = Matrix.Translation(p+Vector((s*rg.uniform(.01, .04), rg.uniform(-.05, .01), 0))) @ Matrix.Rotation(a, 4, 'Y') @ Matrix.Rotation(math.pi/2+rg.gauss(-.35, .3), 4, 'X') @ Matrix.Rotation(rg.gauss(0, .4), 4, 'Y') @ Matrix.Scale(k, 4); bpy.context.scene.collection.objects.link(o)
b_IVY = lambda w: ivy(w, 3); b_IVY2 = lambda w: ivy(w, 8)
def b_VINE(w):                                         # hanging wisteria; the wide end is at the bottom of the picture
    m = mat((1,)); fl = [flower(m, 4, .021, c, o, 'F4E8A0', i, .44) for i, (c, o) in enumerate((c, o) for c in (('5A3A9A', '9A7AD8', 'D8C8F8'), ('6A44A8', 'B49AE8', 'F0E8FF')) for o in (.2, .7, 1.1))]; stick(m, [Vector((.01*math.sin(i), 0, i*.082)) for i in range(11)], .003, .0015, '7A7A58')
    for i in range(330): t = (i+rg.random())/330; r = .085*(1-t)**.7+.008; a = rg.uniform(0, 6.28); n = Vector((math.cos(a), math.sin(a), -.35)); o = rg.choice(fl).copy(); o.matrix_world = Matrix.Translation((n.x*r, n.y*r, .02+t*.79)) @ n.to_track_quat('Z', 'Y').to_matrix().to_4x4() @ Matrix.Rotation(rg.uniform(0, 6), 4, 'Z') @ Matrix.Scale(rg.uniform(.8, 1.15)*(1-.6*t*t), 4); bpy.context.scene.collection.objects.link(o)
def b_SPIKE(w):                                        # tall bell flowers, near white so each drift can be tinted
    m = mat((1,)); fl = [flower(m, 5, .022, ('A8B0C8', 'E8ECF8', 'FFFFFF'), o, 'F0E0A0', i, .42) for i, o in enumerate((.6, .9, 1.2))]; lf = join([(leaf_mesh('l', 7, lambda t: .07*math.sin(math.pi*t**.7), .22, .1, 1.1, [lin(c) for c in ('121C14', '20301E', '34482C')]), Matrix())], 'leaf', m)
    for i in range(7):
        x = (i+.5)/7*.30-.15; H = rg.uniform(.5, .8); b = Vector((x*.3, rg.uniform(-.04, .04), 0)); e = Vector((x*1.1, rg.uniform(-.05, .05), H)); P = [b.lerp(e, (k/12)**.95)+Vector((.012*math.sin(k*.9+i), 0, 0)) for k in range(13)]; stick(m, P, .0035, .0015, '2C3C26')
        for k in range(34): t = .40+.6*k/34; p = P[min(11, int(t*12))].lerp(P[min(12, int(t*12)+1)], t*12 % 1); a = k*2.4; n = Vector((math.cos(a), math.sin(a), -.15)); o = rg.choice(fl).copy(); o.matrix_world = Matrix.Translation(p+n*.012*(1.3-t)) @ n.to_track_quat('Z', 'Y').to_matrix().to_4x4() @ Matrix.Scale((1.35-t)*rg.uniform(.85, 1.1), 4); bpy.context.scene.collection.objects.link(o)
        for k in range(4): put(lf, b.x, b.y, .01, rg.uniform(0, 6.28), rg.uniform(.7, 1.3), (rg.uniform(.7, 1.2), 0))
def flat(objs, n, k, w, fall): [put(rg.choice(objs), r*math.cos(a), 0, w/2+r*math.sin(a), 0, rg.uniform(*k), (0, 0)) for _ in range(n) for r, a in [(w*.47*rg.random()**fall, rg.uniform(0, 6.28))]]
def lay(objs, n, k, w, fall):
    for i in range(n): r = w*.46*rg.random()**fall; a = rg.uniform(0, 6.28); o = rg.choice(objs).copy(); o.matrix_world = Matrix.Translation((r*math.cos(a), -.0006*i, w/2+r*math.sin(a))) @ Matrix.Rotation(math.pi/2, 4, 'X') @ Matrix.Rotation(rg.uniform(0, 6.28), 4, 'Z') @ Matrix.Rotation(rg.gauss(0, .3), 4, 'X') @ Matrix.Scale(rg.uniform(*k), 4); bpy.context.scene.collection.objects.link(o)
def b_PETAL(w): m = mat((1,)); lay([join([(leaf_mesh('p', 5, lambda t: .36*(math.sin(math.pi*min(1, .08+t*.98)**.8)**.75), .017, .3, .5, [lin(c) for c in q]), Matrix())], 'petal', m) for q in PINK], 900, (.8, 1.25), w, .6)
def b_LITTER(w): lay(leaves(), 120, (.05, .10), w, .62)
def shoot(name):
    x, y, w, h, across = CELLS[name]; s = fresh(); rg.seed(name); globals()['b_'+name](across); n = len(s.collection.objects); cd = bpy.data.cameras.new('c'); cd.type = 'ORTHO'; cd.ortho_scale = across*max(1, h/w); cd.clip_end = 100; c = bpy.data.objects.new('c', cd); c.location = (0, -30, across*h/w/2); c.rotation_euler = (math.pi/2, 0, 0); s.collection.objects.link(c); s.camera = c
    s.render.resolution_x, s.render.resolution_y = w, h; s.world.light_settings.distance = across*.12; s.render.image_settings.media_type = 'MULTI_LAYER_IMAGE'; s.render.filepath = f'{CELL}/{name}'; bpy.ops.render.render(write_still=True); print('CELL', name, n, 'pieces', flush=True)
def turf(w=1.3, n=1500):
    """Dense turf straight from above, wrapped at the edges so it tiles: the ground the tufts grow out of."""
    s = fresh(); rg.seed('turf'); g = [o for o in scans('grass_medium_01', lambda n: 'geo' in n)]+scans('grass_bermuda_01', lambda n: 'geometry' not in n)*2; f = scans('celandine_01', lambda n: True)
    for i in range(n):
        o = rg.choice(g if i % 90 else f); x, y, t, k, e = rg.uniform(0, w), rg.uniform(0, w), rg.uniform(0, 6.28), rg.uniform(.9, 1.7), (rg.gauss(0, .5), rg.gauss(0, .5))
        for a in (-w, 0, w):
            for b in (-w, 0, w):
                if -.35 < x+a < w+.35 and -.35 < y+b < w+.35: put(o, x+a, y+b, rg.uniform(-.02, .02) if not a and not b else 0, t, k, e)
    bpy.ops.mesh.primitive_plane_add(size=w*3, location=(w/2, w/2, -.005)); p = bpy.context.object; m = mat((1,)); c = p.data.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); c.data.foreach_set('color', [.030, .024, .015, 1]*4); p.data.materials.append(m)
    cd = bpy.data.cameras.new('c'); cd.type = 'ORTHO'; cd.ortho_scale = w; c = bpy.data.objects.new('c', cd); c.location = (w/2, w/2, 5); s.collection.objects.link(c); s.camera = c; s.render.resolution_x = s.render.resolution_y = 2048; s.world.light_settings.distance = .12
    s.render.image_settings.media_type = 'MULTI_LAYER_IMAGE'; s.render.filepath = CELL+'/TURF'; bpy.ops.render.render(write_still=True); print('TURF', len(s.collection.objects), 'pieces', flush=True)
if not ONLY or 'TURF' in ONLY: turf()
for k in CELLS:
    if not ONLY or k in ONLY: shoot(k)                 # name a cell that doesn't exist to only lay out the sheet
GRADE = dict(IVY=(.050, .092, .036), IVY2=(.050, .092, .036), LITTER=(.30, .165, .065), FIR1=(.034, .056, .036), FIR2=(.034, .056, .036), FIR3=(.034, .056, .036), BOUGH=(.034, .056, .036))   # mean color each plant is brought to
# --- lay the finished cells out on one sheet
import OpenImageIO as oiio
def blur(a, r):
    f = lambda q: np.fft.irfft(np.fft.rfft(q, axis=0)*np.exp(-2*(math.pi*r*np.fft.rfftfreq(q.shape[0]))**2)[:, None, None], q.shape[0], axis=0)
    return np.maximum(0, f(f(a).transpose(1, 0, 2)).transpose(1, 0, 2))
col = np.zeros((SZ, SZ, 4), 'f4'); nor = np.zeros((SZ, SZ, 4), 'f4'); nor[...] = (.5, .5, 1, 1)
for k, (x, y, w, h, _) in CELLS.items():
    if not os.path.exists(f'{CELL}/{k}.exr'): print('missing', k); continue
    q = [oiio.ImageBuf(f'{CELL}/{k}.exr', i, 0) for i in range(oiio.ImageBuf(f'{CELL}/{k}.exr').nsubimages)]; n = [c for b in q for c in b.spec().channelnames]; a = np.dstack([b.get_pixels(oiio.FLOAT) for b in q]); g = lambda *c: a[..., [next(i for i, q in enumerate(n) if q.endswith(e)) for e in c]]
    A = np.clip(g('Combined.A') if any(q.endswith('Combined.A') for q in n) else g('A'), 0, 1); m = np.maximum(A, 1e-3); C = g('Diffuse Color.R', 'Diffuse Color.G', 'Diffuse Color.B')/m; O = np.clip(g('Ambient Occlusion.R')/m, 0, 1); N = g('Normal.X', 'Normal.Y', 'Normal.Z')/m
    N = np.dstack([N[..., 0], N[..., 2], np.abs(N[..., 1])+.15]); N /= np.linalg.norm(N, axis=2, keepdims=True)+1e-6; C = np.clip(C, 0, 1)
    if k in GRADE: l = C@np.array([.3, .6, .1], 'f4'); q = A[..., 0] > .5; e = l[q].mean(); hue = C/np.maximum(l[..., None], 1e-3); hue = .4*hue/hue[q].mean(0)+.6; C = np.clip((l/e)[..., None]**(.55 if k[:3] in ('FIR', 'BOU') else .9)*hue*np.array(GRADE[k], 'f4'), 0, 1)
    C = C*(.45+.55*O)
    F = np.zeros_like(C); W = np.zeros_like(A)          # bleed color outward, so distant plants have no pale edges
    for r in (3, 12, 50): q = blur(np.dstack([C*A, A]), r); t = np.clip(q[..., 3:]*20, 0, 1)*(1-W); F += q[..., :3]/np.maximum(q[..., 3:], 1e-3)*t; W += t
    C = C*A+(F+(1-W)*C[A[..., 0] > .5].mean(0))*(1-A); col[y:y+h, x:x+w] = np.dstack([np.clip(C, 0, 1)**(1/2.2), A]); nor[y:y+h, x:x+w] = np.dstack([N[..., :2]*A*.5+.5, O*A+(1-A), np.ones_like(A)])
def save(a, name, n): b = oiio.ImageBuf(np.ascontiguousarray(np.clip(a, 0, 1), 'f4')); b = oiio.ImageBufAlgo.resize(b, roi=oiio.ROI(0, n, 0, n, 0, 1, 0, 4)) if n != SZ else b; b.specmod().attribute('oiio:UnassociatedAlpha', 1); b.write(f'{OUT}/{name}.png', 'uint8')        # alpha is a mask here, so keep the writer from dividing color by it
def layers(k): q = [oiio.ImageBuf(f'{CELL}/{k}.exr', i, 0) for i in range(oiio.ImageBuf(f'{CELL}/{k}.exr').nsubimages)]; n = [c for b in q for c in b.spec().channelnames]; a = np.dstack([b.get_pixels(oiio.FLOAT) for b in q]); return lambda *c: a[..., [next(i for i, q in enumerate(n) if q.endswith(e)) for e in c]]
g = layers('TURF'); O = np.clip(g('Ambient Occlusion.R'), 0, 1); C = np.clip(g('Diffuse Color.R', 'Diffuse Color.G', 'Diffuse Color.B'), 0, 1)*(.30+.70*O); N = g('Normal.X', 'Normal.Y', 'Normal.Z'); N[N[..., 2] < 0] *= -1
for a, name in ((np.dstack([C**(1/2.2), O]), 'Grass'), (np.dstack([N[..., :2]*.5+.5, O, np.ones_like(O)]), 'Grass_n')): b = oiio.ImageBuf(np.ascontiguousarray(np.clip(a, 0, 1), 'f4')); b.specmod().attribute('oiio:UnassociatedAlpha', 1); b.write(f'{OUT}/{name}.png', 'uint8')
print('turf color', C.mean((0, 1)).round(3), 'tuft color', [col[(512-512):512, i*512:(i+1)*512][col[0:512, i*512:(i+1)*512, 3] > .5].mean(0).round(2)[:3] for i in range(4)])
save(col, 'Leaf', SZ); save(nor, 'Leaf_n', SZ//2); print('sheet done')
