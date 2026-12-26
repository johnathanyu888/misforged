"""Bakes light into one picture: R moon, G open sky, B fire, A sunrise. Run: blender -b environment.blend -P bake.py -- <out> [preview.png]"""
import bpy, sys, math, os, json, numpy as np
from mathutils import Vector
a = sys.argv[sys.argv.index('--')+1:]; OUT = a[0]; SIZE = 2048
s = bpy.context.scene; s.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences
p.compute_device_type = 'CUDA'; p.get_devices()
for d in p.devices: d.use = d.type == 'CUDA'
s.cycles.device = 'GPU'; s.cycles.samples = 256; s.cycles.max_bounces = 5; s.cycles.transparent_max_bounces = 24
near = bpy.data.objects['Courtyard']; LEAF = bpy.data.images.load(os.path.join(OUT, '..', 'Textures', 'Leaf.png'))
def simple(m, img=None):
    m.use_nodes = True; t = m.node_tree; t.nodes.clear(); o = t.nodes.new('ShaderNodeOutputMaterial'); b = t.nodes.new('ShaderNodeBsdfDiffuse'); c = t.nodes.new('ShaderNodeVertexColor'); c.layer_name = 'Col'
    k = t.nodes.new('ShaderNodeVectorMath'); k.operation = 'MULTIPLY'; t.links.new(c.outputs[0], k.inputs[0]); t.links.new(c.outputs[0], k.inputs[1]); t.links.new(k.outputs[0], b.inputs[0]); t.links.new(b.outputs[0], o.inputs[0])
    if m.name in ('Leaf', 'Pine', 'Bloom'):              # only the tree throws shade, and only where it has petals
        x = t.nodes.new('ShaderNodeBsdfTransparent'); q = t.nodes.new('ShaderNodeMixShader'); q.inputs[0].default_value = 0; t.links.new(x.outputs[0], q.inputs[1]); t.links.new(b.outputs[0], q.inputs[2]); t.links.new(q.outputs[0], o.inputs[0])
        if m.name == 'Bloom': n = t.nodes.new('ShaderNodeTexImage'); n.image = LEAF; t.links.new(n.outputs[1], q.inputs[0])
    if img: n = t.nodes.new('ShaderNodeTexImage'); n.image = img; t.nodes.active = n
img = bpy.data.images.new('bake', SIZE, SIZE, float_buffer=True, alpha=False)
for m in bpy.data.materials: simple(m, img if m.name in [q.name for q in near.data.materials] else None)
w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (1, 1, 1, 1)
def sun(az, el, power, soft):
    l = bpy.data.lights.new('sun', 'SUN'); l.energy = power; l.angle = math.radians(soft); o = bpy.data.objects.new('sun', l); s.collection.objects.link(o)
    d = Vector((math.cos(math.radians(az))*math.cos(math.radians(el)), math.sin(math.radians(az))*math.cos(math.radians(el)), math.sin(math.radians(el)))); o.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); return [o]
def fire():
    r = []
    for x, y, z, k in json.load(open(os.path.join(OUT, 'fires.json')))['fires']:
        l = bpy.data.lights.new('f', 'POINT'); l.energy = 95*k; l.shadow_soft_size = .22; o = bpy.data.objects.new('f', l); o.location = (x, y, z+.45); s.collection.objects.link(o); r.append(o)
    for x, y, z, k in json.load(open(os.path.join(OUT, 'lamps.json')))['lamps']:
        l = bpy.data.lights.new('f', 'POINT'); l.energy = 26*k; l.shadow_soft_size = .1; o = bpy.data.objects.new('f', l); o.location = (x, y, z-.35); s.collection.objects.link(o); r.append(o)
    return r
sets = {'moon': (lambda: sun(97, 31, math.pi, 1.6), 0), 'sky': (lambda: [], 1), 'fire': (fire, 0), 'dawn': (lambda: sun(70, 22, math.pi, 1.2), 0)}
if len(a) > 1:
    c = bpy.data.cameras.new('c'); c.lens_unit = 'FOV'; c.angle = math.radians(95); o = bpy.data.objects.new('c', c); s.collection.objects.link(o); s.camera = o; c.clip_end = 5000
    sun(97, 31, 2.2, 1); fire(); bg.inputs[1].default_value = .35; bg.inputs[0].default_value = (.35, .5, 1, 1); s.cycles.samples = 48; s.cycles.use_denoising = True; s.render.resolution_x, s.render.resolution_y = 1200, 675
    for i, (pos, at) in enumerate((((0, -4, 1.7), (0, 12, 4.6)), ((0, 5, 1.7), (0, -12, 5)), ((3, -1, 1.7), (-12, 2, 4)), ((-4, 0, 1.7), (12, 1, 3)), ((0, -34, 26), (0, 2, 2)))):
        o.location = pos; o.rotation_euler = (Vector(at)-Vector(pos)).to_track_quat('-Z', 'Y').to_euler(); s.render.filepath = f'{a[1]}_{i}.png'; bpy.ops.render.render(write_still=True)
    sys.exit()
bpy.data.objects['Far'].hide_render = True; bpy.data.objects['Glow'].hide_render = True
bpy.ops.object.select_all(action='DESELECT'); near.select_set(True); bpy.context.view_layer.objects.active = near
near.data.uv_layers['Light'].active = True; s.render.bake.margin = 6; ch = {}
for k, (mk, sky) in sets.items():
    bg.inputs[1].default_value = sky; objs = mk()
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, use_clear=True)
    for o in objs: bpy.data.objects.remove(o)
    px = np.empty(SIZE*SIZE*4, 'f4'); img.pixels.foreach_get(px); ch[k] = px.reshape(-1, 4)[:, :3].mean(1); print(k, 'mean', ch[k].mean().round(3), 'p99', np.percentile(ch[k], 99).round(2))
enc = lambda v: np.sqrt(np.clip(v/2, 0, 1))         # square root keeps the shadows smooth in 8 bits
r = np.stack([enc(ch[k]) for k in ('moon', 'sky', 'fire', 'dawn')], -1).astype('f4')
im = bpy.data.images.new('Light', SIZE, SIZE, alpha=True); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'
im.pixels.foreach_set(r.ravel()); im.filepath_raw = os.path.join(OUT, '..', 'Textures', 'Light.png'); im.file_format = 'PNG'; im.save()
