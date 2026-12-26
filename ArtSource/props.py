"""Forge tools, materials and gear, one object each at real size. Hand-held things have their pivot at the grip. Run: blender -b -P props.py -- <out>"""
import sys, os; sys.path.insert(0, os.path.dirname(__file__))
from sculpt import *
import raw
OUT = sys.argv[sys.argv.index('--')+1]; reset(); rng = random.Random(4); done = []
W, IR, BR, ST = hexc('C8B4A2'), hexc('8E94A0'), hexc('D8A766'), hexc('D8DAE0')
def el(rx, ry, z, n=12, y=0, x=0): return [(x+rx*math.cos(TAU*i/n), y+ry*math.sin(TAU*i/n), z) for i in range(n)]
def prop(name, limit, angle=40, scale=2.2):
    """Decorator: build one prop, check its triangle budget."""
    def run(fn):
        k = Gear(len(done)+3); k.rng = random.Random(name); fn(k); done.append((name, k)); return fn
    return run
def ringband(k, r, z, h, n=18, M=None, t=.008, col=IR): k.lathe('Metal', [(r, 0), (r+t, .004), (r+t, h-.004), (r, h)], n, (M or Matrix()) @ T(z=z), cap=(False, False), col=col)
def rivets(k, pts, r=.012, col=IR, M=None):
    for p in pts: k.rock('Metal', r, (M or Matrix()) @ T(*p), sub=0, rough=0, col=col)

@prop('ForgingBox', 1500)
def _(k):                                                 # stone-lined crucible with a pouring lip and carry handles
    sq = lambda a, b, z, c=.05: [(-a+c, -b, z), (a-c, -b, z), (a, -b+c, z), (a, b-c, z), (a-c, b, z), (-a+c, b, z), (-a, b-c, z), (-a, -b+c, z)]
    k.loft('Metal', [sq(.24, .17, 0), sq(.27, .2, .03), sq(.29, .22, .27), sq(.31, .24, .29), sq(.31, .24, .32), sq(.27, .2, .32)], cap=(True, False), col=IR)
    k.loft('Stone', [sq(.27, .2, .32), sq(.24, .17, .30), sq(.21, .14, .08)], cap=(False, True), col=hexc('8A8078'))
    k.loft('Metal', [[(-.07, -.23, .20), (.07, -.23, .20), (.075, -.23, .30), (-.075, -.23, .30)], [(-.045, -.33, .265), (.045, -.33, .265), (.06, -.33, .315), (-.06, -.33, .315)]][::-1], col=IR)
    for z in (.07, .2): k.loft('Metal', [sq(.278+z*.05, .208+z*.05, z), sq(.292+z*.05, .222+z*.05, z+.004), sq(.292+z*.05, .222+z*.05, z+.034), sq(.28+z*.05, .21+z*.05, z+.038)], cap=(False, False), col=hexc('6E727E'))
    rivets(k, [(s*x, y, z+.019) for z in (.07, .2) for x in (.08, .2) for s in (-1, 1) for y in (-.226-z*.05, .226+z*.05)], .013)
    for s in (-1, 1): k.tube('Metal', [(s*.30, -.1, .22), (s*.37, -.09, .24), (s*.39, 0, .245), (s*.37, .09, .24), (s*.30, .1, .22)], .014, 7, col=IR)
@prop('MoltenPool', 100)
def _(k): k.lathe('Molten', [(.225, 0, 0), (.12, .006), (.01, .008)], 14, S(1, .68, 1), cap=(False, True), col=hexc('FF8A2A'), mask=1)
@prop('ForgingSlab', 1200)
def _(k):                                                 # waist-high worktop: iron plate on a stone block, iron strapped
    for i, (x, s) in enumerate(((-.42, 1), (.42, 1))): k.box('Stone', .42, .56, .66, T(x), ch=.04, jit=.012, col=ST, mask=.3)
    k.box('Stone', 1.5, .74, .14, T(z=.66), ch=.03, jit=.008, col=ST, mask=.2); k.box('Metal', 1.42, .66, .05, T(z=.80), ch=.012, col=IR)
    for x in (-.6, .6): k.box('Metal', .07, .76, .012, T(x, 0, .85), ch=.003, col=hexc('6E727E')); [k.box('Metal', .07, .014, .2, T(x, s*.385, .66), col=hexc('6E727E')) for s in (-1, 1)]
    rivets(k, [(x, y, .864) for x in (-.6, .6) for y in (-.3, 0, .3)], .016); k.box('Wood', .56, .1, .1, T(0, .02, .2), ch=.015, col=W)
    for s in (-1, 1): k.box('Metal', .09, .12, .09, T(s*.2, .24, .85), ch=.015, col=IR); k.tube('Metal', [(s*.2, .24, .94), (s*.2, .24, 1.0)], .018, 7, col=IR); k.tube('Metal', [(s*.2-.05, .24, 1.0), (s*.2+.05, .24, 1.0)], .01, 6, col=IR)     # wood clamp
@prop('WaterBarrel', 1500)
def _(k):
    n = 16
    for i in range(n):                                    # separate staves
        a0, a1 = TAU*(i+.03)/n, TAU*(i+.97)/n; c = k.rng.uniform(.82, 1.08); rg = lambda r, q, z: [(r*math.cos(a0), r*math.sin(a0), z), (r*math.cos(a1), r*math.sin(a1), z), (q*math.cos(a1), q*math.sin(a1), z), (q*math.cos(a0), q*math.sin(a0), z)]
        k.loft('Wood', [rg(r, r-.03, z) for r, z in ((.30, 0), (.345, .22), (.36, .43), (.345, .66), (.315, .86+k.rng.uniform(-.012, .012)))], cap=(False, True), col=[x*c for x in W])
    for z, r in ((.06, .318), (.27, .354), (.56, .358), (.77, .336)): ringband(k, r, z, .042, 20)
    k.lathe('Water', [(.31, .74), (.02, .742)], 16, cap=(False, True), col=hexc('5C8CA0'), mask=0)
@prop('SwordRack', 1500)
def _(k):
    for s in (-1, 1):
        k.box('Wood', .11, .12, 1.55, T(s*.85), ch=.014, jit=.005, col=W); k.box('Wood', .14, .62, .1, T(s*.85), ch=.015, col=W); k.lathe('Metal', [(.075, 0), (.075, .05), (.02, .1)], 6, T(s*.85, 0, 1.55), col=IR)
        k.tube('Wood', [(s*.85, -.26, .08), (s*.85, -.02, .5)], .035, 6, col=W)
    for z in (.42, .82, 1.22):
        k.box('Wood', 1.66, .07, .09, T(0, .03, z), ch=.012, col=W)
        for x in (-.5, .5): k.tube('Metal', [(x, 0, z+.045), (x, -.13, z+.04), (x, -.16, z+.11)], .014, 6, col=IR); k.box('Metal', .06, .014, .07, T(x, -.01, z+.01), col=IR)
@prop('Bell', 1500, 50)
def _(k):                                                 # hung on a timber frame, meant to be hit with a sword
    k.lathe('Metal', [(.36, .82), (.375, .84), (.37, .88), (.31, .98), (.265, 1.14), (.25, 1.32), (.215, 1.44), (.13, 1.51), (.05, 1.53)], 22, col=BR, cap=(False, True)); k.lathe('Metal', [(.36, .82), (.33, .86), (.24, 1.1), (.2, 1.4), (.02, 1.45)][::-1], 18, col=hexc('7A5C38'), cap=(False, False))
    for z, r in ((.90, .358), (.94, .337), (1.36, .243)): ringband(k, r, z, .018, 22, t=.008, col=BR)
    k.tube('Metal', [(0, 0, 1.4), (.01, 0, .92)], .014, 6, col=IR); k.rock('Metal', .055, T(.01, 0, .87), sub=1, rough=0, col=IR); k.tube('Metal', [(-.05, 0, 1.52), (-.05, 0, 1.62), (.05, 0, 1.62), (.05, 0, 1.52)], .016, 6, col=IR)
    for s in (-1, 1):
        k.box('Wood', .14, .14, 1.86, T(s*.62), ch=.018, jit=.006, col=W); k.box('Wood', .17, .85, .12, T(s*.62), ch=.018, col=W); [k.tube('Wood', [(s*.62, q*.36, .1), (s*.62, q*.04, .62)], .042, 6, col=W) for q in (-1, 1)]; k.tube('Wood', [(s*.56, 0, 1.35), (s*.24, 0, 1.68)], .04, 6, col=W)
    k.box('Wood', 1.56, .16, .16, T(z=1.64), ch=.02, jit=.006, col=W); [ringband(k, .098, -.03, .06, 8, T(s*.3, 0, 1.72) @ R(90, 'Y') @ R(22.5), .01) for s in (-1, 1)]
@prop('TrainingDummy', 1500, 50)
def _(k):
    k.box('Wood', .7, .1, .08, ch=.012, col=W); k.box('Wood', .1, .7, .08, ch=.012, col=W); k.tube('Wood', [(0, 0, 0), (0, 0, 1.0)], .045, 8, col=W); k.tube('Wood', [(-.52, 0, 1.36), (.52, 0, 1.36)], .032, 7, col=W)
    HAY = hexc('D8BC80')
    k.loft('Cloth', [el(.12, .1, .86, 14), el(.19, .15, .94, 14), el(.2, .155, 1.12, 14), el(.235, .165, 1.34, 14), el(.2, .14, 1.46, 14), el(.07, .07, 1.52, 14)], col=HAY); k.loft('Cloth', [el(.06, .06, 1.5), el(.125, .13, 1.6), el(.13, .14, 1.72), el(.08, .09, 1.82), el(.01, .01, 1.85)], col=HAY)
    for z, r in ((1.02, .196), (1.22, .217)): k.tube('Bark', [(r*1.03*math.cos(TAU*i/14), r*.80*math.sin(TAU*i/14), z) for i in range(15)], .012, 5, cap=(False, False), col=hexc('B09070'))
    for s in (-1, 1): k.loft('Cloth', [[(s*x, r*math.cos(TAU*i/9)*s, 1.36+r*math.sin(TAU*i/9)) for i in range(9)] for x, r in ((.2, .085), (.34, .075), (.46, .06), (.5, .035))], col=HAY)
    k.lathe('Metal', [(.142, 0), (.15, .02), (.135, .09), (.08, .15), (.02, .18)], 12, T(z=1.7), cap=(False, True), col=IR); k.box('Metal', .03, .02, .13, T(0, -.145, 1.6), col=IR); k.lathe('Wood', [(.26, 0), (.27, .01), (.27, .03), (.1, .035)], 14, T(-.5, -.09, 1.26) @ R(90, 'X'), col=W); k.lathe('Metal', [(.07, 0), (.05, .035), (.01, .05)], 10, T(-.5, -.125, 1.26) @ R(90, 'X'), col=IR)

# --- tools, held at the origin
@prop('Hammer', 700)
def _(k):
    k.loft('Wood', [el(a, b, z, 8) for a, b, z in ((.013, .017, -.12), (.018, .024, -.11), (.015, .02, 0), (.014, .018, .1), (.012, .016, .24))], col=W); H = T(0, 0, .2)
    sq = lambda s, y, c=.008: [(-s+c, y, -s), (s-c, y, -s), (s, y, -s+c), (s, y, s-c), (s-c, y, s), (-s+c, y, s), (-s, y, s-c), (-s, y, -s+c)]
    k.loft('Metal', [sq(a, y) for a, y in ((.026, -.085), (.032, -.078), (.032, -.045), (.024, -.03), (.024, .025), (.028, .04), (.014, .085))][::-1], H, col=IR); ringband(k, .0165, .17, .012, 8); k.tube('Leather', [(0, 0, -.1), (0, 0, .0)], .0225, 8, col=hexc('8A6A54'), cap=(False, False))
@prop('Pickaxe', 900)
def _(k):                                              # a miner's pick: long point for splitting rock, flat blade for prying out ore
    k.loft('Wood', [el(a, b, z, 10) for a, b, z in ((.015, .021, -.36), (.019, .027, -.345), (.015, .021, -.29), (.0135, .019, -.08), (.0145, .020, .12), (.017, .024, .20), (.0165, .0235, .258))], col=W)
    def head(q, w, t, z): c = .28; return [(-w+c*w, q, z-t), (w-c*w, q, z-t), (w, q, z-t+c*t), (w, q, z+t-c*t), (w-c*w, q, z+t), (-w+c*w, q, z+t), (-w, q, z+t-c*t), (-w, q, z-t+c*t)]
    sag = lambda y: .222-1.15*y*y-.12*max(0, abs(y)-.12)
    k.loft('Metal', [head(y, w, t, sag(y)) for y, w, t in ((-.262, .0012, .0012), (-.250, .0050, .0052), (-.205, .0095, .0105), (-.13, .0135, .0150), (-.055, .0175, .0190), (-.034, .0265, .0285), (.034, .0265, .0285), (.055, .0175, .0180), (.12, .0190, .0120), (.18, .0250, .0070), (.222, .0300, .0022), (.226, .0302, .0008))][::-1], col=IR)
    k.loft('Metal', [el(a, b, z, 10) for a, b, z in ((.0215, .029, .176), (.0235, .031, .180), (.0235, .031, .196))], col=IR); k.box('Metal', .006, .020, .006, T(0, 0, .259), ch=.001, col=IR)          # collar, and the wedge that locks the head on
    k.tube('Leather', [(0, 0, -.33), (0, 0, -.20)], .0235, 10, S(.82, 1.08, 1), col=hexc('6E4C38'), cap=(False, False)); ringband(k, .0180, -.198, .010, 10, S(.86, 1.12, 1))
@prop('CarvingKnife', 400)
def _(k):
    k.loft('Wood', [el(a, b, z, 8) for a, b, z in ((.010, .014, -.075), (.013, .019, -.065), (.010, .014, -.02), (.012, .017, .03), (.009, .012, .05))], col=W); ringband(k, .0125, .044, .012, 8)
    k.loft('Metal', [[(0, -b, z), (.0022, 0, z), (0, c, z), (-.0022, 0, z)] for b, c, z in ((.006, .006, .05), (.012, .009, .06), (.013, .008, .11), (.007, .008, .145), (.0004, .009, .165))], col=hexc('C8CCD4'))

# --- sword parts: guards slide on at the origin, blade up
@prop('GuardBar', 300)
def _(k):
    k.loft('Metal', [[(x, -w, -h), (x, w, -h), (x, w, h), (x, -w, h)] for x, w, h in ((-.115, .006, .006), (-.11, .012, .011), (-.03, .009, .009), (-.018, .017, .013), (.018, .017, .013), (.03, .009, .009), (.11, .012, .011), (.115, .006, .006))], col=IR)
@prop('GuardWings', 500)
def _(k):                                                 # arms sweep toward the blade
    for s in (-1, 1): k.tube('Metal', [(0, 0, 0), (s*.045, 0, .002), (s*.085, 0, .018), (s*.112, 0, .048), (s*.12, 0, .078)], lambda t: .0125-.009*t, 8, col=BR)
    k.box('Metal', .044, .032, .03, T(z=-.015), ch=.006, col=BR); k.lathe('Crystal', [(.002, 0), (.009, .004), (.002, .008)], 8, T(0, -.016, 0) @ R(90, 'X'), col=hexc('FF9A4A'), mask=.8)
@prop('GuardRound', 560)
def _(k):
    n = 24; k.lathe('Metal', [(.014, -.003), (.044, -.0035), (.049, -.0045), (.052, 0), (.049, .0045), (.044, .0035), (.014, .003)], n, col=IR, cap=(True, True)); [k.lathe('Metal', [(.004, 0), (.0035, .004), (.001, .005)], 6, R(60*i) @ T(.032, 0, .003), col=BR) for i in range(6)]
@prop('SwordStarter', 900)
def _(k):                                                 # finished example that sets the bar for forged swords
    k.loft('Metal', [[(-w, 0, z), (-w*.35, -t, z), (0, -t*.55, z), (w*.35, -t, z), (w, 0, z), (w*.35, t, z), (0, t*.55, z), (-w*.35, t, z)] for w, t, z in ((.026, .0042, .01), (.0265, .004, .2), (.025, .0036, .45), (.023, .003, .62), (.017, .0025, .70), (.0006, .0006, .78))], col=hexc('D2D8E2'))
    for s in (-1, 1): k.tube('Metal', [(0, 0, 0), (s*.045, 0, -.002), (s*.09, 0, .01), (s*.108, 0, .024)], lambda t: .0115-.005*t, 8, col=IR); k.rock('Metal', .0085, T(s*.109, 0, .026), sub=1, rough=0, col=IR)
    k.box('Metal', .05, .03, .026, T(z=-.013), ch=.006, col=IR); k.loft('Leather', [el(a, b, z, 10) for a, b, z in ((.0125, .0155, -.012), (.0145, .018, -.06), (.013, .016, -.12), (.0115, .014, -.165))], col=hexc('7A5040'), cap=(False, False))
    for i in range(7): ringband(k, .0135, -.03-i*.019, .005, 10, S(1, 1.2, 1), .0025, hexc('9A8468'))
    k.lathe('Metal', [(.012, -.165), (.02, -.172), (.0245, -.187), (.02, -.202), (.008, -.208)][::-1], 12, S(1, .8, 1), col=IR)

BIG = ('ForgingBox', 'ForgingSlab', 'WaterBarrel', 'SwordRack', 'Bell', 'TrainingDummy', 'MoltenPool'); out = []
for sheet, names in (('PropsBig', [q for q in done if q[0] in BIG]), ('PropsSmall', [q for q in done if q[0] not in BIG])):      # two picture sheets for all the props
    f = Figure(sheet, 4)
    for i, (n, k) in enumerate(names):
        for g in k.g.values(): g['v'] = [(x, y+4*i, z) for x, y, z in g['v']]
        from_gear(f, k, n, {'Bark': 'Oak'})
    if sheet == 'PropsSmall': f.polish()                   # tools and sword parts you hold up close
    o = f.finish(None, OUT, 2048, 40000, cage=.006); bpy.ops.object.select_all(action='DESELECT'); vg = {g.index: g.name for g in o.vertex_groups}; own = [vg[v.groups[0].group] for v in o.data.vertices]
    for i, (n, _) in enumerate(names):
        q = copy(o); q.name = q.data.name = n; bm = bmesh.new(); bm.from_mesh(q.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[v for v in bm.verts if own[v.index] != n], context='VERTS'); bmesh.ops.translate(bm, verts=bm.verts, vec=(0, -4*i, 0)); bm.to_mesh(q.data); bm.free(); q.vertex_groups.clear(); out.append(q); print(f'{n:16s}{len(q.data.polygons):6d} tris')
    bpy.data.objects.remove(o)
f = Figure('PropsRaw', 4)                                  # ore, bars, wood and crystals: sculpted in raw.py, on a sheet of their own
for i, (n, fn, m) in enumerate(raw.MAKE):
    hi, lo = fn(m); [q.data.transform(Matrix.Translation((0, 4*i, 0))) for q in (hi, lo)]; f.zoom[i] = (1.0, False); f.add(hi, None, n, lo=lo)
o = f.finish(None, OUT, 4096, 12000, cage=.006); vg = {g.index: g.name for g in o.vertex_groups}; own = [vg[v.groups[0].group] for v in o.data.vertices]
for i, (n, _, _) in enumerate(raw.MAKE):
    q = copy(o); q.name = q.data.name = n; bm = bmesh.new(); bm.from_mesh(q.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[v for v in bm.verts if own[v.index] != n], context='VERTS'); bmesh.ops.translate(bm, verts=bm.verts, vec=(0, -4*i, 0)); bm.to_mesh(q.data); bm.free(); q.vertex_groups.clear(); out.append(q); print(f'{n:16s}{len(q.data.polygons):6d} tris')
bpy.data.objects.remove(o)
export(os.path.join(OUT, 'Props.fbx'), out)
