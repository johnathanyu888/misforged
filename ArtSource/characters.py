"""The six human-sized enemies, sculpted over Blender's CC0 Human Base Meshes and baked onto light models that share one skeleton. They face -Y.
Run: blender -b -P characters.py -- <human_base_meshes_bundle.blend> <Assets/Art/Models> [names]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sculpt import *
import faces, armor
BUNDLE, OUT, *ONLY = sys.argv[sys.argv.index('--')+1:]; reset()
C = lambda h, k=1: tuple(q*k for q in rgb(h)[:3])
with bpy.data.libraries.load(BUNDLE) as (src, dst): dst.objects = [n for n in src.objects if n in ('GEO-body_male_realistic',)]
SRC = {o.name: link(o) for o in dst.objects}
def base(name, level):
    o = SRC[name]
    for m in o.modifiers:
        if m.type == 'MULTIRES': m.levels = min(level, m.total_levels)
        if m.type == 'SUBSURF': m.levels = level
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); return np.array([v.co for v in me.vertices]) @ np.array(o.matrix_world.to_3x3()).T, [tuple(p.vertices) for p in me.polygons]
BODY, FACES = base('GEO-body_male_realistic', 1); [bpy.data.objects.remove(o) for o in SRC.values()]; HEADS = faces.load(BUNDLE)
J0 = dict(hips=(0, -.02, .93), spine=(0, -.02, 1.06), chest=(0, -.01, 1.20), neck=(0, -.035, 1.435), head=(0, -.05, 1.515), crown=(0, -.05, 1.69))
for s, q in (('L', 1), ('R', -1)): J0.update({'sh'+s: (q*.178, .0, 1.375), 'el'+s: (q*.288, .006, 1.115), 'wr'+s: (q*.366, -.052, .885), 'ha'+s: (q*.415, -.10, .775), 'hi'+s: (q*.092, -.01, .90), 'kn'+s: (q*.134, .0, .49), 'an'+s: (q*.172, .055, .085), 'to'+s: (q*.215, -.10, .02)})
J0 = {k: V3(v) for k, v in J0.items()}; SIDES = (('L', 'Left', 1), ('R', 'Right', -1)); BONES = ('UpperArm', 'sh', 'el', 'Chest'), ('LowerArm', 'el', 'wr', 'UpperArm'), ('Hand', 'wr', 'ha', 'LowerArm'), ('UpperLeg', 'hi', 'kn', 'Hips'), ('LowerLeg', 'kn', 'an', 'UpperLeg'), ('Foot', 'an', 'to', 'LowerLeg')
def rig(p):
    b = {'Hips': (p['hips'], p['spine'], None), 'Spine': (p['spine'], p['chest'], 'Hips'), 'Chest': (p['chest'], p['neck'], 'Spine'), 'Neck': (p['neck'], p['head'], 'Chest'), 'Head': (p['head'], p['crown'], 'Neck')}
    for s, n, _ in SIDES:
        for bone, a, e, par in BONES: b[n+bone] = (p[a+s], p[e+s], par if par in b else n+par)
    return b
# --- close the hands around a grip
R_ = .025; GRIP = {}
for s, n, q in SIDES:
    w = J0['wr'+s]; d = V3((q*.385, -.397, -.833)).normalized(); m = V3((-q, 0, 0)); m = (m-d*m.dot(d)).normalized(); a = d.cross(m); a = a if a.y < 0 else -a; P = BODY-np.array(w); D, M_, A_ = (np.array(k) for k in (d, m, a)); S_, C_, U_ = P@D, P@M_, P@A_; hand = (S_ > .02) & (np.abs(C_) < .09) & (np.abs(U_) < .11) & (BODY[:, 0]*q > .2); s0 = S_[hand].max()-.088; near_ = hand & (np.abs(S_-s0) < .012); cm = np.median(C_[near_]); f = hand & (S_ > s0) & ~((U_ > np.percentile(U_[near_], 80)+.012) & (S_ < s0+.02)); g = np.minimum((S_[f]-s0)/R_, 3.3); rho = R_-(C_[f]-cm); BODY[f] = np.array(w)+np.outer(s0+rho*np.sin(g), D)+np.outer(cm+R_-rho*np.cos(g), M_)+np.outer(U_[f], A_)
    o = w+d*s0+m*(cm+R_)+a*float(np.median(U_[near_])); z = a; y = -d; y = (y-z*y.dot(z)).normalized(); x = y.cross(z); G = Matrix((x, y, z)).transposed().to_4x4(); G.translation = o; GRIP[s] = G
class Person(Figure):
    def __init__(self, name, warp=None, seed=1):
        super().__init__(name, seed); self.warp = warp or (lambda p: V3(p)); self.plain = warp is None; f = warp or (lambda p: p); self.v = np.array([f(V3(q)) for q in BODY]) if warp else BODY; self.p = {k: V3(f(q)) for k, q in J0.items()}; self.b = rig(self.p); self.g = {}
        for s in 'LR': G = GRIP[s].copy(); G.translation = f(G.translation); self.g[s] = G
        N = list(self.b); D = []
        for n in N:
            a, b, _ = self.b[n]; a, b = np.array(a), np.array(b); t = np.clip(((self.v-a)@(b-a))/((b-a)@(b-a)), 0, 1)[:, None]; e = np.linalg.norm(self.v-(a+t*(b-a)), axis=1)*BIAS.get(n.replace('Left', '').replace('Right', ''), 1); e[(self.v[:, 0] < -.02) if n.startswith('Left') else (self.v[:, 0] > .02) if n.startswith('Right') else np.zeros(len(e), bool)] = 9; D.append(e)
        self.lab = np.argmin(D, 0); self.N = N
    def patch(self, names, planes=(), smooth=0, off=0, shape=None, grow=6):
        """A piece of the body surface: which bones, cut by planes (point, direction to keep), smoothed, pushed out."""
        sel = np.isin(self.lab, [self.N.index(n) for n in names]); F = np.array(FACES)
        for _ in range(grow): sel[F[sel[F].any(1)].ravel()] = True
        fs = F[sel[F].all(1)]; idx, inv = np.unique(fs, return_inverse=True); bm = bmesh.new(); vs = [bm.verts.new(q) for q in self.v[idx]]; [bm.faces.new([vs[i] for i in f]) for f in inv.reshape(fs.shape)]
        for co, no in planes: bmesh.ops.bisect_plane(bm, geom=bm.verts[:]+bm.edges[:]+bm.faces[:], plane_co=co, plane_no=no, clear_inner=True)
        bm.verts.ensure_lookup_table(); left = set(bm.verts); best = []
        while left:                                       # keep the largest island
            st = [left.pop()]; isl = [st[0]]
            while st:
                for e in st.pop().link_edges:
                    for q in e.verts:
                        if q in left: left.remove(q); st.append(q); isl.append(q)
            best = max(best, isl, key=len)
        if len(best) < len(bm.verts): k = set(best); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in k], context='VERTS')
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.verts.index_update(); me = bpy.data.meshes.new('t'); bm.to_mesh(me); e = np.array([[v.index for v in q.verts] for q in bm.edges]); bd = np.array([q.is_boundary for q in bm.edges]); bv = np.zeros(len(bm.verts), bool); bv[e[bd].ravel()] = True; bm.free()
        X = np.array([v.co for v in me.vertices]); e_in = e[~bv[e].any(1) | bd | True]
        for _ in range(smooth):
            acc, cnt = np.zeros_like(X), np.zeros(len(X)); 
            for i, j in ((0, 1), (1, 0)): use = ~bv[e[:, i]] | bd; np.add.at(acc, e[use, i], X[e[use, j]]); np.add.at(cnt, e[use, i], 1)
            X = X+.55*(acc/np.maximum(cnt, 1)[:, None]-X)*(cnt > 0)[:, None]
        me.vertices.foreach_set('co', X.astype('f').ravel()); me.update(); nn = np.array([v.normal for v in me.vertices])
        if np.median(((X-X.mean(0))*nn).sum(1)) < 0: me.flip_normals(); nn = -nn
        o_ = np.array([off(V3(q)) for q in X])[:, None] if callable(off) else off; X = X+nn*o_
        if shape: X = np.array([shape(V3(q)) for q in X])
        me.vertices.foreach_set('co', X.astype('f').ravel()); me.update(); return me, e[bd]
    def shell(self, bone, names, planes, off, smooth, kind, col, tris, rim=None, rivets=0, shape=None, glow=0, grow=6, rr=.0055):
        me, bd = self.patch(names, planes, smooth, off, shape, grow); paint(me, col, glow); me.materials.append(surface(kind)); o = link(bpy.data.objects.new(self.name+kind, me)); deco = []; nxt = {}
        for a, b in bd: nxt.setdefault(a, []).append(b); nxt.setdefault(b, []).append(a)
        seen = set(); loops = []
        for a in list(nxt):
            if a in seen: continue
            L = [a]; seen.add(a)
            while True:
                n = [q for q in nxt[L[-1]] if q not in seen]
                if not n: break
                L.append(n[0]); seen.add(n[0])
            if len(L) > 14: loops.append(L)
        X = np.array([v.co for v in me.vertices]); tree = BVHTree.FromPolygons([tuple(q) for q in X], [tuple(p.vertices) for p in me.polygons]); mid = V3(X.mean(0))
        for L in loops:
            P = X[L]; ln = np.linalg.norm(np.roll(P, -1, 0)-P, axis=1); t = np.r_[0, np.cumsum(ln)]; P2 = np.vstack([P, P[:1]]); at_ = lambda n: [V3([np.interp(u, t, P2[:, k]) for k in range(3)]) for u in np.linspace(0, t[-1], n, endpoint=False)]
            if rim:
                n = max(10, int(t[-1]/.045)); 
                def tube(pts, seg_): k = Kit(); k.tube('Metal', [tuple(q) for q in pts]+[tuple(pts[0])], rr, seg_, cap=(False, False)); g = k.g['Metal']; return make('rim', g['v'], g['f'], rim[0], rim[1])
                self.add(tube(at_(n*3), 8), None, bone, lo=solid(tube(at_(n), 4), ('TRIANGULATE', {})))
            if rivets:
                for q in at_(max(4, int(t[-1]/rivets))):
                    r = tree.find_nearest(q+(mid-q).normalized()*.03); u = tree.find_nearest(q+(r[0]-q).normalized()*.017); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=.0042, location=u[0]); d = bpy.context.object; paint(d.data, C('C8B890')); d.data.materials.append(surface('Metal')); deco.append(d)
        return self.add(o, tris, bone, deco)
    def limb(self, n, part, t0, t1, off, smooth, kind, col, tris, rim=None, rivets=0, bone=None, shape=None, glow=0):
        a, b, _ = self.b[n+part]; d = b-a; nb = {'UpperArm': ('UpperArm', 'LowerArm'), 'LowerArm': ('UpperArm', 'LowerArm', 'Hand'), 'UpperLeg': ('UpperLeg', 'LowerLeg'), 'LowerLeg': ('UpperLeg', 'LowerLeg', 'Foot')}[part]; return self.shell(bone or n+part, [n+q for q in nb], [(a+d*t0, d), (a+d*t1, -d)], off, smooth, kind, col, tris, rim, rivets, shape, glow)
    def flesh(self, names, tris, kind, col, off=0, smooth=0, planes=(), glow=0, grow=2, bone=None): me, _ = self.patch(names, planes, smooth, off, None, grow); paint(me, col, glow); me.materials.append(surface(kind)); return self.add(link(bpy.data.objects.new(self.name+kind, me)), tris, bone or self.b)
    def face(self, kind, tris, planes=(), zoom=2.3, hair='Hair', eye='Eye', whole=True):
        """The enemy's own face from faces.py: baked from the detailed head onto one light piece with its eyes."""
        q = faces.FACES_[self.name](HEADS); hi, extra, le = faces.build(self.name, q, kind, None if self.plain else self.warp, hair, eye); self.skull = BVHTree.FromPolygons(q.P.tolist(), q.F.tolist()); lo = copy(hi); bm = bmesh.new(); bm.from_mesh(lo.data); bm.verts.ensure_lookup_table()
        if le: bag = (q.lids() < .0150) & (q.P[:, 1] > faces.EYE[1]+.006); bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.nonzero(bag)[0]], context='VERTS')      # the hidden back of the eye sockets
        for co, no in planes: bmesh.ops.bisect_plane(bm, geom=bm.verts[:]+bm.edges[:]+bm.faces[:], plane_co=co, plane_no=no, clear_inner=True)
        bm.to_mesh(lo.data); bm.free(); lo = lighter(lo, tris) if (old := lo) else lo; bpy.data.objects.remove(old)
        if whole:                                           # split the skin down the back of the head, where nobody looks
            y0 = V3(self.b['Head'][0]).y; bm = bmesh.new(); bm.from_mesh(lo.data); far = [g for g in bm.faces if g.calc_center_median().y > y0]; g = list({*far, *(e for x in far for e in x.edges), *(v for x in far for v in x.verts)})
            if g: [setattr(e, 'seam', True) for e in bmesh.ops.bisect_plane(bm, geom=g, plane_co=(0, 0, 0), plane_no=(1, 0, 0))['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]
            bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(lo.data); bm.free()
        if le: solid(le, ('TRIANGULATE', {})); bpy.ops.object.select_all(action='DESELECT'); le.select_set(True); lo.select_set(True); bpy.context.view_layer.objects.active = lo; bpy.ops.object.join()
        self.zoom[len(self.parts)] = (zoom, whole); self.parts.append((lo, [hi, *extra], 'Head'))
    def drape(self, bone, M, w, h, col, tris=90, folds=3, tear=.1, bend=.03, trim=None, claws=None, kind='Cloth', flare=.15):
        """Hanging cloth with deep folds, a frayed hem, woven border and the claw mark."""
        nx, ny = 44, 60; o = self.rng.uniform(0, 9); v = []; col_ = []
        for j in range(ny+1):
            t = j/ny
            for i in range(nx+1):
                u = i/nx; hem = 1-tear*max(0, noise.noise(V3((u*7, o, 0)))+.35)*(t**3); f = (.003+.022*t)*math.sin(folds*TAU*u+o+.8*math.sin(t*3+o))+.012*t*noise.noise(V3((u*3, t*4, o))); v.append(M @ V3(((u-.5)*w*(1+flare*t), -bend*math.sin(math.pi*u)-bend*t*.6-f, -h*t*hem))); c = col
                if trim and (u < .045 or u > .955 or t > .955): c = trim
                if claws:
                    for k in (-1, 0, 1):
                        if abs(u-.5-k*.15-(t-claws[1])*.35) < .028*(1-abs(t-claws[1])/claws[2]): c = claws[0]
                col_.append((*c, 0))
        f = [(j*(nx+1)+i, (j+1)*(nx+1)+i, (j+1)*(nx+1)+i+1, j*(nx+1)+i+1) for j in range(ny) for i in range(nx)]; q = make(self.name+'drape', v, f, kind, col); q.data.color_attributes['Col'].data.foreach_set('color', np.array(col_, 'f').ravel()); self.add(q, tris, bone)
def el(rx, ry, z, n=28, y=0, x=0, beak=0, ridge=0): return [(x+rx*math.cos(TAU*i/n), y+ry*math.sin(TAU*i/n)*(1+beak*max(0, -math.sin(TAU*i/n))**5), z+ridge*max(0, -math.sin(TAU*i/n))**4) for i in range(n)]
def arc(rx, ry, z, n=22): p = [(rx*math.cos(a), ry*math.sin(a)) for a in [math.radians(-28+236*i/n) for i in range(n+1)]]; return [(x, y, z) for x, y in p]+[(x*.965, y*.97, z) for x, y in p[::-1]]          # open at the face
def front(x, rx, ry, beak): s = math.sqrt(1-(x/rx)**2); return -ry*s*(1+beak*s**5)
def seg(a, b, back=(0, 1, 0)): a, b = V3(a), V3(b); z = (b-a).normalized(); y = V3(back); y = (y-z*y.dot(z)).normalized(); x = y.cross(z); m = Matrix((x, y, z)).transposed().to_4x4(); m.translation = a; return m
STEEL, DARKS, BRASS, HIDE, BLACK, RED = C('B0B2B8'), C('44464E'), C('B08A50'), C('5E4230'), C('28242A'), C('6A2024')
def shoe(f, n, s, kind, col, plates=0, tris=300, w=1.0, top=.125):
    """Boot or steel shoe with a real sole and a pointed toe. plates makes overlapping bands across the foot."""
    a, t = f.p['an'+s], f.p['to'+s]; d = V3((t.x-a.x, t.y-a.y, 0)); L = d.length; M = seg((a.x, a.y, 0), (a.x+d.x, a.y+d.y, 0), (0, 0, 1)); prof = [(-.36, .022, .050), (-.33, .034, .085), (-.20, .043, top), (.02, .046, top), (.22, .046, .098), (.45, .050, .080), (.75, .056, .064), (1.0, .055, .052), (1.22, .044, .042), (1.40, .024, .032), (1.50, .006, .020)]; T_, W_, H_ = zip(*prof); rings = []; N = 46
    for i in range(N+1):
        u = T_[0]+(T_[-1]-T_[0])*i/N; saw = 1+(.075*((u*plates/1.2) % 1) if plates and .12 < u < 1.38 else 0); ww, hh = float(np.interp(u, T_, W_))*w*saw, float(np.interp(u, T_, H_))*saw; rings.append([(ww*math.copysign(abs(math.cos(q))**.8, math.cos(q)), max(0, hh*(.30+.70*math.sin(q)) if math.sin(q) > 0 else hh*.30*(1+math.sin(q))), u*L) for q in [TAU*k/22 for k in range(22)]])
    f.kit(n+'Foot', lambda k: k.loft(kind, rings, M, col=col), 0); f.parts[-1] = (lighter(f.parts[-1][1][0], tris), f.parts[-1][1], n+'Foot')
    f.kit(n+'Foot', lambda k: k.loft('Leather', [[(x*float(np.interp(u, T_, W_))*w*1.06, z, u*L) for x, z in ((-1, 0), (1, 0), (1, .012), (-1, .012))] for u in (-.35, -.2, .2, .7, 1.05, 1.3, 1.45)], M, col=C('1A110C')), 0)
st_ = faces.st
def sm(a, b, x): t = min(1, max(0, (x-a)/(b-a))); return t*t*(3-2*t)
def sword(f, L=.86, w=.027, blade='Metal', col=STEEL, trim=BRASS, notch=0, s='R', fancy=True):
    r = f.rng; G = f.g[s]; n = 14; z = lambda i: .055+L*i/n
    def b(k):
        k.loft('Metal', [[(-w*q+r.uniform(0, notch), 0, z(i)), (-w*q*.32, -.0048, z(i)), (-w*q*.14, -.0026, z(i)), (w*q*.14, -.0026, z(i)), (w*q*.32, -.0048, z(i)), (w*q-r.uniform(0, notch), 0, z(i)), (w*q*.32, .0048, z(i)), (w*q*.14, .0026, z(i)), (-w*q*.14, .0026, z(i)), (-w*q*.32, .0048, z(i))] for i in range(n+1) for q in [1-.30*i/n if i < n else .10]], G @ R(90), col=col)
    f.kit(n and dict(L='Left', R='Right')[s]+'Hand', b, 0, {'Metal': blade})
    f.kit(dict(L='Left', R='Right')[s]+'Hand', lambda k: (k.loft('Metal', [[(x, -a, .044-a+c), (x, a, .044-a+c), (x, a, .044+a+c), (x, -a, .044+a+c)] for x, a, c in ((-.115, .011, .016), (-.10, .007, .012), (-.03, .008, 0), (0, .014, 0), (.03, .008, 0), (.10, .007, .012), (.115, .011, .016))], G @ R(90), col=trim), k.tube('Leather', [(0, 0, -.085+.013*i) for i in range(10)], lambda t: .0135+.0012*math.cos(t*9*math.pi), 9, G, col=HIDE), k.lathe('Metal', [(.008, -.09), (.016, -.10), (.024, -.114), (.022, -.128), (.010, -.138), (.001, -.14)], 12, G, col=trim)), 1, {'Metal': 'Gold' if fancy else blade})
WHO = {}
def enemy(name, limit=14000, **kw):
    def run(fn): WHO[name] = (fn, limit, kw); return fn
    return run

PALE, GOLD, MAGIC, STRAP, CRIM, IVORY = (.235, .250, .300), (.60, .30, .060), (.26, .055, .92), (.060, .026, .014), (.115, .004, .012), (.34, .28, .20)
IRON, EMBER, FIRE, SOOT = (.060, .060, .068), (.185, .092, .040), (.95, .075, .004), (.012, .010, .012)
BONE, VERD, SOUL, TEAL = (.52, .43, .29), (.060, .150, .125), (.02, .85, .60), (.006, .075, .070)
HIDE2, BRONZE = (.115, .046, .018), (.52, .24, .055)
FROST, NIGHT, ICE = (.13, .23, .40), (.005, .010, .052), (.10, .52, 1.0)
def sabatons(f, steel, gold, kind='Metal', metal=1.0):
    """Three pointed plates over each boot."""
    for s, n, _ in SIDES:
        shoe(f, n, s, kind, steel, 0, 300, .98); a_, t_ = f.p['an'+s], f.p['to'+s]; d = V3((t_.x-a_.x, t_.y-a_.y, 0)); M = seg((a_.x, a_.y, 0), (a_.x+d.x, a_.y+d.y, 0), (0, 0, 1)); L = d.length
        for u0, u1, wide, tall, col in ((-.05, .36, .054, .116, steel), (.30, .72, .055, .088, steel), (.66, 1.56, .055, .070, steel)):       # three pointed plates over the boot
            U, W = np.meshgrid(np.linspace(-1, 1, 150), np.linspace(0, 1, 130)); g_ = 1-.92*np.clip((W*(u1-u0)+u0-.95)/.62, 0, 1)**1.7; a = U*1.45; z_ = (u0+(u1-u0)*W+.10*(1-np.abs(U))*(u1 < 1)-.02)*L; P = np.stack([np.sin(a)*wide*g_, (tall-.020*W)*(.25+.75*np.cos(a))*g_**.7+.006, z_], 2); R3 = np.array(M.to_3x3()); armor.panel(f, n+'Foot', P @ R3.T+np.array(M.translation), (5, 7), col, gold, .0095, away=(a_.x+d.x*.5, a_.y+d.y*.5, .01), th=.004, metal=metal)
@enemy('Knight')
def _(f):                                              # an empty suit driven by magic, in pale steel, gold and crimson
    armor.suit(f, FACES, PALE, GOLD, MAGIC, STRAP); armor.helm(f, PALE, GOLD, MAGIC); sabatons(f, PALE, GOLD); armor.cape(f, CRIM, IVORY, GOLD)
    armor.skirts(f, ((-140, 4, .36, .010, CRIM, IVORY, 3, 0), (-4, 140, .36, .016, CRIM, IVORY, 3, 0), (-20, 20, .50, .002, CRIM, GOLD, 1, 1), (135, 225, .48, .006, CRIM, IVORY, 3, 0)), GOLD)
    w = f.p['elL'].lerp(f.p['wrL'], .62); armor.shield(f, T(w.x+.050, w.y-.030, w.z+.02) @ R(72), PALE, GOLD, CRIM, MAGIC); sword(f, .98, .028, col=(.80, .82, .90), trim=GOLD); armor.heroic(f)

@enemy('HauntedArmor')
def _(f):                                              # black iron with a furnace inside, wider and heavier than the knight
    armor.suit(f, FACES, IRON, EMBER, FIRE, SOOT, 1.12, glow=.62); armor.helm(f, IRON, EMBER, FIRE, 'plain', 1.03); sabatons(f, IRON, EMBER); armor.cape(f, SOOT, (.075, .014, .010), EMBER, 1.15, 1.12, 7)
    armor.skirts(f, ((-27, 27, .60, .002, (.075, .014, .010), SOOT, 1, 1), (-140, -20, .46, .012, SOOT, (.075, .014, .010), 5, 0), (20, 140, .46, .012, SOOT, (.075, .014, .010), 5, 0), (145, 215, .55, .006, SOOT, (.075, .014, .010), 3, 0)), EMBER); G = f.g['R']
    ax = lambda s_: [[(s_*x, y, z) for y, z in ((-t, a), (t, a), (t, b), (-t, b))][::s_] for x, t, a, b in ((.012, .020, .50, .64), (.05, .012, .515, .625), (.10, .008, .49, .655), (.150, .005, .435, .705), (.178, .0008, .38, .74))]
    f.kit('RightHand', lambda k: (k.tube('Wood', [(0, 0, -.30), (.004, 0, 0), (-.003, 0, .4), (0, 0, .70)], .0145, 10, G, col=C('4A3428')), [k.lathe('Leather', [(.0165, z), (.018, z+.006), (.0165, z+.012)], 10, G, cap=(False, False), col=HIDE) for z in [-.08+.0145*i for i in range(11)]]), 0); f.kit('RightHand', lambda k: (k.loft('Metal', ax(1), G @ R(-90), col=IRON), k.loft('Metal', [[(-.012, -.02, .52), (-.012, .02, .52), (-.012, .02, .62), (-.012, -.02, .62)], [(-.07, -.012, .555), (-.07, .012, .555), (-.07, .012, .595), (-.07, -.012, .595)], [(-.15, -.001, .56), (-.15, .001, .56), (-.15, .001, .566), (-.15, -.001, .566)]], G @ R(-90), col=IRON), k.lathe('Metal', [(.024, .49), (.027, .50), (.027, .64), (.022, .655), (.012, .70), (.001, .76)], 10, G, col=IRON)), 0); armor.heroic(f)

@enemy('Skeleton')
def _(f):
    p = f.p; r = f.rng; B_ = BONE; RU = {'Metal': 'Rust', 'Bark': 'Rust'}; f.face('Skull', 2300, zoom=1.9, whole=False); f.kit('Head', lambda k: [k.rock('Ember', .0085, T(q*.031, -.108, 1.592), sub=2, rough=0, col=SOUL, mask=1) for q in (-1, 1)])
    def grown(bone, fn, tris, vox=.0042, it=7):          # rough bones, fused and smoothed until they look grown rather than built
        k = Kit(3); k.rng = r; fn(k); V, F = [], []
        for g in k.g.values(): b = len(V); V += g['v']; F += [[b+i for i in q] for q in g['f']]
        q = make(bone, V, F, 'Skull', B_); q.data.validate(); q = solid(q, ('REMESH', dict(mode='VOXEL', voxel_size=vox)), ('SMOOTH', dict(factor=.5, iterations=it))); q.data.materials.clear(); q.data.materials.append(surface('Skull')); paint(q.data, B_); f.add(q, tris, bone)
    def long(k, a, b, r0, r1, bow=(0, 0, 0), knob=1.75):
        a, b = V3(a), V3(b); d = (b-a); P = [a+d*t+V3(bow)*math.sin(math.pi*t) for t in (0, .06, .14, .3, .5, .7, .86, .94, 1)]; w = (r0*knob*.8, r0*knob, r0*1.25, r0, (r0+r1)/2*.9, r1, r1*1.25, r1*knob, r1*knob*.8); k.tube('Metal', [tuple(q) for q in P], lambda t: float(np.interp(t, np.linspace(0, 1, 9), w)), 10)
        s_ = d.normalized().cross(V3((0, 1, 0))).normalized()
        for e, rr in ((a, r0), (b, r1)): [k.rock('Metal', rr*1.45, T(*(e+s_*q*rr*1.0)), sub=2, rough=0) for q in (-1, 1)]
    sp = [V3((0, y, z)) for y, z in ((.035, .94), (.022, 1.0), (.018, 1.06), (.024, 1.12), (.038, 1.18), (.050, 1.24), (.052, 1.30), (.042, 1.36), (.022, 1.42), (.002, 1.47), (-.018, 1.51), (-.03, 1.54))]
    def vert(k, a, b, s_): d = b-a; M = seg(a, b); L = d.length; k.lathe('Metal', [(s_*.7, L*.06), (s_, L*.14), (s_*.82, L*.45), (s_, L*.76), (s_*.7, L*.84)], 12, M); k.tube('Metal', [(0, s_*.5, L*.5), (0, s_*1.7, L*.42), (0, s_*2.7, L*.05)], lambda t: s_*(.42-.22*t), 6, M); [k.tube('Metal', [(q*s_*.4, s_*.7, L*.5), (q*s_*1.5, s_*1.2, L*.55), (q*s_*2.2, s_*1.3, L*.62)], lambda t: s_*(.36-.18*t), 6, M) for q in (-1, 1)]
    for i in range(11):
        n = 'Hips' if i < 1 else 'Spine' if i < 4 else 'Chest' if i < 9 else 'Neck'
        for q in range(2 if i < 9 else 1): a, b = sp[i].lerp(sp[i+1], q/2 if i < 9 else 0), sp[i].lerp(sp[i+1], (q+1)/2 if i < 9 else 1); grown(n, lambda k: vert(k, a, b, .021-.0011*i), 62, .0034, 4)
    def ribs(k):
        for i in range(10):
            z = 1.405-i*.0325; w = (.070, .098, .118, .131, .139, .143, .143, .138, .128, .112)[i]; d = (.055, .078, .094, .104, .110, .113, .113, .110, .10, .085)[i]; drop = .030+.0055*i; e = 1 if i < 7 else (.86, .72, .55)[i-7]
            for q in (-1, 1):
                P = []
                for j in range(13): t = j/12*e; a = math.radians(98-196*t); P.append((q*(w*math.cos(a)**(1) if abs(a) < math.pi/2 else w*math.cos(a)) if False else q*w*max(-.12, math.cos(a)), -.012+d*math.sin(a)*(1.0 if a > 0 else 1.05), z-drop*1.75*sm(0, 1, t)+(.030*sm(.75, 1, t) if i > 2 else 0)))
                k.tube('Metal', [(q*.012, .055, z+.004), *P], lambda t: .0074+.0016*math.sin(math.pi*t), 7)
        k.loft('Metal', [[(-a, -.128+y, z), (a, -.128+y, z), (a, -.116+y, z), (-a, -.116+y, z)] for a, y, z in ((.006, .010, 1.155), (.013, .004, 1.19), (.016, .0, 1.25), (.014, .006, 1.31), (.024, .022, 1.352), (.020, .032, 1.375))])
        for q in (-1, 1): k.tube('Metal', [(q*.016, -.098, 1.372), (q*.07, -.098, 1.386), (q*.12, -.055, 1.392), (q*.165, -.012, 1.392)], .0085, 8); k.loft('Metal', [[(q*x+dx, y+dy, z) for dx, dy in ((-hw, .004), (-hw, -.004), (hw, -.004), (hw, .004))] for x, y, z, hw in ((.078, .098, 1.235, .006), (.088, .098, 1.28, .024), (.096, .094, 1.33, .040), (.105, .082, 1.37, .044), (.112, .076, 1.388, .036))]); k.tube('Metal', [(q*.075, .098, 1.36), (q*.12, .072, 1.388), (q*.168, .03, 1.402)], lambda t: .009, 7)
    grown('Chest', ribs, 1500, .0040, 5)
    def pelvis(k):
        for q in (-1, 1):
            k.loft('Metal', [[(q*x+q*.007*c_, y+.004*e_, z) for c_, e_ in ((-1, -1), (1, -1), (1, 1), (-1, 1))][::q] for x, y, z in ((.026, .050, .925), (.05, .045, .95), (.075, .030, .97))]); rim_ = [(q*.030, .055, .955), (q*.062, .052, 1.005), (q*.104, .018, 1.018), (q*.130, -.028, 1.0), (q*.128, -.056, .962)]; k.tube('Metal', rim_, .0105, 8)
            for u in range(7): a = V3(rim_[0]).lerp(V3(rim_[-1]), u/6) if False else V3(rim_[min(4, int(u*4/6))]).lerp(V3(rim_[min(4, int(u*4/6)+1)]), u*4/6 % 1); b = V3((q*.080, .0, .905)).lerp(V3((q*.088, -.02, .905)), u/6); k.tube('Metal', [tuple(a), tuple(a.lerp(b, .5)+V3((-q*.008, 0, 0))), tuple(b)], .0095, 6)
            k.lathe('Metal', [(.034, -.012), (.036, .004), (.024, .014)], 12, T(q*.088, -.010, .895) @ R(q*75, 'Y')); k.tube('Metal', [(q*.085, -.025, .90), (q*.05, -.062, .892), (q*.008, -.075, .882)], .0105, 7); k.tube('Metal', [(q*.010, -.074, .878), (q*.036, -.05, .838), (q*.056, -.012, .822), (q*.078, .012, .87)], .0105, 7)
        k.loft('Metal', [[(-a, y+.012, z), (a, y+.012, z), (a, y-.010, z), (-a, y-.010, z)] for a, y, z in ((.004, .075, .855), (.018, .078, .885), (.034, .062, .93), (.040, .045, .965))])
    grown('Hips', pelvis, 620, .0044, 6)
    for s, n, q in SIDES:
        J = lambda a: p[a+s]; o_ = V3((q*.012, 0, 0)); grown(n+'UpperArm', lambda k: long(k, J('sh'), J('el'), .0115, .0115), 150); grown(n+'LowerArm', lambda k: (long(k, J('el')+o_, J('wr')+o_, .0072, .0085, (q*.006, 0, 0), 1.5), long(k, J('el')-o_+V3((0, .008, .012)), J('wr')-o_, .0092, .0062, (0, 0, 0), 1.6)), 230, .0034, 4)
        grown(n+'UpperLeg', lambda k: (long(k, J('hi')+V3((q*.045, .0, -.035)), J('kn')+V3((0, 0, .015)), .0155, .0165, (0, -.016, 0)), k.rock('Metal', .023, T(*J('hi')), sub=2, rough=0), k.tube('Metal', [tuple(J('hi')), tuple(J('hi')+V3((q*.045, 0, -.03)))], .013, 8)), 200); grown(n+'LowerLeg', lambda k: (long(k, J('kn')-V3((0, 0, .012)), J('an'), .0165, .0120, (0, -.008, 0), 1.6), long(k, J('kn')+V3((q*.030, .018, -.035)), J('an')+V3((q*.024, .008, -.005)), .0066, .0070, (q*.004, 0, 0), 1.5), k.rock('Metal', .021, T(*J('kn')) @ T(0, -.034, .012) @ S(1, .6, 1.15), sub=2, rough=0)), 300, .0040, 5)
        G = f.g[s]; w = J('wr'); d = (J('ha')-w).normalized()
        def hand(k):
            [k.rock('Metal', .0085, T(*(w+d*(.012+.014*(i//4))+G.col[2].xyz*((i % 4)-1.5)*.012)), sub=1, rough=.2) for i in range(8)]
            for i in range(4):
                u = G.col[2].xyz*((1.5-i)*.0165); kn = G.translation+G.to_3x3() @ V3((0, 0, 0))+u; n_ = (G.translation-(w+d*(G.translation-w).dot(d))); n_ = n_.normalized(); base_ = w+d*.038+u*.8; top = G.translation-n_*.021+u; k.tube('Metal', [tuple(base_), tuple(base_.lerp(top, .5)), tuple(top)], lambda t: .0045+.0022*abs(2*t-1), 7)
                arc = [G.translation+u+(-n_*math.cos(a)+d*math.sin(a))*.021 for a in (0, .75, 1.5, 2.25, 3.0, 3.6)]; k.tube('Metal', [tuple(c_) for c_ in arc], lambda t: .0040+.0018*abs(math.sin(t*3*math.pi+math.pi/2)), 7)
            u = G.col[2].xyz*.034; k.tube('Metal', [tuple(w+d*.02+u*.6), tuple(w+d*.055+u*1.2), tuple(G.translation+u*1.05-d*.012), tuple(G.translation+u*.9+n_*.018+d*.006)], .0052, 7)
        grown(n+'Hand', hand, 430, .0026, 3); a, t_ = J('an'), J('to')
        def foot(k):
            k.rock('Metal', .024, T(a.x, a.y+.028, .026) @ S(.85, 1.35, 1), sub=2, rough=.12); k.rock('Metal', .021, T(a.x, a.y-.008, .052) @ S(1, 1.2, .8), sub=2, rough=.1); [k.rock('Metal', .0125, T(a.x+x*.015+q*.006, a.y-.038-.012*(i % 2), .040-.003*abs(x)), sub=1, rough=.15) for i, x in enumerate((-1.2, -.4, .4, 1.2))]
            for i in range(5): x = (i-2)*.0165*q; e = V3((t_.x+x*1.35, t_.y-.028+(.006*i), .010)); m_ = V3((a.x+(t_.x-a.x)*.62+x*1.15, a.y-.105, .026)); k.tube('Metal', [(a.x+x*.65+q*.006, a.y-.046, .040), tuple(m_), tuple(m_.lerp(e, .5)+V3((0, 0, .004))), tuple(e)], lambda t: .0048+.0022*abs(math.sin(t*2.2*math.pi)), 7)
        grown(n+'Foot', foot, 330, .0032, 4)
    armor.shoulder(f, p['shL'], 'LeftUpperArm', 1, VERD, BRONZE, 1.05); fit_ = armor.Fit(f, FACES); a = np.linspace(-math.pi, math.pi, 420, endpoint=False)      # what is left of the armor
    dome = lambda z, w: np.c_[w*.097*np.sin(a), -.034-w*(.124+.012*np.maximum(0, 1-np.abs(a)/.5))*np.cos(a), z-(.075*np.exp(-(a/.10)**4)+.050*st_(1.15, 1.45, np.abs(a))*st_(2.9, 2.3, np.abs(a))+.055*st_(2.2, 2.9, np.abs(a)))*(w > .8)*np.clip((w-.8)/.2, 0, 1)]
    armor.panel(f, 'Head', np.array([dome(1.628+.108*math.sin(t), math.cos(t)) for t in np.linspace(0, 1.55, 150)]), (9, 28), VERD, BRONZE, .0095, wrap=True, th=.005, edges='t', away=(0, -.03, 1.60), extra=lambda u, v, x, y, d: (lambda g: dict(gold=g, h=.003*g))(np.exp(-(np.abs(np.broadcast_to(a, v.shape))/.05)**4)*(v > .12)+np.exp(-((v-.36)/.022)**4)))
    for s, n, q in SIDES:
        side = V3((-q, .15, 0)); fr = V3((-q*.10, 1, 0)); 
        if s == 'R': armor.panel(f, n+'LowerArm', fit_.limb(p['el'+s], p['wr'+s], side, .22, .90, -118, 118, .002, 150, 150, .09), (5, 8), VERD, BRONZE, .009)
        if s == 'L': armor.panel(f, n+'LowerLeg', fit_.limb(p['kn'+s], p['an'+s], fr, .10, .90, -110, 110, .000, 170, 160, .11), (6, 9), VERD, BRONZE, .0105)
    f.kit('Chest', lambda k: (k.rock('Ember', .046, T(0, -.025, 1.285) @ S(.9, .8, 1.35), sub=2, rough=.35, col=SOUL, mask=.95), [k.rock('Ember', .012, T(x, y, z), sub=1, rough=.3, col=SOUL, mask=.9) for x, y, z in ((.045, -.05, 1.225), (-.05, -.02, 1.33), (.02, -.03, 1.375), (-.035, -.055, 1.21))]))
    f.kit('Hips', lambda k: k.loft('Leather', [[(x, y-.012, z) for x, y, z in el(a_, b_, .965+c_, 22)] for a_, b_, c_ in ((.137, .088, 0), (.144, .094, .004), (.144, .094, .034), (.137, .088, .038))], cap=(False, False), col=HIDE2), 1); armor.skirts(f, ((-40, 40, .44, 0, TEAL, BONE, 3, 0), (140, 220, .46, 0, TEAL, BONE, 3, 0)), BRONZE, -.012, 1.0, (.142, .092)); armor.cape(f, TEAL, BONE, BRONZE, .72, .78, 5, (8, 13)); sword(f, .78, .030, 'Metal', VERD, BRONZE, .005)

def goblin_warp(q):
    """Small, hunched, long-armed and big-headed."""
    q = V3(q); h = sm(1.38, 1.50, q.z); hc = V3((0, -.05, 1.50)); q = q.lerp(hc+(q-hc)*1.42, h); arm = sm(.17, .24, abs(q.x))*sm(.70, .8, q.z)*(1-h); a = V3((math.copysign(.178, q.x), 0, 1.375)); q = q.lerp(a+(q-a)*1.13, arm); hand = sm(.35, .39, abs(q.x))*(1-h)*sm(.6, .7, q.z); leg = 1-sm(.55, .95, q.z); q = V3((q.x*(1+.10*leg), q.y, q.z*(1-.06*leg)-.045*(1-leg))); b = sm(.95, 1.5, q.z); q.y += -.17*b*b+.05*b; q.z -= .05*b; belly = math.exp(-((q.z-1.02)/.09)**2-(q.x/.12)**2)*(q.y < -.02)*(1-arm); q.y -= .045*belly
    return q*.74
@enemy('Goblin', warp=goblin_warp)
def _(f):
    OK, p, RUST = (.070, .105, .026), f.p, (.150, .062, .026); hd = p['head']; tip = min((V3(q) for q in f.v if abs(q[0]) < .01 and hd.z+.01 < q[2] < hd.z+.13), key=lambda q: q.y)
    f.face('Oak', 2500, [(p['neck']-V3((0, 0, .02)), V3((0, 0, 1)))], 1.75); f.flesh(['Hips', 'Spine', 'Chest', *[n+q for _, n, _ in SIDES for q in ('UpperArm', 'LowerArm', 'UpperLeg', 'LowerLeg')]], 1900, 'Oak', OK, planes=[(p['neck']+V3((0, 0, .02)), V3((0, 0, -1)))])
    fit_ = armor.Fit(f, FACES)
    for s, n, q in SIDES:
        f.flesh([n+'Hand'], 460, 'Oak', OK, .002, bone=n+'Hand'); f.flesh([n+'Foot'], 330, 'Oak', OK, .003, planes=[(V3((0, 0, .10)), V3((0, 0, -1)))], bone=n+'Foot')
        side = V3((-q, .15, 0)); armor.panel(f, n+'LowerArm', fit_.limb(p['el'+s], p['wr'+s], side, .18, .92, -122, 122, .008, 140, 150, .09, flare=lambda v, u: .008*st_(.35, 0, v)), (5, 8), HIDE2, BRONZE, .0085, metal=.3, rough=(.62, .28)); armor.panel(f, n+'LowerLeg', fit_.limb(p['kn'+s], p['an'+s], V3((-q*.1, 1, 0)), .16, .90, -125, 125, .009, 140, 150, .11), (5, 8), HIDE2, BRONZE, .0085, metal=.3, rough=(.62, .28))
        f.kit(n+'Foot', lambda k: [k.lathe('Metal', [(.005, 0), (.0045, .01), (.0006, .026)], 7, T(p['to'+s].x+(x*.017)*q, p['to'+s].y-.028+.006*x, .012) @ R(100, 'X'), col=C('5A4A3C')) for x in (-1.6, -.6, .4, 1.4)], 0, {'Metal': 'Bone'})
    fang = lambda k, x, z, L, r, up: k.lathe('Bark', [(r, -.004), (r*.92, L*.35), (r*.55, L*.75), (r*.08, L)], 7, T(*f.warp(V3((x, -.1535+abs(x)*.42, z)))) @ R(14 if up else 166, 'X') @ R(-x*600 if up else x*500, 'Y'), col=C(('D8C8A0', 'C8B488', 'B8A070')[int(abs(x)*1e4) % 3]))
    f.kit('Head', lambda k: ([fang(k, x, 1.4990, L, .0036, True) for x, L in ((-.0235, .017), (.0225, .014))], [fang(k, x, 1.5030, L, .0024, False) for x, L in ((-.0165, .0078), (-.0085, .0050), (.0050, .0062), (.0150, .0082))]), 1, {'Bark': 'Bone'})
    z = p['chest'].z; f.shell('Chest', ['Spine', 'Chest', 'Hips', 'LeftUpperArm', 'RightUpperArm'], [(V3((0, 0, p['spine'].z-.02)), V3((0, 0, 1))), (V3((0, 0, p['neck'].z-.035)), V3((0, .3, -1))), *[(V3((q*.108, 0, z)), V3((-q, 0, -.1))) for q in (-1, 1)]], .010, 10, 'Leather', HIDE, 420, ('Leather', C('2E1C12')), .045); f.kit('Chest', lambda k: (k.tube('Leather', [(.095, -.10+p['neck'].y*.5, z+.105), (.02, p['chest'].y-.135, z+.03), (-.085, p['chest'].y-.085, z-.06)], .011, 7, col=C('2E1C12'))), 1)
    hp = p['hips']; armor.skirts(f, ((-42, 42, .36, .004, CRIM, BONE, 3, 1), (-150, -34, .30, .012, HIDE2, BRONZE, 3, 0), (34, 150, .30, .012, HIDE2, BRONZE, 3, 0), (140, 220, .34, .006, CRIM, BONE, 3, 0)), BRONZE, hp.y-.004, .80, (.148, .128)); f.kit('Hips', lambda k: (k.loft('Leather', [[(x, y+p['hips'].y-.004, zz) for x, y, zz in el(a, b, p['hips'].z+c_, 22)] for a, b, c_ in ((.120, .104, .012), (.127, .111, .016), (.127, .111, .042), (.120, .104, .046))], cap=(False, False), col=C('2E1C12')), k.box('Metal', .042, .012, .036, T(0, p['hips'].y-.117, p['hips'].z+.012), ch=.005, col=C('8A7A60')), k.box('Leather', .05, .036, .06, T(.115, p['hips'].y-.03, p['hips'].z-.03) @ R(70), ch=.012, col=HIDE)), 1)
    top = np.array(f.warp(V3((0, -.045, 1.60)))); a = np.linspace(-math.pi, math.pi, 420, endpoint=False)
    armor.panel(f, 'Head', np.array([top+np.c_[w*.104*np.sin(a), -w*(.122+.012*np.maximum(0, 1-np.abs(a)/.5))*np.cos(a), .020+.104*math.sin(t)-.034*np.exp(-(a/.14)**4)*np.clip((w-.8)/.2, 0, 1)] for t in np.linspace(0, 1.55, 150) for w in [math.cos(t)]]), (8, 24), RUST, BRONZE, .0100, wrap=True, th=.005, edges='t', away=tuple(top), extra=lambda u, v, x, y, d: (lambda g: dict(gold=g, h=.003*g))(sum(np.exp(-(((np.broadcast_to(a, v.shape)-c_+math.pi) % TAU-math.pi)/.07)**4) for c_ in (0, math.pi/2, -math.pi/2, math.pi))*(v > .1)))
    for q, r_, pts in ((1, .024, ((.090, 0, .06), (.150, -.01, .085), (.185, -.02, .150), (.165, -.05, .215))), (-1, .024, ((-.090, 0, .06), (-.142, -.01, .080), (-.165, -.015, .115)))): armor.horn(f, 'Head', [tuple(top+np.array(c_)) for c_ in pts], r_, BONE, BRONZE, (7, 7))
    armor.shoulder(f, p['shR'], 'RightUpperArm', -1, RUST, BRONZE, 1.12, k=.80); G = f.g['R']
    f.kit('RightHand', lambda k: (k.loft('Wood', [[(x*(1+.12*math.sin(3*a+z*30)), y*(1+.12*math.sin(3*a+z*30)), z) for a, (x, y, _) in zip([TAU*i/14 for i in range(14)], el(r_, r_, 0, 14))] for r_, z in ((.010, -.11), (.0145, -.10), (.0135, 0), (.018, .12), (.026, .22), (.040, .31), (.050, .40), (.046, .47), (.026, .515))], G, col=C('6A4A30'))), 1, {'Wood': 'Oak'}); f.kit('RightHand', lambda k: ([k.lathe('Metal', [(r_, z), (r_+.005, z+.003), (r_+.006, z+.026), (r_+.001, z+.03)], 14, G, cap=(False, False), col=C('5A5658')) for r_, z in ((.034, .25), (.050, .37))], [k.lathe('Metal', [(.0085, 0), (.006, .014), (.0006, .042)], 7, G @ T(0, 0, .30+.021*(i % 9)) @ R(i*137.5) @ T(.040) @ R(90, 'Y'), col=C('7A7678')) for i in range(14)]), 0)

@enemy('Bandit')
def _(f):                                              # an outlaw in stolen clothes: linen shirt, wool hood, a scarf over the face. No armor at all
    p = f.p; YEW, LINEN, WOOL, HOSE, SCARF = C('8E6040'), (.092, .066, .042), (.020, .036, .018), (.036, .029, .024), (.130, .016, .014); hz = p['hips'].z
    f.face('Face', 2300, [(V3((0, -.035, 1.58)), V3((0, -1, -.45))), (V3((0, 0, 1.432)), V3((0, 0, 1)))]); wrap = lambda u, t: (lambda a: np.stack(np.broadcast_arrays(np.sin(a)*(.079-.016*t**2), -.040-np.cos(a)*(.133-.012*t**2+.012*np.exp(-(a/.25)**2)*(1-t))+.0013*np.sin(t*15+2.5*np.abs(a)), 1.563-.012*np.abs(a)-.110*t), 2))((u-.5)*3.9)
    armor.cloth(f, 'Head', wrap, (8, 15), SCARF, SCARF, SCARF, .012)          # a scarf tied over nose and mouth, stretched flat rather than clinging
    f.shell(f.b, ['Hips', 'Spine', 'Chest', 'Neck', *[n+q for _, n, _ in SIDES for q in ('UpperArm', 'LowerArm')]], [(V3((0, 0, .90)), V3((0, 0, 1))), (V3((0, 0, 1.47)), V3((0, .2, -1))), *[(p['wr'+s].lerp(p['el'+s], .10), p['el'+s]-p['wr'+s]) for s in 'LR']], .021, 46, 'Cloth', LINEN, 1500, None, 0, lambda v: v+V3((math.sin(v.z*62+v.y*20), math.cos(v.z*55+v.x*18), 0))*(.0060 if abs(v.x) > .2 else .0042))
    f.shell(f.b, ['Hips', *[n+q for _, n, _ in SIDES for q in ('UpperLeg', 'LowerLeg')]], [(V3((0, 0, .30)), V3((0, 0, 1))), (V3((0, 0, 1.0)), V3((0, 0, -1)))], .018, 40, 'Cloth', HOSE, 1000, None, 0, lambda v: v+V3((math.sin(v.z*52+v.y*25), math.cos(v.z*46+v.x*30), 0))*.0045)
    armor.hood(f, WOOL, HIDE2); armor.cape(f, WOOL, HIDE2, LINEN, .86, .80, 7, mark=False); armor.skirts(f, ((-150, -6, .30, .006, LINEN, HIDE2, 5, 0), (6, 150, .30, .006, LINEN, HIDE2, 5, 0), (138, 222, .30, .004, LINEN, HIDE2, 3, 0)), HIDE2)
    f.kit('Chest', lambda k: (k.tube('Leather', [(.135, -.02, 1.415), (.09, -.146, 1.36), (0, -.196, 1.24), (-.10, -.176, 1.10), (-.155, -.07, 1.02), (-.10, .09, 1.06), (.04, .125, 1.24), (.135, .06, 1.38), (.135, -.02, 1.415)], .0125, 8, col=C('2A180E')), k.box('Metal', .032, .012, .040, T(.050, -.182, 1.285) @ R(-14) @ R(35, 'Y'), ch=.004, col=BRASS)), 1)
    f.kit('Hips', lambda k: (k.loft('Leather', [[(x, y-.022, z) for x, y, z in el(a, b, hz+.025+c_, 26)] for a, b, c_ in ((.182, .138, 0), (.190, .146, .004), (.190, .146, .040), (.182, .138, .044))], cap=(False, False), col=C('2A180E')), k.box('Metal', .050, .012, .046, T(0, -.170, hz+.022), ch=.006, col=BRASS), [k.box('Leather', .070, .040, .082, T(0, -.02, hz-.045) @ R(a) @ T(0, -.180, 0), ch=.014, col=HIDE) for a in (58, -66)]), 1)
    for s, n, q in SIDES:                              # strips of cloth wound round the forearms, soft boots
        J = lambda a: p[a+s]; f.shell(n+'Hand', [n+'Hand'], [], .003, 1, 'Leather', C('2C1E18'), 460, None, grow=2); f.limb(n, 'LowerArm', .38, .97, .017, 10, 'Wool', HOSE, 260, shape=lambda v: v+(v-J('el').lerp(J('wr'), min(1, max(0, (v-J('el')).dot(J('wr')-J('el'))/(J('wr')-J('el')).length_squared)))).normalized()*.0035*abs(math.sin((v-J('el')).length*95+v.x*20)))
        f.shell(n+'LowerLeg', [n+'LowerLeg', n+'Foot'], [(V3((0, 0, .38)), V3((0, 0, -1))), (V3((0, 0, .11)), V3((0, 0, 1)))], .017, 12, 'Leather', C('3A2418'), 280, ('Leather', C('5A3C28'))); shoe(f, n, s, 'Leather', C('3A2418'), 0, 280, 1.08, .15)
    G = f.g['R']
    f.kit('RightHand', lambda k: (k.loft('Wood', [el(r_, r_*.92, z, 14) for r_, z in ((.012, -.12), (.019, -.112), (.0145, -.09), (.0145, .06), (.022, .20), (.036, .34), (.050, .46), (.055, .54), (.048, .60), (.024, .635))], G, col=YEW)), 1); f.kit('RightHand', lambda k: ([k.lathe('Metal', [(r_, z), (r_+.006, z+.003), (r_+.007, z+.03), (r_+.002, z+.034)], 14, G, cap=(False, False), col=C('5A5A60')) for r_, z in ((.034, .30), (.051, .46), (.054, .55))], [k.lathe('Metal', [(.010, 0), (.008, .008), (.001, .014)], 8, G @ T(0, 0, .395+.115*(i % 2)) @ R(i*60) @ T(.047) @ R(90, 'Y'), col=C('6A6A70')) for i in range(12)], [k.lathe('Leather', [(.0165, z), (.018, z+.006), (.0165, z+.012)], 10, G, cap=(False, False), col=HIDE) for z in [-.075+.0145*i for i in range(9)]]), 0); armor.heroic(f, 1.07, .95)

@enemy('Wizard')
def _(f):
    p = f.p; RB, TR, CY = (.005, .010, .052), GOLD, ICE; r = f.rng; hz = p['hips'].z
    def shard(k, M, w, L, g=.7, n=6): a = r.uniform(0, 1); k.loft('Crystal', [[(w*q*math.cos(TAU*(i+a)/n)*r.uniform(.86, 1.1), w*q*math.sin(TAU*(i+a)/n)*r.uniform(.86, 1.1), L*z) for i in range(n)] for q, z in ((.6, 0), (1, .22), (.86, .68), (.05, 1))], M, col=CY, mask=g)
    f.face('Ice', 2300, [(V3((0, 0, 1.44)), V3((0, 0, 1))), (V3((0, .0, 0)), V3((0, -1, 0)))], 2.2, whole=False); armor.hood(f, NIGHT, GOLD, 1.0); f.flesh(['Neck'], 160, 'Ice', (.20, .34, .62), planes=[(V3((0, 0, 1.40)), V3((0, 0, 1)))], bone='Neck')      # an old face of ice, deep in a hood
    def robe(u, t): a = (u-.5)*TAU; w = 1+(.015+.085*t)*np.sin(11*a+1.7*np.sin(3*a)); r = .17*t+.03*t*t-.030*np.maximum(0, 1-t/.09); return np.stack(np.broadcast_arrays(np.sin(a)*(.172+r)*w, -.02+.03*t-np.cos(a)*(.136+r)*w, hz+.19-t*(hz+.170)), 2)
    armor.cloth(f, f.b, robe, (11, 57), NIGHT, FROST, GOLD, .075)
    f.shell(f.b, ['Hips', 'Spine', 'Chest', 'Neck', 'LeftUpperArm', 'RightUpperArm'], [(V3((0, 0, .90)), V3((0, 0, 1))), (V3((0, 0, 1.455)), V3((0, .3, -1))), *[(p['sh'+s].lerp(p['el'+s], .8), p['sh'+s]-p['el'+s]) for s in 'LR']], .017, 22, 'Cloth', RB, 620, None, 0, lambda v_: v_+V3((math.sin(v_.z*60+v_.y*30)*.003, math.sin(v_.x*70+v_.z*22)*.0045, 0)))
    f.kit('Chest', lambda k: k.loft('Metal', [[(x*q_, -.205-dy, 1.300+z*q_) for x, z in ((-.034, 0), (-.012, -.044), (.012, -.044), (.034, 0), (.012, .036), (-.012, .036))] for q_, dy in ((1.05, -.012), (1.05, .002), (.86, .008), (.66, .003))], col=GOLD), 0, {'Metal': 'Brass'}); f.kit('Chest', lambda k: shard(k, T(0, -.200, 1.298) @ R(90, 'X'), .020, .030, .95, 6))
    f.kit('Hips', lambda k: k.loft('Leather', [[(x, y-.02, z) for x, y, z in el(a, b, hz+.07+c_, 24)] for a, b, c_ in ((.184, .154, 0), (.194, .164, .004), (.194, .164, .044), (.182, .152, .048))], cap=(False, False), col=HIDE2), 1); armor.cloth(f, 'Hips', lambda u, t: (lambda a, r: np.stack(np.broadcast_arrays(np.sin(a)*(.190+r), -.02+.03*t-np.cos(a)*(.166+r), hz+.075-.84*t), 2))((u-.5)*1.05*(1-.25*t), .155*t+.045*t*t), (7, 5), FROST, NIGHT, GOLD, .026, lambda u, t, x, y: armor.claws(x, y, 0, .55, .17, .0125, .34, .060), 1)
    for s, n, q in SIDES:
        J = lambda a: p[a+s]; M = seg(J('el'), J('wr')); L = (J('wr')-J('el')).length; sl = lambda t, y=0: [M @ V3((a*(1+.07*math.sin(9*TAU*i/60)*t), b_*(1+.07*math.sin(9*TAU*i/60)*t)+.05*t*t, L*(1.02*t-.30))) for i in range(60) for a, b_ in [((.056+.052*t**1.6)*math.cos(TAU*i/60), (.058+.085*t**1.6)*math.sin(TAU*i/60))]]; R3, O3 = np.array(M.to_3x3()), np.array(M.translation)
        def sleeve(u, t): a = u*TAU+(0 if q > 0 else math.pi); g_ = t*1.27; w = 1+.07*np.sin(9*a)*g_; return np.stack(np.broadcast_arrays((.056+.060*g_**1.6)*np.cos(a)*w, (.058+.095*g_**1.6)*np.sin(a)*w+.05*g_*g_, L*(1.02*g_-.30)), 2) @ R3.T+O3
        armor.cloth(f, n+'LowerArm', sleeve, (7, 23), NIGHT, FROST, GOLD, .034); f.flesh([n+'Hand', n+'LowerArm'], 460, 'Ice', (.20, .34, .62), -.001, planes=[(J('el').lerp(J('wr'), .5), J('wr')-J('el'))], bone=n+'Hand'); f.kit(n+'Foot', lambda k: shard(k, T(*J('to')) @ T(0, .05, .015) @ R(80, 'X'), .035, .12, .5))
    G = f.g['R']; f.kit('RightHand', lambda k: (k.tube('Wood', [(0, 0, -.78), (.010, 0, -.4), (-.006, 0, -.1), (.006, .004, .25), (0, 0, .62)], lambda t: .0135+.002*math.sin(t*25), 10, G, col=C('4A3226')), [k.tube('Wood', [(0, 0, .58), (.05*math.cos(a), .05*math.sin(a), .64), (.078*math.cos(a+.5), .078*math.sin(a+.5), .74), (.055*math.cos(a+1), .055*math.sin(a+1), .84), (.016*math.cos(a+1.3), .016*math.sin(a+1.3), .90)], lambda t: .0125*(1-t)+.003, 8, G, col=C('4A3226')) for a in (0, 1.57, 3.14, 4.71)]), 1); f.kit('RightHand', lambda k: (shard(k, G @ T(z=.645), .036, .19, .95, 7), [shard(k, G @ T(z=.65) @ R(a) @ T(.02) @ R(28, 'Y'), .015, .09, .8) for a in (40, 160, 280)])); f.kit('RightHand', lambda k: [k.lathe('Metal', [(.016, z), (.020, z+.004), (.020, z+.020), (.016, z+.024)], 12, G, cap=(False, False), col=TR) for z in (-.76, -.16, .12, .54)], 1, {'Metal': 'Gold'})
    f.kit('Hips', lambda k: [shard(k, R(a) @ T(0, -.43-.05*(i % 2), .30+.17*(i % 4)) @ R(r.uniform(-25, 25), 'X'), .017, .095, .85) for i, a in enumerate(range(10, 370, 52))])

for name, (fn, limit, kw) in WHO.items() if __name__ == '__main__' else ():
    if ONLY and name not in ONLY: continue
    keep = set(bpy.data.objects); f = Person(name, **kw); fn(f)
    if name in ('Knight', 'HauntedArmor'):               # soldiers keep their armor up, so it gets the cleaner steel
        f.polish()
    o = f.finish(f.b, OUT, 2048, limit); export_rig(os.path.join(OUT, name+'.fbx'), o)
    if name == 'Knight': q = copy(o); q.parent = None; q.modifiers.clear(); q.vertex_groups.clear(); q.name = q.data.name = 'Statue'; q = solid(q, ('DECIMATE', dict(ratio=5200/len(q.data.polygons), use_collapse_triangulate=True))); export(os.path.join(OUT, 'Statue.fbx'), [q])      # carved in stone for the courtyard
    for q in list(bpy.data.objects): bpy.data.objects.remove(q)
