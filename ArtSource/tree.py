"""Turns Poly Haven's scan of a real old tree (island_tree_02, CC0) into the light courtyard tree.
Writes tree.npz (trunk, boughs and where blossom grows, all read by environment.py) and the Tree/Bough pictures. Run: blender -b -P tree.py -- <island_tree_02.gltf> <Assets/Art/Textures>"""
import sys, os, bpy, numpy as np

SRC, TEX = sys.argv[-2:]; HERE = os.path.dirname(os.path.abspath(__file__)); SIZE = 2.6; bpy.ops.wm.read_homefile(use_empty=True); bpy.ops.import_scene.gltf(filepath=SRC)
o = next(q for q in bpy.data.objects if q.type == 'MESH'); me = o.data; P = np.array([o.matrix_world @ v.co for v in me.vertices]); F = np.array([p.vertices[:] for p in me.polygons]); M = np.array([p.material_index for p in me.polygons]); UV = np.empty(len(me.loops)*2); me.uv_layers[0].data.foreach_get('uv', UV); UV = UV.reshape(-1, 3, 2)
base = P[(P[:, 2] > .06) & (P[:, 2] < .2)][:, :2]; mid = np.array([*(base.min(0)+base.max(0))/2, .07]); P = (P-mid)*SIZE          # sunk a little, so the sand it was scanned on stays under the paving
def light(f, uv, want):
    """The same shape with fewer triangles, keeping its picture."""
    k, i = np.unique(f, return_inverse=True); m = bpy.data.meshes.new('t'); m.from_pydata(P[k].tolist(), [], i.reshape(-1, 3).tolist()); m.uv_layers.new().data.foreach_set('uv', uv.ravel()); q = bpy.data.objects.new('t', m); bpy.context.scene.collection.objects.link(q); bpy.context.view_layer.objects.active = q
    q.modifiers.new('w', 'WELD').merge_threshold = 1e-4; d = q.modifiers.new('d', 'DECIMATE'); d.ratio = want/len(f); d.use_collapse_triangulate = True; m = q.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); u = np.empty(len(m.loops)*2); m.uv_layers[0].data.foreach_get('uv', u); return np.array([v.co for v in m.vertices], 'f'), np.array([p.vertices[:] for p in m.polygons]), u.reshape(-1, 2).astype('f')
t = M == 0; r = np.linalg.norm(P[F][:, :, :2], axis=2).min(1); t &= ~((P[F][:, :, 2].max(1) < .02) & (r > .5)); tv, tf, tu = light(F[t], UV[t], 3000)
b = np.flatnonzero(M == 2); _, ids = np.unique(P[F[b]].reshape(-1, 3).round(4), axis=0, return_inverse=True); ids = ids.reshape(-1, 3); lab = np.arange(ids.max()+1)
while True:                                                 # find each separate bough, then keep the big ones: the blossom hides the rest
    n = lab.copy(); m = lab[ids].min(1); [np.minimum.at(n, ids[:, k], m) for k in range(3)]; n = n[n]
    if (n == lab).all(): break
    lab = n
part = lab[ids[:, 0]]; area = np.linalg.norm(np.cross(P[F[b][:, 1]]-P[F[b][:, 0]], P[F[b][:, 2]]-P[F[b][:, 0]]), axis=1); size = np.bincount(part, area); big = np.argsort(-size)[:110]; b = b[np.isin(part, big)]; bv, bf, bu = light(F[b], UV[b], 2200)
leaf = P[F[M == 1]].mean(1); r = np.random.default_rng(3); leaf = leaf[r.permutation(len(leaf))[:30000]]; tips = [leaf[0]]; d = np.full(len(leaf), 9e9)
for _ in range(119): d = np.minimum(d, ((leaf-tips[-1])**2).sum(1)); tips.append(leaf[int(d.argmax())])       # evenly spread through the real crown
for _ in range(4): tips = [leaf[a].mean(0) if (a := ((leaf[:, None, :]-np.array(tips)[None])**2).sum(2).argmin(1) == i).any() else q for i, q in enumerate(tips)]
np.savez_compressed(HERE+'/tree.npz', v=tv, f=tf, uv=tu, bv=bv, bf=bf, buv=bu, tips=np.array(tips, 'f')); print('TREE trunk', len(tf), 'boughs', len(bf), 'size', P.min(0).round(1), P.max(0).round(1))
for name, scan in (('Tree', 'island_tree_02'), ('Bough', 'island_tree_02_branches')):
    get = lambda k: (lambda im: (im.colorspace_settings.__setattr__('name', 'Non-Color'), np.array(im.pixels[:], 'f').reshape(im.size[1], im.size[0], 4))[1])(bpy.data.images.load(os.path.join(os.path.dirname(SRC), 'textures', f'{scan}_{k}_2k.jpg'))); c, n, a = get('diff'), get('nor_gl'), get('arm'); lum = c[..., :3].mean(2); c[..., 3] = 1-a[..., 1]; n[..., 2] = .35+.65*a[..., 0]; n[..., 3] = np.clip(.45+(lum-lum.mean())*1.2, 0, 1)          # height guessed from brightness: cracks are dark
    for k, px in (('c', c), ('n', n)): im = bpy.data.images.new(name+k, px.shape[1], px.shape[0], alpha=True); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(px.ravel()); im.filepath_raw = os.path.join(TEX, f'{name}_{k}.png'); im.file_format = 'PNG'; im.save()
