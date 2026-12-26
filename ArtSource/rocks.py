"""Thins the scanned mossy boulders down to game size. Run: blender -b --factory-startup -P rocks.py -- <scans> <Assets/Art/Textures>. Writes Scan.png, Scan_n.png and rocks.json, used by kit.scan"""
import bpy, sys, os, json
SRC, TEX = sys.argv[-2:]; out = []
for k, a in enumerate(('rock_moss_set_01', 'rock_moss_set_02')):
    with bpy.data.libraries.load(f'{SRC}/{a}/{a}.blend') as (s, d): d.objects = s.objects
    for tris in (300, 80):
     for o in sorted((o for o in d.objects if o and o.type == 'MESH'), key=lambda o: o.name):
        o = o.copy(); bpy.context.scene.collection.objects.link(o); o.modifiers.clear(); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = tris/len(o.data.polygons); m.use_collapse_triangulate = True
        e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); co = [tuple(v.co) for v in e.vertices]; lo = [min(c[i] for c in co) for i in range(3)]; hi = [max(c[i] for c in co) for i in range(3)]; s = max(hi[i]-lo[i] for i in range(3)); uv = e.uv_layers.active.data
        out.append(dict(lod=tris, v=[[round((c[0]-(lo[0]+hi[0])/2)/s, 4), round((c[1]-(lo[1]+hi[1])/2)/s, 4), round((c[2]-lo[2])/s, 4)] for c in co], f=[list(p.vertices) for p in e.polygons], uv=[[(round((uv[i].uv.x+k)/2, 5), round(uv[i].uv.y, 5)) for i in p.loop_indices] for p in e.polygons]))
out.sort(key=lambda r: -r['lod']); json.dump(out, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'rocks.json'), 'w')); print('ROCKS', [len(r['f']) for r in out])

import OpenImageIO as oiio, numpy as np, glob
def read(k):
    a = []
    for i in (1, 2):                                   # through Blender, which reads every format the scans come in
        im = bpy.data.images.load(next(iter(glob.glob(f'{SRC}/rock_moss_set_0{i}/textures/*_{k}_*')))); w, h = im.size; p = np.empty(w*h*4, 'f4'); im.pixels.foreach_get(p); a.append(p.reshape(h, w, 4)[::-1, :, :3])
    return np.hstack(a)
c, n, r = read('diff'), read('nor_gl'), read('rough')[..., :1]; l = c.mean(2, keepdims=True); h = np.clip((l-l.mean())*1.6+.5, 0, 1)
for a, name in ((np.dstack([(l+(c-l)*.75)*.9, 1-r]), 'Scan'), (np.dstack([n[..., :2], np.clip(.6+l, 0, 1), h]), 'Scan_n')): b = oiio.ImageBuf(np.ascontiguousarray(np.clip(a, 0, 1), 'f4')); b.specmod().attribute('oiio:UnassociatedAlpha', 1); b.write(f'{TEX}/{name}.png', 'uint8')
print('SCAN', c.shape, n.mean((0, 1)).round(2), r.mean().round(2))
