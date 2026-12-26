"""Grows the landscape: a designed valley, then rain erosion carves the mountains around it. Writes land.npy (height in meters).
Run: uv run --with numpy --with numba --with scipy --with pillow python land.py [preview.png]"""
import sys, os, numpy as np, numba as nb, heapq; from scipy.ndimage import gaussian_filter, zoom, map_coordinates
HERE = os.path.dirname(os.path.abspath(__file__)); N, HALF = 1024, 3600.0; WATER = -43.2; CITY = (10, 610); VILLAGE = (168, 232)
RIVER = [(-205, 318), (-262, 296), (-330, 262), (-392, 190), (-440, 90), (-520, -40), (-640, -190), (-820, -330), (-1100, -430), (-1700, -520), (-3600, -700)]
rng = np.random.default_rng(3); PERM = np.tile(rng.permutation(512), 3); GA = rng.uniform(0, 2*np.pi, 512); GX, GY = np.cos(GA), np.sin(GA)
def noise(x, y):
    xi, yi = np.floor(x).astype(np.int64), np.floor(y).astype(np.int64); xf, yf = x-xi, y-yi; u, v = xf**3*(xf*(xf*6-15)+10), yf**3*(yf*(yf*6-15)+10); xi &= 511; yi &= 511
    g = lambda a, b, dx, dy: (lambda h: GX[h]*dx+GY[h]*dy)(PERM[PERM[(xi+a) & 511]+((yi+b) & 511)])
    return 1.5*((g(0, 0, xf, yf)*(1-u)+g(1, 0, xf-1, yf)*u)*(1-v)+(g(0, 1, xf, yf-1)*(1-u)+g(1, 1, xf-1, yf-1)*u)*v)
def fbm(x, y, s, o, n=5, ridge=False):
    r = 0; a = 1; t = 0
    for i in range(n): k = noise(x/s*2**i+o*17.3+i*5.1, y/s*2**i+o*9.7-i*3.3); r = r+a*((1-2*np.abs(k)) if ridge else k); t += a; a *= .5
    return r/t
def sm(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
def seg_dist(x, y, P):
    d = np.full_like(x, 1e9)
    for (ax, ay), (bx, by) in zip(P, P[1:]): t = np.clip(((x-ax)*(bx-ax)+(y-ay)*(by-ay))/((bx-ax)**2+(by-ay)**2), 0, 1); d = np.minimum(d, np.hypot(x-ax-t*(bx-ax), y-ay-t*(by-ay)))
    return d
def design(x, y):
    r = np.hypot(x, y); roll = 3.4*fbm(x, y, 60, 1, 4)+.5*fbm(x, y, 9, 2, 3)
    top = -.45+roll*sm(17, 70, r)+70*sm(95, 420, -y+.25*np.abs(x))*(1+.5*fbm(x, y, 260, 3, 5))+34*sm(130, 460, np.abs(x))*sm(80, -80, y)
    t = sm(19, 165, np.maximum(y+6*fbm(x, y, 50, 11, 3), (np.abs(x)-52)*.6))*sm(-190, -30, y); h = top*(1-t)+(-37.5+roll*1.5+9*fbm(x, y, 130, 4, 5))*t
    h = h+24*np.exp(-((x-CITY[0])**2+(y-CITY[1])**2)/120**2)+15*np.exp(-((x-VILLAGE[0])**2+(y-VILLAGE[1])**2)/62**2)
    e = np.hypot((x-10)/238, (y-330)/158)+.16*fbm(x, y, 120, 6, 5); h = -58+(h+58)*sm(.86, 1.10, e); d = seg_dist(x, y, RIVER)+14*fbm(x, y, 70, 7, 4)*sm(-230, -330, x); h = np.where(x < -190, -50+(h+50)*sm(11, 40, d), h)
    return -.32+(h+.32)*sm(13.5, 20, r)
@nb.njit(cache=True)
def flood(h, fixed):
    n = h.shape[0]; done = np.zeros((n, n), nb.uint8); q = [(h[0, 0], 0)]; q.pop()
    for i in range(n):
        for j in range(n):
            if fixed[i, j] or i == 0 or j == 0 or i == n-1 or j == n-1: heapq.heappush(q, (h[i, j], i*n+j)); done[i, j] = 1
    rec = np.arange(n*n); order = np.empty(n*n, nb.int64); c = 0
    while q:                                               # every cell learns which neighbor its water leaves by
        z, k = heapq.heappop(q); order[c] = k; c += 1; i, j = k//n, k % n
        for a in range(-1, 2):
            for b in range(-1, 2):
                u, v = i+a, j+b
                if 0 <= u < n and 0 <= v < n and not done[u, v]:
                    done[u, v] = 1
                    if h[u, v] <= z: h[u, v] = z+1e-3
                    rec[u*n+v] = k; heapq.heappush(q, (h[u, v], u*n+v))
    return rec, order
@nb.njit(cache=True)
def carve(h, rec, order, fixed, up, k, m, dx):
    n = h.shape[0]; H = h.ravel(); F = fixed.ravel(); Uf = up.ravel(); kf = k.ravel(); A = np.full(n*n, dx*dx)
    for q in range(n*n):                                   # steepest way out, but never uphill of the flood order
        i, j = q//n, q % n
        if F[q] or rec[q] == q: continue
        best = (H[q]-H[rec[q]])/dx/1.2
        for a in range(-1, 2):
            for b in range(-1, 2):
                u, v = i+a, j+b
                if (a or b) and 0 <= u < n and 0 <= v < n:
                    s = (H[q]-H[u*n+v])/(dx*(1.41421 if a and b else 1.0))
                    if s > best: best = s; rec[q] = u*n+v
    for c in range(n*n-1, -1, -1):
        q = order[c]
        if rec[q] != q: A[rec[q]] += A[q]
    for c in range(n*n):
        q = order[c]; p = rec[q]
        if F[q] or p == q: continue
        d = dx*(1.41421 if abs(q//n-p//n)+abs(q % n-p % n) == 2 else 1.0); f = kf[q]*A[q]**m/d; H[q] = (H[q]+Uf[q]+f*H[p])/(1+f)
    return A.reshape(n, n)
@nb.njit(cache=True)
def slump(h, fixed, dx, lim, its, soft):
    n = h.shape[0]
    for _ in range(its):                                   # rock steeper than it can stand slides down
        for i in range(1, n-1):
            for j in range(1, n-1):
                if fixed[i, j]: continue
                for a in range(-1, 2):
                    for b in range(-1, 2):
                        d = h[i, j]-h[i+a, j+b]-lim[i, j]*dx*(1.41421 if a and b else 1.0)
                        if d > 0: h[i, j] -= d*.16; h[i+a, j+b] += 0 if fixed[i+a, j+b] else d*.16
        for i in range(1, n-1):                            # and soil creeps, which rounds the slopes between gullies
            for j in range(1, n-1):
                if not fixed[i, j]: h[i, j] += soft*(h[i-1, j]+h[i+1, j]+h[i, j-1]+h[i, j+1]+.7*(h[i-1, j-1]+h[i+1, j+1]+h[i-1, j+1]+h[i+1, j-1])-6.8*h[i, j])
def grid(n): c = (np.arange(n)+.5)/n*2*HALF-HALF; return np.meshgrid(c, c)     # rows are y
def setup(n):
    x, y = grid(n); r = np.hypot(x, y); az = np.degrees(np.arctan2(y, x)); rr = np.where(y > 0, r, r*1.12)*(1+.22*fbm(x, y, 900, 8, 4)); rv = seg_dist(x, y, RIVER)
    U = sm(600, 1500, rr)*(1-.80*np.exp(-((az-90)/10)**2))*(.45+.95*sm(-.35, .45, fbm(x, y, 1300, 9, 4))); return x, y, rr, rv, U, ((rr < 600) | (rv < 45)).astype(np.uint8), design(x, y)
def relief(out):
    """Relief.png: RG surface direction. Shade.png: R moonlight, G sunlight, B open sky, A where forest grows."""
    from PIL import Image; H = np.load(os.path.join(HERE, 'land.npy')).astype('f4'); n = H.shape[0]; gy, gx = np.gradient(H, 2*HALF/n); q = np.dstack([-gx, -gy, np.ones_like(H)]); q /= np.linalg.norm(q, axis=2, keepdims=True)
    enc = lambda a: (np.clip(a[::-1], 0, 1)*255+.5).astype('u1'); Image.fromarray(enc(np.dstack([q[..., 0]*.5+.5, q[..., 1]*.5+.5, np.ones_like(H)])), 'RGB').resize((4096, 4096), Image.BICUBIC).save(out+'/Relief_n.png')
    L = zoom(H, .5, order=1); m = L.shape[0]; dx = 2*HALF/m; lit = []; I, J = np.mgrid[0:m, 0:m].astype('f4')
    for x, y, z in ((-.1045, .851, .515), (.317, .871, .375)):
        f = np.hypot(x, y); o = np.full_like(L, -9); d = dx*1.5
        while d < 2600: s = map_coordinates(L, [I+y/f*d/dx, J+x/f*d/dx], order=1, mode='nearest')-d*z/f-L; o = np.maximum(o, s/(d*.05+4)); d *= 1.13
        lit.append(1-sm(-.6, .6, o))
    ao = np.ones_like(L)
    for r in (3, 9, 27): ao *= 1-np.clip((gaussian_filter(L, r)-L)/(r*dx*.55), 0, .6)
    x, y = grid(m); g = np.clip(np.hypot(*np.gradient(L, dx)), 0, 3); wood = sm(430, 760, np.hypot(x, y))*(1-sm(.75, 1.25, g+.3*fbm(x, y, 60, 21, 4)))*(1-sm(210, 460, L+150*fbm(x, y, 300, 22, 4)))*sm(-.5, -.1, fbm(x, y, 170, 23, 4)+.15)*sm(WATER+2, WATER+9, L)
    Image.fromarray(enc(np.dstack([*lit, ao, wood])), 'RGBA').save(out+'/Shade.png'); print('relief done', [round(float(a.mean()), 2) for a in (*lit, ao, wood)])
if __name__ == '__main__' and sys.argv[1:2] == ['relief']: relief(sys.argv[2])
elif __name__ == '__main__':
    h = None; STEPS = int(os.environ.get('STEPS', 3)); RISE = float(os.environ.get('RISE', 7))
    for n, its in ((256, 90), (512, 45), (1024, 12))[:STEPS]:      # coarse to fine: big valleys first, then gullies
        x, y, rr, rv, U, fixed, base = setup(n); dx = 2*HALF/n
        h = base+U*rng.uniform(0, 60, (n, n)) if h is None else np.where(fixed, base, zoom(h, 2, order=1)+U*rng.uniform(-3, 3, (n, n)))
        K = .34*np.exp(.8*fbm(x, y, 380, 12, 5)); lim = 1.05+.7*fbm(x, y, 240, 13, 4)
        for it in range(its):
            h = np.ascontiguousarray(h, 'f8'); rec, order = flood(h, fixed); A = carve(h, rec, order, fixed, U*RISE, K, .46, dx); slump(h, fixed, dx, lim, 3, .006*(14/dx))
        print(n, 'peak', h.max().round(), 'mean', h[np.hypot(x, y) > 1200].mean().round(), flush=True)
    M = 3072; x2, y2 = grid(M); up = lambda a: map_coordinates(a, [((y2+HALF)/(2*HALF)*n-.5), ((x2+HALF)/(2*HALF)*n-.5)], order=3, mode='nearest')
    H = up(gaussian_filter(h, .6)); w = sm(560, 800, up(rr)); w = w*sm(40, 110, up(rv)); gx, gy = np.gradient(H, 2*HALF/M); s = np.clip(np.hypot(gx, gy), 0, 1.4)
    H = H+w*s*(15*fbm(x2, y2, 90, 14, 6, True)-6); H = design(x2, y2)*(1-w)+H*w
    if STEPS == 3: np.save(os.path.join(HERE, 'land.npy'), H.astype('f4')); np.save(os.path.join(HERE, 'flow.npy'), np.log10(A).astype('f2')); print('land done')
    for a in range(10, 360, 40): q = np.radians(a); R = np.arange(100, 3400, 15); g = H[((R*np.sin(q)+HALF)/(2*HALF)*M).astype(int), ((R*np.cos(q)+HALF)/(2*HALF)*M).astype(int)]; e = np.degrees(np.arctan2(g, R)); print(f'{a}: {e.max():.0f} deg at {R[e.argmax()]} m')
    if len(sys.argv) > 1:
        from PIL import Image; gx, gy = np.gradient(H, 2*HALF/M); nn = np.dstack([-gx*0-gy*0-gy, -gx, np.ones_like(H)]); nn /= np.linalg.norm(nn, axis=2, keepdims=True); l = np.clip(nn@np.array([-.6, .45, .66]), 0, 1); c = np.dstack([l*.9, l*.95, l]); c[H < WATER] = (.1, .3, .5); Image.fromarray((np.clip(c[::-1], 0, 1)*255).astype('u1')).resize((1200, 1200)).save(sys.argv[1])
