"""Misforged courtyard and valley. Run: blender -b -P environment.py -- <output folder>"""
import sys, os, json; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from kit import *
OUT = sys.argv[sys.argv.index('--')+1]
reset(); K = Kit(7); rng = random.Random(11); fires = []
STONE, DARK, PALE = hexc('D8DAE0'), hexc('A6AAB8'), hexc('E8E6E2')
WOOD, IRON, BRASS = hexc('C0AC9C'), hexc('9AA0AC'), hexc('E0B070')
GOLD, VIOLET, TEAL = hexc('FFB04A'), hexc('9A6BFF'), hexc('7FE3D4')
lamps = []                                             # small warm lights: x, y, z, strength

# ---------------------------------------------------------------- fortress parts
def arch_hole(w, sill, spring, n=8):
    """Round-topped opening."""
    r = [(w/2*math.cos(math.pi*i/n), spring+w/2*math.sin(math.pi*i/n)) for i in range(n+1)]
    return [(-w/2, sill), (w/2, sill)]+r if spring > sill+.01 else r
def circle(r, cx, cz, n=12, a0=0): return [(cx+r*math.cos(TAU*i/n+a0), cz+r*math.sin(TAU*i/n+a0)) for i in range(n)]
def steps(x0, x1, z0, z1, rough):
    """A broken wall top. It breaks along the stone rows, never into spikes."""
    out = []; n = max(3, int(abs(x1-x0)/.55)); o = rng.uniform(0, 99)
    for i in range(n):
        t = (i+.5)/n; z = z0+(z1-z0)*t+rough*2.2*noise.noise(Vector((t*2.6, o, 0))); z = round(z/.36)*.36+rng.uniform(-.03, .03)
        for e in (i/n+.004, (i+1)/n-.004): out.append((x0+(x1-x0)*e+(rng.uniform(-.06, .06) if 0 < i < n-1 else 0), z+rng.uniform(-.03, .03)))
    return out
def voussoirs(M, w, h0, depth, thick, n, stop=(1, 1), col=STONE, mat='Stone'):
    """Round arch of cut stones. stop says how much of each side still stands."""
    for s in (-1, 1):
        for i in range(n):
            if (i+.5)/n > stop[0 if s < 0 else 1]: continue
            a0, a1 = (math.radians(90*(i+j)/n+(.5 if j == 0 else -.5)) for j in (0, 1)); r = w/2; t = thick*rng.uniform(.9, 1.1); e = .05
            y = depth/2*rng.uniform(.94, 1.04); P = lambda a, q, yy: (s*q*math.cos(a), yy, h0+q*math.sin(a)); da = e/r
            f0 = [P(a0+da, r+e, -y), P(a1-da, r+e, -y), P(a1-da, r+t-e, -y), P(a0+da, r+t-e, -y)]; m0 = [P(a0, r, -y+e), P(a1, r, -y+e), P(a1, r+t, -y+e), P(a0, r+t, -y+e)]
            m1 = [(x, -yy, z) for x, yy, z in m0]; b0 = [(x, -yy, z) for x, yy, z in f0]
            v = [(x+rng.uniform(-.012, .012), yy, z+rng.uniform(-.012, .012)) for x, yy, z in f0+m0+m1+b0]
            f = [(3, 2, 1, 0)]+[(k*4+q, k*4+(q+1) % 4, k*4+4+(q+1) % 4, k*4+4+q) for k in range(3) for q in range(4)]+[(12, 13, 14, 15)]
            if s > 0: f = [x[::-1] for x in f]
            K.add(mat, v, [x[::-1] for x in f], M, col=col, mask=.4, vary=.14)
def column(M, h, r, broken=False, col=STONE, n=16):
    """Heavy round pillar with an iron band."""
    K.box('Stone', r*3.0, r*3.0, .3, M, ch=.07, jit=.015, col=col, mask=.7, vary=.08); K.box('Stone', r*2.6, r*2.6, .22, M @ T(z=.3), ch=.07, jit=.015, col=col, mask=.6, vary=.08)
    z = .5; i = 0; top = h if broken else h-.62; Q = M @ R(22.5)
    while z < top-.1:                                    # stacked drums, each a little out of line
        d = min(rng.uniform(.85, 1.2), top-z); k = r*rng.uniform(.97, 1.03); last = broken and z+d > top-.1; J = Q @ T(rng.uniform(-.02, .02), rng.uniform(-.02, .02), z) @ R(rng.uniform(-3, 3))
        rg = lambda q, zz, j=0: [(q*(1.05 if a % 2 else .93)*math.cos(TAU*a/n), q*(1.05 if a % 2 else .93)*math.sin(TAU*a/n), zz+rng.uniform(-j, j)) for a in range(n)]
        K.loft('Stone', [rg(k*.94, 0), rg(k, .05), rg(k, d-.05)]+([rg(k*.8, d, .28)] if last else [rg(k*.94, d)]), J, cap=(False, last), col=col, mask=.5, vary=.1); z += d; i += 1
    if not broken:
        K.lathe('Metal', [(r*1.05, 0), (r*1.09, .03), (r*1.09, .15), (r*1.05, .18)], n, Q @ T(z=h-1.32), col=IRON)
        for ring, (n_, up_) in enumerate(((8, 0), (8, .20))):       # two rows of carved leaves curl out under the block
            for a in range(n_):
                L = Q @ R(360*(a+ring*.5)/n_) @ T(z=h-1.12+up_); pr = [(1.02, 0, .10), (1.06, .16, .15), (1.24, .32, .13), (1.42, .36, .07), (1.46, .27, .02)]
                v = [(sx*w_*r/.5, -r*q+(.03 if sx else 0), z_) for q, z_, w_ in pr for sx in (-1, 0, 1)]; K.add('Stone', v, [(i*3+j, i*3+j+1, i*3+j+4, i*3+j+3) for i in range(4) for j in range(2)], L, col=col, mask=.35)
        for k, (q, d) in enumerate(((1.5, .2), (1.75, .22), (2.0, .2))): K.box('Stone', r*2*q*.75, r*2*q*.75, d, M @ T(z=h-.62+k*.21), ch=.06, jit=.015, col=col, mask=.4, vary=.08)
def crenels(M, w, depth, n, miss=.25, h=.95):
    for i in range(n):
        if rng.random() > miss: K.box('Masonry', w/n*.6, depth, h*rng.uniform(.75, 1.05), M @ T((i+.5-n/2)*w/n), ch=.05, jit=.02, col=STONE, mask=.6, uvs=.4, vary=.08)
def loose(M, pts, depth):
    """Single stones still clinging to a broken edge."""
    for x, z in pts:
        if rng.random() < .62: K.box('Stone', rng.uniform(.4, .75), depth*rng.uniform(.4, .95), rng.uniform(.18, .34), M @ T(x, rng.uniform(-.1, .1), z-.08) @ R(rng.uniform(-14, 14)), ch=.045, jit=.03, col=STONE, mask=.75, vary=.16)
def rubble(M, n, spread, size):
    for _ in range(n):
        a = rng.uniform(0, TAU); d = spread*math.sqrt(rng.random()); s = size*rng.uniform(.35, 1.2)
        P = M @ T(d*math.cos(a), d*math.sin(a)*.6, -.06+max(0, (1-d/spread))*size*.6*rng.random()) @ R(rng.uniform(0, 360)) @ R(rng.uniform(-28, 28), 'X')
        if rng.random() < .55: K.box('Stone', s*1.5, s*.85, s*.7, P, ch=s*.12, jit=s*.07, col=STONE, mask=.7, vary=.15)
        else: K.scan(M @ T(d*math.cos(a), d*math.sin(a)*.6, -.08*s) @ R(rng.uniform(0, 360)), s*1.5, col=PALE, mask=.35, vary=.15)

def lancet(M, w, h, cold=False):
    """Tall round-topped window with an iron lattice and thick old glass, lit from inside. M stands on the sill, facing -y."""
    hs = h-w/2; Rr = [(w/2*math.cos(t), hs+w/2*math.sin(t)) for t in [math.pi*i/8 for i in range(9)]]; out = [(-w/2, 0), (w/2, 0)]+Rr; k = dict(col=PALE, mask=.35)
    pal = [hexc(c) for c in (('8A6BFF', '7A5CF0', 'A084FF') if cold else ('FFB04A', 'FFA040', 'FFC062', 'F0903A'))]; m = max(2, round(hs/.42)); half = lambda z: w/2 if z <= hs else math.sqrt(max(0, w*w/4-(z-hs)**2))
    q = lambda P, c: K.add('Ember', [(x, -.03, z) for x, z in P], [tuple(range(len(P)))], M, col=c, mask=rng.uniform(.14, .34))
    for j in range(m):
        for s in range(3): x = -w/2+s*w/3; a, b = hs*j/m, hs*(j+1)/m; q([(x, a), (x+w/3, a), (x+w/3, b), (x, b)], rng.choice(pal))
    q(Rr, pal[0]); n = max(3, round(h/(w*.36)))
    for j in range(-3, n+1):                            # crossed iron bars
        for s in (-1, 1):
            seg_ = [(s*(-w/2+w*t), (j+t*3)*h/n) for t in [i/12 for i in range(13)]]; seg_ = [(x, z) for x, z in seg_ if 0 <= z <= h and abs(x) <= half(z)+.001]
            if len(seg_) > 1: K.tube('Metal', [(x, -.05, z) for x, z in (seg_[0], seg_[-1])], .010+.006*w, 4, M, col=(.13, .13, .15), cap=(False, False))
    K.box('Stone', w*1.5, .34, .13, M @ T(0, -.12, -.12), ch=.03, **k); nb = 9
    for s in (-1, 1):
        for j in range(max(2, round(hs/.36))): d = hs/max(2, round(hs/.36)); K.box('Stone', w*(.20 if j % 2 else .28), .20, d*.96, M @ T(s*w*(.60 if j % 2 else .64), -.06, d*j), ch=.025, jit=.008, vary=.12, **k)
    for i in range(nb): K.loft('Stone', [[(q_*math.cos(a), y_, hs+q_*math.sin(a)) for q_, a in ((w*.5, math.pi*(i+.03)/nb), (w*.74, math.pi*(i+.03)/nb), (w*.74, math.pi*(i+.97)/nb), (w*.5, math.pi*(i+.97)/nb))] for y_ in (.04, -.17)], M, vary=.12, **k)
def buttress(M, h, w=.95):
    """Stepped support with sloping shoulders and a little spire."""
    rg = lambda d, z, k=1: [(-w/2*k, -d, z), (w/2*k, -d, z), (w/2*k, .5, z), (-w/2*k, .5, z)]
    K.loft('Masonry', [rg(1.05, -.3, 1.15), rg(1.05, .7, 1.15), rg(.95, .85), rg(.92, h*.5), rg(.6, h*.58), rg(.58, h*.88), rg(.2, h)], M, col=STONE, mask=.5, uvs=.4, vary=.05)
    for z, d in ((.72, 1.12), (h*.5, .98), (h*.88, .64)): K.box('Stone', w*1.18, d+.4, .15, M @ T(0, -d/2+.2, z), ch=.04, col=PALE, mask=.7)
    P = M @ T(0, -.3, h*.9); K.box('Stone', .46, .46, .7, P, ch=.04, col=PALE, mask=.4); K.lathe('Stone', [(.36, .66), (.34, .78), (.2, 1.2), (.05, 1.9), (.10, 1.96), (.02, 2.12)], 6, P, col=PALE, mask=.3)
def course(M, w, z, y=-.72):
    """Moulded band with a row of small teeth under it."""
    K.box('Stone', w, .26, .15, M @ T(0, y, z), ch=.04, col=PALE, mask=.55)
    for i in range(int(w/.42)): K.box('Stone', .19, .17, .15, M @ T(-w/2+.21+i*.42, y+.02, z-.15), col=PALE, mask=.3)

# ---------------------------------------------------------------- floor
rs = [0, 1.6, 3.2, 4.8, 6.4, 8, 9.6, 11.2, 12.8, 14.6]
for a, b in zip(rs, rs[1:]):
    n = 24 if b < 3 else 64; rep = max(1, round(TAU*(a+b)/2/3.2)); v = []; uv = []; f = []; w = []
    for i in range(n+1):
        t = TAU*i/n
        for r in (a, b):
            rr = r if r < 14 else r+noise.noise(Vector((math.cos(t)*3, math.sin(t)*3, 5)))*1.6
            v.append((rr*math.cos(t), rr*math.sin(t), 0)); uv.append((i/n*rep, r/3.2)); w.append(max(0, min(1, (r-6)/7)))
    f = [(2*i, 2*i+1, 2*i+3, 2*i+2) for i in range(n)]
    K.add('Floor', v, f, uv=[(x/2.6, y/2.6) for x, y, _ in v], col=hexc('D6D8E0'), wind=w)

# ---------------------------------------------------------------- walls
def wall(deg, z0, z1, rough=.55, win=0, r=13.0, w=5.5):
    M = polar(r, deg); top = steps(w/2, -w/2, z1, z0, rough); lo = min(z for _, z in top); holes = []
    if win == 1 and lo > 4: holes = [arch_hole(1.7, 1.3, 2.9)]
    if win == 2: holes = [[(x-.13, 2.2), (x+.13, 2.2), (x+.13, 3.9), (x-.13, 3.9)] for x in (-1.4, 1.4)]
    K.slab('Masonry', [(-w/2, -.4), (w/2, -.4)]+top, holes, 1.35, M, col=STONE, mask=.5, uvs=.4, vary=.04); loose(M, top[1:-1], 1.3)
    K.slab('Masonry', [(-w/2, 0), (w/2, 0), (w/2, .75), (-w/2, .75)], (), 1.75, M, col=DARK, mask=.85, uvs=.4)       # thicker foot
    if win == 1 and holes:
        voussoirs(M, 1.7, 2.9, 1.5, .36, 5, col=PALE); K.box('Stone', 2.3, 1.65, .2, M @ T(z=1.12), ch=.05, col=PALE, mask=.8)
        for i in range(4): K.tube('Metal', [((i-1.5)*.36, 0, 1.3), ((i-1.5)*.36+(0 if i != 2 else .2), 0 if i != 2 else -.3, 3.6 if i != 2 else 2.5)], .028, 5, M, col=IRON)
        K.tube('Metal', [(-.85, 0, 2.3), (.85, 0, 2.3)], .028, 5, M, col=IRON)
for deg, a, b, wn in ((45, 2.6, 1.3, 0), (22.5, 6.8, 3.4, 0), (0, 8.2, 7.4, 0), (-22.5, 8.6, 8.2, 0), (-45, 8.6, 8.6, 1),
                      (202.5, 5.6, 8.2, 0), (180, 1.5, 3.4, 0), (157.5, 2.2, 1.2, 0), (135, 1.3, 2.4, 0)): wall(deg, a, b, .5, wn)
for d_, h_ in ((-11.25, 6.4), (-33.75, 7.4), (191.25, 4.6), (213.75, 5.8)): buttress(polar(12.55, d_), h_)
for d_ in (202.5,): [lancet(polar(13.0, d_) @ T(x, -.69, 1.5), 1.05, 2.9) for x in (-1.25, 1.25)]; course(polar(13.0, d_), 5.1, 4.75)
for d_ in (-22.5, -45): course(polar(13.0, d_), 5.1, 4.9)
lancet(polar(13.0, -22.5) @ T(0, -.69, 1.7), 1.25, 3.0, True)
M = polar(13.0, 225)                                    # the breach: one of the three ways in
top = steps(2.75, 1.45, 8.5, 5.6, .3)+steps(1.2, -1.1, .9, .75, .1)+steps(-1.35, -2.75, 4.9, 8.4, .3)
K.slab('Masonry', [(-2.75, -.4), (2.75, -.4)]+top, (), 1.35, M, col=STONE, mask=.5, uvs=.4, vary=.04); loose(M, top[1:-1], 1.3)
K.scan(M @ T(0, -.2, -.35) @ R(80), 3.4, 0, col=PALE, mask=.3); K.scan(M @ T(.5, .9, -.3) @ R(200), 2.4, 3, col=PALE, mask=.3); rubble(M @ T(0, -1.6), 12, 2.2, .7); rubble(M @ T(0, 2.0), 10, 2.4, .8)
for deg in (-45, -22.5):                            # fighting platform along the tall walls
    M = polar(12.6, deg) @ T(z=6.4)
    for i in range(6): K.box('Wood', .2, 1.7, .22, M @ T((i-2.5)*.95, -.5, -.2), ch=.03, jit=.01, col=WOOD, vary=.12)
    for i in range(5):
        if rng.random() < .8: K.box('Wood', 5.2*rng.uniform(.7, 1), .27, .07, M @ T(rng.uniform(-.2, .2), -.15-i*.29, .02) @ R(rng.uniform(-1.5, 1.5)), jit=.012, col=WOOD, vary=.2)
    for i in (0, 2, 5): K.tube('Wood', [((i-2.5)*.95, -1.2, -.15), ((i-2.5)*.95, .1, -1.5)], .08, 6, M, col=WOOD)

# ---------------------------------------------------------------- the broken gate that frames the great sword
A = T(0, 11.6); W = 8.6; AH = 6.2
for s in (-1, 1):
    P = A @ T(s*5.35)
    K.box('Stone', 2.7, 2.7, .7, P @ T(z=-.1), ch=.12, jit=.03, col=DARK, mask=.9)
    top = steps(1.05, -1.05, 11.2 if s < 0 else 7.4, 10.0 if s < 0 else 9.0, .5)
    K.slab('Masonry', [(-1.05, .5), (1.05, .5)]+top, (), 2.0, P, col=STONE, mask=.4, uvs=.4); loose(P, top[1:-1], 1.9)
    for i in range(12):                                  # corner stones, long and short
        for q in (-1, 1): K.box('Stone', .75 if i % 2 else .5, .5 if i % 2 else .75, .44, P @ T(q*(1.08-(.36 if i % 2 else .24)), -1.04+(.24 if i % 2 else .36), .6+i*.46), ch=.05, jit=.015, col=PALE, mask=.45, vary=.12)
    K.box('Stone', 2.6, 2.5, .34, P @ T(z=AH-.05), ch=.09, jit=.02, col=PALE, mask=.5)
    K.slab('Masonry', [(-.6, -.4), (.6, -.4), (.6, 4.2), (-.6, 5.6)], (), 3.4, P @ T(s*.5, 1.9), col=DARK, mask=.6, uvs=.4)
voussoirs(A, W, AH+.3, 1.75, .85, 13, (.97, .52), PALE); voussoirs(A @ T(y=.05), W+1.72, AH+.3, 1.45, .4, 15, (.8, .4), STONE)
for x, y, z, l in ((-2.9, -.6, 10.2, 3.4), (2.95, -.5, 9.4, 2.2)):       # torn gate chains
    for i in range(int(l/.17)):
        K.loft('Metal', [[(.055*math.cos(TAU*k/6), .02, -.17*i+.085*math.sin(TAU*k/6)) for k in range(6)], [(.055*math.cos(TAU*k/6), -.02, -.17*i+.085*math.sin(TAU*k/6)) for k in range(6)]][::-1], A @ T(x, y, z) @ R(90*(i % 2)), col=IRON)

# ---------------------------------------------------------------- the keep behind the player: two drum towers and an iron gate
F = T(0, -12.9) @ R(180)
top = [(4.2, 9.2), (-4.2, 9.2)]
K.slab('Masonry', [(-4.2, -.4), (4.2, -.4)]+top, [arch_hole(3.6, -.39, 2.6)], 2.0, F, col=STONE, mask=.4, uvs=.4)
voussoirs(F @ T(y=-.1), 3.6, 2.6, 2.1, .55, 9, col=PALE); voussoirs(F @ T(y=-.05), 4.72, 2.6, 2.05, .26, 9, col=STONE)
for i in range(9): K.box('Stone', .34, .8, .42, F @ T((i-4)*.93, -1.25, 7.35), ch=.05, col=PALE, mask=.3); K.box('Stone', .34, .45, .3, F @ T((i-4)*.93, -1.1, 7.07), ch=.05, col=PALE, mask=.3)
K.slab('Masonry', [(-4.3, 0), (4.3, 0), (4.3, 1.4), (-4.3, 1.4)], (), .55, F @ T(0, -1.4, 7.75), col=STONE, mask=.4, uvs=.4); crenels(F @ T(0, -1.4, 9.15), 8.6, .55, 7, .22)
for i in range(7):                                       # portcullis, half raised and bent
    x = (i-3)*.52; b = .12*math.sin(i*1.3); zt = 2.6+math.sqrt(max(0, 1.8**2-x*x)); K.tube('Metal', [(x, .1, zt), (x+b*.2, .1, 2.75), (x+b*.3, .1, 2.32+.14*abs(math.sin(i*2.1)))], .042, 5, F, col=IRON)
for z in (2.62, 3.05, 3.5, 3.95): x = min(1.72, math.sqrt(max(.1, 1.8**2-max(0, z-2.6)**2))); K.box('Metal', 2*x, .05, .075, F @ T(0, .06, z), col=IRON)
for x in (-1.15, 0, 1.15): lancet(F @ T(x, -1.03, 5.42+(.12 if not x else 0)), .62, 1.42)
course(F, 7.2, 5.22, -1.06)
def drum(M, r, h, whole):
    n = 26; rg = lambda q, z, j=0: [(q*math.cos(TAU*i/n), q*math.sin(TAU*i/n), z+rng.uniform(-j, j)) for i in range(n)]
    K.loft('Masonry', [rg(r*1.14, -.4), rg(r*1.12, 1.1), rg(r, 2.0), rg(r*.98, h*.6), rg(r*.97, h)] if whole else [rg(r*1.14, -.4), rg(r*1.12, 1.1), rg(r, 2.0), [(x, y, z+(1.6*math.cos(math.atan2(y, x)-1.0)-.4*rng.random())) for x, y, z in rg(r*.98, h*.72, .35)]], M, cap=(False, True), col=STONE, mask=.45, uvs=.4)
    K.lathe('Stone', [(r*1.0, 0), (r*1.06, .06), (r*1.06, .3), (r*1.0, .36)], n, M @ T(z=h*.55), col=PALE, mask=.5, cap=(False, False))
    for a in (-120, -60, 0, 60, 180): K.box(*(('Ember', .16, .1, 1.24) if a in (-60, 60) else ('Ink', .2, .12, 1.3)), M @ T(z=h*.3+(a % 100)*.02) @ R(a) @ T(0, -r*.985), col=hexc('FFB861') if a in (-60, 60) else (.02, .02, .03), mask=.55); K.box('Stone', .62, .16, .2, M @ T(z=h*.3+(a % 100)*.02+1.3) @ R(a) @ T(0, -r*.985), ch=.03, col=PALE)
    for a, q in ((-26, .30), (22, .66), (-50, .72)) if whole else ((20, .30),): lancet(M @ T(z=h*q) @ R(a) @ T(0, -r*.985), .66, 1.9, not whole)
    if not whole: return
    SL = hexc('7C86A4'); K.lathe('Stone', [(r*.98, h+.9), (r*1.0, h+1.5), (r*.80, h+2.3), (r*.52, h+3.5), (r*.26, h+4.8), (.07, h+6.0)], 16, M, cap=(False, True), col=SL, mask=.2, uvs=.7); K.tube('Metal', [(0, 0, h+5.9), (0, 0, h+7.2)], .04, 5, M, col=BRASS); K.lathe('Metal', [(.03, h+6.1), (.16, h+6.3), (.03, h+6.5)], 8, M, col=BRASS)
    for i in range(n): K.box('Stone', .3, .6, .5, M @ R(360*i/n) @ T(0, -r*1.08, h-.45), ch=.05, col=PALE, mask=.3)
    K.loft('Masonry', [rg(r*.96, h-.03), rg(r*1.24, h), rg(r*1.24, h+1.25), rg(r*1.02, h+1.25), rg(r*1.02, h+.3)], M, cap=(False, True), col=STONE, mask=.4, uvs=.4)
    for i in range(10):
        if i not in (3, 7): K.box('Masonry', r*.42, .5, 1.0*rng.uniform(.8, 1.05), M @ R(36*i) @ T(0, -r*1.13, h+1.25), ch=.05, jit=.02, col=STONE, mask=.6, uvs=.4, vary=.08)
drum(F @ T(5.9, .2), 2.35, 12.8, True); drum(F @ T(-5.9, .2), 2.35, 11.5, False)
for i in range(1): K.box('Stone', 5.4, 1.6, .1, F @ T(0, -1.5, 0), ch=.04, jit=.012, col=PALE, mask=.6)

# ---------------------------------------------------------------- inner columns and arcades
for deg, h, br in ((36, 3.4, True), (-20, 5.6, False), (-51, 5.6, False), (231, 5.6, False), (200, 5.6, False), (146, 2.3, True), (-75, 6.8, True), (255, 4.4, True)):
    column(polar(9.4, deg), h, .52, br, col=PALE)
for a, st in (((-20, -51), (1, 1)), ((200, 231), (.75, 1))):
    m = sum(a)/2; h = math.radians(abs(a[0]-a[1])/2); M = polar(9.4*math.cos(h), m); w = 2*9.4*math.sin(h)
    voussoirs(M, w-1.0, 5.6, 1.0, .5, 8, st, PALE); voussoirs(M, w+.02, 5.6, .8, .26, 9, st, STONE)
M = T(4.6, -4.4) @ R(28)                               # a fallen column, to run around
for i, x in enumerate((0, 1.75, 3.6)):
    K.lathe('Stone', [(.5, 0), (.54, .05), (.54, 1.35), (.5, 1.4)], 8, M @ T(x, rng.uniform(-.2, .2), .47) @ R(90, 'Y') @ R(22.5+7*i), col=PALE, mask=.7, vary=.06)
for d, n, s, z in ((52, 9, 1.3, .55), (126, 10, 1.4, .6), (150, 9, 1.4, .5), (172, 6, 1.2, .5), (34, 6, .8, .4), (-68, 7, 1.0, .5), (250, 7, 1.0, .45), (-5, 0, 1, 1), (100, 5, 1.0, .4), (78, 6, 1.0, .5)):
    rubble(polar(11.4, d), n, s*1.5, z)

# ---------------------------------------------------------------- stone warriors in full plate, leaning on war hammers
def warrior(M):                                        # only the plinth: the knight on it is Statue.fbx, placed by WorldBuilder
    K.box('Stone', 2.7, 2.5, .5, M, ch=.12, jit=.03, col=DARK, mask=.9); K.box('Stone', 2.25, 2.0, .8, M @ T(z=.5), ch=.1, jit=.02, col=STONE, mask=.6)
warrior(T(-7.35, 8.7) @ R(38)); warrior(T(7.35, 8.7) @ R(-38))

# ---------------------------------------------------------------- the forge
Q = polar(11.3, 0)
K.box('Masonry', 4.4, 2.6, .92, Q, ch=.05, col=STONE, mask=.2, uvs=.4)
K.box('Stone', 4.6, 2.75, .14, Q @ T(z=.9), ch=.05, col=PALE, mask=.1)
K.slab('Masonry', [(-2.1, 0), (2.1, 0), (2.1, 2.2), (-2.1, 2.2)], [arch_hole(2.6, .001, .12, 8)], .5, Q @ T(0, -.75, 1.0), col=STONE, uvs=.4)
voussoirs(Q @ T(0, -.85, 1.0), 2.6, .12, .62, .36, 6, col=PALE)
for s in (-1, 1): K.box('Masonry', .55, 2.2, 2.2, Q @ T(s*1.85, .1, 1.0), col=DARK, uvs=.4)
sq = lambda a, b, z, y=0: [(-a, -b+y, z), (a, -b+y, z), (a, b+y, z), (-a, b+y, z)]
K.loft('Masonry', [sq(2.3, 1.25, 3.2), sq(2.3, 1.25, 3.5), sq(1.0, .8, 5.6, .3), sq(.9, .75, 10.6, .3)], Q, uvs=.4, col=STONE, mask=.25)
K.box('Stone', 2.3, 2.0, .35, Q @ T(0, .3, 10.6), ch=.08, col=PALE, mask=.4)
for i in range(26):
    K.rock(*(hot := rng.random() < .45) and ('Ember',) or ('Stone',), rng.uniform(.1, .2), Q @ T(rng.uniform(-1.2, 1.2), rng.uniform(-.75, .5), 1.05+rng.random()*.1), sub=1, rough=.35, col=hexc('FF7A2A') if hot else (.09, .07, .065), mask=rng.uniform(.10, .5) if hot else 0)
fires += [(Q @ T(x, -.15, 1.12)).translation[:]+(s,) for x, s in ((-.65, .8), (0, 1.25), (.7, .9))]
for deg, far in ((56, 7.4), (124, 7.4), (-36, 7.4), (217, 6.6), (-80, 17.2), (260, 17.2)):                        # braziers
    P = polar(far, deg); fires.append((P @ T(z=1.22)).translation[:]+(.85,))
    K.lathe('Metal', [(.12, .85), (.36, .95), (.5, 1.2), (.54, 1.22), (.46, 1.2), (.3, 1.05)], 12, P, col=IRON, cap=(True, True))
    K.lathe('Metal', [(.42, 0), (.42, .06), (.12, .14), (.06, .3), (.06, .75), (.12, .88)], 8, P, col=IRON)
    for i in range(12): r_ = .38*math.sqrt(rng.random()); a_ = rng.uniform(0, TAU); hot = rng.random() < .62-.6*r_; K.rock('Ember' if hot else 'Stone', rng.uniform(.055, .095), P @ T(r_*math.cos(a_), r_*math.sin(a_), 1.17+.10*(1-r_/.4)), sub=0, rough=.45, col=hexc(rng.choice(('FF6A1A', 'FF8A2A', 'FF4A10'))) if hot else (.06, .045, .04), mask=rng.uniform(.3, .9) if hot else 0)
    for i in range(3): a_ = rng.uniform(0, 20)+120*i; K.tube('Stone', [(.36, 0, 1.16), (.10, .02, 1.34), (-.10, 0, 1.52)], lambda t: .050-.018*t, 6, P @ R(a_), cap=(True, True), col=(.055, .040, .035)); K.tube('Ember', [(.22, -.012, 1.285), (.02, .008, 1.44)], .034, 4, P @ R(a_), cap=(False, False), col=hexc('FF5A14'), mask=.55)
    for i in range(4): K.tube('Metal', [(.3, 0, .98), (.62, 0, 1.12), (.58, 0, 1.5)], lambda t: .03-.02*t, 4, P @ R(90*i+45), col=BRASS)
for m, z, L in ((-35.5, 9.3, 2.4), (215.5, 9.3, 2.8)):   # hanging crystal lamps
    P = polar(9.05, m); K.tube('Metal', [(0, 0, z), (0, 0, z-L)], .025, 4, P, col=IRON)
    P = P @ T(z=z-L-.75); K.lathe('Metal', [(.05, .75), (.26, .6), (.28, .55)], 6, P, col=BRASS); K.lathe('Metal', [(.28, .02), (.2, -.06), (.03, -.2)], 6, P, col=BRASS)
    K.lathe('Glow', [(.02, .02), (.13, .2), (.13, .36), (.02, .56)], 6, P, col=VIOLET, mask=.85)
    for i in range(3): K.box('Metal', .03, .03, .55, P @ R(120*i) @ T(.25), col=BRASS)

# ---------------------------------------------------------------- the glowing sigil in the floor
def ribbon(pts, w, col=GOLD, z=.012, close=False, M=None):
    pts = [Vector((x, y, z)) for x, y in pts]; n = len(pts); v = []; ph = []
    for i, p in enumerate(pts):
        a = pts[(i-1) % n] if close or i else p; b = pts[(i+1) % n] if close or i < n-1 else p
        d = (b-a).normalized(); s = Vector((-d.y, d.x, 0))*w/2; v += [tuple(p+s), tuple(p-s)]
    m = n if close else n-1
    q = M or Matrix(); ph = [min(1, (q @ Vector(p)).to_2d().length/9.6) for p in v]
    K.add('Sigil', v, [(2*i+1, 2*((i+1) % n)+1, 2*((i+1) % n), 2*i) for i in range(m)], M, col=col, wind=ph, uv=[(0, 0)]*len(v))
def ring2(r, w, n=64, col=GOLD): ribbon([(r*math.cos(TAU*i/n), r*math.sin(TAU*i/n)) for i in range(n)], w, col, close=True)
for r, w, n in ((1.55, .05, 40), (1.42, .02, 40), (3.86, .035, 72), (4.62, .06, 72), (4.74, .02, 72)): ring2(r, w*.6, n)
runes = [[((0,0),(0,1)),((0,1),(.5,.65)),((.5,.65),(0,.4))],[((0,0),(.25,1)),((.25,1),(.5,0)),((.1,.45),(.4,.6))],[((0,0),(0,1)),((0,.5),(.5,1)),((0,.5),(.5,0))],
         [((.25,0),(.25,1)),((0,.7),(.5,.3))],[((0,1),(.5,1)),((.25,1),(.25,0)),((0,.4),(.5,.4))],[((0,0),(.5,1)),((0,1),(.5,0)),((0,0),(0,1))],[((0,.5),(.25,1)),((.25,1),(.5,.5)),((.5,.5),(.25,0)),((.25,0),(0,.5))]]
for i in range(30):
    M = R(12*i) @ T(4.0) @ R(-90) @ T(-.12) @ S(.48)
    for a, b in runes[(i*5+i//4) % 7]: ribbon([a, b], .055, GOLD, .012/.48, M=M)
an = [(-.95, .42), (-.35, .30), (-.35, .42), (.62, .42), (.62, .20), (.22, .05), (.16, -.22), (.42, -.42), (.42, -.55), (-.42, -.55), (-.42, -.42), (-.16, -.22), (-.22, .02), (-.5, .12)]; ribbon(an, .045, GOLD, .012, True)
ribbon([(-.05, .62), (.05, .82), (-.03, .9), (.08, 1.12)], .035, GOLD); ribbon([(.3, .6), (.42, .8)], .03); ribbon([(-.3, .6), (-.4, .78)], .03)
def inscribe(M, s, n, z0, dz, col, k0=0):              # runes cut in stone that wake as the light rolls out from the circle
    for i in range(n):
        for a, b in runes[(k0+i*3) % 7]: ribbon([a, b], .085, col, 0, M=M @ T(-s*.25, 0, z0+i*dz) @ R(90, 'X') @ S(s))
ICE, LILAC = hexc('6EE0FF'), hexc('B28CFF')
for s in (-1, 1): inscribe(T(s*5.35, 11.6-1.03), .5, 8, 1.35, .62, ICE, 2+s)
for j, (d_, n_) in enumerate(((36, 3), (-20, 0), (-51, 6), (231, 0), (200, 6), (146, 2), (-75, 7), (255, 5))): inscribe(polar(9.4, d_) @ T(0, -.56), .34, n_, 1.0, .52, LILAC if j % 2 else ICE, j)
for i in range(12): ribbon([(4.9*math.cos(TAU*i/12), 4.9*math.sin(TAU*i/12)), (5.5*math.cos(TAU*i/12), 5.5*math.sin(TAU*i/12))], .04)

# ---------------------------------------------------------------- the lantern tree
TR = polar(11.5, 172)
_t = np.load(os.path.join(HERE, 'tree.npz')); tips = [Vector(q) for q in _t['tips'].tolist()]          # a scan of a real tree, made light by tree.py
for m, v, f, u, a in (('Tree', 'v', 'f', 'uv', .55), ('Bough', 'bv', 'bf', 'buv', 0)): f = _t[f]; K.add(m, [tuple(q) for q in _t[v][f.ravel()].tolist()], [(i, i+1, i+2) for i in range(0, f.size, 3)], TR, col=(1, 1, 1), mask=a, uv=[tuple(q) for q in _t[u].tolist()])
def leaf(p, d, up, L, w, col, mask, M=None):
    d = Vector(d).normalized(); s = d.cross(Vector(up)); s = s.normalized() if s.length > .01 else Vector((1, 0, 0)); p = Vector(p); n = s.cross(d)*L*.12
    K.add('Leaf', [tuple(p), tuple(p+d*L*.45+s*w+n), tuple(p+d*L), tuple(p+d*L*.45-s*w+n)], [(0, 1, 2), (0, 2, 3)], M, col=col, mask=mask, uv=[(.993, .012)]*4, vary=.18)
IVYR, IVY2, BLOOM, BLOOM2, VINE, SPIKE, PETAL, LITTER, FERN, WEED, PERI, MOSS, TWIG, LOW = (cell(n) for n in 'IVY IVY2 BLOOM BLOOM2 VINE SPIKE PETAL LITTER FERN WEED PERI MOSS TWIG LOW'.split()); TUFT = [cell(n) for n in 'T1 T2 T1 T2 B1 B2'.split()]; SWARD, WIDE = cell('SWARD'), cell('MEADOW'); TALL = TUFT; FIRS = [cell('FIR%d' % i) for i in (1, 1, 2, 3)]
def card(p, d, face, L, col, mask, M=None, w=.9, uv=IVYR, mat='Leaf'):
    """A flat piece showing a sprig, grass tuft or pine from the plant sheet, growing from p along d."""
    d = Vector(d).normalized(); s = d.cross(Vector(face)); s = s.normalized() if s.length > .01 else d.orthogonal().normalized(); p = Vector(p); s *= L*w/2; a, b, c, e = uv
    K.add(mat, [tuple(p-s), tuple(p+s), tuple(p+d*L+s), tuple(p+d*L-s)], [(0, 1, 2, 3)], M, col=col, wind=[mask*.4, mask*.4, mask, mask], uv=[(a, b), (c, b), (c, e), (a, e)], vary=.2)
LC = [hexc(c) for c in ('FFFFFF', 'FFF6F8', 'FFF0F6', 'FFFAF4')]
def sprig(p, d, face, L, mask, M, w, uv, mat, fold, light, tint):
    """Like card, but creased down the middle, and each corner gets its own light."""
    d = Vector(d).normalized(); s = d.cross(Vector(face)); s = s.normalized() if s.length > .01 else d.orthogonal().normalized(); n = s.cross(d); p = Vector(p); h = L*w/2; a, b, c, e = uv; m = (a+c)/2
    P = [p-s*h-n*fold*L, p+n*fold*L*.6, p+s*h-n*fold*L, p+d*L-s*h-n*fold*L*1.5, p+d*L-n*fold*L*.3, p+d*L+s*h-n*fold*L*1.5]; K.add(mat, [tuple(q) for q in P], [(0, 1, 4, 3), (1, 2, 5, 4)], M, col=(1, 1, 1), wind=[mask*.4]*3+[mask]*3, uv=[(a, b), (m, b), (c, b), (a, e), (m, e), (c, e)])
    g = K.g[mat]['c']; g[-6:] = [(*[min(1, x*y) for x, y in zip(light(q), tint)], g[i-6][3]) for i, q in enumerate(P)]
CL = np.array([tuple(q) for q in tips]); TRI = TR.to_3x3().inverted(); MOONW = np.array(TRI @ Vector((math.cos(math.radians(97))*math.cos(math.radians(31)), math.sin(math.radians(97))*math.cos(math.radians(31)), math.sin(math.radians(31))))); UPW = np.array((0, 0, 1.0))
def through(q, d, size=.42): r = CL-np.array(q); t = r @ d; e = ((r-t[:, None]*d)**2).sum(1); return math.exp(-.30*float((np.exp(-e/(2*size*size))*(t > .12)).sum()))      # how much light gets through the crown from that side
def crown(q): m, u = through(q, MOONW), through(q, UPW); k = min(1, .16+.62*m+.36*u); return [a+(b-a)*k for a, b in zip((.17, .085, .17), (1.0, .96, .98))]          # plum shadows, pale lit side
for p in tips:                                         # blossom
    for _ in range(5):
        q = p+Vector((rng.gauss(0, .34), rng.gauss(0, .34), rng.gauss(.05, .24))); sprig(q, (rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-.5, .7)), (rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-.2, 1)), rng.uniform(.62, 1.15), .2, TR, 1, rng.choice((BLOOM, BLOOM2)), 'Bloom', rng.uniform(.10, .24), crown, [c*rng.uniform(.86, 1.06) for c in rng.choice(LC)])
    if rng.random() < .12:                             # long hanging flowers, clear of your head
        L = min(rng.uniform(1.0, 2.3), (TR @ p).z-2.5); a = rng.uniform(0, 3.14); x, y = rng.gauss(0, .3), rng.gauss(0, .3)
        if L > .6: [sprig(p+Vector((x, y, .1)), (0, 0, -1), (math.cos(a+k), math.sin(a+k), 0), L, .55, TR, .5, VINE, 'Bloom', .03, crown, LC[0]) for k in (0, 1.57)]
def lantern(M, k=1):
    """Iron lantern with a warm heart. M is where its chain hangs from."""
    K.tube('Metal', [(0, 0, 0), (0, 0, -.42)], .012, 4, M, col=IRON); P = M @ T(z=-.86); K.lathe('Metal', [(.02, .46), (.07, .42), (.15, .33), (.155, .31)], 8, P, col=IRON); K.lathe('Metal', [(.13, .0), (.14, .02), (.12, .05)], 8, P, col=IRON)
    K.lathe('Ember', [(.085, .05), (.105, .17), (.085, .31)], 8, P, col=hexc('FFB861'), mask=.8, cap=(False, False)); [K.box('Metal', .014, .014, .28, P @ R(90*i) @ T(.125, 0, .04), col=IRON) for i in range(4)]; lamps.append((*(P @ T(z=.18)).translation, k))
low = sorted((p for p in tips if 3.3 < (TR @ p).z < 6.5), key=lambda p: rng.random()); hung = []
for p in low:
    if len(hung) < 8 and all((p-q).length > 1.5 for q in hung): hung.append(p); lantern(TR @ T(*p) @ T(z=-rng.uniform(0, .5)))
for M, y in ((A @ T(-4.1, -1.3, 5.2), 0), (A @ T(4.1, -1.3, 5.2), 0), (F @ T(-2.35, -1.6, 4.4), 0), (F @ T(2.35, -1.6, 4.4), 0), (polar(8.7, -20) @ T(.75, 0, 4.4), 0), (polar(8.7, 200) @ T(-.75, 0, 4.4), 0), (polar(12.0, 22.5) @ T(-2, 0, 3.6), 0), (polar(12.0, -45) @ T(1.9, 0, 4.4), 0)):
    K.tube('Metal', [(0, .75, .1), (0, .35, .16), (0, 0, 0)], .028, 5, M, col=IRON); lantern(M)
for _ in range(70):                                    # petals gathered on the stones under the tree
    a = rng.uniform(0, TAU); d = 6.5*math.sqrt(rng.random()); c = TR.translation; x, y = c.x+2.2+d*math.cos(a), c.y+d*math.sin(a); s = rng.uniform(.6, 1.25)
    if math.hypot(x, y) < 12: K.add('Bloom', [(x+s*u*math.cos(a)-s*w*math.sin(a), y+s*u*math.sin(a)+s*w*math.cos(a), .012+.012*rng.random()) for u, w in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, 1, 2, 3)], col=LC[1], mask=0, uv=[(PETAL[0], PETAL[1]), (PETAL[2], PETAL[1]), (PETAL[2], PETAL[3]), (PETAL[0], PETAL[3])])
# ivy, grass and lamp flowers
IVY = [hexc(c) for c in ('F0F0E8', 'FFF8E0', 'D8E4DC', 'F0E4C8')]
def ivy(M, n, w, h, drop):
    """A thick hanging mat: a dark layer against the wall and sprigs standing out from it, brighter toward the tips."""
    for _ in range(n):
        x = rng.uniform(-w/2, w/2); L = rng.uniform(.5, 1)*drop; z = h+rng.uniform(-.4, .1); m = int(L/.36)+1; bulge = rng.uniform(.10, .30)
        for i in range(m):
            x += rng.uniform(-.14, .14); out = bulge*math.sin(math.pi*min(1, (i+1)/m*1.1))**.7; zz = z-i*.36+.2; tn = rng.choice(IVY)
            if i % 2 == 0: card((x, -.03, zz), (rng.uniform(-.4, .4), 0, -1), (0, -1, 0), rng.uniform(.8, 1.1), [q*.30 for q in tn], .05, M, 1, rng.choice((IVYR, IVY2)))
            sprig((x+rng.uniform(-.1, .1), -.05-out*.5, zz), (rng.uniform(-.7, .7), -.30-.5*rng.random(), -1), (rng.uniform(-.7, .7), -1, rng.uniform(.1, .7)), rng.uniform(.5, .85), .12, M, 1, rng.choice((IVYR, IVY2)), 'Leaf', rng.uniform(.12, .26), lambda q, y0=-.05-out*.5: [a+(b-a)*min(1, max(0, (y0-q.y)*2.6+.25)) for a, b in zip((.20, .27, .20), (1.05, 1.05, .85))], tn)
for deg, h, d, n in ((45, 1.6, 1.2, 6), (22.5, 4.6, 3.0, 8), (-22.5, 8.3, 4.5, 9), (-45, 9.3, 5, 9), (202.5, 6.8, 4, 9), (157.5, 1.5, 1.2, 6), (135, 1.6, 1.3, 6)): ivy(polar(12.5, deg), n, 4.8, h, d)
ivy(F @ T(-3.2, -1.72), 9, 2, 8.9, 4.5); ivy(F @ T(3.5, -1.72), 6, 1.4, 8.9, 3.5); ivy(A @ T(-5.35, -1.05), 9, 2.0, 9.6, 5.5); ivy(A @ T(5.35, -1.05), 8, 2.0, 7.4, 4)
for i in range(16):
    a = math.radians(rng.uniform(15, 85)); r = W/2; ivy(A @ T(-r*math.cos(a), rng.uniform(-.8, .6), AH+.3+r*math.sin(a)), 1, .1, 0, rng.uniform(.6, 2.2))
def grass(x, y, k=1.0, z=0):
    for q in range(2): a = rng.uniform(0, 3.14); card((x, y, z-.02), (rng.uniform(-.1, .1), rng.uniform(-.1, .1), 1), (math.cos(a), math.sin(a), 0), rng.uniform(.36, .7)*k, rng.choice(IVY), .16, None, 1, rng.choice(TUFT), 'Turf')
    return
n = 0
while n < 420:
    a = rng.uniform(0, TAU); r = 14.2-abs(rng.gauss(0, 2.1)); x, y = r*math.cos(a), r*math.sin(a)
    if r < 7.6 or (abs(x-10) < 1.8 and abs(y) < 2.6): continue
    if noise.noise(Vector((x*.45, y*.45, 3))) < -.02 or y < -10.5: continue
    grass(x, y); n += 1
    if n % 3 == 0:                                      # drifts of glowing flowers, one color to each patch
        col = (hexc('9FE8FF'), hexc('C9A8FF'), hexc('FFF4E0'), hexc('8FC8FF'))[int((noise.noise(Vector((x*.22, y*.22, 9)))+1)*2) % 4]; h = rng.uniform(.4, .78)
        for q in range(2): a = rng.uniform(0, 3.14); card((x+rng.gauss(0, .16), y+rng.gauss(0, .16), -.02), (rng.uniform(-.12, .12), rng.uniform(-.12, .12), 1), (math.cos(a), math.sin(a), 0), h, col, .2, None, .5, SPIKE, 'Bloom')
# torn banners
def banner(M, w, h, col, seed):
    nx, nz = 4, 9; v = []; uv = []; wd = []
    for j in range(nz+1):
        for i in range(nx+1):
            t = j/nz; tear = (.0 if j < nz else (.0, .5, .12, .62, .2)[(i+seed) % 5])
            v.append(((i/nx-.5)*w*(1-.08*t), -.06*math.sin(i*1.7+j*.6)-.02, -(t+tear*.18)*h)); uv.append((i/nx, 1-t)); wd.append(t*.35)
    K.add('Cloth', v, [(j*(nx+1)+i, (j+1)*(nx+1)+i, (j+1)*(nx+1)+i+1, j*(nx+1)+i+1) for j in range(nz) for i in range(nx)], M, col=col, wind=wd, uv=uv)
    K.tube('Wood', [(-w*.6, 0, .02), (w*.6, 0, .02)], .045, 6, M, col=WOOD)
for s in (-1, 1): banner(F @ T(s*2.75, -1.74, 8.9), 1.15, 4.4, hexc('7A2A34'), s+1)
for deg, z in ((-20, 5.1), (231, 5.1)): banner(polar(8.75, deg) @ T(z=z), .95, 3.0, hexc('7A2A34'), deg % 3)

# ================================================================ the land: one continuous surface from the courtyard to the mountains
from terrain import *; from mathutils.bvhtree import BVHTree
def fcol(h): return hexc(h)
na, nr = 216, 74; v = []
for j in range(nr+1):
    r = 13.6*(3450/13.6)**(j/nr)
    for i in range(na): a = TAU*(i+.5*(j % 2))/na; x, y = r*math.cos(a), r*math.sin(a); v.append((x, y, height(x, y)))
f = []
for j in range(nr):
    for i in range(na):
        a, b, d, e = j*na+i, j*na+(i+1) % na, (j+1)*na+i, (j+1)*na+(i+1) % na; f += [(a, d, b), (b, d, e)] if j % 2 == 0 else [(a, d, e), (a, e, b)]
LAND = BVHTree.FromPolygons([Vector(p) for p in v], f)
def drop(x, y):                                        # exact height of the mesh, so nothing floats or sinks
    q = LAND.ray_cast(Vector((x, y, 900)), Vector((0, 0, -1)))[0]; return q.z if q else height(x, y)
road = along(ROAD, 5)
def ground(x, y, z):
    """Tint, and how bare the soil is (alpha). Rock, snow and woods are decided per pixel in the shader."""
    g = nz(x, y, 60, 4); r = math.hypot(x, y); t = Vector(hexc('E8E4CC')).lerp(Vector(hexc('F4E0B4')), sm(-.2, .5, g)).lerp(Vector(hexc('C8DCD0')), sm(.0, .5, nz(x, y, 140, 8)))
    return (*t, max(.85*(1-sm(1, 6, z-WATER)), .9*(1-sm(13.5, 18, math.hypot(x*1.02, y+28)+4*nz(x, y, 7, 3))), 1-sm(1.5, 4.2, min((Vector((x, y))-p).length for p in road)+1.4*nz(x, y, 4, 2)) if r < 130 else 0))
g = K.g.setdefault('Land', dict(v=[], f=[], uv=[], c=[])); g['v'] += v; g['c'] += [ground(*p) for p in v]; g['f'] += [list(q) for q in f]; FIRE = [q for q in json.load(open(os.path.join(OUT, 'campfires.json')))['fires']]+[(p.x+3, p.y, 0, .6, 0) for p in road[2::4] if 24 < p.length < 200]
def glow(x, y): return tuple(min(4, sum(s*1.5/(1+((x-a)**2+(y-b)**2)*.16) for a, b, _, s, c in FIRE if c == k and (x-a)**2+(y-b)**2 < 500)) for k in (0, 1))      # campfire light on the ground: u warm, v cold
GL = [glow(p[0], p[1]) if math.hypot(p[0], p[1]) < 220 else (0, 0) for p in v]; g['uv'] += [[GL[i] for i in q] for q in f]
# --- water: the lake and the river that leaves it, all at one level
v = [(10, 330, WATER)]; N = 56
for k in (.45, .8, 1.16): v += [(10+238*k*math.cos(TAU*i/N), 330+158*k*math.sin(TAU*i/N), WATER) for i in range(N)]
K.add('Water', v, [(0, 1+i, 1+(i+1) % N) for i in range(N)]+[(1+j*N+i, 1+(j+1)*N+i, 1+(j+1)*N+(i+1) % N, 1+j*N+(i+1) % N) for j in range(2) for i in range(N)], uv=[(0, 0)]+[(k, 0) for k in (.45, .8, 1.16) for _ in range(N)])
def strip(P, w, lift, mat, col, mask=0, flat=None, uv=None):
    """A ribbon laid over the land."""
    vv = []; uu = []; L = 0
    for i, p in enumerate(P):
        d = (P[min(i+1, len(P)-1)]-P[max(0, i-1)]).normalized(); s = Vector((-d.y, d.x)); W = w(i/(len(P)-1)) if callable(w) else w; L += (p-P[i-1]).length if i else 0
        for q in (1, 0, -1): a = p.xy+s*W*q; vv.append((a.x, a.y, flat if flat is not None else drop(a.x, a.y)+(lift(p) if callable(lift) else lift))); uu.append((.5+q*.5, L/9))
    K.add(mat, vv, [(3*i+q, 3*i+q+1, 3*i+q+4, 3*i+q+3) for i in range(len(P)-1) for q in (0, 1)], col=col, mask=mask, uv=uu)
strip(along(RIVER, 24), 30, 0, 'Water', (1, 1, 1), flat=WATER)
strip([p for p in road if p.length > 118], lambda t: 3.4-.8*t, lambda p: .10+.0022*p.length, 'Far', fcol('B8A890'))
torches = [p for i, p in enumerate(road) if i % 4 == 2 and p.length > 24]
for i, p in enumerate(torches):
    d = Vector((1, 0)); z = drop(p.x+3, p.y); k = 1+p.length/260; K.box('Far', .12*k, .12*k, 2.2*k, T(p.x+3, p.y, z-.2), col=fcol('5A4A44')); K.box('Far', .26*k, .26*k, .42*k, T(p.x+3, p.y, z+2.0*k), col=hexc('FFB040'), mask=1)
way = [(p.x+3, p.y, drop(p.x+3, p.y)+2.3*(1+p.length/260), min(3.6, .8+p.length*.007)) for p in torches]
# --- the arched bridge where the road crosses the river
i0 = min(range(len(road)), key=lambda i: min((road[i]-q).length for q in along(RIVER, 6))); c = road[i0]; d = (road[i0+3]-road[i0-3]).normalized(); B = T(c.x, c.y, WATER+7.5) @ R(math.degrees(math.atan2(d.y, d.x)))
K.slab('Far', [(-44, -16), (44, -16), (44, -2.4), (22, .4), (0, 1.3), (-22, .4), (-44, -2.4)], [[(x*1.0+s, z) for x, z in arch_hole(15, -15.5, -8.2, 6)] for s in (-22, 0, 22)], 7, B, col=fcol('B4B0B0'), uvs=.08)
for s in (-1, 1): [K.box('Far', 2.4, .8, 1.5, B @ T(-40+i*5, s*3.3, 1.1-abs(i-8)**1.6*.10), col=fcol('BCB8B8')) for i in range(17)]
# --- waterfalls: each one finds its own way down the mountain
def fall(x, y, w):
    P = [Vector((x, y))]
    for _ in range(90):
        x, y = P[-1]; e = 7; g = Vector((height(x-e, y)-height(x+e, y), height(x, y-e)-height(x, y+e))); g = g.normalized() if g.length > .01 else Vector((0, -1)); g = (g*.75+(P[-1]-P[-2]).normalized()*.45 if len(P) > 1 else g).normalized(); P.append(P[-1]+g*12)
        if height(*P[-1]) < WATER+3 or lake(*P[-1]) < 1.0: break
    vv = []; uu = []; H0, H1 = height(*P[0]), height(*P[-1])
    for i, p in enumerate(P): d = (P[min(i+1, len(P)-1)]-P[max(0, i-1)]).normalized(); s = Vector((-d.y, d.x)); W = w*(.55+.6*i/len(P)); z = max(drop(*(p+s*W*.5)), drop(*(p-s*W*.5)), drop(*p))+2.2; vv += [(*(p+s*W), z), (*(p-s*W), z)]; uu += [(0, .06+.45*i/len(P)), (1, .06+.45*i/len(P))]
    K.add('Fall', vv, [(2*i, 2*i+1, 2*i+3, 2*i+2) for i in range(len(P)-1)], uv=uu, col=(.8, .9, 1), mask=1)
for a, r, w in (): fall(r*math.cos(math.radians(a)), r*math.sin(math.radians(a)), w)
# --- the first misforged blade, fallen from the sky. The enemy city mines it.
G = T(18, 640, 0); STEEL, EDGE = fcol('8C9BBC'), fcol('C8D6F0'); HOT = hexc('FF8A30')
def blade(M, z0, z1, w0, w1, jag0, jag1, seed):
    r = random.Random(seed); n = 10
    cut = lambda z, w, j: [(x*w, z+(r.uniform(-1, 1)*j)) for x in [-1+2*i/n for i in range(n+1)]]
    lo, hi = cut(z0, w0, jag0), cut(z1, w1, jag1)
    prof = lambda x, w: 14*(1-abs(x/w))**.8 if abs(x) > w*.3 else 8
    m = 9; rows = [[(lo[i][0]+(hi[i][0]-lo[i][0])*j/m, lo[i][1]+(hi[i][1]-lo[i][1])*j/m) for i in range(n+1)] for j in range(m+1)]; wd = lambda j: w0+(w1-w0)*j/m
    for s in (-1, 1):
        for i in range(n):
            for j in range(m):
                q = [(j, i), (j, i+1), (j+1, i+1), (j+1, i)]; v = [(rows[a][b][0], s*prof(rows[a][b][0], wd(a)), rows[a][b][1]) for a, b in q]; h = max(0, 1-((m-j) if jag1 else j)/3.2)**2; b_ = Vector(EDGE if i in (0, n-1) else fcol('5E6A88') if 3 <= i <= 6 else STEEL)*r.uniform(.72, 1.08)
                K.add('Far', v, [(0, 1, 2, 3) if s < 0 else (3, 2, 1, 0)], M, col=tuple(b_.lerp(Vector(hexc('FF7A38')), h*.45)), uv=[(p[0]/300, p[2]/300) for p in v], wind=[h*.12]*4)
    for pts, w, up in ((lo, w0, False), (hi, w1, True)):   # molten break
        if (jag1 if up else jag0) < 1: continue
        v = [(x, -prof(x, w), z) for x, z in pts]+[(x, prof(x, w), z) for x, z in pts]; ff = [(i, i+1, n+2+i, n+1+i) for i in range(n)]
        K.add('Far', v, ff if up else [q[::-1] for q in ff], M, col=HOT, mask=1, uv=[(0, 0)]*len(v))
        k = 7 if up else -7; v = [(x, -prof(x, w)-.5, z+(1.5 if up else -1.5)) for x, z in pts]+[(x*.99, -prof(x, w)-.5, z-k*r.uniform(.5, 1.9)) for x, z in pts]
        K.add('Far', v, [q[::-1] if up else q for q in ff], M, col=HOT, uv=[(0, 0)]*len(v), wind=[1]*(n+1)+[0]*(n+1))
    x = r.uniform(-6, 6); z = z0+(z1-z0)*.08; pts = []
    while z < z1*.97-8 or len(pts) < 3: pts.append((x, z)); x = max(-w0*.5, min(w0*.5, x+r.uniform(-14, 14))); z += r.uniform(9, 20)
    v = []
    for i, (x, z) in enumerate(pts): t = .95*(1-i/len(pts))+.25; v += [(x-t, -14.2, z), (x+t, -14.2, z)]
    K.add('Far', v, [(2*i, 2*i+1, 2*i+3, 2*i+2) for i in range(len(pts)-1)], M, col=HOT, mask=.95, uv=[(0, 0)]*len(v))
    for x, z in pts[1:-1]:
        for _ in range(2): a = r.uniform(-1.2, 1.2)+(0 if r.random() < .5 else math.pi); L = r.uniform(4, 13); e = (x+L*math.cos(a), z+L*math.sin(a)*.8); q = (e[0]+L*.5*math.cos(a+.7), e[1]+L*.5*math.sin(a+.7)); K.add('Far', [(x, -14.2, z-.5), (x, -14.2, z+.5), (e[0], -14.2, e[1]+.25), (e[0], -14.2, e[1]-.25), (q[0], -14.2, q[1])], [(0, 3, 2, 1), (3, 4, 2)] if math.cos(a) > 0 else [(0, 1, 2, 3), (3, 2, 4)], M, col=HOT, mask=.8, uv=[(0, 0)]*5)
blade(G @ T(-14) @ R(12, 'Y'), -110, 62, 27, 25.5, 0, 13, 3)
U = G @ T(-9, 0, 6) @ R(16, 'Y')
blade(U, 74, 212, 25, 23, 12, 0, 5)
K.loft('Far', [[(X, y*k, Z+z*k) for y, z in ((-12, -4), (12, -4), (12, 15), (-12, 15))] for X, k, Z in ((-84, .1, 176), (-79, .4, 184), (-66, .62, 194), (-44, .72, 203), (-17, .85, 208), (-15, 1.3, 207), (15, 1.3, 207), (17, .85, 208), (44, .72, 203), (66, .62, 194), (79, .4, 184), (84, .1, 176))], U, col=fcol('A89880'), uvs=.06)
K.lathe('Far', [(6.5, 222), (7.5, 226), (6, 230), (7, 246), (6, 250), (6.6, 268), (5.5, 272), (6, 290), (8.5, 292), (8.5, 297)], 8, U, col=fcol('6A5A66'), uvs=.06)
K.lathe('Far', [(1, 0), (8.5, 7), (1, 14)], 6, U @ T(0, -16, 208), col=HOT, mask=1, uvs=.06)
K.tube('Far', [(13.5*math.sin(TAU*i/12), 0, 310-13.5*math.cos(TAU*i/12)) for i in range(13)], 4, 6, U, col=fcol('A89880'), uvs=.06, cap=(False, False))    # ring pommel
for i in range(17):
    a = rng.uniform(0, TAU); d = rng.uniform(12, 52); s = rng.uniform(2, 8.5)
    P = G @ T(6+d*math.cos(a), rng.uniform(-25, 10), 82+d*.5*math.sin(a)+rng.uniform(-6, 26)) @ R(rng.uniform(0, 360), 'Y') @ R(rng.uniform(-30, 30), 'X')
    K.loft('Far', [[(-s*.5, 0, 0), (0, -s*.25, 0), (s*.6, 0, s*.2), (0, s*.25, 0)], [(-s*.2, 0, s*1.9), (0, -s*.12, s*1.7), (s*.3, 0, s*1.6), (0, s*.1, s*1.7)]], P, col=STEEL, uvs=.06, mask=0)
    K.add('Far', [(-s*.5, -.1, 0), (0, -s*.27, 0), (s*.6, -.1, s*.2), (0, -s*.2, s*.5)], [(0, 1, 3), (1, 2, 3)], P, col=HOT, mask=.9, uv=[(0, 0)]*4)

def lit(P, w, h, a=.7): K.box('Far', w, .4, h, P, col=rng.choice((hexc('FFB45A'), hexc('FF9A4A'), hexc('FFC880'))), mask=1 if rng.random() < a else .1)
def house(x, y, turn, k=1, roofs=('4A4468', '54465A', '3E4C6C'), wall_=('8E8794', '9C8F88')):
    z = drop(x, y)-1.2; w, l, h = rng.uniform(5, 7)*k, rng.uniform(7, 11)*k, rng.uniform(5, 8)*k; P = T(x, y, z) @ R(turn); K.box('Far', w, l, h, P, col=fcol(rng.choice(wall_)), uvs=.06)
    K.loft('Far', [[(-w/2-.8, -l/2-.6, h-.4), (w/2+.8, -l/2-.6, h-.4), (w/2+.8, l/2+.6, h-.4), (-w/2-.8, l/2+.6, h-.4)], [(-.05, -l/2-.6, h+w*.85), (.05, -l/2-.6, h+w*.85), (.05, l/2+.6, h+w*.85), (-.05, l/2+.6, h+w*.85)]], P, cap=(False, False), col=fcol(rng.choice(roofs)), uvs=.06)
    for u in (-1, 1): lit(P @ T(u*w*.24, -l/2-.08, h*.4), 1.1*k, 1.5*k, .8)
CX = Vector((-96, 572, drop(-96, 572)-6)); C = T(*CX) @ S(1.28); CITY0 = len(K.g['Far']['v']) if 'Far' in K.g else 0       # their citadel, on the shore beside the blade
WALL, TRIM, ROOF = fcol('A8A4B0'), fcol('C4BEC2'), fcol('54506A')
def arch_win(P, w, h, lit_=.66):
    """Tall round-topped window in a stone frame, some with a light inside."""
    pts = [(-w/2, 0), (w/2, 0), (w/2, h-w*.5), (w*.36, h-w*.15), (0, h), (-w*.36, h-w*.15), (-w/2, h-w*.5)]; on = rng.random() < lit_
    K.add('Far', [(x, -.12, z) for x, z in pts], [tuple(range(7))], P, col=rng.choice((hexc('FFB45A'), hexc('FFA24A'), hexc('FFC880'))) if on else (.05, .06, .10), mask=rng.uniform(.6, 1) if on else 0, uv=[(0, 0)]*7)
    for s in (-1, 1): K.box('Far', w*.16, .5, h*.78, P @ T(s*w*.58, -.1, -.1), col=TRIM, uvs=.1)
    K.box('Far', w*1.5, .8, w*.18, P @ T(0, -.2, -w*.2), col=TRIM, uvs=.1)
def spire(P, r, h, n=12):
    """Slate roof with flared eaves, hips and an iron finial."""
    K.lathe('Far', [(r*1.28, -.6), (r*1.22, 0), (r*.86, h*.2), (r*.52, h*.5), (r*.2, h*.82), (.12, h)], n, P, col=ROOF, uvs=.16); K.tube('Far', [(0, 0, h-1), (0, 0, h+r*.9)], .16, 4, P, col=TRIM); K.lathe('Far', [(.05, 0), (r*.1, r*.1), (.05, r*.2)], 5, P @ T(z=h+r*.3), col=hexc('D8B070'))
    for a in (-70, -110, 40) if h > 16 else (): D = P @ R(a+90) @ T(0, -r*.8, h*.2); K.box('Far', r*.34, r*.3, r*.36, D, col=WALL, uvs=.1); K.loft('Far', [[(-r*.24, -r*.2, r*.34), (r*.24, -r*.2, r*.34), (r*.24, r*.3, r*.34), (-r*.24, r*.3, r*.34)], [(-.02, -r*.2, r*.66), (.02, -r*.2, r*.66), (.02, r*.3, r*.66), (-.02, r*.3, r*.66)]], D, col=ROOF, uvs=.16); lit(D @ T(0, -r*.16, r*.08), r*.14, r*.22, .8)
def teeth(P, r, n, w, h, d):
    for i in range(n): K.box('Far', w, d, h, P @ R(360*i/n) @ T(0, -r), col=TRIM, uvs=.1)
def tower(x, y, r, h, roof, z=0, side=True):
    P = C @ T(x, y, z); n = 14 if r > 7 else 10; K.lathe('Far', [(r*1.28, -16), (r*1.2, 2), (r*1.04, 9), (r, 10), (r*.97, h-3)], n, P, col=WALL, uvs=.10)
    for q in (.30, .58, .82): K.lathe('Far', [(r*.99, h*q), (r*1.07, h*q+.25), (r*1.07, h*q+.9), (r*.99, h*q+1.2)], n, P, cap=(False, False), col=TRIM, uvs=.1)
    K.lathe('Far', [(r*.97, h-3.4), (r*1.2, h-.4), (r*1.2, h+2.2), (r*1.05, h+2.2)], n, P, col=WALL, uvs=.10); k = max(9, int(r*2)); teeth(P @ T(z=h-3), r*1.09, k, .55, 2.4, .9); teeth(P @ T(z=h+2.1), r*1.14, k, TAU*r*1.14/k*.55, 1.7, .8)
    if r > 5.5:
        for i in range(6): B = P @ R(60*i+15) @ T(0, -r*1.1); K.loft('Far', [[(-.9, -1.5, -14), (.9, -1.5, -14), (.9, 1.2, -14), (-.9, 1.2, -14)], [(-.8, -.9, h*.3), (.8, -.9, h*.3), (.8, 1.2, h*.3), (-.8, 1.2, h*.3)], [(-.7, .4, h*.42), (.7, .4, h*.42), (.7, 1.2, h*.42), (-.7, 1.2, h*.42)]], B, col=TRIM, uvs=.1)
    for i in range(int(h/8.5)):
        for a in (-8, -38, 26) if i % 2 else (-22, 12, -56): arch_win(P @ T(z=7+i*8.5) @ R(a) @ T(0, -r*1.005), .95, 3.2, .5)
    if roof: spire(P @ T(z=h+2.2), r*.98, roof, n)
    if side and r > 6.5:                                # little turrets growing out of the big ones
        for a in (-48, 40): Q = P @ T(z=h*.66) @ R(a) @ T(0, -r*1.08); K.lathe('Far', [(.2, -5), (r*.30, -1), (r*.32, 0), (r*.30, 9), (r*.36, 10), (r*.36, 11)], 8, Q, col=WALL, uvs=.1); spire(Q @ T(z=11), r*.32, r*1.25, 8); arch_win(Q @ T(0, -r*.31, 4), .7, 2.4, .7)
tower(0, 0, 12, 78, 46); tower(-20, 8, 7, 98, 34); tower(17, -12, 7.5, 54, 28); tower(29, 6, 6.6, 68, 30); tower(-32, -10, 7.5, 44, 26); tower(5, -29, 5, 33, 20, side=False); tower(-15, -27, 5, 38, 22, side=False); tower(41, -9, 5, 31, 19, side=False); tower(-45, 2, 5.5, 26, 18, side=False)
def hall(x, y, sx, sy, h, n):
    """Great hall: buttressed walls, a row of tall windows, steep roof with dormers."""
    P = C @ T(x, y); K.box('Far', sx, sy, h+12, P @ T(z=-12), col=WALL, uvs=.10); K.box('Far', sx+1.2, sy+1.2, .9, P @ T(z=h-.6), col=TRIM, uvs=.1); K.box('Far', sx+.8, sy+.8, .7, P @ T(z=h*.42), col=TRIM, uvs=.1)
    K.loft('Far', [[(-sx/2-1.2, -sy/2-1.2, h), (sx/2+1.2, -sy/2-1.2, h), (sx/2+1.2, sy/2+1.2, h), (-sx/2-1.2, sy/2+1.2, h)], [(-sx/2, -sy*.18, h+sy*.62), (sx/2, -sy*.18, h+sy*.62), (sx/2, sy*.18, h+sy*.62), (-sx/2, sy*.18, h+sy*.62)], [(-sx/2+1, -.1, h+sy*.86), (sx/2-1, -.1, h+sy*.86), (sx/2-1, .1, h+sy*.86), (-sx/2+1, .1, h+sy*.86)]], P, col=ROOF, uvs=.16)
    for i in range(n+1): X = -sx/2+sx*i/n; K.loft('Far', [[(X-.6, -sy/2-1.9, -10), (X+.6, -sy/2-1.9, -10), (X+.6, -sy/2, -10), (X-.6, -sy/2, -10)], [(X-.5, -sy/2-1.1, h*.7), (X+.5, -sy/2-1.1, h*.7), (X+.5, -sy/2, h*.7), (X-.5, -sy/2, h*.7)], [(X-.4, -sy/2-.1, h*.82), (X+.4, -sy/2-.1, h*.82), (X+.4, -sy/2, h*.82), (X-.4, -sy/2, h*.82)]], P, col=TRIM, uvs=.1); K.lathe('Far', [(.5, 0), (.3, .8), (.05, 3)], 4, P @ T(X, -sy/2-.6, h*.82), col=TRIM)
    for i in range(n):
        X = -sx/2+sx*(i+.5)/n; arch_win(P @ T(X, -sy/2-.02, h*.50), sx/n*.36, h*.38, .8); arch_win(P @ T(X, -sy/2-.02, h*.14), sx/n*.26, h*.2, .5)
        if i % 2: D = P @ T(X, -sy/2+.3, h+sy*.10); K.box('Far', 1.9, 2.4, 2.4, D, col=WALL, uvs=.1); K.loft('Far', [[(-1.4, -1.5, 2.3), (1.4, -1.5, 2.3), (1.4, 2, 2.3), (-1.4, 2, 2.3)], [(-.05, -1.5, 4.4), (.05, -1.5, 4.4), (.05, 2, 4.4), (-.05, 2, 4.4)]], D, col=ROOF, uvs=.16); lit(D @ T(0, -1.3, .6), .8, 1.3, .8)
hall(8, -14, 38, 15, 32, 7); hall(-16, -11, 26, 20, 28, 5); hall(24, -1, 26, 16, 38, 5); hall(-36, 0, 22, 14, 19, 4)
Q = C @ T(-5, -29); K.slab('Far', [(-6, -14), (6, -14), (6, 27), (-6, 27)], [arch_hole(7, .5, 13, 10)], 8, Q, col=WALL, uvs=.1)           # the great forge hall: a furnace mouth you can see across the lake
K.add('Far', [(-3.6, 1, .4), (3.6, 1, .4), (3.6, 1, 17), (-3.6, 1, 17)], [(0, 1, 2, 3)], Q, col=hexc('FF7A2C'), mask=.7, uv=[(0, 0)]*4); K.add('Far', [(-3.2, .9, .4), (3.2, .9, .4), (2.2, .9, 6), (0, .9, 9.5), (-2.2, .9, 6)], [(0, 1, 2, 3, 4)], Q, col=hexc('FFC060'), mask=.95, uv=[(0, 0)]*5)
for i in range(11): a, b = math.pi*(i+.04)/11, math.pi*(i+.96)/11; K.loft('Far', [[(q_*math.cos(t), y_, 13+q_*math.sin(t)) for q_, t in ((3.5, a), (4.9, a), (4.9, b), (3.5, b))] for y_ in (0, -4.8)], Q, col=TRIM, uvs=.1)
for z_ in (18.6, 26.4): K.box('Far', 13, 9, .9, Q @ T(z=z_), col=TRIM, uvs=.1)
for i in range(7): K.box('Far', 1.1, .9, 1.7, Q @ T(-5.6+i*1.87, -4.2, 27.2), col=TRIM)
for s in (-1, 0, 1): arch_win(Q @ T(s*3.3, -4.05, 20.4), 1.5, 4.4, 1)
for s in (-1, 1): K.lathe('Far', [(1.9, 20), (1.5, 40), (1.9, 41), (1.9, 43), (1.4, 43)], 8, Q @ T(s*4, 3), col=WALL, uvs=.1); way.append((*(Q @ Vector((s*4, 3, 44))), 9))
K.lathe('Far', [(.1, -5), (2.4, 0), (.1, 7)], 6, C @ T(-20, 8, 150), col=hexc('A67CFF'), mask=1); way.append((*(C @ Vector((-20, 8, 151))), 14))
for i in range(5): a = TAU*i/5; K.lathe('Far', [(.05, -1.6), (.6, 0), (.05, 2)], 5, C @ T(-20+7*math.cos(a), 8+7*math.sin(a), 148+2*math.sin(a*2)), col=hexc('8AB4FF'), mask=.9)
for (a, b, z) in (((0, 0), (-20, 8), 60), ((17, -12), (29, 6), 44)):                                     # covered bridges between towers
    d = Vector((b[0]-a[0], b[1]-a[1])); M = C @ T((a[0]+b[0])/2, (a[1]+b[1])/2, z) @ R(math.degrees(math.atan2(d.y, d.x))); K.box('Far', d.length, 2.6, 3.2, M, col=TRIM, uvs=.1); K.loft('Far', [[(-d.length/2, -1.7, 3.1), (d.length/2, -1.7, 3.1), (d.length/2, 1.7, 3.1), (-d.length/2, 1.7, 3.1)], [(-d.length/2, -.05, 5.2), (d.length/2, -.05, 5.2), (d.length/2, .05, 5.2), (-d.length/2, .05, 5.2)]], M, col=ROOF, uvs=.16); [lit(M @ T(q*d.length*.25, -1.4, 1), .7, 1.4, .9) for q in (-1, 0, 1)]
n = 0
while n < 96:                                          # a town that lives off the metal: homes, workshops, forge stacks
    x, y = rng.uniform(-150, 165), rng.uniform(498, 625); q = math.hypot((x-8)/160, (y-580)/80)
    if q > 1 or lake(x, y) < 1.13 or math.hypot(x-CX.x, y-CX.y) < 50 or abs(x-10) < 26 and y > 590: continue
    house(x, y, rng.uniform(-30, 30), rng.uniform(1.2, 1.9), ('3E3650', '4A3A48', '3A3E58'), ('8A8090', '94867E')); n += 1
    if n % 11 == 0: z = drop(x, y); K.lathe('Far', [(3.4, 0), (2.4, 20), (2.9, 21), (2.9, 24)], 8, T(x+7, y, z), col=fcol('8A8490'), uvs=.06); K.lathe('Far', [(2.3, 23.6), (.1, 24.4)], 8, T(x+7, y, z), cap=(False, True), col=hexc('FF8A3A'), mask=1); way.append((x+7, y, z+26, 9))
P = [(-164+330*i/26, 502+16*math.cos((i/26-.5)*5)+rng.uniform(-1, 1)) for i in range(27)]    # town wall along the water, with towers, walk and teeth
for i, ((ax, ay), (bx, by)) in enumerate(zip(P, P[1:])):
    L = math.dist((ax, ay), (bx, by)); z = max(WATER+1, min(drop(ax, ay), drop(bx, by)))-4; M = T((ax+bx)/2, (ay+by)/2, z) @ R(math.degrees(math.atan2(by-ay, bx-ax)))
    if not -22 < (ax+bx)/2 < -4:
        K.loft('Far', [[(-L/2-.5, -2.9, 0), (L/2+.5, -2.9, 0), (L/2+.5, 2, 0), (-L/2-.5, 2, 0)], [(-L/2-.5, -2, 7), (L/2+.5, -2, 7), (L/2+.5, 2, 7), (-L/2-.5, 2, 7)], [(-L/2-.5, -2, 15), (L/2+.5, -2, 15), (L/2+.5, 2, 15), (-L/2-.5, 2, 15)]], M, col=WALL, uvs=.1); K.box('Far', L+1, 5, 1, M @ T(z=14.6), col=TRIM, uvs=.1)
        for q in range(6): K.box('Far', L/6*.55, .8, 1.7, M @ T(-L/2+L*(q+.5)/6, -2.1, 15.6), col=TRIM, uvs=.1); K.box('Far', .5, .7, 1.4, M @ T(-L/2+L*(q+.5)/6, -2.3, 13.2), col=TRIM)
        for q in (-1, 1): K.loft('Far', [[(q*L*.25-.8, -4, 0), (q*L*.25+.8, -4, 0), (q*L*.25+.8, -1.9, 0), (q*L*.25-.8, -1.9, 0)], [(q*L*.25-.6, -2.2, 11), (q*L*.25+.6, -2.2, 11), (q*L*.25+.6, -1.9, 11), (q*L*.25-.6, -1.9, 11)]], M, col=TRIM, uvs=.1)
        if rng.random() < .7: lit(M @ T(rng.uniform(-3, 3), -2.7, 11.4), .5, .8, 1)
    if i % 4 == 0 or i in (11, 13):
        Q = T(ax, ay, z); K.lathe('Far', [(6, 0), (5, 6), (4.8, 21), (6, 24), (6, 27), (5.4, 27)], 10, Q, col=WALL, uvs=.1); teeth(Q @ T(z=21.4), 5.3, 12, .5, 2.2, .8); teeth(Q @ T(z=27), 5.7, 10, 1.7, 1.5, .7); K.lathe('Far', [(4.95, 13), (5.3, 13.2), (5.3, 13.8), (4.95, 14)], 10, Q, cap=(False, False), col=TRIM); spire(Q @ T(z=28), 4.6, 13, 10)
        for a_, h_ in ((-14, 9), (20, 16), (-30, 17)): arch_win(Q @ T(z=h_) @ R(a_) @ T(0, -4.95), .8, 2.6, .75)
gx = -13; gy = 500; z = max(WATER+1, drop(gx, gy))-3; Q = T(gx, gy, z)              # the water gate, with a causeway of torches
K.slab('Far', [(-10, 0), (10, 0), (10, 24), (-10, 24)], [arch_hole(7, .01, 8.5, 8)], 7, Q, col=WALL, uvs=.1); K.box('Far', 21.5, 8, 1.2, Q @ T(z=23.4), col=TRIM, uvs=.1); K.add('Far', [(-3.4, 2.8, 0), (3.4, 2.8, 0), (3.4, 2.8, 12), (-3.4, 2.8, 12)], [(0, 1, 2, 3)], Q, col=hexc('FF9A48'), mask=.75, uv=[(0, 0)]*4)
for i in range(8): K.box('Far', 1.5, 1, 1.8, Q @ T(-9.2+i*2.63, -3.6, 24.6), col=TRIM)
for i in range(5): arch_win(Q @ T(-7+i*3.5, -3.55, 15.5), 1.1, 3.6, .9)
for i in range(6): K.box('Far', .2, .2, 11.5, Q @ T(-3+i*1.2, -2.6, 1.5), col=(.10, .10, .14))
for x in (-34, 22, 48):                                # wooden piers, moored boats, lamps mirrored in the lake
    for q in range(6): K.box('Far', 3.4, 5.2, .5, T(x, 484-q*5.2, WATER+1.6), col=fcol('8A7464')); [K.box('Far', .5, .5, 6, T(x+s*1.5, 484-q*5.2, WATER-3.6), col=fcol('6A584C')) for s in (-1, 1)]
    way.append((x, 457, WATER+4.6, 3.2)); K.box('Far', .25, .25, 3, T(x, 457, WATER+2), col=fcol('5A4A44')); K.box('Far', .7, .7, .9, T(x, 457, WATER+4.8), col=hexc('FFB040'), mask=1)
def boat(x, y, a, k, sail):
    B = T(x, y, WATER) @ R(a) @ S(k); K.loft('Far', [[(u*w, q*5, z) for u, z in ((-1, 1.6), (-.7, .3), (0, -.4), (.7, .3), (1, 1.6))] for q, w in ((-1, .1), (-.6, 1.1), (0, 1.5), (.7, 1.3), (1, .9))], B, closed=False, col=fcol('6E5A4C')); K.loft('Far', [[(u*w, q*5, z) for u, z in ((1, 1.6), (.7, .3), (0, -.4), (-.7, .3), (-1, 1.6))] for q, w in ((-1, .1), (-.6, 1.1), (0, 1.5), (.7, 1.3), (1, .9))], B, closed=False, col=fcol('4A3C34')); K.box('Far', .22, .22, 9, B, col=fcol('5A4A40')); K.box('Far', .5, .5, .6, B @ T(0, 4, 2.6), col=hexc('FFB45A'), mask=1); way.append((x, y, WATER+3, 2.2))
    if sail: v = [(u*2.6*(1-.2*t), -.3-1.1*math.sin(math.pi*(t*.8+.1))*(1-u*u*.6), 2.4+5.8*t) for t in (0, .33, .66, 1) for u in (-1, -.5, 0, .5, 1)]; f = [(j*5+i, j*5+i+1, j*5+i+6, j*5+i+5) for j in range(3) for i in range(4)]; K.add('Far', v, f+[q[::-1] for q in f], B, col=fcol('B8A8A0'), uvs=.2)
for q in ((-39, 470, 80, 1, 0), (-28, 464, 95, 1, 0), (28, 472, 85, 1.1, 0), (54, 465, 100, 1, 0), (-60, 380, 40, 1.2, 1), (74, 335, -30, 1.2, 1), (20, 268, 75, .9, 0), (-108, 300, 20, .9, 0)): boat(*q)
g = K.g['Far']                                         # their fires light the city from below
for i in range(CITY0, len(g['v'])):
    x, y, z = g['v'][i]; c = g['c'][i]
    if c[3] < .1: h = max(0, z-drop(x, y)); w = .95*math.exp(-h/26)+.16; g['c'][i] = (min(1, c[0]*(1+.75*w)), min(1, c[1]*(1+.18*w)), c[2]*(1-.25*w), c[3]+w*.05)
for x0, y0, x1, y1, w in ((20, 622, 34, 560, 2.6), (6, 624, -26, 566, 2.2), (30, 620, 92, 572, 2.2)): strip([Vector((x0+(x1-x0)*i/9+5*math.sin(i*1.1), y0+(y1-y0)*i/9)) for i in range(10)], w, 1.6, 'Far', HOT, .95)      # molten metal led from the blade to the forges
for i in range(26):                                    # their fields, in strips along the shore
    x, y = -235+rng.uniform(-60, 45), 470+rng.uniform(-70, 60)
    if lake(x, y) > 1.2 and min((Vector((x, y))-p).length for p in road) > 9: M = R(rng.choice((12, 102))); a, b = rng.uniform(9, 14), rng.uniform(16, 28); q = [M @ Vector((u*a, w*b, 0)) for u, w in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; K.add('Far', [(x+p.x, y+p.y, drop(x+p.x, y+p.y)+1.0) for p in q], [(0, 1, 2, 3)], col=fcol(rng.choice(('A89A5C', '8A9A5A', 'B8A468', '7A8A5C'))), uv=[(p.x/9, p.y/9) for p in q])
for i in range(40):                                    # a quiet village on the near shore: the people you protect
    a = rng.uniform(0, TAU); q = 44*math.sqrt(rng.random()); x, y = VILLAGE[0]+q*math.cos(a), VILLAGE[1]+q*math.sin(a)*.8
    if lake(x, y) > 1.12: house(x, y, rng.uniform(-35, 35), .95)
x, y = VILLAGE[0]+4, VILLAGE[1]+10; z = drop(x, y)-2; K.lathe('Far', [(6, 0), (5, 4), (4.6, 24), (6, 26), (6, 30)], 9, T(x, y, z), col=fcol('9296A8'), uvs=.06); K.lathe('Far', [(6.8, 30), (.2, 40)], 9, T(x, y, z), col=fcol('5A6078'), uvs=.06); lit(T(x, y-4.8, z+17), 2.4, 4, 1)
# --- woods, blossom groves and meadow
def pine(M, k):
    i = rng.randrange(4); h = (19.2, 19.2, 18.9, 20.1)[i]*rng.uniform(.75, 1.2); w = h*(.172, .172, .164, .164)[i]; c = [q*rng.uniform(.8, 1.15) for q in (.86, .9, .86)]; a = rng.uniform(0, 3.14); u = FIRS[i]
    for k in (0, math.pi/2): x, y = math.cos(a+k)*w, math.sin(a+k)*w; K.add('Pine', [(-x, -y, 0), (x, y, 0), (x, y, h), (-x, -y, h)], [(0, 1, 2, 3)], M, col=c, uv=[(u[0], u[1]), (u[2], u[1]), (u[2], u[3]), (u[0], u[3])])
def clear(x, y, d=7): return lake(x, y) > 1.12 and min((Vector((x, y))-p).length for p in road) > d and math.hypot(x, y+28) > 21 and math.hypot(x-VILLAGE[0], y-VILLAGE[1]) > 48 and not (-165 < x < 170 and 490 < y < 640)
n = 0
while n < 2300:
    a = rng.uniform(0, TAU); r = 36*(1000/36)**(rng.random()**.8); x, y = r*math.cos(a), r*math.sin(a); z = height(x, y)
    if nz(x, y, 75, 1) < (-.02 if y < -30 or abs(x) > 90 else .22) or z > 95 or z < WATER+2 or not clear(x, y): continue
    if abs(x) < 26 and 0 < y < 190: continue               # keep the view to the lake open
    pine(T(x, y, drop(x, y)-.5), 1); n += 1
n = 0
while n < 70:                                          # blossom groves by the water and along the road
    a = rng.uniform(5, 175); r = rng.uniform(42, 330); x, y = r*math.cos(math.radians(a)), r*math.sin(math.radians(a))
    if not clear(x, y, 6) or abs(x) < 15 and y < 170 or nz(x, y, 60, 3) < .02: continue
    z = drop(x, y); h = rng.uniform(5.5, 9)*(1+r/500); K.tube('Far', [(x, y, z-.4), (x+h*.06, y, z+h*.28), (x-h*.04, y, z+h*.55)], lambda t: h*.045*(1-.6*t), 5, col=fcol('5A4A4E')); c = rng.choice((hexc('FFFFFF'), hexc('FFDCE8'), hexc('F4D8FF')))
    for i in range(6): b = TAU*i/6+rng.random(); card((x+h*.05*math.cos(b), y+h*.05*math.sin(b), z+h*.42), (math.cos(b)*.8, math.sin(b)*.8, rng.uniform(.25, 1.1)), (rng.uniform(-1, 1), rng.uniform(-1, 1), .4), h*rng.uniform(.5, .66), c, .2, None, 1.05, rng.choice((BLOOM, BLOOM2)), 'Bloom')
    n += 1
def meadow(r0, r1):
    """One closed layer of grass: overlapping rows around the courtyard, nearest first so the far ones are mostly hidden and cost little."""
    r = r0; n = 0
    while r < r1:
        k = (r/15)**.8; gap = .38*k; wide = 1.25*k**.75; m = int(TAU*r/(wide*.62)); a0 = rng.uniform(0, TAU)
        for i in range(m):
            a = a0+TAU*(i+rng.uniform(-.35, .35))/m; q = r+rng.uniform(-1.3, 1.3)*gap; x, y = q*math.cos(a), q*math.sin(a); edge = min((Vector((x, y))-p).length for p in road[-60:])-2.5-.8*nz(x, y, 3, 1); camp_ = math.hypot(x, y+28)-15.2-1.2*nz(x, y, 4, 2)
            if edge < 0 or camp_ < 0: continue
            low = min(1, .45+.4*min(edge, camp_)); f_ = nz(x, y, 13, 9); h = (.47+.15*nz(x, y, 9, 4)+.07*nz(x, y, 2.3, 7))*rng.uniform(.82, 1.2)*low*k**.25; b = a+rng.gauss(0, .30); lean = rng.uniform(.25, .75); up = (lean*math.cos(a)+rng.gauss(0, .1), lean*math.sin(a)+rng.gauss(0, .1), 1); face = (math.cos(b), math.sin(b), 0); g_ = ground(x, y, 0); tint = [min(1, c*rng.uniform(.90, 1.06)) for c in g_[:3]]; z = drop(x, y)-.03; n += 1
            card((x, y, z), up, face, h, tint, .22, None, wide/h, WIDE if f_ > .05 and rng.random() < .5 else SWARD, 'Turf')
            u = rng.random()
            if u < .045: card((x, y, z), up, face, h*rng.uniform(1.25, 1.7), tint, .22, None, 1, rng.choice(TUFT), 'Turf')            # a taller plant here and there
            elif f_ > -.04 and u < .20+.8*f_: card((x, y, z), up, face, h*rng.uniform(1.0, 1.45), (1, 1, 1), .22, None, 1, (TUFT[-1], TUFT[-2], PERI, WEED)[int((nz(x, y, 17, 12)+1)*3+rng.random()) % 4], 'Turf')      # drifts of wild flowers
            elif u > .992: card((x, y, z), up, face, h*1.2, (1, 1, 1), .12, None, 2, FERN, 'Turf')
        r += gap
    print('MEADOW', n)
meadow(14.4, 62)
for i in range(46):                                    # scanned boulders, sunk into the turf, each with its skirt of grass
    a = rng.uniform(0, TAU); r = rng.uniform(16.5, 60); x, y = r*math.cos(a), r*math.sin(a); s = rng.choice((.6, .9, 1.4, 2.2, 3.4))*rng.uniform(.8, 1.2)
    if min((Vector((x, y))-p).length for p in road[-60:]) < 2.6+s*.5 or math.hypot(x, y+28) < 17+s or (abs(x) < 10+y*.25 and y > 0 and s > .8): continue
    K.scan(T(x, y, drop(x, y)-s*.10) @ R(rng.uniform(0, 360)), s, col=PALE, mask=.3, vary=.12)
    for q in range(int(4+s*4)): b = rng.uniform(0, TAU); u = s*.46; px, py = x+u*math.cos(b), y+u*math.sin(b); card((px, py, drop(px, py)-.04), (math.cos(b)*.25, math.sin(b)*.25, 1), (math.cos(b), math.sin(b), 0), rng.uniform(.3, .55), rng.choice(IVY), .15, None, 1, rng.choice(TUFT), 'Turf')
# small life inside the walls: moss on ledges, ferns in corners, fallen leaves, dead twigs
for _ in range(90): a = rng.uniform(0, TAU); r = rng.uniform(10.6, 12.3); x, y = r*math.cos(a), r*math.sin(a); card((x, y, -.01), (0, 0, 1), (math.cos(a+rng.gauss(0, .5)), math.sin(a), 0), rng.uniform(.05, .10), (1, 1, 1), .0, None, 4, MOSS)
for _ in range(34):
    a = rng.uniform(0, TAU); r = rng.uniform(11.2, 12.1); x, y = r*math.cos(a), r*math.sin(a)
    if abs(x-11) > 2.4 or abs(y) > 2.6: [card((x, y, -.03), (rng.uniform(-.2, .2), rng.uniform(-.2, .2), 1), (math.cos(q), math.sin(q), 0), rng.uniform(.35, .6), (1, 1, 1), .10, None, 2 if c is FERN else 1, c) for c in (rng.choice((FERN, FERN, WEED, PERI)),) for q in (a, a+1.4)]
for _ in range(46):
    a = rng.uniform(0, TAU); r = rng.uniform(6.5, 12.4); x, y = r*math.cos(a), r*math.sin(a); b = rng.uniform(0, TAU); s = rng.uniform(.4, .8); u = LITTER if rng.random() < .8 else TWIG; h = s if u is LITTER else s*.25
    K.add('Leaf', [(x+s*p*math.cos(b)-h*w*math.sin(b), y+s*p*math.sin(b)+h*w*math.cos(b), .014+.01*rng.random()) for p, w in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, 1, 2, 3)], col=(.8, .8, .8), mask=0, uv=[(u[0], u[1]), (u[2], u[1]), (u[2], u[3]), (u[0], u[3])])
json.dump({'way': way}, open(os.path.join(OUT, 'way.json'), 'w'))

# ================================================================ save
near = K.build('Courtyard', angle=46, only=('Floor', 'Masonry', 'Stone', 'Scan', 'Wood', 'Metal', 'Bark', 'Tree', 'Bough', 'Ember', 'Ink'))
plants = K.build('Plants', only=('Leaf', 'Turf', 'Bloom', 'Cloth', 'Pine'), weld=False); glow = K.build('Glow', only=('Sigil', 'Glow'), weld=False)
far = K.build('Far', angle=42, only=('Land', 'Water', 'Far', 'Fall'), weld=False)
json.dump({'fires': fires}, open(os.path.join(OUT, 'fires.json'), 'w')); json.dump({'lamps': lamps}, open(os.path.join(OUT, 'lamps.json'), 'w'))
bpy.ops.object.select_all(action='DESELECT'); near.select_set(True); bpy.context.view_layer.objects.active = near
near.data.uv_layers.new(name='Light'); near.data.uv_layers['Light'].active = True
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.0012, area_weight=.0); bpy.ops.object.mode_set(mode='OBJECT')
total = 0
for o in (near, plants, glow, far):
    me = o.data; n = len(me.polygons); total += n; per = {}
    idx = np.zeros(n, int); me.polygons.foreach_get('material_index', idx)
    print(f'{o.name:10s} {n:6d} tris ', {m.name: int((idx == i).sum()) for i, m in enumerate(me.materials)})
print('TOTAL', total)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), 'environment.blend'))
unseen(near, YARD+WARD[::3], [(3, -9, 15)])      # after saving, so the light bake still sees whole walls
export(os.path.join(OUT, 'Environment.fbx'), [near, plants, glow, far])
