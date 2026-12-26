"""The dragon: rough forged pieces fused into one scaled body, with separate horns, claws, teeth and wing skin.
Run: blender -b -P dragon.py -- <Assets/Art/Models>"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sculpt import *
OUT = sys.argv[sys.argv.index('--')+1]; reset(); SIDES = (('L', 'Left', 1), ('R', 'Right', -1))
H = {n: hexc(c) for n, c in dict(rust='A87450', iron='8E94A0', dark='4A4C56', steel='C4CAD6', sky='8FA8D8', brass='D8A766', oak='B08A62', yew='C08050', hide='7A5642', black='3A3238', red='74283A', robe='38405C', trim='B89858', bone='B8A088').items()}
def el(rx, ry, z, n=10, y=0, x=0): return [(x+rx*math.cos(TAU*i/n), y+ry*math.sin(TAU*i/n), z) for i in range(n)]
def seg(a, b, back=(0, 1, 0)):
    a, b = V3(a), V3(b); z = (b-a).normalized(); y = V3(back); y = (y-z*y.dot(z)).normalized(); x = y.cross(z); m = Matrix((x, y, z)).transposed().to_4x4(); m.translation = a; return m
def limb(k, mat, a, b, rings, n=8, back=(0, 1, 0), cap=(True, True), **kw):
    """rings: (t along the limb, width, depth, shift back)"""
    L = (V3(b)-V3(a)).length; k.loft(mat, [el(q[1], q[2], q[0]*L, n, q[3] if len(q) > 3 else 0) for q in rings], seg(a, b, back), cap=cap, uvs=kw.pop('uvs', 2.5), **kw)
def build(k):
    C, D, G, HOT = H['sky'], [a*.55 for a in H['sky']], H['brass'], hexc('B9A0FF'); bones = {}; r = k.rng
    path = [V3(q) for q in ((0, 5.6, .5), (0, 4.8, .55), (0, 4.0, .72), (0, 3.2, 1.0), (0, 2.45, 1.35), (0, 1.75, 1.65), (0, 1.0, 1.85), (0, .1, 1.95), (0, -.75, 2.1), (0, -1.35, 2.5), (0, -1.75, 3.0), (0, -2.05, 3.5), (0, -2.45, 3.9), (0, -2.95, 4.05))]
    rad = [.03, .09, .15, .22, .31, .42, .56, .66, .62, .46, .36, .29, .25, .23]; nm = ['Tail6', 'Tail5', 'Tail4', 'Tail3', 'Tail2', 'Tail1', 'Hips', 'Spine', 'Chest', 'Neck1', 'Neck2', 'Neck3', 'Neck4']
    bones['Hips'] = (path[6], path[7], None); prev = 'Hips'
    for i in range(7, 13): bones[nm[i]] = (path[i], path[i+1], prev); prev = nm[i]
    bones['Head'] = (path[13], path[13]+V3((0, -.9, -.12)), 'Neck4'); prev = 'Hips'
    for i in range(5, -1, -1): bones[nm[i]] = (path[i+1], path[i], prev); prev = nm[i]
    for i in range(13):                                    # overlapping forged plates, glowing seams between them
        k.bone = nm[i]; a, b = path[i], path[i+1]; fwd = i < 6; L = (b-a).length; r0, r1 = rad[i], rad[i+1]; Q = seg(a, b, (0, 0, 1) if abs((b-a).normalized().z) < .8 else (0, -1, 0)); n = 12 if r1 > .2 else 8
        for q in range(2):
            t0, t1 = q*.5, q*.5+.56; s0, s1 = r0+(r1-r0)*t0, r0+(r1-r0)*t1; up = lambda e, z: [(x*.92, y*(1.12 if y > 0 else 1), z) for x, y, _ in el(e, e, 0, n)]
            k.loft('Metal', [up(s0*.93, L*t0), up(s0*1.0+.012, L*(t0+.06)), up(s1*.92, L*t1)] if not fwd else [up(s0*.92, L*t0), up(s1*1.0+.012, L*(t1-.06)), up(s1*.93, L*t1)], Q, cap=(True, True), col=C if q else [c*.88 for c in C], uvs=.9)
            z = L*(t0+.28); h = (.1+.32*s0)*(1.25 if i > 8 else 1); top = (s0+s1)/2*1.08; k.loft('Metal', [[(-.035-.05*s0, top*.9, z-.12-.1*s0), (0, top*.88, z-.2*s0-.14), (.035+.05*s0, top*.9, z-.12-.1*s0), (0, top*.9, z+.16+.1*s0)][::-1], [(-.004, top+h, z-.2-.12*s0), (0, top+h, z-.22-.12*s0), (.004, top+h, z-.2-.12*s0), (0, top+h, z-.17-.12*s0)][::-1]][::-1], Q, col=D)
        k.loft('Ember', [el(r0*.86, r0*.86, 0, 8), el(r1*.86, r1*.86, L, 8)], Q, cap=(False, False), col=HOT, mask=.5)
    k.bone = 'Tail6'; k.loft('Metal', [[(-.03, 0, 0), (0, -.05, 0), (.03, 0, 0), (0, .05, 0)], [(-.24, 0, .22), (0, -.05, .2), (.24, 0, .22), (0, .05, .2)], [(-.003, 0, .85), (0, -.003, .85), (.003, 0, .85), (0, .003, .85)]], seg(path[0]+V3((0, -.05, 0)), path[0]+V3((0, 1, 0)), (0, 0, 1)), col=D)
    k.bone = 'Chest'; k.lathe('Crystal', [(.05, 0), (.24, .1), (.2, .3), (.02, .42)], 7, T(0, -1.02, 1.78) @ R(118, 'X') @ T(z=-.12), col=HOT, mask=.3)      # the heart
    for q in (-1, 1): [k.tube('Metal', [(q*.42, -.62, 1.55+.24*i), (q*.36, -1.0, 1.55+.26*i), (q*.1, -1.2, 1.62+.27*i)], lambda t: .06*(1-t)+.02, 6, col=D) for i in range(3)]
    # head
    k.bone = 'Head'; o = path[13]; Q = seg(o+V3((0, .12, .03)), o+V3((0, -.95, -.15)), (0, 0, 1)); hx = lambda w, lo, hi, z, br=0: [(-w, lo, z), (w, lo, z), (w*1.02, (lo+hi)/2, z), (w*.62, hi+br, z), (0, hi+br*.4, z), (-w*.62, hi+br, z), (-w*1.02, (lo+hi)/2, z)]
    k.loft('Metal', [hx(.2, -.12, .2, 0), hx(.27, -.1, .24, .18, .03), hx(.25, -.07, .2, .4, .06), hx(.17, -.05, .12, .58), hx(.15, -.05, .1, .8), hx(.15, -.06, .115, .98, .02), hx(.08, -.05, .05, 1.1)], Q, col=C, uvs=1.2)
    for q in (-1, 1):
        k.rock('Ember', .042, Q @ T(q*.222, .1, .42) @ S(.6, .8, 1.3), sub=1, rough=0, col=hexc('FFD0FF'), mask=1); k.loft('Metal', [[(q*.12, .23, .22), (q*.26, .17, .2), (q*.2, .16, .2)][::q], [(q*.15, .25, .4), (q*.275, .165, .42), (q*.2, .17, .4)][::q], [(q*.1, .15, .6), (q*.17, .1, .58), (q*.12, .11, .58)][::q]], Q, col=D); k.rock('Ember', .02, Q @ T(q*.07, .08, 1.05), sub=0, rough=0, col=HOT, mask=.8)
        k.tube('Metal', [(q*.15, .2, .12), (q*.26, .36, -.12), (q*.36, .44, -.45), (q*.38, .4, -.8), (q*.32, .46, -1.1)], lambda t: .075*(1-t)+.006, 8, Q, col=G, uvs=1.5); k.tube('Metal', [(q*.23, .05, .06), (q*.38, .06, -.12), (q*.45, .02, -.36)], lambda t: .045*(1-t)+.005, 6, Q, col=G)
        for i in range(7): z = .5+.085*i; k.loft('Metal', [el(.016, .016, 0, 5), el(.001, .001, (.12 if i in (5, 1) else .07), 5)], Q @ T(q*(.155-.02*(i == 6)), -.045, z) @ R(90, 'X'), col=H['bone'])
    J0 = o+V3((0, -.02, -.1)); bones['Jaw'] = (J0, J0+V3((0, -.8, -.35)), 'Head'); k.bone = 'Jaw'; Qj = seg(J0, J0+V3((0, -.86, -.42)), (0, 0, 1)); k.loft('Metal', [[(-w, -h, z), (w, -h, z), (w*.95, .02, z), (-w*.95, .02, z)] for w, h, z in ((.17, .08, 0), (.19, .1, .2), (.13, .08, .5), (.12, .07, .8), (.05, .03, .93))], Qj, col=C, uvs=1.2)
    for q in (-1, 1):
        for i in range(6): k.loft('Metal', [el(.014, .014, 0, 5), el(.001, .001, .1 if i == 5 else .06, 5)], Qj @ T(q*.112, .01, .38+.085*i) @ R(-90, 'X'), col=H['bone'])
        k.loft('Metal', [el(.02, .02, 0, 5), el(.001, .001, .16, 5)], Qj @ T(q*.1, -.06, .35+0) @ R(130, 'X'), col=G)
    k.loft('Ember', [[(-.1, 0, .1), (.1, 0, .1), (.08, .035, .1), (-.08, .035, .1)], [(-.05, 0, .7), (.05, 0, .7), (.03, .03, .7), (-.03, .03, .7)]], Qj @ T(0, .02, 0), col=hexc('8A3048'), mask=.02)
    for s, n, q in SIDES:                                    # legs and wings
        for leg, par, pts, R2 in (('Fore', 'Chest', ((.42, -.6, 1.75), (.68, -.35, 1.05), (.66, -.72, .28), (.68, -.98, .06)), .85), ('Hind', 'Hips', ((.42, 1.2, 1.7), (.74, .85, 1.0), (.72, 1.42, .42), (.74, 1.18, .06)), 1.1)):
            P = [V3((q*x, y, z)) for x, y, z in pts]; b = [n+leg+w for w in ('Upper', 'Lower', 'Foot')]
            for i in range(3): bones[b[i]] = (P[i], P[i+1], b[i-1] if i else par)
            k.bone = b[0]; limb(k, 'Metal', P[0], P[1], [(-.15, .16*R2, .22*R2), (.2, .2*R2, .28*R2), (.7, .15*R2, .19*R2), (1.04, .1*R2, .12*R2)], 9, col=C, uvs=1); k.bone = b[1]; k.rock('Metal', .13*R2, T(*P[1]), sub=1, rough=.1, col=D); limb(k, 'Metal', P[1], P[2], [(0, .1*R2, .12*R2), (.3, .11*R2, .14*R2), (1.03, .075*R2, .08*R2)], 8, col=C, uvs=1)
            k.bone = b[2]; f = P[3]; k.rock('Metal', .1*R2, T(*P[2]), sub=1, rough=.1, col=D); limb(k, 'Metal', P[2], (f.x, f.y, .1), [(0, .08*R2, .09*R2), (1, .13*R2, .08*R2)], 8, col=C, uvs=1)
            for t in (-1, 0, 1): d = V3((t*.42, -1, 0)).normalized(); a = V3((f.x+t*.07, f.y, .09)); k.tube('Metal', [tuple(a), tuple(a+d*.17+V3((0, 0, .05))), tuple(a+d*.3+V3((0, 0, -.03)))], lambda u: .06*(1-.25*u)*R2, 6, col=C); k.tube('Metal', [tuple(a+d*.28), tuple(a+d*.42+V3((0, 0, .03))), tuple(a+d*.55+V3((0, 0, -.085)))], lambda u: .042*(1-u)*R2+.003, 6, col=G)
        A0, A1, A2 = V3((q*.42, -.25, 2.55)), V3((q*1.55, .25, 3.75)), V3((q*2.75, -.35, 4.75)); tips = [V3((q*5.2, .55, 4.9)), V3((q*4.7, 1.7, 3.5)), V3((q*3.55, 2.35, 2.55)), V3((q*2.0, 2.35, 2.0))]
        W = [n+'Wing'+w for w in ('Arm', 'Fore', 'Tip')]; bones[W[0]] = (A0, A1, 'Chest'); bones[W[1]] = (A1, A2, W[0]); bones[W[2]] = (A2, tips[0], W[1])
        k.bone = W[0]; limb(k, 'Metal', A0, A1, [(-.05, .15, .17), (.2, .13, .15), (1, .075, .08)], 8, col=C, uvs=1); k.bone = W[1]; k.rock('Metal', .11, T(*A1), sub=1, rough=.1, col=D); limb(k, 'Metal', A1, A2, [(0, .075, .08), (1, .05, .055)], 7, col=C, uvs=1); k.tube('Metal', [tuple(A2), tuple(A2+V3((q*.05, -.25, .22))), tuple(A2+V3((q*.0, -.5, .2)))], lambda t: .06*(1-t)+.004, 6, col=G)
        k.bone = W[2]; mids = [A2.lerp(t, .5)+V3((0, 0, .22-.06*i)) for i, t in enumerate(tips)]; [k.tube('Metal', [tuple(A2), tuple(m), tuple(t)], lambda u: .042*(1-u)+.006, 6, col=D) for m, t in zip(mids, tips)]
        root = [A0+V3((0, .3, -.1)), V3((q*.5, 1.0, 2.15))]; bn = []; v = []; f = []       # wing skin, hung between the fingers
        def sheet(P0, P1, E0, E1, m0, m1, b0, b1, nu=5):
            base = len(v); g = lambda a, m, e, u: a*(1-u)**2+(m*2-(a+e)*.5)*2*u*(1-u)+e*u*u
            for i in range(nu+1):
                u = i/nu; x, y = g(P0, m0, E0, u), g(P1, m1, E1, u)
                for w in range(5): t = w/4; c = x.lerp(y, t); mid = math.sin(math.pi*t); c = c+(A2-c)*(.16*mid*u)+V3((0, 0, -.12*mid*u)); v.append(tuple(c)); bn.append(b0 if t < .5 else b1)
            f.extend((base+i*5+w, base+i*5+w+1, base+(i+1)*5+w+1, base+(i+1)*5+w) for i in range(nu) for w in range(4))
        for i in range(3): sheet(A2, A2, tips[i], tips[i+1], mids[i], mids[i+1], W[2], W[2])
        sheet(A2, A0, tips[3], root[1], mids[3], (A0+root[1])/2, W[1], 'Chest'); sheet(A2, A0, A1.lerp(A2, .02), A1.lerp(A0, .02), A2.lerp(A1, .5), A0.lerp(A1, .5), W[1], W[0], 2)
        k.bone = bn; k.add('Leather', v, f if q < 0 else [t[::-1] for t in f], col=hexc('6E5C8C'), uvs=.8); k.add('Leather', [tuple(V3(c)+V3((0, 0, -.012))) for c in v], [t[::-1] for t in f] if q < 0 else f, col=hexc('584A74'), uvs=.8)
    return bones

def sm(a, b, x): t = min(1, max(0, (x-a)/(b-a))); return t*t*(3-2*t)
k = Gear(7); k.rng = random.Random('Dragon'); bones = build(k); f = Figure('Dragon', 7); g = k.g['Metal']; SKY = H['sky']; hide = lambda c: abs(c[0]/c[2]-SKY[0]/SKY[2]) < .03     # hide or horn, told apart by color
seen = {}; to = [seen.setdefault(tuple(round(c, 4) for c in q), i) for i, q in enumerate(g['v'])]; g['f'] = [q for q in (tuple(dict.fromkeys(to[i] for i in q)) for q in g['f']) if len(q) > 2]     # join end caps to their tubes, or fusing drops them as open shells
isl = [-1]*len(g['v']); nb = [[] for _ in isl]
for q in g['f']: [nb[a].append(b) for a, b in zip(q, (*q[1:], q[0]))]; [nb[b].append(a) for a, b in zip(q, (*q[1:], q[0]))]
n = 0; used = {i for q in g['f'] for i in q}
for i in range(len(isl)):
    if isl[i] < 0 and i in used:
        st = [i]; isl[i] = n
        while st:
            for b in nb[st.pop()]:
                if isl[b] < 0: isl[b] = n; st.append(b)
        n += 1
P = np.array(g['v']); body_ = set()
for q in range(n):                                     # thick blue pieces become flesh, thin or gold ones stay sharp
    ix = [i for i, a in enumerate(isl) if a == q]; d = np.ptp(P[ix], axis=0); w = sorted(d)[1]
    if hide(g['c'][ix[0]]) and w > .13 and not all('Wing' in g['b'][i] and 'Tip' in g['b'][i] for i in ix): body_.add(q)
def sub(keep): m = {i: j for j, i in enumerate([i for i, a in enumerate(isl) if keep(a)])}; ix = list(m); return ix, [g['v'][i] for i in ix], [tuple(m[i] for i in q) for q in g['f'] if keep(isl[q[0]])]
ix, v, fs = sub(lambda a: a in body_); o = make('hide', v, fs, 'Scale', (1, 1, 1)); outward(o); o = solid(o, ('REMESH', dict(mode='VOXEL', voxel_size=.026)), ('SMOOTH', dict(factor=.6, iterations=9))); o.data.materials.clear(); o.data.materials.append(surface('Scale')); paint(o.data, (1, 1, 1)); A = o.data.color_attributes['Col']
tint = []
for x, nz in [(q.co.x, q.normal.z) for q in o.data.vertices]:       # read first: every color write makes Blender rebuild the normals
    up = sm(-.3, .8, nz); belly = sm(.2, -.7, nz)*(abs(x) < .5); base = V3((.115, .165, .30)).lerp(V3((.045, .065, .15)), up).lerp(V3((.34, .36, .42)), belly*.7); tint.append((*base, 0))
A.data.foreach_set('color', np.array(tint, 'f').ravel()); f.add(o, 9000, bones); ix, v, fs = sub(lambda a: a not in body_); o = make('horn', v, fs, 'Scale', (1, 1, 1)); outward(o); A = o.data.color_attributes['Col']
for i, j in enumerate(ix): c = g['c'][j]; A.data[i].color = (.07, .09, .17, 0) if hide(c) else (.30, .22, .13, 0) if c[0] > c[2]*1.3 else (.50, .42, .32, 0)
o.data.materials.clear(); o.data.materials.append(surface('Bone')); f.add(o, None, [g['b'][j] for j in ix], lo=solid(copy(o), ('TRIANGULATE', {}))); del k.g['Metal']; from_gear(f, k)
r = f.finish(bones, OUT, 2048, 17000, cage=.05, gap=14); export_rig(os.path.join(OUT, 'Dragon.fbx'), r)
