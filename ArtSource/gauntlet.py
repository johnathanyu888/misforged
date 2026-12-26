"""The player's own gauntlet: pale steel and gold over dark leather, with a joint in every finger so it can follow a tracked hand.
blender -b --factory-startup -P ArtSource/gauntlet.py -- <Assets/Art/Models>. Right hand, palm down, fingers forward; the left hand is the same model mirrored."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sculpt import *
import armor
OUT = sys.argv[sys.argv.index('--')+1]; f = Figure('Gauntlet'); f.reach = .03; UP = V3((0, 0, 1)); STEEL, GOLD, HIDE, MAGIC = (.235, .250, .300), (.60, .30, .060), (.045, .022, .013), (.26, .055, .92)
CHAINS = dict(Index=((.0285, -.088, .003), (.048, .029, .023), .06), Middle=((.0095, -.092, .006), (.053, .033, .024), .01), Ring=((-.0100, -.088, .003), (.048, .030, .023), -.05), Little=((-.0285, -.079, -.002), (.037, .023, .021), -.13)); f.b = {'Hand': (V3((0, 0, 0)), V3((0, -.085, .004)), None)}; JOINTS = {}
for n, (base, ln, yaw) in CHAINS.items():
    P = [V3(base)]
    for i, L in enumerate(ln): dip = .10+.17*i; P.append(P[-1]+V3((math.sin(yaw)*math.cos(dip), -math.cos(yaw)*math.cos(dip), -math.sin(dip)))*L)
    JOINTS[n] = P
JOINTS['Thumb'] = [V3(q) for q in ((.022, -.022, -.008), (.047, -.050, -.014), (.063, -.080, -.018), (.070, -.106, -.022))]
for n, P in JOINTS.items():
    for i, part in enumerate(('Proximal', 'Intermediate', 'Distal')): f.b[n+part] = (P[i], P[i+1], 'Hand' if not i else n+('Proximal', 'Intermediate')[i-1])
k = Kit(3); ring = lambda y, w, h, z: [(w*math.copysign(abs(math.cos(a))**.8, math.cos(a)), y, z+h*math.sin(a)) for a in [TAU*i/20 for i in range(20)]]
k.loft('Metal', [ring(y, w, h, z) for y, w, h, z in ((.085, .036, .032, 0), (.04, .031, .025, 0), (0, .030, .021, 0), (-.03, .037, .018, 0), (-.065, .041, .0165, 0), (-.088, .038, .013, 0), (-.098, .030, .008, 0))])
for n, P in JOINTS.items(): r = dict(Thumb=.0115, Little=.0082).get(n, .0094); k.tube('Metal', [tuple(q) for q in P], lambda t: r*(1.06-.24*t), 12); [k.rock('Metal', r*(1.04-.09*i), T(*q), sub=2, rough=0) for i, q in enumerate(P)]
k.rock('Metal', .019, T(.022, -.030, -.006) @ S(1, 1.3, .8), sub=2, rough=0); V, F = [], []
for g in k.g.values(): b = len(V); V += g['v']; F += [[b+i for i in q] for q in g['f']]
o = make('glove', V, F, 'Leather', HIDE); o.data.validate(); o = solid(o, ('REMESH', dict(mode='VOXEL', voxel_size=.0016)), ('SMOOTH', dict(factor=.5, iterations=5))); o.data.materials.clear(); o.data.materials.append(surface('Leather')); paint(o.data, HIDE); f.add(o, 1100, f.b)
P_ = lambda *a, **kw: armor.panel(f, *a, **kw)
for n, P in JOINTS.items():                              # three pointed scales on every finger, each tucked under the one behind it
    r = dict(Thumb=.0142, Little=.0106).get(n, .0120)
    for i, part in enumerate(('Proximal', 'Intermediate', 'Distal')):
        up = UP if n != 'Thumb' else V3((.75, .15, .65)); d = P[i+1]-P[i]; w = r*(1-.10*i); P_(n+part, armor.scale(P[i]+d*(.10 if i else .22), P[i+1]+d*(.10 if i < 2 else .16), up, w, w*(1.10 if i < 2 else .74), 88, .22), (4, 7), STEEL, GOLD, .0036, edges='b', th=.0014, step=.0004, eng=False, extra=lambda u, v, x, y, dd: dict(h=.0010*np.maximum(0, 1-np.abs(x)/.004), gold=0*v))
a = np.linspace(-1, 1, 200)[None]; v = np.linspace(0, 1, 170)[:, None]
def back(y0, y1, w0, w1, z0, z1, arch, pt): w = w0+(w1-w0)*v; return np.stack(np.broadcast_arrays(a*w, y0+(y1-y0)*v-pt*v*np.maximum(0, 1-np.abs(a)*1.15), z0+(z1-z0)*v-arch*np.abs(a)**2.4+.0030*np.maximum(0, 1-np.abs(a)/.35)), 2)
mark = lambda u, v, x, y, d: (lambda c, r: dict(gold=armor.st(.15, .4, r), h=.0011*armor.st(.1, .5, r), cut=armor.st(.1, .5, c)))(armor.claws(x, y, .001, .034, .0195, .0021, .34, .0088), armor.claws(x, y, .001, .034, .0230, .0042, .34, .0088)*(1-armor.claws(x, y, .001, .034, .0195, .0021, .34, .0088)))
G, N = P_('Hand', back(-.004, -.070, .031, .042, .0245, .0225, .018, .006), (7, 9), STEEL, GOLD, .0052, th=.002, step=.0009, extra=mark, away=(0, -.04, -.1))
yy = np.cumsum(np.linalg.norm(np.diff(G[:, 100], axis=0, prepend=G[:1, 100]), axis=1)); xx = np.cumsum(np.linalg.norm(np.diff(G, axis=1, prepend=G[:, :1]), axis=2), 1); xx = xx-xx[:, -1:]/2
for kk, s_ in ((-1, .74), (0, 1), (1, .74)):               # the claw mark glows
    R_ = [[], []]
    for t in np.linspace(-.96, .96, 8):
        i = int(np.abs(yy-(.034+t*.0195*s_)).argmin())
        for e, side in ((-1, 0), (1, 1)): j = int(np.abs(xx[i]-(.001+kk*.0088-t*.0195*s_*.34+e*.0019*math.sqrt(1-t*t))).argmin()); R_[side].append(G[i, j]+N[i, j]*.0012)
    q = make('claw', np.array(R_).reshape(-1, 3), [(i, i+1, i+9, i+8) for i in range(7)], 'Hair', MAGIC, .8); armor.outward_to(q, (0, -.04, -.05)); f.add(q, None, 'Hand', lo=solid(copy(q), ('TRIANGULATE', {})))
P_('Hand', back(-.062, -.090, .042, .042, .0245, .0195, .016, .004), (4, 9), STEEL, GOLD, .0034, edges='b', th=.002, step=.0006, eng=False, away=(0, -.08, -.1))
for n in ('Index', 'Middle', 'Ring', 'Little'): q = JOINTS[n][0]; P_('Hand', armor.cap(q+V3((0, .002, .002)), (0, -.35, 1), (0, -1, 0), .0118 if n != 'Little' else .0102, -90, 90, -58, 62, 60, 60, (.92, 1.05, 1.0), None, .0022), (4, 6), STEEL, GOLD, .0022, th=.0014, step=.0004, eng=False)       # knuckles
an = np.linspace(-math.pi, math.pi, 420, endpoint=False)[None]; w2 = np.linspace(0, 1, 170)[:, None]; topw = np.maximum(0, np.cos(an))
cuff = lambda y0, y1, r0, r1, pt: np.stack(np.broadcast_arrays(np.sin(an)*(r0+(r1-r0)*w2**1.5), y0+(y1-y0)*w2+pt*w2*np.maximum(0, 1-np.abs(an)/.9), np.cos(an)*(r0+(r1-r0)*w2**1.5)*.90), 2)
fin = lambda u, v, x, y, d: (lambda g: dict(gold=g, h=.0016*g))(np.exp(-(np.broadcast_to(an, v.shape)/.075)**4)*(d > .004))
P_('Hand', cuff(.022, .150, .0365, .0560, .022), (7, 18), STEEL, GOLD, .0068, wrap=True, edges='b', th=.0025, step=.0011, extra=fin, away=(0, .08, 0))
for y0, r in ((.010, .0385), (-.002, .0365)): P_('Hand', cuff(y0, y0+.030, r, r+.0035, .006), (3, 16), STEEL, GOLD, .0030, wrap=True, edges='b', th=.0016, step=.0005, eng=False, away=(0, y0+.015, 0))
o = f.finish(f.b, OUT, 2048, 4200, cage=.004, gap=1); export_rig(os.path.join(OUT, 'Gauntlet.fbx'), o)
