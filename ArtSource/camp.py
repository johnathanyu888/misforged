"""The Lower Ward: the small forge street outside the iron gate. The enemy took it, and its cold forge now raises soldiers out of slag and scrap.
Run: blender -b -P camp.py -- <out>. Fire light and its shadows are baked per vertex into the second UV (y)."""
import sys, os, json; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *; from terrain import height, ROAD, along
OUT = sys.argv[sys.argv.index('--')+1]; reset(); K = Gear(5); rng = random.Random(21)
WOOD, DKW, IRON, HIDE, CAN, STONE, DIRT = (hexc(c) for c in ('B09C8A', '8A7868', '8A90A0', '8A6248', 'B8A88E', '9A9CA6', '8A7C70')); COLD = hexc('9A6BFF'); fires = []   # x, y, z, size, 0 warm or 1 cold
def sh(c, a, b): k = rng.uniform(a, b); return [q*k for q in c]      # one brightness for the whole piece
def gz(x, y): return height(x, y)+.07

BONE, WAR, FUR, ROPE, STRAW = (hexc(c) for c in ('D8CCB4', '352B40', '6A5648', 'A8926E', '9A8A66')); glim = []       # glim: small lamps that light their surroundings but have no flame of their own
def at(x, y, a=0): return T(x, y, gz(x, y)) @ R(a)
def lamp(M):
    """Horn lantern. M is where it hangs."""
    K.tube('Metal', [(0, 0, 0), (0, 0, -.22)], .008, 3, M, col=IRON, cap=(False, False)); K.lathe('Metal', [(.02, -.2), (.11, -.27), (.10, -.29)], 6, M, col=IRON); K.lathe('Ember', [(.075, -.46), (.085, -.38), (.07, -.29)], 6, M, col=hexc('FFB050'), mask=.75); K.lathe('Metal', [(.10, -.50), (.10, -.46), (.02, -.46)], 6, M, col=IRON)
    for i in range(3): a = TAU*i/3; K.tube('Metal', [(.092*math.cos(a), .092*math.sin(a), -.47), (.092*math.cos(a), .092*math.sin(a), -.28)], .009, 3, M, col=IRON, cap=(False, False))
    p = M @ Vector((0, 0, -.38)); glim.append((p.x, p.y, p.z, .62))

def beam(M, a, b, w=.2, col=DKW):
    d = Vector(b)-Vector(a); q = d.to_track_quat('Z', 'Y').to_matrix().to_4x4(); K.box('Wood', w, w, d.length, M @ T(*a) @ q, ch=.015, col=sh(col, .85, 1.1), uvs=1)

C = T(.2, -32.4, gz(.2, -32.4)); fires.append((.2, -32.4, 1.05, 1.15, 1)); DS = hexc('6E6C7A')
def masonry(M, sx, sy, h, n, course_=.30, col=DS):
    """Wall of cut blocks, broken joints."""
    for j in range(max(1, round(h/course_))):
        d = h/max(1, round(h/course_)); m = n+(j % 2); e = [0]+[(i+1-.5*(j % 2))/n for i in range(m-1)]+[1]
        for i in range(m): K.box('Stone', sx*(e[i+1]-e[i])*.985, sy*rng.uniform(.95, 1.04), d*.97, M @ T(sx*((e[i]+e[i+1])/2-.5), 0, j*d), ch=.03, jit=.012, col=sh(col, .8, 1.1), uvs=.9)
for a in range(4): masonry(C @ R(90*a) @ T(0, -1.25, -.2), 2.7, .42, 1.15, 4)
K.box('Stone', 2.4, 2.4, .7, C, col=sh(DS, .5, .5)); K.lathe('Molten', [(1.0, .76), (.6, .84), (.05, .88)], 16, C, cap=(False, True), col=COLD, mask=.7)
for i in range(16): a = rng.uniform(0, TAU); K.rock('Stone' if i % 3 else 'Molten', rng.uniform(.09, .18), C @ T(1.0*math.cos(a), 1.0*math.sin(a), .82), sub=0, rough=.4, col=hexc('3A3844') if i % 3 else COLD, mask=0 if i % 3 else .6)
for sx in (-1, 1):
    for sy in (-1, 1): masonry(C @ T(sx*1.14, sy*1.14, .95), .46, .46, 1.75, 1, .35)
for a in range(4):                                     # hood on iron-strapped beams, then the chimney
    W = C @ R(90*a); K.box('Wood', 2.9, .26, .24, W @ T(0, -1.2, 2.68), ch=.02, col=DKW, uvs=1); K.add('Stone', [(-1.42, -1.42, 2.92), (1.42, -1.42, 2.92), (.52, -.52, 4.3), (-.52, -.52, 4.3)], [(0, 1, 2, 3)], W, col=DS, uvs=.8); K.tube('Metal', [(-1.42, -1.42, 2.94), (-.52, -.52, 4.32)], .035, 5, W, col=IRON); masonry(W @ T(0, -.44, 4.25), 1.05, .22, 2.3, 2, .33)
    K.box('Stone', 1.35, .3, .2, W @ T(0, -.5, 6.5), ch=.03, col=DS); K.box('Metal', 2.7, .02, .09, W @ T(0, -1.475, .55), col=IRON)
K.add('Molten', [(-.42, -.42, 6.6), (.42, -.42, 6.6), (.42, .42, 6.6), (-.42, .42, 6.6)], [(0, 1, 2, 3)], C, col=COLD, mask=.35)
B = C @ T(2.35, .2, .95) @ R(-90)                       # great bellows
K.box('Wood', 1.0, 1.5, .07, B @ T(0, 0, -.3), ch=.02, col=WOOD, uvs=1); K.box('Wood', 1.0, 1.5, .07, B @ T(0, .05, .42) @ R(-9, 'X'), ch=.02, col=WOOD, uvs=1)
for j in range(4): z = -.22+j*.17; K.loft('Leather', [[(q*.47, -.72, zz), (q*.47*-1, -.72, zz), (-q*.47, .72, zz), (q*.47, .72, zz)][::-1] for q, zz in ((1, z), (.90, z+.085), (1, z+.17))], B, cap=(False, False), col=HIDE)
K.tube('Metal', [(0, -.7, 0), (0, -1.25, .0)], lambda t: .12*(1-.5*t), 8, B, col=IRON); K.tube('Wood', [(0, .9, 1.1), (0, -.1, .55)], .04, 6, B, col=DKW); [K.box('Wood', .1, .1, .7, B @ T(sx*.45, sy*.6, -.98), col=DKW) for sx in (-1, 1) for sy in (-1, 1)]

def heap(x, y, r, n):                                      # scrap waiting for its turn: blades, helms, shields, rings
    z = gz(x, y); K.rock('Stone', r*.8, T(x, y, z-.12) @ S(1.2, 1, .5), sub=2, rough=.35, col=hexc('7A7270'))
    for _ in range(n):
        a = rng.uniform(0, TAU); d = r*math.sqrt(rng.random()); P = T(x+d*math.cos(a), y+d*math.sin(a), z+(1-d/r)*r*.42) @ R(rng.uniform(0, 360)) @ R(rng.uniform(20, 95), 'X'); c = rng.choice((IRON, hexc('A8785A'), hexc('B0B4C0'))); k = rng.random()
        if k < .5: K.loft('Metal', [[(-.035, 0, zz), (0, -.008, zz), (.035, 0, zz), (0, .008, zz)] for zz in (0, .75)]+[[(-.002, 0, .95), (0, -.002, .95), (.002, 0, .95), (0, .002, .95)]], P, col=c); K.box('Metal', .2, .03, .03, P @ T(z=-.03), col=c); K.tube('Leather', [(0, 0, -.2), (0, 0, 0)], .016, 5, P, col=HIDE)
        elif k < .75: K.lathe('Metal', [(.13, 0), (.14, .06), (.12, .16), (.05, .22)], 9, P, cap=(False, True), col=c)
        else: K.lathe('Wood', [(.36, 0), (.36, .03), (.1, .07)], 12, P, col=WOOD); K.lathe('Metal', [(.09, .05), (.05, .11)], 8, P, cap=(False, True), col=c)

heap(2.9, -34.0, 1.0, 10)

def barrel(x, y, k=1): K.lathe('Wood', [(.26*k, 0), (.32*k, .25*k), (.33*k, .42*k), (.31*k, .62*k), (.26*k, .84*k), (.24*k, .81*k)], 12, T(x, y, gz(x, y)), col=WOOD); [K.lathe('Metal', [(r*k, z*k), (r*k+.012, z*k+.005), (r*k+.012, z*k+.045), (r*k, z*k+.05)], 12, T(x, y, gz(x, y)), cap=(False, False), col=IRON) for r, z in ((.295, .1), (.328, .5), (.29, .7))]
for q in ((-4.4, -22.5), (-4.9, -23.0, .8), (4.5, -16.9), (7.2, -23.0), (7.5, -29.8), (-6.4, -30.8), (2.2, -37.4), (2.7, -37.0, .8)): barrel(*q)
for x, y, a, k in ((-4.6, -17.0, 12, .7), (4.4, -22.6, 20, .7), (4.9, -23.3, -12, .55), (-7.0, -23.0, 30, .75), (-2.6, -37.2, 8, .7)):
    M = T(x, y, gz(x, y)) @ R(a); K.box('Wood', k, k, k*.85, M, ch=.02, col=WOOD, uvs=1.2); [K.box('Wood', .08, k*1.04, k*.88, M @ T(s*k*.45), col=DKW, uvs=1.2) for s in (-1, 1)]

def rack(x, y, a):                                           # spears and axes in a frame
    M = T(x, y, gz(x, y)) @ R(a)
    for s in (-1, 1): K.tube('Wood', [(s*1.0, .35, 0), (s*1.0, 0, 1.25)], .05, 5, M, col=DKW); K.tube('Wood', [(s*1.0, -.35, 0), (s*1.0, 0, 1.25)], .05, 5, M, col=DKW)
    K.tube('Wood', [(-1.15, 0, 1.2), (1.15, 0, 1.2)], .045, 5, M, col=WOOD)
    for i in range(7):
        P = M @ T(-.85+i*.28, -.42, 0) @ R(-17, 'X') @ R(rng.uniform(-4, 4), 'Y'); h = rng.uniform(1.9, 2.4); K.tube('Wood', [(0, 0, 0), (0, 0, h)], .02, 5, P, col=WOOD)
        if i % 3: K.loft('Metal', [[(-w, 0, z), (0, -.012, z), (w, 0, z), (0, .012, z)] for w, z in ((.02, h-.02), (.055, h+.08), (.002, h+.34))], P, col=hexc('C0C6D2'))
        else: K.loft('Metal', [[(.015, -.015, h-.22), (.015, .015, h-.22), (.015, .015, h-.06), (.015, -.015, h-.06)], [(.2, -.002, h-.32), (.2, .002, h-.32), (.2, .002, h+.03), (.2, -.002, h+.03)]], P, col=hexc('C0C6D2'))

def wheel(M, r=.55):
    K.lathe('Wood', [(r*.84, -.045), (r, -.05), (r, .05), (r*.84, .045)], 16, M, cap=(False, False), col=WOOD); K.lathe('Wood', [(r*.84, .045), (r*.84, -.045)], 16, M, cap=(False, False), col=DKW); K.lathe('Metal', [(r, -.055), (r*1.03, -.05), (r*1.03, .05), (r, .055)], 16, M, cap=(False, False), col=IRON); K.lathe('Wood', [(.09, -.12), (.10, 0), (.09, .12)], 8, M, col=DKW)
    for i in range(8): a = TAU*i/8; K.tube('Wood', [(.08*math.cos(a), .08*math.sin(a), 0), (r*.86*math.cos(a), r*.86*math.sin(a), 0)], .025, 4, M, col=WOOD, cap=(False, False))
def sack(M, k=.34): K.rock('Cloth', k, M @ T(z=k*.6) @ S(1, .8, .85), sub=1, rough=.16, col=sh(hexc('B49A74'), .7, 1), uvs=1.6); K.lathe('Leather', [(k*.2, k*1.32), (k*.15, k*1.42), (k*.26, k*1.6)], 6, M, cap=(False, True), col=ROPE)
def wagon(x, y, a, load):
    M = at(x, y, a)
    for i in range(5): K.box('Wood', .27, 2.7, .06, M @ T(-.56+i*.28, 0, .78), jit=.01, col=sh(WOOD, .8, 1.1), uvs=1)
    for s in (-1, 1):
        for z in (.90, 1.14): K.box('Wood', .05, 2.75, .19, M @ T(s*.72, 0, z), jit=.01, col=sh(WOOD, .8, 1.1), uvs=1)
        for q in (-1.2, 0, 1.2): K.box('Wood', .07, .07, .72, M @ T(s*.765, q, .7), col=DKW)
        for q in (-.85, .95): wheel(M @ T(s*.93, q, .55) @ R(90, 'Y'))
        K.tube('Wood', [(s*.4, -1.3, .75), (s*.35, -3.1, .25)], .045, 6, M, col=WOOD)
    for q in (-.85, .95): K.tube('Wood', [(-.95, q, .55), (.95, q, .55)], .055, 6, M, col=DKW)
    if load == 'ore':
        for _ in range(16): K.rock('Stone' if rng.random() < .6 else 'Metal', rng.uniform(.14, .27), M @ T(rng.uniform(-.5, .5), rng.uniform(-1.1, 1.1), rng.uniform(.95, 1.25)), sub=1, rough=.45, col=rng.choice((hexc('6A6470'), hexc('8A7468'), hexc('9AA0B0'))))
        for _ in range(4): K.rock('Molten', .09, M @ T(rng.uniform(-.4, .4), rng.uniform(-1, 1), 1.36), sub=0, rough=.4, col=hexc('FF7A30'), mask=.5)
    else:
        for i in range(7): sack(M @ T(rng.uniform(-.4, .4), -1.0+i*.33, .8) @ R(rng.uniform(0, 360)), .33)

def mail_stand(x, y, a, k=0):
    """Armor waiting on a cross of poles."""
    M = at(x, y, a); K.tube('Wood', [(0, 0, 0), (0, 0, 1.75)], .035, 5, M, col=DKW); K.tube('Wood', [(-.42, 0, 1.38), (.42, 0, 1.38)], .03, 5, M, col=DKW); [K.tube('Wood', [(0, 0, .12), (.34*math.cos(b), .34*math.sin(b), 0)], .03, 4, M, col=DKW) for b in (0, 2.1, 4.2)]; c = (IRON, hexc('6E6478'), hexc('9A7A5C'))[k % 3]; el = lambda rx, ry, z: [(rx*math.cos(TAU*i/12), ry*math.sin(TAU*i/12)*(1.25 if i > 6 else 1), z) for i in range(12)]
    K.loft('Metal', [el(.20, .14, .82), el(.17, .12, .95), el(.215, .155, 1.18), el(.22, .14, 1.36), el(.11, .09, 1.46)], M, cap=(False, False), col=c); K.box('Metal', .02, .02, .5, M @ T(0, -.19, .9), col=[q*1.2 for q in c])
    for j in range(3): K.loft('Metal', [el(.215+.03*j, .155+.02*j, .80-.09*j), el(.195+.03*j, .14+.02*j, .89-.09*j)], M, cap=(False, False), col=[q*.92 for q in c])
    for s in (-1, 1): [K.lathe('Metal', [(.15-.02*j, 0), (.13-.02*j, .07), (.05, .12)], 9, M @ T(s*(.28+.05*j), 0, 1.36-.07*j) @ R(s*(30+12*j), 'Y'), cap=(False, True), col=c) for j in range(3)]
    K.lathe('Metal', [(.115, 1.56), (.125, 1.64), (.12, 1.74), (.08, 1.84), (.02, 1.90)], 10, M, cap=(True, True), col=c); K.box('Metal', .16, .02, .022, M @ T(0, -.122, 1.67), col=(.04, .04, .05))

def bench(x, y, a):
    M = at(x, y, a); [K.box('Wood', 1.9, .26, .06, M @ T(0, -.27+i*.27, .82), jit=.008, col=sh(WOOD, .8, 1.1), uvs=1) for i in range(3)]; [K.box('Wood', .09, .09, .84, M @ T(s*.82, q*.3), col=DKW) for s in (-1, 1) for q in (-1, 1)]; K.box('Wood', 1.7, .5, .04, M @ T(z=.28), col=DKW, uvs=1)
    for i in range(6): P = M @ T(-.75+i*.29, rng.uniform(-.2, .2), .895) @ R(rng.uniform(0, 180)) @ R(90, 'X'); K.tube('Wood', [(0, 0, -.18), (0, 0, .12)], .015, 4, P, col=WOOD); K.box('Metal', .13, .04, .05, P @ T(z=.13), col=IRON)
    for i in range(3): K.lathe('Metal', [(.13, 0), (.14, .06), (.11, .17), (.03, .23)], 9, M @ T(-.5+i*.45, .05, .31), cap=(False, True), col=rng.choice((IRON, hexc('A8785A'))))
    K.lathe('Wood', [(.17, 0), (.20, .30), (.18, .30), (.16, .04)], 10, M @ T(1.25, 0, 0), col=WOOD); lamp(M @ T(.8, .3, 1.55)); K.tube('Wood', [(.8, .34, .8), (.8, .34, 1.6), (.8, .2, 1.6)], .02, 4, M, col=DKW)

def woodpile(x, y, a):
    M = at(x, y, a)
    for j in range(4):
        for i in range(6-j): K.tube('Bark', [(-.45+rng.uniform(-.05, .05), (i-(5-j)/2)*.21, .10+j*.18), (.45+rng.uniform(-.05, .05), (i-(5-j)/2)*.21, .10+j*.18)], .10, 7, M, col=sh(hexc('A89888'), .75, 1.1), uvs=1.5)

def standard(x, y, a, h=4.8):
    """War standard: black field, gold border, the three cuts of the broken blade."""
    M = at(x, y, a); K.tube('Wood', [(0, 0, -.3), (0, 0, h)], .055, 7, M, col=DKW); K.loft('Metal', [[(-w, 0, z), (0, -.02, z), (w, 0, z), (0, .02, z)] for w, z in ((.03, h), (.10, h+.16), (.002, h+.5))], M, col=hexc('B8BCC8')); K.lathe('Metal', [(.05, h-.05), (.10, h), (.05, h+.05)], 8, M, col=hexc('C8A050')); K.tube('Wood', [(-.62, -.07, h-.35), (.62, -.07, h-.35)], .035, 6, M, col=DKW); G_ = hexc('B08C48')
    f_ = lambda u, t: (u*.55, -.10-.10*math.sin(t*4.2+u*1.3)*t, h-.38-2.5*t-(.42*abs(u) if t == 1 else 0)); T_ = (0, .25, .5, .75, 1); v = [f_(u, t) for t in T_ for u in (-1, -.5, 0, .5, 1)]; f = [(j*5+i, (j+1)*5+i, (j+1)*5+i+1, j*5+i+1) for j in range(4) for i in range(4)]; K.add('Cloth', v, f+[q[::-1] for q in f], M, col=hexc('221A2C'), uvs=1.2)
    off = lambda q: (q[0], q[1]-.012, q[2])
    for u in (-1, .86): vv = [off(f_(u+e, t)) for t in T_ for e in (0, .14)]; K.add('Cloth', vv, [(2*j, 2*j+2, 2*j+3, 2*j+1) for j in range(4)], M, col=G_, uvs=1.2)
    for i, L in ((-1, .20), (0, .28), (1, .20)): c_ = [off(f_(i*.30+.10*q, .42+L*.6*q)) for q in (-1, 1)]; K.add('Cloth', [(c_[0][0]-.02, *c_[0][1:]), (c_[1][0]-.035, *c_[1][1:]), (c_[1][0]+.035, *c_[1][1:]), (c_[0][0]+.05, *c_[0][1:])], [(0, 1, 2, 3)], M, col=G_, uvs=1.2)

def mess(x, y, a):
    """Trestle table, benches, jugs, cups and bread."""
    M = at(x, y, a); [K.box('Wood', 2.4, .24, .05, M @ T(0, -.25+i*.25, .76), jit=.008, col=sh(WOOD, .75, 1), uvs=1) for i in range(3)]
    for s in (-1, 1): beam(M, (s*.9, -.35, 0), (s*.9, .25, .76), .07); beam(M, (s*.9, .35, 0), (s*.9, -.25, .76), .07); K.box('Wood', 2.2, .28, .05, M @ T(0, s*.78, .43), jit=.008, col=sh(WOOD, .7, .95), uvs=1); [K.box('Wood', .07, .22, .43, M @ T(q*.85, s*.78), col=DKW) for q in (-1, 1)]
    for i in range(6): K.lathe('Metal' if i % 2 else 'Wood', [(.042, 0), (.05, .01), (.045, .11), (.036, .11), (.034, .02)], 8, M @ T(-.9+i*.34, rng.uniform(-.25, .25), .81), col=hexc('A8A8B0') if i % 2 else WOOD)
    K.lathe('Stone', [(.07, 0), (.12, .10), (.10, .22), (.05, .28), (.065, .33)], 10, M @ T(.35, .02, .81), col=hexc('A87858')); K.rock('Leather', .12, M @ T(-.35, .05, .84) @ S(1.4, 1, .7), sub=1, rough=.1, col=hexc('C89858')); K.lathe('Metal', [(.10, 0), (.16, .02), (.15, .012)], 12, M @ T(-.05, -.12, .81), col=hexc('A8A8B0'))

M = at(2.1, -30.2, 20); K.tube('Bark', [(0, 0, -.1), (0, 0, .52)], .30, 10, M, col=hexc('8A7868'), uvs=1.5); K.loft('Metal', [[(-w-ex, -d, z), (w, -d, z), (w, d, z), (-w-ex, d, z)] for w, d, z, ex in ((.20, .13, .52, 0), (.12, .08, .60, 0), (.11, .07, .70, 0), (.26, .10, .76, .06), (.27, .10, .88, .16))], M, col=hexc('8A90A0')); K.box('Molten', .5, .045, .025, M @ T(.02, 0, .885) @ R(12), col=COLD, mask=.65); K.tube('Wood', [(.2, -.3, .60), (.36, -.44, .05)], .018, 5, M, col=WOOD); K.box('Metal', .09, .09, .17, M @ T(.2, -.3, .56) @ R(30, 'X'), col=IRON)
M = at(-2.4, -30.6, -25); K.lathe('Stone', [(.42, -.06), (.43, 0), (.42, .06)], 20, M @ T(z=.72) @ R(90, 'X'), col=hexc('B8B0A8'), uvs=1); K.tube('Metal', [(0, -.35, .72), (0, .35, .72), (.18, .35, .72), (.18, .5, .72)], .02, 5, M, col=IRON); [K.tube('Wood', [(q*.42, s*.22, 0), (0, s*.22, .78)], .04, 5, M, col=DKW) for s in (-1, 1) for q in (-1, 1)]

for x, y, h in ((-2.9, -15.7, 2.5), (2.9, -15.7, 2.5), (-3.0, -35.4, 2.6), (3.6, -36.2, 2.6)):      # torch poles with iron claws
    z = gz(x, y); K.tube('Wood', [(x, y, z-.2), (x, y, z+h-.3)], .06, 6, col=DKW); [K.tube('Metal', [(x, y, z+h-.45), (x+.17*math.cos(a), y+.17*math.sin(a), z+h-.2), (x+.11*math.cos(a), y+.11*math.sin(a), z+h+.12)], .016, 4, col=IRON) for a in (0, 1.57, 3.14, 4.71)]; K.lathe('Metal', [(.05, z+h-.45), (.13, z+h-.3), (.12, z+h-.28)], 8, T(x, y, 0), col=IRON); fires.append((x, y, z+h-.22, .5, 0))

# --- houses: stone below, timber and plaster above, leaning a little over the street
ASH, PLA, TIM = hexc('A6A4A2'), hexc('F2E8D0'), hexc('6A5244')
def window(W, x, z, w, h, lit=True, shut=True):
    """Leaded window in the wall W, which faces -y."""
    P = W @ T(x, 0, z); K.add('Ember' if lit else 'Metal', [(-w/2, -.03, 0), (w/2, -.03, 0), (w/2, -.03, h), (-w/2, -.03, h)], [(0, 1, 2, 3)], P, col=rng.choice((hexc('FFB050'), hexc('FFA444'), hexc('FFC068'))) if lit else (.05, .06, .09), mask=rng.uniform(.22, .42) if lit else 0)
    for q in (-1, 1): K.box('Wood', .09, .14, h+.18, P @ T(q*(w/2+.045), -.03, -.09), col=TIM, uvs=1); K.box('Wood', w+.2, .14, .09, P @ T(0, -.03, h if q > 0 else -.09), col=TIM, uvs=1)
    K.box('Wood', .045, .07, h, P @ T(0, -.05, 0), col=TIM); K.box('Wood', w+.34, .24, .06, P @ T(0, -.08, -.15), col=TIM, uvs=1); n = 4
    for i in range(1, n): K.box('Metal', w, .015, .012, P @ T(0, -.045, h*i/n), col=(.10, .10, .11))
    for q in (-1, 1): K.box('Metal', .012, .015, h, P @ T(q*w/4, -.045, 0), col=(.10, .10, .11))
    if shut:
        for q in (-1, 1):
            c = hexc('4E5A56'); O = P @ T(q*(w/2+.10), -.07, 0) @ R(q*rng.uniform(8, 24)); [K.box('Wood', w*.15, .03, h, O @ T(q*w*(.08+.155*i), 0, 0), col=sh(c, .7, 1), uvs=1) for i in range(3)]; [K.box('Metal', w*.42, .012, .04, O @ T(q*w*.23, -.022, h*t), col=IRON) for t in (.18, .76)]
def house(x, y, a, w=5.2, d=4.4, h1=2.7, h2=2.3, door=-1.2, dorm=False, sign=None, stone=ASH, plaster=PLA):
    M = at(x, y, a) @ R(rng.uniform(-1, 1), 'Y'); up = h1+.16; w2, d2 = w+.35, d+.75; U = M @ T(0, -.18, up)
    K.box('Stone', w-.12, d-.12, h1, M, col=sh(stone, .5, .5))
    for k in range(4):                                 # coursed stone, with room left for door and windows
        W = M @ R(90*k) @ T(0, -(w if k % 2 else d)/2+.05); L = d if k % 2 else w; m = 6; dz = h1/m; hole = [(door-.62, door+.62, 0, 2.2), (door+1.45, door+2.75, .9, 2.05)] if k == 0 else []; n = max(4, round(L/.62)); K.box('Stone', L+.16, .26, .34, W, col=sh(stone, .7, .8), uvs=.9)
        for j in range(m):
            e = [0]+[(i+1-.5*(j % 2))/n for i in range(n-1+j % 2)]+[1]
            for u0, u1 in zip(e, e[1:]):
                p, q = -L/2+u0*L, -L/2+u1*L; z = j*dz
                for h0, h1_, hz0, hz1 in hole:
                    if z+dz*.5 > hz0 and z+dz*.5 < hz1: p, q = (p, min(q, h0)) if (p+q)/2 < (h0+h1_)/2 else (max(p, h1_), q)
                if q-p > .08 and k != 2: K.box('Stone', q-p-.015, .20*rng.uniform(.9, 1.15), dz*.96, W @ T((p+q)/2, 0, z), ch=.022 if k == 0 else 0, jit=.01, col=sh(stone, .72, 1.08), uvs=.9)
    W = M @ T(0, -d/2-.02, 0); K.box('Stone', w2, d2, h2, U, col=sh(plaster, .9, 1), uvs=.22); glim.append((*(U @ T(0, -d2/2-1.2, h2*.45)).translation, .75))        # window light on the plaster
    for k in (0, 1, 3):                                # the wall the lamps fall on, split up so the light can vary across it
        L, D2 = ((d2, w2) if k % 2 else (w2, d2)); nx, nz = 7, 3; K.add('Stone', [(-L/2+L*i/nx, -D2/2-.006, h2*j/nz) for j in range(nz+1) for i in range(nx+1)], [(j*(nx+1)+i, j*(nx+1)+i+1, (j+1)*(nx+1)+i+1, (j+1)*(nx+1)+i) for j in range(nz) for i in range(nx)], U @ R(90*k), col=sh(plaster, .9, 1), uvs=.22)
    for i in range(4): K.box('Wood', .245, .07, 2.1, W @ T(door-.37+i*.247, .02, .06), col=sh(hexc('7A5A44'), .7, 1.05), uvs=1)      # door
    for z in (.45, 1.65): K.box('Metal', .92, .02, .07, W @ T(door, -.03, z), col=IRON)
    K.lathe('Metal', [(.05, 0), (.05, .02), (.02, .05)], 8, W @ T(door+.34, -.03, 1.1) @ R(90, 'X'), col=hexc('B08C48')); [K.box('Wood', .15, .28, 2.3, W @ T(door+s*.58, 0, 0), ch=.02, col=TIM, uvs=1) for s in (-1, 1)]; K.box('Wood', 1.5, .32, .2, W @ T(door, 0, 2.18), ch=.02, col=TIM, uvs=1); K.box('Stone', 1.4, .55, .15, W @ T(door, -.3, -.02), ch=.03, col=stone, uvs=.9)
    window(W @ T(0, .02, 0), door+2.1, .98, .95, .95); L_ = W @ T(door+.95, -.02, 2.15); K.tube('Metal', [(0, 0, .1), (0, -.36, .16), (0, -.40, .02)], .014, 4, L_, col=IRON); lamp(L_ @ T(0, -.40, .02))
    for i in range(9): K.box('Wood', .13, .62, .16, M @ T(-w/2+.1+i*(w-.2)/8, -d/2-.24, h1), col=sh(TIM, .8, 1.1), uvs=1)      # joists that carry the overhang
    for k in range(4):
        L = d2 if k % 2 else w2; F_ = U @ R(90*k) @ T(0, -(w2 if k % 2 else d2)/2); m = 4 if k % 2 else 5; tb = lambda: sh(TIM, .75, 1.1)
        for z, t in ((-.05, .22), (h2*.46, .13), (h2-.12, .18)): K.box('Wood', L+.12, .13, t, F_ @ T(0, 0, z), ch=.012, col=tb(), uvs=1)
        for i in range(m+1): K.box('Wood', .17 if i in (0, m) else .13, .12, h2, F_ @ T(-L/2+L*i/m, 0, 0), jit=.006, col=tb(), uvs=1)
        if k == 2: continue
        for i in range(m):                             # braces and crosses between the posts
            p, q = -L/2+L*i/m, -L/2+L*(i+1)/m
            if i in (0, m-1): beam(F_, (p if i else q, 0, .1), (q if i else p, 0, h2*.46), .11, TIM); beam(F_, (q if i else p, 0, h2*.52), (p if i else q, 0, h2-.1), .11, TIM)
            elif k: beam(F_, (p, 0, .1), (q, 0, h2*.46), .10, TIM); beam(F_, (q, 0, .1), (p, 0, h2*.46), .10, TIM)
        if k == 0: [window(F_, s*L*.20, h2*.52, .74, h2*.36, rng.random() < .8, False) for s in (-1, 0, 1) if s or m % 2 == 0]; window(F_, 0, h2*.52, .74, h2*.36, True, False)
        else: window(F_, 0 if m % 2 else L*.125, h2*.52, .62, h2*.36, rng.random() < .6, False)
    D = d2/2+.42; H = D*1.22; z0 = h2-.38; rows, cols = 9, 7; X = w2/2+.38
    for s in (-1, 1):                                  # shingle courses, each piece its own tone, over a sagging ridge
        pt = lambda u, t, lift=0: (u*X, s*D*(1-t), z0+H*t-.13*math.cos(u*1.5)*(.4+.6*t)+lift)
        for j in range(rows):
            for i in range(cols):
                a0, a1 = -1+2*i/cols, -1+2*(i+1)/cols; o = rng.uniform(.03, .065); v = [pt(a0, j/rows-.012, o), pt(a1, j/rows-.012, o), pt(a1, (j+1)/rows+.01, .012), pt(a0, (j+1)/rows+.01, .012)]; v += [(p_[0], p_[1], p_[2]-.05) for p_ in v[:2]]; f = [(0, 1, 2, 3), (4, 5, 1, 0)]; K.add('Wood', v, f if s < 0 else [q[::-1] for q in f], U, col=sh(hexc('6C5C5A'), .62, 1.12), uvs=1.3)
        q = [pt(u, t, -.06) for u, t in ((-1, 0), (1, 0), (1, 1), (-1, 1))]; K.add('Wood', q, [(3, 2, 1, 0) if s < 0 else (0, 1, 2, 3)], U, col=sh(TIM, .5, .5), uvs=1)
        for e in (-1, 1): beam(U, (e*X, s*D*1.02, z0-.02), (e*X, 0, z0+H+.02), .10, TIM)
    K.tube('Leather', [(u*X*1.02, 0, z0+H+.03-.13*math.cos(u*1.5)) for u in (-1, -.5, 0, .5, 1)], .075, 6, U, col=hexc('5A4C4A'), uvs=1.4)
    for e in (-1, 1):                                  # gables
        g_ = [(e*w2/2, -d2/2, h2), (e*w2/2, d2/2, h2), (e*w2/2, 0, h2+d2/2*1.22)]; K.add('Stone', g_, [(0, 1, 2) if e > 0 else (2, 1, 0)], U, col=sh(plaster, .85, .95), uvs=.4); beam(U, (e*w2/2, 0, h2), (e*w2/2, 0, h2+d2*.58), .13, TIM); [beam(U, (e*w2/2, s*d2*.26, h2), (e*w2/2, 0, h2+d2*.34), .10, TIM) for s in (-1, 1)]
    Cc = U @ T(w*.27, .55, z0+H*.45); [masonry(Cc @ R(90*k) @ T(0, -.33), .78, .18, H*.95, 2, .27, sh(stone, .7, .8)) for k in range(4)]; K.box('Stone', 1.0, 1.0, .14, Cc @ T(z=H*.95), ch=.03, col=stone); [K.lathe('Leather', [(.13, 0), (.11, .32), (.14, .36)], 8, Cc @ T(s*.2, 0, H*.95+.14), cap=(False, False), col=hexc('A86848')) for s in (-1, 1)]
    if dorm:
        Q = U @ T(-w*.16, -D*.56, z0+H*.34); K.box('Stone', 1.15, 1.3, .95, Q @ T(0, .3, 0), col=plaster, uvs=.4); window(Q @ T(0, -.36, 0), 0, .2, .66, .62, True, False); [beam(Q, (s*.58, -.36, 0), (s*.58, -.36, .95), .10, TIM) for s in (-1, 1)]
        for s in (-1, 1): v = [(s*.78, -.55, .82), (0, -.55, 1.52), (0, 1.25, 1.52), (s*.78, .75, .82)]; K.add('Wood', v, [(0, 1, 2, 3), (3, 2, 1, 0)], Q, col=sh(hexc('6C5C5A'), .7, 1), uvs=1.3); beam(Q, (s*.78, -.55, .82), (0, -.55, 1.52), .08, TIM)
        K.add('Stone', [(-.58, -.35, .9), (.58, -.35, .9), (0, -.35, 1.45)], [(0, 1, 2)], Q, col=plaster, uvs=.4)
    if sign:
        Q = U @ T(-w2/2+.35, -d2/2, h2*.40); K.tube('Metal', [(0, 0, .35), (0, -1.0, .38)], .02, 5, Q, col=IRON); K.tube('Metal', [(0, 0, 0), (0, -.35, .08), (0, -.62, .36)], .014, 4, Q, col=IRON); O = Q @ T(0, -.72, -.28) @ R(90); [K.tube('Metal', [(s*.2, 0, .52), (s*.2, 0, .66)], .008, 3, O, col=IRON) for s in (-1, 1)]; K.box('Wood', .62, .05, .52, O, ch=.012, col=hexc('5A3A30'), uvs=1)
        for s in (-1, 1):
            E_ = O @ T(0, s*.032, .26) @ (R(180) if s > 0 else R(0)); G_ = hexc('C8A050')
            if sign == 'anvil': K.add('Metal', [(-.22, 0, .10), (.20, 0, .10), (.20, 0, .02), (.07, 0, -.02), (.12, 0, -.14), (-.12, 0, -.14), (-.05, 0, -.02)], [(6, 5, 4, 3, 2, 1, 0)], E_, col=G_)
            elif sign == 'cup': K.add('Metal', [(-.12, 0, -.16), (.10, 0, -.16), (.12, 0, .14), (-.14, 0, .14)], [(0, 1, 2, 3)], E_, col=G_); K.tube('Metal', [(.11, 0, .08), (.21, 0, .05), (.20, 0, -.08), (.10, 0, -.10)], .018, 4, E_, col=G_)
            else: K.lathe('Metal', [(.18, 0), (.15, .02), (.02, .03)], 12, E_ @ R(90, 'X'), cap=(False, True), col=G_)
GREY, OCH, ROSE = hexc('DCD8D0'), hexc('E8CC98'), hexc('E2BCAC')
for q in ((-7.3, -19.6, 90, dict(sign='cup', dorm=True, plaster=PLA)), (7.4, -19.4, -90, dict(sign='shield', plaster=OCH, h2=2.5)), (-10.3, -26.4, 82, dict(plaster=ROSE, w=5.8, h2=2.4, dorm=True)), (10.4, -26.0, -84, dict(dorm=True, plaster=GREY, w=5.6)), (-9.0, -33.6, 122, dict(sign='anvil', plaster=OCH)), (9.2, -33.4, -124, dict(plaster=PLA, dorm=True, h2=2.5)), (-5.2, -39.0, 160, dict(plaster=GREY, w=4.8)), (5.4, -39.0, 200, dict(sign='cup', plaster=ROSE, w=4.8, dorm=True))): house(*q[:3], **q[3])
hi = lambda x, y, h: (x, y, gz(x, y)+h)
def garland(a, b, n, sag):                             # lamps strung over the street
    P = [Vector(a).lerp(Vector(b), i/14)-Vector((0, 0, sag*4*(i/14)*(1-i/14))) for i in range(15)]; K.tube('Leather', P, .012, 3, col=hexc('5A4C40'), cap=(False, False)); [lamp(T(*(Vector(a).lerp(Vector(b), t)-Vector((0, 0, sag*4*t*(1-t)))))) for t in [(i+.5)/n for i in range(n)]]
garland(hi(-4.8, -18.6, 4.9), hi(4.9, -20.2, 4.9), 5, .55); garland(hi(-7.4, -25.2, 5.0), hi(7.6, -27.4, 5.0), 7, .8); garland(hi(-6.8, -32.0, 5.0), hi(-3.0, -36.6, 4.9), 3, .4); garland(hi(6.9, -31.8, 5.0), hi(3.2, -36.6, 4.9), 3, .4)
# the well
M = at(4.7, -28.0, 20)
for j in range(3): [K.box('Stone', .50, .26, .29, M @ R(30*i+15*(j % 2)) @ T(0, -.86, j*.29-.05), ch=.03, jit=.012, col=sh(ASH, .75, 1.08), uvs=1) for i in range(12)]
K.lathe('Water', [(.76, .45), (.02, .45)], 14, M, cap=(False, False), col=hexc('2A3A4A')) if False else K.lathe('Metal', [(.76, .45), (.02, .452)], 14, M, cap=(False, False), col=(.05, .08, .11)); [beam(M, (s*.95, 0, 0), (s*.95, 0, 2.3), .15, TIM) for s in (-1, 1)]; K.tube('Wood', [(-1.05, 0, 1.75), (1.05, 0, 1.75)], .09, 8, M, col=WOOD); K.tube('Metal', [(1.05, 0, 1.75), (1.22, 0, 1.75), (1.22, .28, 1.75), (1.4, .28, 1.75)], .02, 5, M, col=IRON); K.tube('Leather', [(.1, 0, 1.68), (.1, -.05, 1.18)], .014, 4, M, col=ROPE); K.lathe('Wood', [(.12, 0), (.16, .26), (.14, .26), (.11, .03)], 10, M @ T(.1, -.05, .9), col=WOOD)
for s in (-1, 1):
    for j in range(4): t0, t1 = j/4, (j+1)/4+.02; v = [(-1.3, s*(.95*(1-t0)), 2.15+.75*t0+.04), (1.3, s*(.95*(1-t0)), 2.15+.75*t0+.04), (1.3, s*max(0, .95*(1-t1)), 2.15+.75*t1), (-1.3, s*max(0, .95*(1-t1)), 2.15+.75*t1)]; K.add('Wood', v, [(0, 1, 2, 3), (3, 2, 1, 0)], M, col=sh(hexc('6C5C5A'), .65, 1.1), uvs=1.2)
# a market stall gone quiet
M = at(-5.0, -28.6, 74); [beam(M, (sx*1.25, sy*.7, 0), (sx*1.25, sy*.7, 2.05+.35*(sy > 0)), .10, TIM) for sx in (-1, 1) for sy in (-1, 1)]; K.box('Wood', 2.7, .95, .07, M @ T(0, -.35, .85), col=WOOD, uvs=1); [K.box('Wood', .33, .04, .78, M @ T(-1.17+i*.335, -.78, .05), jit=.008, col=sh(WOOD, .6, .95), uvs=1) for i in range(8)]
for i in range(8): x0 = -1.5+i*.375; g_ = lambda u, t: (u, -1.15+2.0*t, 2.05+.42*t-.07*math.sin(math.pi*t)); v = [g_(x0+e*.375, t) for t in (0, .5, 1) for e in (0, 1)]+[(x0+.1875, -1.17, 1.80), (x0, -1.15, 1.92), (x0+.375, -1.15, 1.92)]; f = [(0, 1, 3, 2), (2, 3, 5, 4), (7, 6, 8, 1, 0)]; K.add('Cloth', v, f+[q[::-1] for q in f], M, col=hexc('7A3A3C') if i % 2 else hexc('BDB09A'), uvs=1)
for i in range(3):
    B = M @ T(-.85+i*.85, -.38, .92) @ R(rng.uniform(-6, 6)); K.box('Wood', .68, .52, .16, B, col=sh(WOOD, .7, .9), uvs=1.2); [K.rock('Leather', rng.uniform(.055, .075), B @ T(rng.uniform(-.26, .26), rng.uniform(-.18, .18), .19), sub=1, rough=.06, col=sh((hexc('A83A34'), hexc('C89A48'), hexc('8A9A5A'))[i], .75, 1.1)) for _ in range(11)]
K.tube('Wood', [(-1.2, .68, 1.7), (1.2, .68, 1.7)], .03, 5, M, col=WOOD); [K.lathe('Leather', [(.0, 0), (.07, .06), (.06, .26), (.02, .36)], 7, M @ T(-.9+i*.32, .68, 1.3), col=sh(hexc('9A5A44'), .7, 1.1)) for i in range(6)]

rack(-3.4, -24.9, 100); wagon(6.3, -24.0, 96, 'sacks'); [mail_stand(*q) for q in ((-1.9, -34.9, 170, 1), (-2.9, -33.2, 80, 0), (-2.9, -32.1, 95, 2))]; bench(3.5, -31.4, -80); woodpile(-6.2, -36.4, 35); woodpile(7.2, -30.8, 60); mess(-3.9, -21.3, 88)
for x, y in ((-4.7, -23.6), (4.2, -17.5), (6.9, -29.2), (-6.0, -25.4), (-5.8, -31.2)): sack(at(x, y, rng.uniform(0, 360)), rng.uniform(.26, .34))
for q in ((-3.7, -15.9, 186), (3.7, -15.9, 174), (-2.4, -37.6, 186), (2.3, -36.6, 176)): standard(*q)

def build(k, name, **a): o = gear(k, name, 42, reach=.9, **a); print(name.upper(), len(o.data.polygons), 'tris'); return o
# --- the old battlefield: blades of a forgotten war still stand in the grass, among stones that remember it
CAMP, K = K, Gear(9); rd = along(ROAD, 3)[-90:]
def old_sword(x, y, L, lean, turn):
    M = T(x, y, height(x, y)-.12*L) @ R(turn) @ R(lean, 'X') @ R(180, 'X') @ T(z=-L); w = .034*L; c = rng.choice((hexc('A8A2A0'), hexc('A88870'), hexc('9AA4B4')))
    K.loft('Metal', [[(-w*q, 0, z*L), (0, -w*.2, z*L), (w*q, 0, z*L), (0, w*.2, z*L)] for z, q in ((.02, 1.1), (.5, 1), (.96, .8))], M, col=c, uvs=1.5/L); K.loft('Metal', [[(s*.15*L, -.012*L, z), (s*.15*L, .012*L, z), (s*.15*L, .012*L, z+.02*L), (s*.15*L, -.012*L, z+.02*L)][::1] for s, z in ((-1, .035*L), (0, 0), (1, .035*L))], M, col=[q*.8 for q in c], uvs=1.5/L)
    K.tube('Leather', [(0, 0, -.22*L), (0, 0, 0)], .015*L, 6, M, col=HIDE); K.rock('Metal', .032*L, M @ T(z=-.24*L), sub=1, rough=0, col=c)
n = 0
while n < 54:
    a = rng.uniform(0, TAU); r = rng.uniform(17.5, 62); x, y = r*math.cos(a), r*math.sin(a)
    if min((Vector((x, y))-p).length for p in rd) < 3 or math.hypot(x, y+29) < 19: continue
    old_sword(x, y, rng.uniform(1.1, 1.7) if n % 7 else rng.uniform(3.4, 5.6), rng.uniform(-24, 24), rng.uniform(0, 360)); n += 1
RUNE = [[(0, 0), (0, 1)], [(0, 1), (.5, .65)], [(.5, .65), (0, .4)], [(0, .4), (.5, 0)]], [[(0, 0), (.25, 1)], [(.25, 1), (.5, 0)], [(.1, .45), (.4, .6)]], [[(.25, 0), (.25, 1)], [(0, .7), (.5, .3)], [(0, .3), (.5, .7)]]
def runestone(x, y, h, turn):
    M = T(x, y, height(x, y)-.3) @ R(turn) @ R(rng.uniform(-7, 7), 'Y'); w = h*.22; K.loft('Stone', [[(q*w*k+rng.uniform(-.03, .03)*h, e*w*.5*k+rng.uniform(-.02, .02)*h, z*h) for q, e in ((-1, -.7), (-.4, -1), (.5, -1), (1, -.6), (1, .7), (.3, 1), (-.6, 1), (-1, .6))] for z, k in ((0, 1.1), (.35, 1.04), (.75, .92), (.95, .7), (1.03, .35))], M, col=hexc('A8AAB6'), uvs=.6)
    for i in range(3):
        for a, b in rng.choice(RUNE): p, q = ((-.11*h+u[0]*.4*h*.55, -w*.56, h*(.66-.22*i)+u[1]*h*.15) for u in (a, b)); K.tube('Crystal', [p, q], .013*h, 4, M, col=hexc('7FE8FF'), mask=.9)
for x, y, h, t in ((-7, 21, 2.7, 160), (7.5, 23, 2.4, 205), (-13, 33, 3.4, 150), (13.5, 36, 3.1, 212), (-19, 50, 4.2, 150), (20, 54, 4.0, 210), (24, 6, 3.0, 270), (-25, 9, 2.8, 95), (27, -14, 3.6, 300), (-27, -9, 3.2, 70)): runestone(x, y, h, t)
fields = build(K, 'Fields'); K = CAMP
o = gear(K, 'Camp', 42, reach=.9, lights=[(x, y, z+.5, 1.5*s if not c else 0) for x, y, z, s, c in fires]+glim, cold=[(x, y, z+.9, 1.6*s) for x, y, z, s, c in fires if c])
print('CAMP', len(o.data.polygons), 'tris', len(fires), 'fires'); json.dump({'fires': fires}, open(os.path.join(OUT, 'campfires.json'), 'w')); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), 'camp.blend')); export(os.path.join(OUT, 'Camp.fbx'), [unseen(o, WARD+YARD[::2], [(3, -9, 15)]), fields])
