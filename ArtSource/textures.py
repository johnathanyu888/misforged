"""Packs CC0 scans into two files per surface: Name (RGB color, A smoothness) and Name_n (RG normal, B crevice shade, A height).
Run: uv run --with pillow --with numpy python textures.py <downloads> <Assets/Art/Textures>.  Sources are listed in docs/CREDITS.md"""
import sys, os, glob, numpy as np; from PIL import Image
SRC, OUT = sys.argv[1:3]
def load(p, n, mode='RGB'): return np.asarray(Image.open(f'{SRC}/{p}').convert(mode).resize((n, n), Image.LANCZOS), 'f4')/255
def save(a, name): Image.fromarray((np.clip(a, 0, 1)*255+.5).astype('u1'), 'RGBA').save(f'{OUT}/{name}.png', optimize=True)
def pack(name, n, col, nor, rough, ao, disp, sat=1, gain=1, mean=None):
    c = load(col, n); l = c.mean(2, keepdims=True); c = l+(c-l)*sat
    if mean: c = c*(mean/c.mean())
    r = load(rough, n, 'L'); h = load(disp, n, 'L'); h = (h-h.min())/max(np.ptp(h), 1e-3); a = load(ao, n, 'L') if ao else np.ones((n, n), 'f4')
    save(np.dstack([c*gain, 1-r]), name); m = load(nor, n); save(np.dstack([m[..., 0], m[..., 1], a, h]), name+'_n'); print(name, n, 'mean color', c.mean((0, 1)).round(2), 'smooth', (1-r).mean().round(2))
ph = lambda a: [f'{a}_{m}.jpg' for m in ('Diffuse', 'nor_gl', 'Rough', 'AO', 'Displacement')]
pack('Masonry', 2048, *ph('stone_brick_wall_001'), sat=.18, mean=.35)
pack('Floor', 2048, *ph('monastery_stone_floor'), sat=.35, mean=.31)
pack('Stone', 2048, *ph('mossy_rock'), sat=.38, mean=.38)
pack('Rock', 2048, *ph('rock_face_03'), sat=.30, mean=.36)
pack('Wood', 1024, *ph('weathered_brown_planks'), sat=.8, mean=.40)
pack('Dirt', 2048, *ph('forest_ground_04'), sat=.65, mean=.27)
pack('Bark', 2048, *ph('sakura_bark'), sat=.6, mean=.38)
pack('Cloth', 512, *ph('rough_linen'), sat=0, mean=.6)
m = 'z_Metal046B/Metal046B_1K-JPG_'; pack('Metal', 1024, m+'Color.jpg', m+'NormalGL.jpg', m+'Roughness.jpg', None, m+'Displacement.jpg', mean=.42)
# soft tiling noise for mist, fire and sky: four patterns in one file
N = 512; yy, xx = np.mgrid[0:N, 0:N].astype('f4')/N
def vn(fx, fy, seed):
    g = np.random.default_rng(seed).random((fy, fx), 'f4'); x = xx*fx; y = yy*fy; i, j = x.astype(int), y.astype(int); u, v = x-i, y-j; u, v = u*u*(3-2*u), v*v*(3-2*v); a, b = (i+1) % fx, (j+1) % fy
    return (g[j, i]*(1-u)+g[j, a]*u)*(1-v)+(g[b, i]*(1-u)+g[b, a]*u)*v
def fbm(f, seed, o=6, sx=1, sy=1): return np.clip((sum(vn(f*sx*2**k, f*sy*2**k, seed+k)*.5**(k+1) for k in range(o))/(1-.5**o)-.5)*1.9+.5, 0, 1)
p = np.random.default_rng(81).random((8, 8, 2), 'f4')*.8+.1; d = np.full((N, N), 9., 'f4'); i, j = (xx*8).astype(int), (yy*8).astype(int)
for b in (-1, 0, 1):
    for a in (-1, 0, 1): q = p[(j+b) % 8, (i+a) % 8]; d = np.minimum(d, np.hypot(i+a+q[..., 0]-xx*8, j+b+q[..., 1]-yy*8))
save(np.dstack([fbm(4, 61), fbm(8, 71, 5), 1-np.clip(d, 0, 1), fbm(2, 91, 6, 1, 3)]), 'Noise')
# everything that moves shares one stack of six small surfaces, so each prop or enemy is a single draw call
n = 512; m = 'z_Leather/Leather037_1K-JPG_'
c = load(m+'Color.jpg', n); l = c.mean(2, keepdims=True); c = l*(.42/l.mean())+(c-l)*.2; h = load(m+'Displacement.jpg', n, 'L'); h = (h-h.min())/max(np.ptp(h), 1e-3); q = load(m+'NormalGL.jpg', n)
leather = (np.dstack([c, 1-load(m+'Roughness.jpg', n, 'L')]), np.dstack([q[..., 0], q[..., 1], .6+.4*h, h]))
get = lambda s: np.asarray(Image.open(f'{OUT}/{s}.png').resize((n, n), Image.LANCZOS), 'f4')/255
for suf, i in (('', 0), ('_n', 1)): save(np.vstack([get(s+suf) for s in ('Metal', 'Stone', 'Wood', 'Bark', 'Cloth')]+[leather[i]]), 'Gear'+suf)
print('Gear stack')

# wind waves: a random sea in frequency space, so it tiles perfectly
n = 512; r0 = np.random.default_rng(5); k = np.fft.fftfreq(n)*n; kx, ky = np.meshgrid(k, k); K = np.hypot(kx, ky)+1e-6; wd = np.array((.93, .36)); P = np.exp(-(5/K)**2)/K**3.4*(.25+.75*((kx*wd[0]+ky*wd[1])/K)**2)*np.exp(-(K/150)**2); P[0, 0] = 0
F = (r0.normal(size=(n, n))+1j*r0.normal(size=(n, n)))*np.sqrt(P); h = np.fft.ifft2(F).real; gx, gy = np.fft.ifft2(1j*kx*F).real, np.fft.ifft2(1j*ky*F).real; q = 2.6*max(gx.std(), gy.std()); save(np.dstack([-gx/q*.5+.5, -gy/q*.5+.5, h/h.std()*.17+.5, np.ones((n, n))]), 'Waves_n'); print('Waves')
