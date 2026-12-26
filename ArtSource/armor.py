"""Bold game armor: smooth plates that follow the body, stepped in layers, edged in raised engraved gold. Every plate is a grid of points, so its
relief and paint are drawn straight onto it, then baked by sculpt.py onto a light copy of the same grid."""
from sculpt import *
from faces import st, nz
import functools
A = np.array
def curve(pts, n=8, loop=False):
    """Smooth line through a few points."""
    P = np.array(pts, float); P = np.vstack([P[-1], P, P[:2]]) if loop else np.vstack([2*P[0]-P[1], P, 2*P[-1]-P[-2]]); t = np.arange(n)[:, None]/n; out = [.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t**2+(3*b-a-3*c+d)*t**3) for a, b, c, d in zip(P, P[1:], P[2:], P[3:])]; return np.vstack(out+([] if loop else [P[-2:-1]]))
def lerp(a, b, t): return a+(b-a)*t
def soft(H, n=2, wrap=False):
    """Average with the neighbors, n times."""
    for _ in range(n): Q = np.pad(H, ((1, 1), (0, 0)), 'edge'); H = (Q[:-2]+2*H+Q[2:])/4; Q = np.pad(H, ((0, 0), (1, 1)), 'wrap' if wrap else 'edge'); H = (Q[:, :-2]+2*H+Q[:, 2:])/4
    return H
def normals(G, wrap=False):
    Q = np.pad(G, ((1, 1), (0, 0), (0, 0)), 'edge'); dv = Q[2:]-Q[:-2]; Q = np.pad(G, ((0, 0), (1, 1), (0, 0)), 'wrap' if wrap else 'edge'); du = Q[:, 2:]-Q[:, :-2]; n = np.cross(du, dv); return n/np.maximum(np.linalg.norm(n, axis=2), 1e-9)[..., None]
def mesh(G, N, th, wrap, name):
    """Grid to points and faces. Free edges fold back by th, which gives the plate its thickness."""
    m, n = G.shape[:2]; f = lambda i, j: i*n+j % n; F = [(f(i, j), f(i, j+1), f(i+1, j+1), f(i+1, j)) for i in range(m-1) for j in range(n if wrap else n-1)]; V = [G.reshape(-1, 3)]
    if th:
        ring = [(0, j) for j in range(n)]+([] if wrap else [(i, n-1) for i in range(1, m)]+[(m-1, j) for j in range(n-2, -1, -1)]+[(i, 0) for i in range(m-2, 0, -1)]); b = m*n; V.append(A([G[i, j]-N[i, j]*th for i, j in ring])); k = len(ring); F += [(f(*ring[(q+1) % k]), f(*ring[q]), b+q, b+(q+1) % k) for q in range(k)]
        if wrap: b2 = b+k; V.append(G[-1]-N[-1]*th); F += [(f(m-1, j), f(m-1, j+1), b2+(j+1) % n, b2+j) for j in range(n)]; ring += [(m-1, j) for j in range(n)]
        return np.vstack(V), F, A([i*n+j for i, j in ring])
    return V[0], F, A([], int)
def panel(f, bone, G, light, steel, gold, b=.0085, wrap=False, th=.005, edges='tblr', extra=None, step=.0016, rough=(.34, .28), metal=1.0, away=None, glow=0, eng=True, shade=.30, trim=1.0):
    """One plate. G is its surface (rows, columns, xyz); light is how many rows and columns the headset draws. extra(u, v, x, y, d) may add gold, cuts and height."""
    m, n = G.shape[:2]; N = normals(G, wrap)
    if away is not None and ((G-A(away))*N).sum() < 0: G = G[:, ::-1]; N = normals(G, wrap)
    du = np.linalg.norm(np.diff(G, axis=1, append=G[:, :1] if wrap else G[:, -1:]), axis=2); x = np.cumsum(du, 1)-du; X = x[:, -1:]+(du[:, -1:] if wrap else 0); dv = np.linalg.norm(np.diff(G, axis=0, prepend=G[:1]), axis=2); y = np.cumsum(dv, 0); Y = y[-1:]; far = np.full((m, n), 9.0)
    dt, db, dl, dr = y if 't' in edges else far, Y-y if 'b' in edges else far, x if 'l' in edges and not wrap else far, X-x if 'r' in edges and not wrap else far; d = np.minimum(np.minimum(dt, db), np.minimum(dl, dr)); s = np.where(np.minimum(dt, db) < np.minimum(dl, dr), x, y); U, W = np.meshgrid(np.linspace(0, 1, n), np.linspace(0, 1, m))
    g = (d < b).astype(float); h = .0026*st(0, .0014, d)*st(b, b-.0016, d)-.0010*np.exp(-((d-b-.0012)/.0011)**2)+step*st(b+.0075, b+.0095, d); line = np.zeros((m, n))
    if eng: z = np.abs(((s/.013) % 1)-.5)*2; line = g*np.exp(-((z-(d/b*1.5-.25))/.13)**2)*(d > b*.16)*(d < b*.84)
    cut = np.zeros((m, n))
    if extra:
        q = extra(U, W, x-X/2, y, d); g = np.maximum(g, q.get('gold', 0)); h = h+q.get('h', 0); cut = np.maximum(cut, q.get('cut', 0)); line = np.maximum(line, q.get('line', 0))
    h = h-.0007*line-.0030*cut; k = h-soft(h, 6, wrap); lit = np.clip(k*900, 0, 1); dark = np.clip(-k*700, 0, 1); P3 = G.reshape(-1, 3); big = nz(P3/.05+3, 1, 3).reshape(m, n); fine = nz(P3/.011, 1, 3).reshape(m, n); fall = 1+shade*(.5-W)          # painted light: brighter toward the top of every plate
    c = A(steel)*((1+.22*big+.05*fine)*fall)[..., None]; cg = A(gold)*((1+.30*big+.10*fine)*fall)[..., None]; c = c*(1-g[..., None])+cg*g[..., None]; c = c*(1+.75*lit[..., None])+.05*lit[..., None]; c = c*(1-.72*dark[..., None])*(1-.62*line[..., None]); c = c*(1-.93*cut[..., None])
    dirt = np.clip(st(-.25, 1.0, big+.5*nz(P3/.022+9, 1, 4).reshape(m, n))+.8*st(.022, 0, d-b)*(d > b), 0, 1); Q = P3@A(((.8, .1, .6), (-.5, .3, .8), (.2, 1, .1))); scr = np.maximum(st(.40, .52, nz(Q*A((260, 18, 60)), 1, 1)), st(.42, .54, nz(Q*A((22, 60, 280))+5, 1, 1))).reshape(m, n)*(1-cut)*(metal > .5); c = c*(1-.55*dirt[..., None]*A((.86, .95, 1.08)))+.10*scr[..., None]*c.max(2, keepdims=True)*3
    r = rough[0]*(1-g)+rough[1]*g+.10*big+.24*dirt-.05*scr+.30*dark+.3*line+.5*cut; H = G+N*h[..., None]; V, F, rim = mesh(H, N, th, wrap, 'hi'); full = lambda a: np.concatenate([a.reshape(m*n, -1), a.reshape(m*n, -1)[rim]*(.45 if a.ndim == 3 else 1)]) if len(rim) else a.reshape(m*n, -1)
    me = bpy.data.meshes.new('plate'); me.from_pydata(V.tolist(), [], F); me.update(); C_ = np.clip(full(c), .003, .95); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[C_, np.full(len(V), glow)].astype('f').ravel()); a = me.color_attributes.new('Mat', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[np.clip(full(r), .08, 1), full(np.maximum(g*trim, metal)*(1-cut)), np.zeros(len(V)), np.ones(len(V))].astype('f').ravel()); me.materials.append(surface('Painted')); hi = link(bpy.data.objects.new('plate', me))
    i = np.unique(np.linspace(0, m-1, light[0]).round().astype(int)); j = np.linspace(0, n-(n/light[1] if wrap else 1), light[1]).round().astype(int); g0 = G[i][:, j]; v, F2, _ = mesh(g0, N[i][:, j], th, wrap, 'lo'); lo = solid(make('lo', v, F2, 'Painted', (1, 1, 1), glow), ('TRIANGULATE', {})); f.zoom[len(f.parts)] = (1.15, False); f.add(hi, None, bone, lo=lo); return G, N
def light_strip(f, bone, G, N, sel, col, lift=.0012, light=(2, 12)):
    """A slit of magic lying in a cut: sel(u) gives its lower and upper row at each column, from 0 to 1."""
    m, n = G.shape[:2]; j = np.linspace(0, n-1, 90); rows = []
    for t in np.linspace(0, 1, 9): row = []; [row.append((a := sel(q/(n-1)))[0]+(a[1]-a[0])*t) for q in j]; r = A(row)*(m-1); i0 = np.clip(r.astype(int), 0, m-2); fr = (r-i0)[:, None]; jj = j.astype(int); rows.append(G[i0, jj]*(1-fr)+G[i0+1, jj]*fr+N[i0, jj]*lift)
    R_ = A(rows); t = np.abs(np.linspace(-1, 1, 9))[:, None]*np.ones((1, 90)); c = A(col)*(1-.35*t)[..., None]+A((1, .9, 1))*(.30*(1-t)**2)[..., None]; me = make('slit', R_.reshape(-1, 3), [(a*90+q, a*90+q+1, a*90+91+q, a*90+90+q) for a in range(8) for q in range(89)], 'Hair', (1, 1, 1), 1); me.data.color_attributes['Col'].data.foreach_set('color', np.c_[c.reshape(-1, 3), np.ones(810)].astype('f').ravel())
    q = np.linspace(0, 89, light[1]).round().astype(int); L = R_[[0, 8]][:, q]; k = len(q); f.add(me, None, bone, lo=solid(make('slitlo', L.reshape(-1, 3), [(a, a+1, a+k+1, a+k) for a in range(k-1)], 'Hair', (1, 1, 1), 1), ('TRIANGULATE', {})))
# ---------------------------------------------------------------- finding the body underneath
class Fit:
    def __init__(self, f, faces_): self.f = f; self.t = BVHTree.FromPolygons([tuple(q) for q in f.v], [tuple(int(i) for i in q) for q in faces_])
    def limb(self, a, b, back, t0, t1, a0, a1, off, m=150, n=150, most=.12, top=None, bottom=None, flare=None):
        """Grid wrapped round a limb from t0 to t1, a0 to a1 degrees (0 = front). top and bottom bend its ends; flare adds to the radius."""
        a, b = V3(a), V3(b); z = (b-a).normalized(); y = V3(back); y = (y-z*y.dot(z)).normalized(); x = y.cross(z); L = (b-a).length; an = np.radians(np.linspace(a0, a1, n)); R_ = np.zeros((24, 48)); T_ = np.linspace(min(t0, t1)-.12, max(t0, t1)+.12, 24); W_ = np.linspace(-math.pi, math.pi, 48, endpoint=False)
        for i, t in enumerate(T_):
            for j, w in enumerate(W_): d = x*math.sin(w)-y*math.cos(w); h = self.t.ray_cast(a+z*(L*t), d, most); R_[i, j] = h[3] if h[0] else np.nan
        R_ = np.where(np.isnan(R_), np.nanmedian(R_), R_); R_ = np.maximum(soft(R_, 6, True), R_*.0)
        U = np.linspace(0, 1, n); tp = A([top(u) if top else 0 for u in U]); bt = A([bottom(u) if bottom else 0 for u in U]); v = np.linspace(0, 1, m)[:, None]; T = (t0+tp)*(1-v)+(t1+bt)*v; w = ((an+math.pi) % TAU)/TAU*48; j0 = w.astype(int) % 48; fw = w-np.floor(w); ti = np.clip((T-T_[0])/(T_[1]-T_[0]), 0, 22.999); i0 = ti.astype(int); fi = ti-i0; r = lambda i, j: R_[i, j % 48]
        q = (r(i0, j0[None])*(1-fi)+r(i0+1, j0[None])*fi)*(1-fw)+(r(i0, j0[None]+1)*(1-fi)+r(i0+1, j0[None]+1)*fi)*fw+off
        if flare: q = q+flare(v, U[None])
        D = A(x)[None]*np.sin(an)[:, None]-A(y)[None]*np.cos(an)[:, None]; return A(a)+A(z)*(L*T)[..., None]+D[None]*q[..., None]
def cap(center, out, up, r, a0, a1, e0, e1, m=130, n=170, sq=(1, 1, 1), top=None, crease=0):
    """Part of a rounded dome: out is where it points, a its spread from side to side, e from its rim up over the top, in degrees."""
    z = V3(out).normalized(); y = V3(up); y = (y-z*y.dot(z)).normalized(); x = y.cross(z); a = np.radians(np.linspace(a0, a1, n))[None]; u = np.linspace(0, 1, n)[None]; e = np.radians(lerp(e0, e1, np.linspace(0, 1, m)[:, None])+(top(u, np.linspace(0, 1, m)[:, None]) if top else 0)); R_ = A((x, y, z)).T; P = np.stack(np.broadcast_arrays(np.sin(a)*np.cos(e)*sq[0], np.sin(e)*sq[1], np.cos(a)*np.cos(e)*sq[2]), 2)*r; P = P*(1+crease/r*np.maximum(0, 1-np.abs(np.broadcast_to(u, P.shape[:2])-.5)*4)[..., None]); return A(center)+P @ R_.T
def cloth(f, bone, P, light, field, rim, gold, w=.030, motif=None, tongues=0, lining=None, glow=0):
    """Hanging cloth: P(u, t) gives its points, t runs down. A colored border, a gold line, a cut hem, and a woven motif."""
    n, m = 200, 260; U, T = np.meshgrid(np.linspace(0, 1, n), np.linspace(0, 1, m)); tz = lambda u: 1-.085*np.abs(np.abs(((u*tongues) % 1)-.5)*2)**.8 if tongues else 1+0*u; G = P(U, T*tz(U)); c0 = G.mean((0, 1)) if 'Arm' in str(bone) else G*A((0, 0, 1))+A((0, -.02, 0)); G = G[:, ::-1] if ((G-c0)*normals(G)).sum() < 0 else G; du = np.linalg.norm(np.diff(G, axis=1, append=G[:, -1:]), axis=2); x = np.cumsum(du, 1)-du; X = x[:, -1:]; dv = np.linalg.norm(np.diff(G, axis=0, prepend=G[:1]), axis=2); y = np.cumsum(dv, 0); Y = y[-1:]; d = np.minimum(np.minimum(x, X-x), Y-y); N = normals(G); P3 = G.reshape(-1, 3); big = nz(P3/.09, 1, 3).reshape(m, n); thread = nz(P3/.0035, 1, 2).reshape(m, n)
    e = st(w, w-.0015, d); g = np.exp(-((d-w)/.0026)**4)+np.exp(-((d-.004)/.003)**4)+np.exp(-((d-w-.010)/.0012)**4); q = np.clip(motif(U, T, x-X/2, y), 0, 1) if motif else 0; g = np.clip(np.maximum(g, q), 0, 1); fold = np.clip(.5+soft((G*N).sum(2)-soft((G*N).sum(2), 60), 2)*55, .25, 1.35)
    c = A(field)*(1-e[..., None])+A(rim)*e[..., None]; c = c*(1-g[..., None])+A(gold)*g[..., None]; c = c*((1.10-.45*T)*(1+.25*big+.10*thread)*fold)[..., None]; H = G+N*(.0011*g+.0002*thread)[..., None]; V, F, _ = mesh(H, N, 0, False, 'c'); me = bpy.data.meshes.new('cloth'); me.from_pydata(V.tolist(), [], F); me.update(); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[np.clip(c.reshape(-1, 3), .003, .9), np.zeros(m*n)].astype('f').ravel()); a = me.color_attributes.new('Mat', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[np.full(m*n, .95), np.zeros((m*n, 2)), np.ones(m*n)].astype('f').ravel()); me.materials.append(surface('Painted')); hi = link(bpy.data.objects.new('cloth', me))
    j = np.linspace(0, n-1, light[1]).round().astype(int); i = np.linspace(0, m-1, light[0]).round().astype(int); v, F2, _ = mesh(G[i][:, j], N[i][:, j], 0, False, 'l'); f.add(hi, None, bone, lo=solid(make('clothlo', v, F2, 'Painted', (1, 1, 1)), ('TRIANGULATE', {})))
def claws(x, y, cx, cy, L, w, lean=.34, gap=.030):
    """Our mark: three claw cuts. Returns how far inside a cut each point is, 0 to 1."""
    out = np.zeros_like(x+y)
    for k, s in ((-1, .74), (0, 1), (1, .74)): t = (y-cy)/(L*s); out = np.maximum(out, st(0, .25, 1-np.abs(x-cx-k*gap+t*L*s*lean)/(w*np.sqrt(np.maximum(1e-4, 1-t*t))))*(np.abs(t) < 1))
    return out
# ---------------------------------------------------------------- whole suits
def scale(a, b, up, ra, rb, ang=82, point=.2, sq=.92):
    """One small pointed plate curved over the line a to b, for fingers and wrists."""
    a, b = V3(a), V3(b); L = (b-a).length; d = (b-a)/L; o = V3(up); o = (o-d*o.dot(d)).normalized(); x = d.cross(o); w = np.radians(np.linspace(-ang, ang, 70))[None]; v = np.linspace(0, 1, 50)[:, None]; r = ra+(rb-ra)*v**1.6; t = v*(1-point)+point*v*np.maximum(0, 1-np.abs(w)/math.radians(ang)*1.3); return A(a)+(np.sin(w)*r)[..., None]*A(x)+(np.cos(w)*r*sq)[..., None]*A(o)+np.broadcast_to(t*L, (50, 70))[..., None]*A(d)
def shoulder(f, sh, n, q, steel, gold, big=1.0, panel=panel, k=1.0, fit=None):
    """A low cap over the joint and three pointed bands down the arm, each flaring out over the next."""
    sh = V3(sh); el = V3(f.p['el'+n[0]]); d = (el-sh).normalized(); z = V3((q, -.06, .30)).normalized()
    for t, r in ((.104, .063), (.066, .070), (.028, .077)):
        c = sh+d*(t*k*big+.012*k); x = V3((0, -1, 0)); o_ = (V3((q, 0, 0))-d*d.dot(V3((q, 0, 0)))).normalized(); a = np.radians(np.linspace(-98, 98, 190))[None]; v = np.linspace(0, 1, 90)[:, None]; u = np.abs(a)/math.radians(98); R_ = r*big*k*(1+.20*v**2.2); L = (.056*v+.022*np.maximum(0, 1-u*1.5)*v+.010*(1-v)*u)*k*big
        G = A(c)+(np.sin(a)*R_*1.06)[..., None]*A(x)+(np.cos(a)*R_)[..., None]*A(o_)+np.broadcast_to(L, (90, 190))[..., None]*A(d); panel(f, n+'UpperArm', G, (4, 11), steel, gold, .0085*k, edges='blr', th=.005, away=tuple(c))
    top = lambda u, v: -15*np.maximum(0, 1-np.abs(u-.5)*2.6)*(1-v)-8*(1-v); G = cap(sh+V3((q*.002, .002, -.006))*k, z, (0, 0, 1), .094*big*k, -94, 94, -13, 80, 130, 190, (1.02, .74, .98), top, .012*k); c = A(sh); v = np.linspace(0, 1, 130)[:, None, None]; G = c+(G-c)*(1+.13*(1-v)**5)
    mark = lambda u, v, x, y, d: (lambda c: dict(gold=st(.2, .5, c), h=.0022*st(.1, .5, c)))(claws(x, y, 0, .072*k, .036*k, .0060*k, .3, .021*k)); panel(f, n+'UpperArm', G, (7, 15), steel, gold, .0105*k, th=.006, extra=mark)
def suit(f, faces_, steel, gold, magic, leather, big=1.0, under='Vein', glow=.92, metal=1.0, rough=(.34, .28)):
    panel = functools.partial(globals()['panel'], metal=metal, rough=rough); p, F_ = f.p, Fit(f, faces_); sides = (('L', 'Left', 1), ('R', 'Right', -1)); hz = p['hips'].z; CYB = -.012
    f.flesh(['Hips', 'Spine', 'Chest', 'Neck', *[n+q for _, n, _ in sides for q in ('UpperArm', 'UpperLeg', 'LowerArm', 'LowerLeg')]], 1500, under, magic if under == 'Vein' else leather, -.002 if under == 'Vein' else .001, 4, [(V3((0, 0, .10)), V3((0, 0, 1))), (V3((0, 0, 1.50)), V3((0, 0, -1)))], glow)
    # breastplate and backplate, cut to a point at the waist, with the claw mark burning through
    top, bot = V3((0, CYB, 1.455)), V3((0, CYB, 1.055)); point = lambda u: .17*(1-abs(u-.5)*2)**1.4-.10; neck = lambda u: .13*math.exp(-((u-.5)/.20)**2); keel = lambda v, u: .016*np.maximum(0, 1-np.abs(u-.5)/.22)*st(0, .4, v)-.010*np.exp(-((v-.42)/.20)**2)-.012*st(.55, 1, v)
    def mark(u, v, x, y, d): c = claws(x, y, .006, .175, .092, .0085); rim = claws(x, y, .006, .175, .105, .0165)*(1-c); rib = sum(np.exp(-((y-.262-.024*k-.42*np.abs(x))/.0036)**4) for k in (0, 1))*(np.abs(x) < .135); wing = np.maximum(np.clip(rib, 0, 1), np.exp(-((y-.040-.34*np.abs(x))/.0045)**4)*(np.abs(x) > .030)*(d > .015)); return dict(gold=np.maximum(st(.15, .4, rim), wing), h=.0022*st(.1, .5, rim)+.0018*wing, cut=st(.1, .5, c))
    G, N = panel(f, 'Chest', F_.limb(top, bot, (0, 1, 0), .02, .93, -88, 88, .020, 330, 330, .20, neck, point, keel), (12, 15), steel, gold, .0150, extra=mark, th=.007, step=.0026)
    X_ = A(range(3)); mid = G.shape[1]//2
    for k, s_ in ((-1, .74), (0, 1), (1, .74)):
        q = np.linspace(-.97, .97, 14); rows = [[], []]; yy = np.cumsum(np.linalg.norm(np.diff(G[:, mid], axis=0, prepend=G[:1, mid]), axis=1)); xx = np.cumsum(np.linalg.norm(np.diff(G, axis=1, prepend=G[:, :1]), axis=2), 1); xx = xx-xx[:, -1:]/2
        for t in q:
            i = int(np.abs(yy-(.175+t*.092*s_)).argmin())
            for w, side in ((-1, 0), (1, 1)): j = int(np.abs(xx[i]-(.006+k*.030-t*.092*s_*.34+w*.0076*math.sqrt(1-t*t))).argmin()); rows[side].append(G[i, j]+N[i, j]*.0006)
        Lr = A(rows); V_ = Lr.reshape(-1, 3); Fq = [(a, a+1, a+15, a+14) for a in range(13)]; o = make('claw', V_, Fq, 'Hair', magic, .72); outward_to(o, (0, 0, 1.25)); f.add(o, None, 'Chest', lo=solid(copy(o), ('TRIANGULATE', {})))
    spine = lambda u, v, x, y, d: dict(gold=np.exp(-(x/.010)**4)*(d > .012), h=.003*np.exp(-(x/.010)**4))
    panel(f, 'Chest', F_.limb(top, bot, (0, 1, 0), .04, .90, 97, 263, .020, 260, 260, .20, None, lambda u: .10*(1-abs(u-.5)*2)-.05), (8, 11), steel, gold, .0130, extra=spine, th=.007)
    panel(f, 'Neck', F_.limb((0, -.004, 1.52), (0, CYB, 1.42), (0, 1, 0), .12, .92, -180, 180, .016, 60, 260, .12, flare=lambda v, u: .020*st(.5, 1, v)), (3, 16), steel, gold, .006, wrap=True, th=.004, away=(0, 0, 1.47))
    for i in range(2): panel(f, 'Spine', F_.limb((0, CYB, 1.13), (0, CYB, .93), (0, 1, 0), .02+.30*i, .40+.30*i, -66+6*i, 66-6*i, .015-.004*i, 90, 260, .20, bottom=lambda u: .20*(1-abs(u-.5)*2)-.05, top=lambda u: .16*(1-abs(u-.5)*2)), (3, 9), steel, gold, .0085, th=.004, edges='blr')
    # belt
    H = F_.limb((0, CYB, hz+.10), (0, CYB, hz-.06), (0, 1, 0), .30, .66, -180, 180, .020, 60, 420, .24); panel(f, 'Hips', H, (3, 20), leather, gold, .0042, wrap=True, rough=(.62, .3), metal=0, away=(0, 0, hz), eng=False)
    fy = float(H[30, :, 1].min()); f.kit('Hips', lambda k: (k.loft('Metal', [[(x*q, fy-dy, hz+.022+z*q) for x, z in ((-.040, 0), (-.014, -.032), (.014, -.032), (.040, 0), (.014, .032), (-.014, .032))] for q, dy in ((1.06, -.004), (1.06, .006), (.92, .011), (.74, .007))], col=gold), k.loft('Crystal', [[(x*q, fy-dy, hz+.022+z*q) for x, z in ((-.016, 0), (0, -.018), (.016, 0), (0, .018))] for q, dy in ((1, .007), (.55, .014), (.05, .016))], col=magic, mask=.9)), 0, {'Metal': 'Brass'})
    for s, n, q in sides:
        J = lambda a: p[a+s]; side = V3((-q, .15, 0))
        shoulder(f, J('sh'), n, q, steel, gold, big, panel)
        fin = lambda u, v, x, y, d: dict(gold=np.exp(-(x/.0055)**4)*(d > .010), h=.0030*np.exp(-(x/.0055)**4))
        panel(f, n+'UpperArm', F_.limb(J('sh'), J('el'), side, .46, .88, -100, 100, .010, 110, 150, .10, bottom=lambda u: .10*(1-abs(u-.5)*2)-.03), (4, 8), steel, gold, .0095, extra=fin)
        d = (J('wr')-J('el')).normalized(); el_ = V3(J('el')); back = V3((q*.25, 1, .05)); panel(f, n+'LowerArm', cap(el_+V3((0, .004, 0)), back, -d, .054, -86, 86, -58, 58, 90, 110, (1, 1.25, 1.08)), (5, 7), steel, gold, .0075)
        panel(f, n+'LowerArm', F_.limb(J('el'), J('wr'), side, .20, .92, -118, 118, .011, 170, 170, .09, top=lambda u: -.20*(1-abs(u-.5)*2)**2+.03, flare=lambda v, u: .010*st(.35, 0, v)+.006*st(.8, 1, v)), (6, 9), steel, gold, .0115, extra=fin)
        f.shell(n+'Hand', [n+'Hand'], [], .003, 1, 'Leather', tuple(k*.6 for k in leather), 420, None, grow=2); hd = (J('ha')-J('wr')).normalized(); panel(f, n+'Hand', F_.limb(V3(J('wr'))-hd*.02, V3(J('ha')), side, .20, .98, -62, 62, .012, 80, 100, .07, bottom=lambda u: .12*(1-abs(u-.5)*2)), (4, 6), steel, gold, .006)
        c_ = f.g[s].translation; ax_ = f.g[s].col[2].xyz.normalized(); wr = V3(J('wr')); n_ = c_-(wr+hd*(c_-wr).dot(hd)); n_ = (n_-ax_*n_.dot(ax_)).normalized(); hd_ = (hd-ax_*hd.dot(ax_)).normalized()
        for i in range(4):
            at = lambda w, r: c_+ax_*((1.5-i)*.0182)+(-n_*math.cos(w)+hd_*math.sin(w))*r
            for w0, w1 in ((.15, 1.12), (.98, 1.95)): panel(f, n+'Hand', scale(at(w0, .0320), at(w1, .0320), at((w0+w1)/2, 1)-c_, .0105, .0122), (3, 5), steel, gold, .0024, edges='b', th=.0015, step=.0003, eng=False)
        # legs
        fr = V3((-q*.10, 1, 0)); panel(f, n+'UpperLeg', F_.limb(J('hi'), J('kn'), fr, .34, .86, -112, 112, .013, 190, 200, .14, bottom=lambda u: -.05*(1-abs(u-.5)*2)), (5, 10), steel, gold, .0115, extra=fin)
        panel(f, n+'LowerLeg', cap(V3(J('kn'))+V3((0, -.004, .006)), (q*.06, -1, .02), (0, 0, 1), .068, -92, 92, -62, 74, 130, 140, (.98, 1.34, 1.02), lambda u, v: 14*(1-np.abs(u-.5)*2)*(2*v-1)), (6, 8), steel, gold, .0135, extra=lambda u, v, x, y, d: dict(gold=np.exp(-((np.abs(x)+np.abs(y-.075)*.55-.020)/.0030)**4), h=.0022*np.exp(-((np.abs(x)+np.abs(y-.075)*.55-.020)/.0030)**4)))
        panel(f, n+'LowerLeg', F_.limb(J('kn'), J('an'), fr, .20, .97, -128, 128, .012, 220, 200, .11, top=lambda u: -.09*(1-abs(u-.5)*2)**2+.02, bottom=lambda u: .06*abs(u-.5)*2-.05, flare=lambda v, u: .010*np.exp(-((u-.5)/.07)**2)), (7, 11), steel, gold, .0125, extra=fin)
def heroic(f, leg=1.09, head=.93):
    """Longer legs and a smaller head than a real person, the way heroes are drawn. Runs once everything is on."""
    hip = f.p['hips'].z; up = hip*(leg-1); neck = V3((0, -.02, 1.47))
    def move(P, bone):
        P = np.array(P, float); z = P[:, 2]; arm = np.full(len(P), any(q in bone for q in ('Arm', 'Hand'))) if isinstance(bone, str) else (np.abs(P[:, 0]) > .23) & (z > .6); low = np.where((z < hip) & ~arm, z*leg, z+up)
        if bone == 'Head': P = A(neck)+(P-A(neck))*head; low = P[:, 2]+up
        if not isinstance(bone, str) or bone in ('Spine', 'Chest', 'Hips', 'body'): P[:, 0] *= 1-.085*np.exp(-((P[:, 2]-1.055)/.085)**2)*~arm
        P[:, 2] = low; return P
    for lo, his, bone in f.parts:
        for o in {lo, *his}:
            me = o.data; me.transform(o.matrix_world); o.matrix_world = Matrix(); X = np.empty(len(me.vertices)*3, 'f'); me.vertices.foreach_get('co', X); me.vertices.foreach_set('co', move(X.reshape(-1, 3), bone).astype('f').ravel()); me.update()
    f.b.update({n: (*(V3(move([tuple(q)], n if 'Arm' in n or 'Hand' in n else 'body')[0]) for q in v[:2]), v[2]) for n, v in f.b.items()})
def outward_to(o, c):
    no = A([p.normal for p in o.data.polygons]); ce = A([p.center for p in o.data.polygons])-A(c)
    if (no*ce).sum() < 0: o.data.flip_normals()
def helm(f, steel, gold, magic, style='claw', size=1.0):
    """A closed steel helmet. claw: the knight's, with three swept blades. plain: the haunted armor's, plain and old, one level sight. No slanted eyes, teeth or horns: they read as a cartoon face."""
    e0, lift, start, thin = dict(claw=(1.586, .030, .055, .0062), plain=(1.592, .004, .10, .0040))[style]; beak, drop = dict(claw=(.036, .016), plain=(.022, .010))[style]; mid = A((0, -.040, 1.58)); fit = lambda P: mid+(A(P)-mid)*size*A((1.05, 1.02, .81))          # a head is about 1.3 times as tall as it is wide
    prof = curve([(1.440, .054, .096, .062), (1.462, .062, .104, .072), (1.500, .075, .106, .088), (1.540, .083, .102, .100), (1.585, .086, .098, .110), (1.630, .082, .088, .112), (1.672, .070, .072, .104), (1.708, .050, .050, .086), (1.734, .024, .024, .052), (1.742, .002, .002, .004)], 26); CY = -.040; n = 420; a = np.linspace(-math.pi, math.pi, n, endpoint=False); rows = []
    for z, w, fr, bk in prof:
        s = np.sin(a); c = np.cos(a); q = np.where(c > 0, fr, bk); jaw = st(1.56, 1.45, z); keel = beak*np.maximum(0, 1-np.abs(a)/.95)*st(1.74, 1.62, z)*(.55+.45*jaw)+.012*np.maximum(0, 1-(math.pi-np.abs(a))/.5)*st(1.50, 1.56, z)*st(1.74, 1.66, z); rows.append(np.c_[s*w*(1-.10*jaw*np.maximum(c, 0)), CY-c*(q+keel)+0*a, z+0*a-drop*np.exp(-(a/.55)**2)*st(1.50, 1.448, z)])
    G = A(rows)[::-1]
    zz = G[..., 2]; aa = np.broadcast_to(a, zz.shape); eye = e0+lift*(np.abs(aa)/.9)**1.3
    def face(u, v, x, y, d):
        A_ = np.abs(aa); gate = st(1.02, .96, A_); slit = np.exp(-((zz-eye)/thin)**6)*gate*st(start-.025, start+.015, A_); lip = np.exp(-((np.abs(zz-eye)-.0115)/.0034)**4)*st(1.12, 1.06, A_); end = np.exp(-((A_-1.08)/.030)**4)*(np.abs(zz-eye) < .014); ridge = np.maximum(np.exp(-(A_/.045)**4)*(zz > eye+.010), np.exp(-((math.pi-A_)/.055)**4)*(zz > 1.505)); nape = np.exp(-((zz-1.505-.050*st(2.2, 1.5, A_)*1.6)/.0036)**4)*(A_ > 1.50); cheek = np.exp(-((A_-(.30+4.6*np.maximum(0, eye-zz-.018)))/.032)**4)*(zz < eye-.018)*(zz > 1.478); brow = np.exp(-((zz-eye-.040-.030*st(.2, 1.6, A_))/.0036)**4)*(A_ > .10)
        holes = sum(np.exp(-(((A_-.17-.075*i)*.105)**2+(zz-1.516-.0085*i+.013*j)**2)/.0024**2) for i in range(4) for j in range(3)); g = np.clip(lip+end+ridge+cheek+brow+nape, 0, 1) if style == 'claw' else np.clip(lip*.9+ridge*(zz > 1.63), 0, 1); return dict(gold=g, h=.0028*g-.004*np.clip(holes, 0, 1), cut=np.clip(slit+st(.3, .7, holes), 0, 1), line=np.exp(-((zz-eye-.056-.030*st(.2, 1.6, A_))/.0010)**2)*.8*(A_ > .12)*(style == 'claw'))
    panel(f, 'Head', fit(G), (22, 26), steel, gold, .0085, wrap=True, th=.005, edges='b', extra=face, away=(0, CY, 1.57)); N = normals(G, True)
    for q in (-1, 1):
        A2 = np.linspace(start, 1.0, 40); R_ = []
        for o_ in (-.84*thin, .84*thin):
            row = []
            for t in A2: j = int(np.abs(a-q*t).argmin()); z = e0+lift*(t/.9)**1.3+o_*(1 if t < .9 else (1.0-t)/.1); ii = float(np.interp(-z, -G[:, j, 2], np.arange(len(G)))); i = min(int(ii), len(G)-2); pt = G[i, j]*(1-ii+i)+G[i+1, j]*(ii-i); row.append(pt+N[i, j]*(np.sign((N[i, j]*(pt-A((0, CY, 1.57)))).sum())*.0010))
            R_.append(row)
        L = fit(A(R_)); o = make('eye', L.reshape(-1, 3), [(i, i+1, i+41, i+40) for i in range(39)], 'Hair', magic, .80); outward_to(o, (0, CY, 1.57)); i8 = np.linspace(0, 39, 8).round().astype(int); f.add(o, None, 'Head', lo=(lambda l: (outward_to(l, (0, CY, 1.57)), solid(l, ('TRIANGULATE', {})))[1])(make('eyelo', L[:, i8].reshape(-1, 3), [(i, i+1, i+9, i+8) for i in range(7)], 'Hair', magic, .80)))
    # the three blades
    for x0, lean, ln, hgt, rise, z0, y1 in ((0, 0, .30, .088, .115, 1.700, -.085), (.060, .55, .25, .062, .085, 1.655, -.060), (-.060, -.55, .25, .062, .085, 1.655, -.060)) if style == 'claw' else ():
        def side(sg, m=70, k=170):                          # one face of a blade: rooted in the brow, curving back to a point
            t = np.linspace(0, 1, k)[None]; v = np.linspace(0, 1, m)[:, None]; tall = hgt*np.sin(np.minimum(1, t**.62)*math.pi*.5)*(1-t**2.6)**.8; low = z0+rise*t**2.0-.022*np.sin(t*math.pi)-.014; z = low+tall*v; y = y1+ln*t-.030*v*(1-t); dx = np.sign(x0)*(.014*np.sin(t*math.pi*.8)+.022*t)+math.sin(lean)*tall*v*.75; thick = (.0075*(1-v)**.7+.0010)*st(0, .06, t)*(1-.8*t)+.0008; return np.stack(np.broadcast_arrays(x0+dx+sg*thick, y, z), 2)
        for sg in (-1, 1): panel(f, 'Head', fit(side(sg)), (4, 10), steel, gold, .0100 if not x0 else .0080, th=0, edges='blr', away=(x0+(-sg)*.25, CY+.08, z0+.05), shade=-.35)
def horn(f, bone, pts, r, steel, gold, light=(9, 7)):
    C_ = curve(pts, 24); T_ = np.gradient(C_, axis=0); T_ /= np.linalg.norm(T_, axis=1)[:, None]; x = np.cross(T_, (0, 1, .2)); x /= np.linalg.norm(x, axis=1)[:, None]; y = np.cross(T_, x); t = np.linspace(0, 1, len(C_)); a = np.linspace(0, TAU, 90, endpoint=False); w = r*(1-t)**.75+.0008; G = C_[:, None]+(x[:, None]*np.cos(a)[None, :, None]+y[:, None]*np.sin(a)[None, :, None])*(w[:, None]*(1+.05*np.cos(4*a[None]+9*t[:, None])))[..., None]
    band = lambda u, v, x, y, d: (lambda g: dict(gold=g, h=.0022*g-.0012*np.abs(np.sin(v*46))*(v > .30)*(1-v)))(np.exp(-((v-.26)/.022)**4)+np.exp(-((v-.86)/.16)**8))
    panel(f, bone, G, light, steel, gold, .012, wrap=True, th=0, edges='t', extra=band, away=tuple(C_.mean(0)), step=0)
def cape(f, field, rim, gold, wide=1.0, long=1.17, tongues=10, light=(11, 21), k=1.0, at=(0, 0, 0), mark=True):
    """A cloak hung from the shoulders with the claw mark across it."""
    def P(u, t): a = (u-.5)*2; w = (.33+.30*t**.8)*wide; fold = .020*np.sin(u*TAU*4+.6+1.2*t)*(.25+.75*t); return np.stack(np.broadcast_arrays(a*w*.5*k+at[0], (.132+.155*t+.030*t*t-.055*a*a*(1-t*.4)+fold)*k+at[1], (1.425-long*t+.012*np.cos(a*3))*k+at[2]), 2)
    cloth(f, 'Chest', P, light, field, rim, gold, .038*k, (lambda u, t, x, y: claws(x, y, 0, .55*k*long/1.17, .25*k*long/1.17, .019*k, .34, .088*k)) if mark else None, tongues)
def skirts(f, sets, gold, y=-.022, k=1.0, r0=(.172, .128)):
    """Panels round the hips: (from, to in degrees, length, clearance, field, rim, tongues, claw mark)."""
    hz = f.p['hips'].z
    for a0, a1, L, r, c, b, tg, mk in sets:
        P = lambda u, t: (lambda a: np.stack(np.broadcast_arrays(np.sin(a)*(r0[0]+r+.066*t)*k, y-np.cos(a)*(r0[1]+r+.052*t)*k+.010*k*np.sin(u*TAU*2+a0*.03+1.2*t)*(.25+.75*t), hz+(.022-L*t)*k), 2))(np.radians(a0+(20*t**1.2 if abs(a0) < 12 else 0)+(a1-a0-(20*t**1.2 if min(abs(a0), abs(a1)) < 12 else 0))*u)); c_ = (a0+a1)/2; cloth(f, 'Hips' if abs(c_) < 20 or abs(c_) > 135 else 'LeftUpperLeg' if c_ > 0 else 'RightUpperLeg', P, (7, 7 if tg != 1 else 5), c, b, gold, .024*k, (lambda u, t, x, y: claws(x, y, 0, .33*k, .105*k, .0085*k, .34, .040*k)) if mk else None, tg)
def hood(f, col, gold, met=0):
    """A deep hood with a drooping peak, and the shoulder cape it is sewn to."""
    ph = np.radians(np.linspace(-138, 138, 260))[None]; t = np.linspace(0, 1, 200)[:, None]; low = st(1.45, 2.35, np.abs(ph)); w = (.112+.012*np.sin(t*math.pi))*np.sqrt(np.maximum(0, 1-t**3.2)); h = (.132+.010*np.sin(t*math.pi))*np.sqrt(np.maximum(0, 1-t**3.2)); y = -.172+.292*t+.070*np.abs(np.sin(ph/2))**1.6*(1-t)+.018*np.cos(ph)*(t < 2)*-(1-t)**3; fold = .0035*np.sin(ph*7+t*9)*np.sin(t*math.pi)
    G = np.stack(np.broadcast_arrays((w+fold)*np.sin(ph)*(1+.10*low), y, 1.592-.072*(1-t)**2.2*np.cos(ph)+(h+fold)*np.cos(ph)*(1+.35*low)-.02*low), 2); panel(f, 'Head', G, (9, 17), col, gold, .0090, edges='t', th=.006, rough=(.95, .9-.6*met), metal=0, trim=met, away=(0, -.03, 1.58), eng=met > 0, step=.0010)
    a = np.linspace(-math.pi, math.pi, 420, endpoint=False)[None]; t = np.linspace(0, 1, 160)[:, None]; pt = .055*np.maximum(0, 1-np.abs(a)/.7)+.045*np.maximum(0, 1-(math.pi-np.abs(a))/.7); f_ = .006*np.sin(a*9+2)*t; G = np.stack(np.broadcast_arrays((.098+.135*t**.85+f_)*np.sin(a), -.018-(.100+.075*t**.85+f_)*np.cos(a), 1.492-.135*t**1.3-pt*t), 2); panel(f, 'Chest', G, (6, 24), col, gold, .011, wrap=True, edges='b', th=.006, rough=(.95, .9-.6*met), metal=0, trim=met, eng=met > 0, away=(0, -.018, 1.36), step=.0010)
def shield(f, M, steel, gold, field, magic):
    bone = 'Shield'; f.b[bone] = (M.translation.copy(), M.translation+V3((0, 0, -.2)), 'LeftLowerArm')          # its own joint, so it can face an attack or be knocked away
    n, m = 240, 320; U, W = np.meshgrid(np.linspace(-1, 1, n), np.linspace(0, 1, m)); half = .205*(1-.05*np.cos(W*3))*np.where(W < .45, 1, np.sqrt(np.maximum(1-((W-.45)/.55)**2.1, 0)))+.004; X = U*half; Z = .300-.70*W+.030*np.abs(U)**2*(1-W)-.022*np.exp(-(U/.25)**2)*0; Y = -.078+.95*X*X+.010*np.abs(U); G = np.stack([X, Y, Z], 2); R_ = A(M.to_3x3()); G = G @ R_.T+A(M.translation)
    def art(u, v, x, y, d): c = claws(X, Z, 0, .010, .165, .0125, -.34, .058); r = claws(X, Z, 0, .010, .182, .0215, -.34, .058)*(1-c); return dict(gold=st(.15, .4, r), h=.0024*st(.1, .5, r), cut=st(.1, .5, c)*.0+0*x)
    panel(f, bone, G, (11, 9), field, gold, .0165, th=.012, extra=art, rough=(.42, .24), metal=.15, step=.004)
