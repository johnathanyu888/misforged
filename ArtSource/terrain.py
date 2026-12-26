"""The shape of the land, shared by everything that stands on it. Blender axes: +y is the view through the broken gate, -y is the road and the camp."""
import math; from mathutils import Vector, noise
WATER = -43.2; CITY = (10, 610); VILLAGE = (168, 232)
ROAD = [(-14, 520), (-120, 506), (-212, 462), (-272, 392), (-292, 300), (-262, 214), (-196, 150), (-132, 108), (-92, 58), (-74, 4), (-60, -38), (-34, -62), (-10, -60), (0, -44), (0, -26), (0, -15.5)]      # city gate to iron gate
RIVER = [(-205, 318), (-262, 296), (-330, 262), (-392, 190), (-440, 90), (-520, -40), (-640, -190), (-820, -330)]
def sm(a, b, x): t = min(1, max(0, (x-a)/(b-a))); return t*t*(3-2*t)
def nz(x, y, s, o=0): return noise.noise(Vector((x/s, y/s, o)))
def along(P, step):
    """Even points along a smooth curve through P."""
    out = []
    for i in range(len(P)-1):
        a, b, c, d = (Vector(P[max(0, min(len(P)-1, i+k))]) for k in (-1, 0, 1, 2)); n = max(1, int((c-b).length/step))
        for q in range(n): t = q/n; out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return out+[Vector(P[-1])]
def lake(x, y): return math.hypot((x-10)/238, (y-330)/158)+.10*nz(x, y, 90, 6)
import numpy as np, os
_H = np.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'land.npy'), mmap_mode='r'); _N = _H.shape[0]
def height(x, y):
    u = min(_N-1.001, max(0, (x+3600)/7200*_N-.5)); v = min(_N-1.001, max(0, (y+3600)/7200*_N-.5)); i, j = int(v), int(u); a, b = v-i, u-j
    return float((_H[i, j]*(1-b)+_H[i, j+1]*b)*(1-a)+(_H[i+1, j]*(1-b)+_H[i+1, j+1]*b)*a)
