"""Real skies for the dome. Sky.png covers the upper half: RGB a photographed sunrise, A photographed moonlit cloud. Moon.png is NASA's lunar map, seen from Earth.
Run: blender -b --factory-startup -P sky.py -- <hdri folder> <Assets/Art/Textures>"""
import bpy, sys, os, math, numpy as np, OpenImageIO as oiio
SRC, OUT = sys.argv[-2:]; W, H = 2048, 1024
def hdr(n): im = bpy.data.images.load(f'{SRC}/{n}'); w, h = im.size; p = np.empty(w*h*4, 'f4'); im.pixels.foreach_get(p); return p.reshape(h, w, 4)[..., :3]     # row 0 is the ground
def fit(a, w, h): return oiio.ImageBufAlgo.resize(oiio.ImageBuf(np.ascontiguousarray(a, 'f4')), roi=oiio.ROI(0, w, 0, h, 0, 1, 0, a.shape[2])).get_pixels(oiio.FLOAT)
def save(a, n): b = oiio.ImageBuf(np.ascontiguousarray(np.clip(a, 0, 1), 'f4')); b.specmod().attribute('oiio:UnassociatedAlpha', 1); b.write(f'{OUT}/{n}.png', 'uint8')
def blur(a, r): f = lambda q: np.fft.irfft(np.fft.rfft(q, axis=0)*np.exp(-2*(math.pi*r*np.fft.rfftfreq(q.shape[0]))**2)[:, None], q.shape[0], axis=0); return f(f(a).T).T
def upper(a): h = a.shape[0]; return a[h//2:]
s = upper(hdr('belfast_sunset_puresky.hdr')); l = s.max(2); c = np.unravel_index(blur(l, 6).argmax(), l.shape)[1]/s.shape[1]; s = np.roll(s, int((.25-c)*s.shape[1]), 1)      # sun turned to a quarter of the way round
s = fit(s, W, H); s = s/np.percentile(s.mean(2), 70)*.36; s = s/(1+s*.45)
k = upper(hdr('kloppenheim_07_puresky.hdr')); l = fit(k, W, H).mean(2); l = l/(blur(l, 130)+1e-4); l = np.clip((l-.72)/.75, 0, 1)
save(np.dstack([np.sqrt(np.clip(s, 0, 1)), l])[::-1], 'Sky'); print('SKY', s.mean((0, 1)).round(2), l.mean().round(2))
if os.path.exists(f'{SRC}/moon.png'):
    m = hdr('moon.png'); h, w = m.shape[:2]; y, x = np.mgrid[-1:1:512j, -1:1:512j]; r = x*x+y*y; z = np.sqrt(np.clip(1-r, 0, 1)); lon, lat = np.arctan2(x, z), np.arcsin(np.clip(y, -1, 1)); q = m[np.clip(((lat/math.pi+.5)*h).astype(int), 0, h-1), np.clip(((lon/math.tau+.5)*w).astype(int), 0, w-1)].mean(2); q = q/q[r < .9].mean()*.5
    save(np.dstack([q, q, q, np.ones_like(q)])[::-1], 'Moon'); print('MOON', q.std().round(2))
