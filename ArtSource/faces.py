"""Realistic faces: the full-detail CC0 base head, reshaped, wrinkled and painted per enemy, with real eyes and separate hairs.
Everything is worked out on the detailed head in its own coordinates (faces -Y, eyes at z 1.574, mouth at z 1.502), then warped to the enemy's body.
characters.py bakes it onto a light head."""
from sculpt import *
EYE, ER = np.array((.0329, -.1219, 1.5737)), .0120
def load(bundle):
    """The head and neck of the base body and the skull, at high detail, as (points, quads)."""
    out = []
    with bpy.data.libraries.load(bundle) as (_, d): d.objects = ['GEO-body_male_realistic', 'Skull - Realistic']
    for o, level, floor in zip(d.objects, (3, 3), (1.40, -9)):
        link(o); o.modifiers[0].levels = level; me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); v = np.empty(len(me.vertices)*3, 'f'); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3) @ np.array(o.matrix_world.to_3x3()).T; q = np.empty(len(me.loops), 'i'); me.loops.foreach_get('vertex_index', q); q = q.reshape(-1, 4)
        q = q[(v[q, 2] > floor).all(1)]; ids, inv = np.unique(q, return_inverse=True); out.append((v[ids].astype(float), inv.reshape(-1, 4))); bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
    return out
# ---------------------------------------------------------------- fields over the points
def st(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
def nz(P, s, o=3): return np.array([noise.fractal(V3(q), 1.0, 2.0, o) for q in P*s])
def normals(P, F): n = np.cross(P[F[:, 2]]-P[F[:, 0]], P[F[:, 3]]-P[F[:, 1]]); out = np.zeros_like(P); [np.add.at(out, F[:, i], n) for i in range(4)]; return out/np.maximum(np.linalg.norm(out, axis=1), 1e-12)[:, None]
def blob(P, c, r):
    """Soft bump on both sides of the face at once; c and r are (x, y, z)."""
    return np.exp(-(((np.abs(P[:, 0])-c[0])/r[0])**2+((P[:, 1]-c[1])/r[1])**2+((P[:, 2]-c[2])/r[2])**2))
def near(X, Z, line):
    """Distance to a line drawn on the front of the face, and how far along it."""
    best = np.full(len(X), 9.0); at_ = np.zeros(len(X)); L = np.array(line, float); n = len(L)-1
    for i in range(n): a, d = L[i], L[i+1]-L[i]; t = np.clip(((X-a[0])*d[0]+(Z-a[1])*d[1])/(d@d), 0, 1); e = np.hypot(X-a[0]-t*d[0], Z-a[1]-t*d[1]); k = e < best; best[k] = e[k]; at_[k] = (i+t[k])/n
    return best, at_
# line (x, z), depth, width, in millimetres; drawn on both sides
WRINKLES = [
    ([(0, 1.6115), (.018, 1.6135), (.036, 1.6110), (.046, 1.6070)], .8, 1.3), ([(0, 1.6225), (.016, 1.6245), (.036, 1.6215), (.049, 1.6160)], .9, 1.4), ([(0, 1.6335), (.020, 1.6350), (.042, 1.6290)], .7, 1.4), ([(.004, 1.6435), (.030, 1.6420)], .4, 1.3),
    ([(.0052, 1.5800), (.0068, 1.5900), (.0058, 1.6010)], 1.2, 1.3), ([(0, 1.5790), (.0075, 1.5765)], .7, 1.0), ([(0, 1.5735), (.0065, 1.5710)], .4, .8),
    ([(.0505, 1.5750), (.0580, 1.5810), (.0650, 1.5880)], .7, .9), ([(.0510, 1.5725), (.0600, 1.5735), (.0680, 1.5755)], .8, .9), ([(.0500, 1.5700), (.0580, 1.5655), (.0650, 1.5610)], .7, .9), ([(.0480, 1.5665), (.0540, 1.5595), (.0590, 1.5510)], .4, .9),
    ([(.0170, 1.5655), (.0240, 1.5610), (.0340, 1.5595), (.0450, 1.5640)], .8, 1.1), ([(.0165, 1.5615), (.0230, 1.5535), (.0340, 1.5500), (.0440, 1.5530)], 1.1, 1.8),
    ([(.0165, 1.5455), (.0240, 1.5370), (.0310, 1.5230), (.0350, 1.5080), (.0345, 1.4960)], 1.7, 2.0), ([(.0300, 1.4990), (.0325, 1.4900), (.0315, 1.4800)], .9, 1.5), ([(0, 1.4860), (.0100, 1.4850), (.0170, 1.4810)], 1.0, 1.8),
    ([(.0190, 1.5830), (.0270, 1.5845), (.0380, 1.5840), (.0475, 1.5780)], .7, .9)]
class Face:
    """One face in progress: P are the points, c the painted color, g the glow."""
    def __init__(self, head, seed, tint):
        self.P0, self.F = head; self.P = self.P0.copy(); self.c = np.tile(np.array(tint, float), (len(self.P), 1)); self.g = np.zeros(len(self.P)); self.r = np.random.default_rng(seed); self.o = self.r.uniform(0, 50, 3); self.hair = []; self.front = st(-.02, -.07, self.P0[:, 1])
    def n(self, s, o=3, stretch=(1, 1, 1)): return nz((self.P0+self.o)*np.array(stretch), s, o)
    def push(self, w, d): self.P += w[:, None]*np.array(d) if len(np.shape(d)) == 1 else w[:, None]*d
    def swell(self, h): self.P += normals(self.P, self.F)*h[:, None]
    def wide(self, w, k): self.P[:, 0] *= 1+w*k
    def tint(self, w, col): w = np.clip(w, 0, 1)[:, None]; self.c = self.c*(1-w)+self.c*np.array(col)*w
    def dye(self, w, col): w = np.clip(w, 0, 1)[:, None]; self.c = self.c*(1-w)+np.array(col)*w
    def wrinkle(self, k=1.0, lines=WRINKLES, dark=.45):
        a, b = self.n(60, 2)*.0011, nz((self.P0+self.o+7), 60, 2)*.0011; X, Z = np.abs(self.P0[:, 0]+a*.6), self.P0[:, 2]+b; h = np.zeros(len(X)); ink = np.zeros(len(X)); vary = .75+.5*self.n(30, 2)
        for ln, d, w in lines: e, t = near(X, Z, ln); w = w*.001; f = d*.001*np.minimum(1, 5*np.minimum(t+.02, 1.02-t) if ln[0][0] > .001 else 5*(1.02-t)); g = np.exp(-(e/w)**2); h += f*(.42*np.exp(-((e-2.1*w)/(1.1*w))**2)-g); ink = np.maximum(ink, g*np.minimum(1, d)*(f > 0))
        self.swell(h*k*self.front*vary); self.tint(ink*dark*self.front, (.42, .27, .24))
    def scar(self, line, w=1.3, side=1):
        e, t = near(self.P0[:, 0]*side+self.n(90, 2)*.0008, self.P0[:, 2], line); w = w*.001*(1.15-np.abs(t-.45)); g = np.exp(-(e/w)**2)*self.front; self.swell(-.0011*g+.0006*np.exp(-((e-2*w)/w)**2)*self.front); self.dye(g*.75, (.62, .36, .30)); self.tint(np.exp(-(e/(3*w))**2)*.35*self.front, (1.1, .72, .66))
    def lips(self):
        x, z = np.abs(self.P0[:, 0]), self.P0[:, 2]; return st(1.12, .86, np.hypot(x/.0285, (z-1.5012)/(.0088*(1-.55*(x/.03)**2)+1e-4)))*(self.P0[:, 1] < -.115)
    def room(self): q = self.P[self.F]; a = np.linalg.norm(np.cross(q[:, 2]-q[:, 0], q[:, 3]-q[:, 1]), axis=1); out = np.zeros(len(self.P)); [np.add.at(out, self.F[:, i], a) for i in range(4)]; return out/out.max()       # skin each point stands for, so hair grows evenly
    def squint(self, k=1.0): self.push(blob(self.P0, (.0335, -.133, 1.5800), (.0155, .012, .0042)), (0, -.0004*k, -.0021*k)); self.push(blob(self.P0, (.0335, -.133, 1.5685), (.0150, .012, .0032)), (0, 0, .0007*k))
    def lids(self): return np.linalg.norm(np.c_[np.abs(self.P[:, 0]), self.P[:, 1:]]-EYE, axis=1)
    def skin(self, blush=1.0, age=1.0):
        """Color that varies the way real skin does: redder where blood is near, sallow on the brow, spots, veins and grime."""
        P = self.P0; a, b = self.n(22, 4), self.n(75, 4); self.tint(.5+.8*a, (1.10, .90, .84)); self.tint(st(.05, .5, b)*.45, (.78, .66, .62)); red = 1.0*blob(P, (0, -.160, 1.540), (.014, .020, .012))+.75*blob(P, (.040, -.125, 1.543), (.018, .03, .015))+.8*blob(P, (.086, -.035, 1.555), (.012, .04, .04))+.4*blob(P, (0, -.14, 1.48), (.016, .03, .010))
        self.tint(np.clip(red*blush*(.75+.6*a), 0, 1)*.75, (1.16, .62, .54)); self.tint(blob(P, (.030, -.13, 1.558), (.014, .03, .0065))*.65*age, (.74, .54, .60)); self.tint(blob(P, (.020, -.13, 1.574), (.006, .03, .010))*.6, (.70, .48, .46)); self.tint(blob(P, (0, -.14, 1.62), (.05, .05, .02))*.35, (1.10, 1.06, .92))
        k = self.r.integers(0, len(P), 170); k = k[(P[k, 1] < -.05) & (P[k, 2] > 1.47)]; pts = P[k]
        for q, s in zip(pts, self.r.uniform(.0007, .0019, len(pts))**1.0): self.tint(np.exp(-(((P-q)**2).sum(1))/s**2)*self.r.uniform(.25, .7)*age, (.52, .36, .30))
        lip = self.lips(); self.dye(lip*.72, self.c.mean(0)*np.array((1.02, .56, .54))); self.swell(lip*(.0005*np.sin(P[:, 0]*2600+4*self.n(60, 2))-.0002)*(np.abs(P[:, 2]-1.5012) > .0008)); self.tint(np.exp(-((P[:, 2]-1.5016)/.0010)**2)*lip, (.25, .13, .12)); d = self.lids(); rim = st(.0142, .0124, d)*(self.P[:, 1] < -.118); up = self.P[:, 2] > EYE[2]+.0005
        self.tint(rim*np.where(up, .85, .55), (.30, .17, .15)); self.dye(rim*np.where(up, 0, .35), (.55, .26, .22)); self.tint(st(.1, .45, self.n(14, 5))*.35*age, (.50, .42, .36))
    def pores(self, k=1.0): self.swell(k*(.00012*self.n(420, 2)+.00022*self.n(150, 3))*self.front); 
    def eyes(self, iris, inner, pupil=11.0, slit=0, glow=0, white=(.44, .385, .34), size=1.0, blood=1.0):
        """Two eyeballs with fibres in the iris, a dark outer ring, veins, and a shadow under the upper lid."""
        out = []
        for lo in (0, 1):
            na, nt = (14, 6) if lo else (180, 110); V, C, F = [], [], []
            for sd in (1, -1):
                b = len(V)
                for j in range(nt+1):
                    th = (math.radians(92)*j/nt) if not lo else math.radians((0, 14, 30, 46, 66, 90, 96)[j]); d_ = math.degrees(th)
                    for i in range(na):
                        a = TAU*i/na; x, z, y = math.sin(th)*math.cos(a), math.sin(th)*math.sin(a), math.cos(th); r = ER*size+(.0005*max(0, 1-(d_/33)**2)); V.append((sd*(EYE[0]+x*r), EYE[1]-y*r, EYE[2]+z*r))
                        f = noise.noise(V3((math.cos(a)*9, math.sin(a)*9, d_*.05+sd))); f2 = noise.noise(V3((math.cos(a)*22, math.sin(a)*22, d_*.12))); pd = pupil if not slit else pupil*(1.9 if abs(math.cos(a)) < 1e-9 else min(1.9, slit/max(abs(math.cos(a)), 1e-3)))
                        t = min(1, max(0, (d_-pd)/(29-pd))); irc = [(q*(1-t)+w*t)*(.85+.9*f+.5*f2) for q, w in zip(inner, iris)]; irc = [q*(1-.75*sm_(24, 30, d_)) for q in irc]
                        v = max(0, 1-abs(noise.noise(V3((x*5+sd*3, z*9, 2)))*9))*sm_(34, 60, d_)*.55*blood; w = [q*(1-.25*sm_(35, 75, d_)*k) for q, k in zip(white, (.3, 1.1, 1.2))]; w = [w[0]*(1-.15*v), w[1]*(1-.6*v), w[2]*(1-.62*v)]
                        s = sm_(28.5, 32, d_); q = [p*(1-s)+u*s for p, u in zip(irc, w)]; q = [p*sm_(pd-.8, pd+.8, d_) for p in q]; q = [p*(1-.62*sm_(.18, .62, z)) for p in q]; hot = math.exp(-(((x*sd+.17)/.055)**2+((z-.17)/.065)**2)); C.append((*[max(0, p)+.55*hot for p in q], glow*(d_ < 33)))
                F += [(b+j*na+i, b+(j+1)*na+i, b+(j+1)*na+(i+1) % na, b+j*na+(i+1) % na)[::sd] for j in range(nt) for i in range(na)]
            out.append((np.array(V), F, np.array(C)))
        self.eye = out
    def strands(self, w, n, flow, length, thick, cols, lift=.25, droop=0, wild=.35):
        """Separate hairs growing out of the skin where w is high. flow(P) gives the direction to lie in."""
        P, N = self.P, normals(self.P, self.F); w = np.clip(w, 0, 1)*self.room(); k = self.r.choice(len(P), n, p=w/w.sum()); p, m = P[k], N[k]; d = flow(P[k])+self.r.normal(0, wild, (n, 3)); d -= m*(d*m).sum(1)[:, None]; d /= np.linalg.norm(d, axis=1)[:, None]; L = (length*self.r.uniform(.6, 1.25, n))[:, None]; pts = [p-m*.0004]+[p+d*L*t+m*L*lift*math.sin(t*2.4)+np.array((0, 0, -1))*L*droop*t*t+self.r.normal(0, .04, (n, 3))*L for t in (.33, .66, 1)]; sd = np.cross(d, m); th = thick*self.r.uniform(.7, 1.3, n)[:, None]; V = np.stack([q+o for q, s in zip(pts, (1, 1, .75, .12)) for o in (sd*th*s, m*th*s, -sd*th*s)], 1).reshape(-1, 3)
        q = np.array([(j*3+i, j*3+(i+1) % 3, j*3+3+(i+1) % 3, j*3+3+i) for j in range(3) for i in range(3)]); F = (q[None]+np.arange(n)[:, None, None]*12).reshape(-1, 4); c = np.array(cols)[self.r.integers(0, len(cols), n)]*self.r.uniform(.6, 1.3, n)[:, None]; self.hair.append((V, F, np.repeat(c, 12, 0)))
    def brows(self, cols, n=700, line=((.0095, 1.5860), (.021, 1.5925), (.036, 1.5960), (.052, 1.5895)), w=.0027, length=.0070, thick=.00016):
        e, t = near(np.abs(self.P0[:, 0]), self.P0[:, 2]+self.n(80, 2)*.001, line); m = np.exp(-(e/(w*(1.15-.55*t)))**2)*self.front; self.tint(m*.55, (.45, .36, .32)); self.swell(m*.0007); self.strands(m**1.5, n, lambda p: np.c_[np.sign(p[:, 0])*(1.0), np.zeros(len(p)), .9-np.abs(p[:, 0])*28], length, thick, cols, .07, 0, .14)
    def beard(self, cols, n=6500, length=.013, puff=.004, thick=.00020):
        x, y, z = np.abs(self.P0[:, 0]), self.P0[:, 1], self.P0[:, 2]+self.n(70, 3)*.004; cheek = 1.512+np.clip((y+.145)/.085, 0, 1)*.052; m = st(cheek+.003, cheek-.004, z)*st(1.440, 1.462, z)*st(-.040, -.056, y); m = np.where((x < .036) & (y < -.125), np.maximum(m*(z < 1.497), st(1.5285, 1.5245, z)*(z > 1.499)), m)
        m = np.clip(m*(1-1.3*self.lips()), 0, 1); self.swell(m*puff*(.7+.6*self.n(45, 2))); self.tint(m*.9, (.22, .19, .19)); self.strands(m, n, lambda p: np.c_[np.sign(p[:, 0])*(.5*(p[:, 2] > 1.505)), .1+0*p[:, 0], -np.ones(len(p))], length, thick, cols, .10, .10, .20); return m
def sm_(a, b, x): t = min(1, max(0, (x-a)/(b-a))); return t*t*(3-2*t)
# ---------------------------------------------------------------- the people
def bandit(heads):
    """Outlaw in middle age: broken nose, sunken cheeks, scarred brow, short dark beard."""
    f = Face(heads[0], 5, (.36, .205, .135)); P = f.P0; f.push(blob(P, (.046, -.115, 1.520), (.020, .05, .017)), (0, .0065, 0)); f.wide(blob(P, (.052, -.10, 1.520), (.02, .06, .02)), -.055); f.push(blob(P, (.050, -.118, 1.556), (.016, .03, .009)), (0, -.0045, .001)); f.push(np.exp(-((P[:, 2]-1.594)/.0085)**2)*st(-.10, -.13, P[:, 1]), (0, -.0045, -.0020)); f.push(blob(P, (.012, -.14, 1.588), (.012, .03, .007)), (0, -.0010, -.0035)); f.push(blob(P, (.0, -.155, 1.558), (.009, .03, .007)), (.0028, -.0042, 0)); f.push(blob(P, (0, -.16, 1.538), (.016, .02, .012)), (-.0012, -.001, -.001)); f.wide(blob(P, (.014, -.15, 1.536), (.010, .02, .008)), .10); f.push(f.lips(), (0, .0025, 0)); f.push(blob(P, (.060, -.075, 1.487), (.02, .04, .015)), (0, -.002, -.002)); f.P[:, 0] += .0012*np.sin(P[:, 2]*70)*f.front
    f.squint(1.1); f.wrinkle(1.0); f.skin(1.0, 1.0); f.scar([(.045, 1.612), (.040, 1.594), (.043, 1.578), (.0465, 1.560), (.047, 1.538)], side=-1); f.pores(); H = [(.020, .012, .009), (.034, .020, .014), (.055, .034, .022), (.13, .115, .10)]; f.brows(H, 1300); f.beard(H, 15000, .013, .0045); f.eyes((.055, .075, .060), (.17, .115, .045)); return f
def knight(heads):
    """A soldier: lean, fair and blue-eyed. His helm hides him from the nose down."""
    f = Face(heads[0], 11, (.46, .285, .205)); P = f.P0; f.push(np.exp(-((P[:, 2]-1.594)/.0085)**2)*st(-.10, -.13, P[:, 1]), (0, -.0040, -.0022)); f.push(blob(P, (.012, -.14, 1.588), (.012, .03, .007)), (0, -.0010, -.0032)); f.push(blob(P, (.050, -.118, 1.556), (.016, .03, .009)), (0, -.0030, .001)); f.push(blob(P, (.046, -.115, 1.520), (.020, .05, .017)), (0, .0045, 0)); f.push(blob(P, (0, -.155, 1.562), (.008, .03, .008)), (0, -.0030, 0)); f.squint(1.0); f.wrinkle(.80); f.skin(1.15, .7); f.scar([(.052, 1.556), (.036, 1.548), (.024, 1.545)], .9); f.pores(); H = [(.10, .055, .028), (.16, .095, .050), (.07, .038, .02)]; f.brows(H, 1200); f.eyes((.045, .10, .19), (.16, .23, .30)); return f
def goblin(heads):
    """Old wood given a face: hooked nose, heavy brow, sunken cheeks, long ears, a wide mean mouth."""
    f = Face(heads[0], 23, (.070, .105, .026)); P = f.P0; x = np.abs(P[:, 0]); sg = np.sign(P[:, 0]); y, z = P[:, 1], P[:, 2]
    ear = st(.0735, .0790, x)*st(1.520, 1.532, z)*st(1.596, 1.589, z)*st(-.070, -.062, y)*st(.012, .002, y); h = np.clip((z-1.527)/.062, 0, 1.05); L = h**1.35; axis = np.c_[sg*.080, np.full(len(P), -.030), np.full(len(P), 1.555)]; tgt = axis+(P-axis)*np.c_[1.25*(1-.35*L), 1.35*(1-.95*np.minimum(L, 1)), 1.0-.88*np.minimum(L, 1)]+np.c_[sg*(.012+.115*L), .040*L, .012+.040*L]; f.P += (tgt-P)*ear[:, None]
    nose = np.exp(-(((x)/.0135)**2+((z-1.541)/.0145)**2))*st(-.138, -.158, y); f.push(nose, (0, -.034, -.013)); f.push(np.exp(-((x/.010)**2+((z-1.560)/.011)**2))*st(-.13, -.148, y), (.0, -.013, 0)); f.wide(blob(P, (.014, -.148, 1.534), (.011, .02, .008)), .32); f.push(np.exp(-((z-1.594)/.010)**2)*st(-.09, -.13, y), (0, -.0100, -.0030)); f.push(blob(P, (.012, -.14, 1.590), (.012, .03, .008)), (0, -.002, -.006)); f.push(blob(P, (.046, -.115, 1.522), (.022, .05, .017)), (0, .010, 0)); f.wide(blob(P, (.056, -.10, 1.522), (.02, .06, .022)), -.10); f.push(blob(P, (.049, -.118, 1.553), (.016, .03, .010)), (0, -.0090, .001)); f.push(blob(P, (0, -.145, 1.476), (.016, .03, .013)), (0, -.013, -.006)); f.wide(f.lips(), .22); f.push(f.lips()*st(.012, .034, x), (0, .001, .0045))
    f.wrinkle(1.9, WRINKLES+[([(.0060, 1.5560), (.0120, 1.5500), (.0130, 1.5430)], 1.0, 1.1), ([(0, 1.5660), (.0080, 1.5630)], 1.0, 1.0), ([(.040, 1.540), (.047, 1.522), (.045, 1.505)], 1.2, 1.7), ([(.050, 1.545), (.057, 1.525), (.054, 1.505)], 1.0, 1.6), ([(0, 1.4770), (.012, 1.4755)], .9, 1.3)], .75); f.skin(.5, 1.2); f.dye(f.lips()*.75, (.12, .085, .05)); f.pores(2.4)
    for q in ((.021, -.142, 1.556, 3.0), (-.044, -.12, 1.536, 2.4), (.006, -.16, 1.548, 2.0), (.030, -.13, 1.612, 2.6), (-.016, -.145, 1.484, 2.6), (-.052, -.10, 1.600, 2.2)): f.swell(.0017*np.exp(-(((P[:, 0]-q[0])**2+(z-q[2])**2)/(q[3]*.001)**2))*f.front)
    f.brows([(.035, .040, .020), (.06, .065, .03)], 520, w=.0046, length=.015, thick=.0004); f.strands((ear > .5)*st(1.55, 1.54, z)*1.0+1e-9, 160, lambda p: np.c_[np.sign(p[:, 0]), -np.ones(len(p))*.4, np.zeros(len(p))], .014, .0003, [(.05, .05, .03)]); f.eyes((.55, .24, .02), (.95, .62, .06), 8.5, slit=2.6, glow=.62, white=(.40, .30, .13), blood=1.6); return f
def wizard(heads):
    """An old man's face cut from clear crystal: every wrinkle is there, but frost and cracks show instead of skin."""
    f = Face(heads[0], 31, (.20, .34, .62)); P = f.P0; x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; f.push(blob(P, (.046, -.115, 1.520), (.022, .05, .019)), (0, .0100, 0)); f.wide(blob(P, (.056, -.10, 1.520), (.02, .06, .022)), -.10); f.push(blob(P, (.050, -.118, 1.556), (.016, .03, .009)), (0, -.0060, .001)); f.push(np.exp(-((z-1.595)/.009)**2)*st(-.10, -.13, y), (0, -.0055, -.0015)); f.push(blob(P, (0, -.155, 1.556), (.008, .03, .013)), (0, -.0055, 0)); f.push(blob(P, (0, -.16, 1.537), (.011, .02, .010)), (0, -.005, -.004)); f.push(blob(P, (0, -.14, 1.474), (.015, .03, .010)), (0, -.006, -.004))
    f.wrinkle(1.7, dark=0); f.squint(.8); f.g[:] = .10; lip = f.lips(); f.tint(lip*np.exp(-((z-1.5016)/.0010)**2), (.3, .35, .45)); f.brows([(.55, .72, .95), (.75, .88, 1.0)], 420, length=.013, thick=.0007, w=.0044); f.eyes((.05, .20, .62), (.55, .85, 1.0), 7, glow=.34, white=(.42, .62, .95), blood=0); return f
def skull(heads):
    """Old iron bone: open seams, cracks, chipped brow, stained teeth, and coals deep in the sockets."""
    v, F = heads[1]; c = (v.min(0)+v.max(0))/2; v = (v-c)*1.02+np.array((0, -.055, 1.583)); f = Face((v, F), 3, (.40, .335, .265)); P = f.P0; x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; a, b = f.n(16, 5), f.n(60, 4)
    f.tint(st(-.1, .5, a)*.75, (.60, .47, .36)); f.tint(st(.12, .5, b)*.55, (.55, .42, .33)); jag = nz((P+f.o), 210, 2)*.0045; seam = np.minimum(np.where((z > 1.60), np.abs(y+.028+jag), 9), np.where((y > -.028) & (z > 1.62), np.abs(P[:, 0]+jag), 9)); g = np.exp(-(seam/.0011)**2); f.swell(-.0011*g); f.tint(g*.8, (.28, .20, .15))
    for ln, w in (([(-.050, 1.672), (-.036, 1.655), (-.039, 1.638), (-.022, 1.622), (-.018, 1.604)], 1.0), ([(-.036, 1.655), (-.018, 1.650), (-.008, 1.638)], .7), ([(.030, 1.560), (.040, 1.550), (.044, 1.538)], .7)): e, t = near(P[:, 0]+b*.0022, z+a*.002, ln); g = np.exp(-(e/(w*.001*(1.15-t*.8)))**2)*f.front; f.swell(-.0022*g); f.tint(g, (.10, .07, .05))
    f.swell(.0007*b); d = ((x-.031)**2+(y+.110)**2+(z-1.592)**2)**.5; f.tint(st(.030, .018, d), (.22, .16, .13)); hot = np.exp(-(d/.0125)**2); f.g = .9*hot; f.dye(hot, (.02, .85, .60)); return f
FACES_ = dict(Bandit=bandit, Knight=knight, Goblin=goblin, Wizard=wizard, Skeleton=skull)
def build(fig, f, kind, warp=None, hairkind='Hair', eyekind='Eye'):
    """The detailed pieces, in the enemy's own space: (head, [eyes, hairs]) plus the light eyes."""
    W = (lambda P: np.array([warp(V3(q)) for q in P])) if warp else (lambda P: P)
    def ob(tag, P, F, c, k): me = bpy.data.meshes.new(fig+tag); P = W(P); F = np.asarray(F, 'i'); me.from_pydata(P.tolist(), [], F.tolist()); me.update(); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[np.clip(c[:, :3], 0, 4), c[:, 3] if c.shape[1] > 3 else np.zeros(len(P))].astype('f').ravel()); me.materials.append(surface(k)); return link(bpy.data.objects.new(fig+tag, me))
    h = ob('face', f.P, f.F, np.c_[f.c, f.g], kind); extra = [ob('hair', *q, hairkind) for q in f.hair]; le = None
    if hasattr(f, 'eye'): extra.append(ob('eyes', *f.eye[0], eyekind)); le = ob('eyeslo', *f.eye[1], eyekind)
    return h, extra, le
