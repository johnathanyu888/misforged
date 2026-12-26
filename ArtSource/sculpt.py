"""Sculpt-and-bake tools for characters and hero props. Every part has a detailed version and a light one. Dents, rivets, wear, grain and weave are
baked from the first onto the second, so a headset only draws the light one with two pictures: <Name>_c (color, A smoothness) and <Name>_n (RG relief, B crevices, A metal)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import bmesh
from mathutils.bvhtree import BVHTree
V3 = Vector
# ---------------------------------------------------------------- surfaces, as Cycles nodes
class Nodes:
    def __init__(self, t): self.t = t
    def __call__(self, kind, *a, out=0, **props):
        n = self.t.nodes.new('ShaderNode'+kind)
        for k, v in props.items(): setattr(n, k, v)
        for i, v in enumerate(a):
            if v is None: continue
            if isinstance(v, bpy.types.NodeSocket): self.t.links.new(v, n.inputs[i])
            else: n.inputs[i].default_value = v
        return n.outputs[out]
    def math(self, op, a, b=0.0, c=0.0): return self('Math', a, b, c, operation=op)
    def mix(self, f, a, b): n = self.t.nodes.new('ShaderNodeMix'); n.data_type = 'RGBA'; [self.t.links.new(v, s) if isinstance(v, bpy.types.NodeSocket) else setattr(s, 'default_value', v) for v, s in ((f, n.inputs[0]), (a, n.inputs[6]), (b, n.inputs[7]))]; return n.outputs[2]
    def noise(self, scale, detail=4, stretch=None, rough=.55):
        p = self('NewGeometry')
        if stretch: p = self('VectorMath', p, stretch, operation='MULTIPLY')
        return self('TexNoise', p, None, scale, detail, rough)
    def ramp(self, v, a, b): return self('MapRange', v, a, b, 0.0, 1.0, clamp=True)
    def vor(self, scale, feature='F1', rnd=1.0):
        n = self.t.nodes.new('ShaderNodeTexVoronoi'); n.feature = feature; self.t.links.new(self('NewGeometry'), n.inputs['Vector']); n.inputs['Scale'].default_value = scale; n.inputs['Randomness'].default_value = rnd; return n.outputs['Distance']
def rgb(h, k=1): return (*[(int(h[i:i+2], 16)/255)**2.2*k for i in (0, 2, 4)], 1)
def surface(kind):
    """Returns the material. Its three sockets (color, mask, shader) are wired to the output one at a time while baking."""
    m = bpy.data.materials.get('S_'+kind)
    if m: return m
    m = bpy.data.materials.new('S_'+kind); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); n = Nodes(t); at = t.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'; tint = at.outputs['Color']
    ao = n('AmbientOcclusion', None, .05, out=1); geo = t.nodes.new('ShaderNodeNewGeometry'); bev = n('Bevel', .006); edge = n.ramp(n.math('SUBTRACT', 1.0, n('VectorMath', bev, geo.outputs['Normal'], operation='DOT_PRODUCT', out=1)), .004, .06); big = n.noise(6); fine = n.noise(70, 6); cav = n.math('SUBTRACT', 1.0, n.ramp(ao, .35, .95)); mul = lambda c, f: n.mix(1.0, c, f) if False else n('VectorMath', c, f, operation='MULTIPLY'); metal, br, dist = 0.0, .5, .002
    if kind in ('Metal', 'Rust', 'Skull', 'Gold'):
        scr = n.ramp(n.noise(26, 3, (9, 1, .7)), .60, .72); scr2 = n.ramp(n.noise(26, 3, (.8, 1, 10)), .62, .73); dent = n.vor(24, 'SMOOTH_F1'); pit = n.ramp(fine, .56, .74); rust = n.ramp(n.math('ADD', n.math('MULTIPLY', cav, .55), n.noise(9, 8)), .66 if kind not in ('Rust', 'Skull') else .36, .86 if kind not in ('Rust', 'Skull') else .74); metal = 1.0
        tar = n.ramp(n.noise(11, 8), .38, .70); base = mul(tint, n('CombineXYZ', *[n.math('ADD', .20, n.math('MULTIPLY', n.math('ADD', big, n.math('MULTIPLY', tar, .7)), .62))]*3)); worn = n.mix(edge, base, mul(tint, (1.55, 1.55, 1.6))); c = n.mix(n.math('MULTIPLY', n.math('MAXIMUM', scr, scr2), .55), worn, mul(tint, (1.5, 1.5, 1.55))); dirt = rgb('2A221C') if kind != 'Gold' else rgb('3A2410'); c = n.mix(n.math('MULTIPLY', cav, .8), c, dirt)
        rc = n.mix(n.noise(40, 6), rgb('5A2A14'), rgb('A85A28')); c = n.mix(rust if kind not in ('Gold', 'Skull') else 0.0 if kind == 'Gold' else n.math('MULTIPLY', n.math('SUBTRACT', rust, cav), .45), c, rc); metal = n.math('SUBTRACT', 1.0, n.math('MULTIPLY', rust, .85)) if kind != 'Gold' else 1.0
        rough = n.math('ADD', n.math('ADD', .27 if kind not in ('Rust', 'Skull') else .5, n.math('MULTIPLY', n.math('SUBTRACT', 1.0, tar), .30)), n.math('MULTIPLY', n.math('MAXIMUM', cav, rust), .4)); h = n.math('ADD', n.math('MULTIPLY', dent, .55), n.math('SUBTRACT', n.math('MULTIPLY', pit, -.10 if kind not in ('Rust', 'Skull') else -.45), n.math('MULTIPLY', n.math('MAXIMUM', scr, scr2), .07))); br, dist = (.75, .010) if kind not in ('Rust', 'Skull') else (.8, .005)
    elif kind in ('Plate', 'Brass'):                    # looked-after armor: hammered smooth, fine hairlines, dark only in the seams
        ham = n.vor(38, 'SMOOTH_F1'); hair = n.math('MAXIMUM', n.ramp(n.noise(120, 2, (6, 6, .5)), .66, .74), n.ramp(n.noise(110, 2, (.5, .5, 7)), .68, .76)); tone = n.noise(4, 4); tar = n.ramp(n.noise(16, 7), .52, .78); c = mul(tint, n('CombineXYZ', *[n.math('ADD', .48, n.math('MULTIPLY', tone, .72))]*3)); c = n.mix(n.math('MULTIPLY', tar, .40), c, mul(tint, (.52, .47, .43))); c = n.mix(n.math('MULTIPLY', hair, .22), c, mul(tint, (1.5, 1.5, 1.5))); c = n.mix(n.math('MULTIPLY', edge, .75), c, mul(tint, (1.55, 1.55, 1.6))); c = n.mix(n.math('MULTIPLY', cav, .85), c, rgb('15110F')); metal = 1.0; rough = n.math('ADD', .20, n.math('ADD', n.math('MULTIPLY', tar, .22), n.math('MULTIPLY', n.math('MAXIMUM', cav, n.math('MULTIPLY', tone, .35)), .5))); h = n.math('SUBTRACT', n.math('MULTIPLY', ham, .8), n.math('MULTIPLY', hair, .03)); br, dist = .35, .004
    elif kind == 'Wool':                                # felted cloth: soft, slightly fuzzy, faded on the folds
        fz = n.noise(330, 5); wear = n.noise(6, 6); c = mul(tint, n('CombineXYZ', *[n.math('ADD', .35, n.math('MULTIPLY', n.math('ADD', n.math('MULTIPLY', fz, .55), n.math('MULTIPLY', wear, .75)), 1.0))]*3)); c = n.mix(n.math('MULTIPLY', edge, .4), c, mul(tint, (1.7, 1.65, 1.55))); c = n.mix(n.math('MULTIPLY', cav, .6), c, rgb('0A0908')); rough = .95; h = n.math('ADD', n.math('MULTIPLY', fz, .6), n.math('MULTIPLY', n.noise(40, 4), .5)); br, dist = .5, .0022
    elif kind == 'Mail':                                # rows of small riveted rings
        u = n('SeparateXYZ', n('NewGeometry')); X = n.math('MULTIPLY', n.math('ADD', u, t.nodes[u.node.name].outputs[1]), 420.0); Z = n.math('MULTIPLY', t.nodes[u.node.name].outputs[2], 420.0); row = n.math('MULTIPLY', n.math('SINE', n.math('ADD', X, n.math('MULTIPLY', n.math('FLOOR', n.math('DIVIDE', Z, math.pi)), math.pi/2))), n.math('SINE', Z)); ring = n.math('ABSOLUTE', row); h = n.ramp(n.math('ABSOLUTE', n.math('SUBTRACT', ring, .5)), .48, .05); c = n.mix(h, rgb('0C0C10'), mul(tint, (.85, .85, .9))); c = n.mix(n.ramp(n.noise(11, 6), .56, .75), c, rgb('4A2C1C')); rough = n.math('SUBTRACT', .62, n.math('MULTIPLY', h, .22)); metal = n.math('MULTIPLY', h, .9); br, dist = 1.0, .003
    elif kind == 'Cloth':
        u = n('SeparateXYZ', n('NewGeometry')); q = t.nodes[u.node.name]; w = n.math('MULTIPLY', n.math('SINE', n.math('MULTIPLY', n.math('ADD', q.outputs[0], q.outputs[1]), 1500.0)), n.math('SINE', n.math('MULTIPLY', q.outputs[2], 1500.0))); fold = n.noise(9, 3, (2.4, 2.4, .5)); stain = n.noise(5, 7); c = mul(tint, n('CombineXYZ', *[n.math('ADD', .12, n.math('MULTIPLY', n.math('ADD', n.ramp(stain, .25, .75), n.math('MULTIPLY', w, .05)), .95))]*3)); c = n.mix(n.math('MULTIPLY', edge, .5), c, mul(tint, (1.6, 1.55, 1.5))); c = n.mix(n.math('MULTIPLY', cav, .7), c, rgb('0E0A0C')); rough = .92; h = n.math('ADD', n.math('MULTIPLY', w, .03), n.math('MULTIPLY', fold, 1.6)); br, dist = .7, .010
    elif kind == 'Leather':
        crk = n.ramp(n.vor(140, 'DISTANCE_TO_EDGE'), 0.0, .10); wrk = n.noise(14, 5, (1, 1, 2.2)); c = mul(tint, n('CombineXYZ', *[n.math('ADD', .10, n.math('MULTIPLY', n.math('ADD', n.ramp(n.noise(9, 7), .28, .75), n.math('MULTIPLY', crk, .25)), .85))]*3)); c = n.mix(n.math('MULTIPLY', edge, .75), c, mul(tint, (2.1, 1.9, 1.7))); c = n.mix(n.math('MULTIPLY', cav, .85), c, rgb('0C0705')); rough = n.math('ADD', .45, n.math('MULTIPLY', wrk, .35)); h = n.math('ADD', n.math('MULTIPLY', crk, .13), n.math('MULTIPLY', wrk, 1.2)); br, dist = .6, .005
    elif kind == 'Face':                                # living skin: the big colors are painted on the points, pores and oil come from here
        por = n.vor(900); c = mul(tint, n('CombineXYZ', n.math('ADD', .86, n.math('MULTIPLY', fine, .28)), n.math('ADD', .80, n.math('MULTIPLY', fine, .40)), n.math('ADD', .78, n.math('MULTIPLY', fine, .44)))); c = n.mix(n.math('MULTIPLY', n.math('SUBTRACT', 1.0, n.ramp(por, .05, .45)), .30), c, mul(tint, (.72, .60, .56))); c = n.mix(n.math('MULTIPLY', cav, .80), c, mul(tint, (.36, .16, .12))); rough = n.math('ADD', .50, n.math('MULTIPLY', big, .26)); h = n.math('ADD', n.math('MULTIPLY', n.ramp(por, 0.0, .5), .5), n.math('MULTIPLY', n.noise(210, 4), .7)); br, dist = .45, .0008
    elif kind == 'Painted':                             # color, roughness and metal all come from the points
        q = t.nodes.new('ShaderNodeAttribute'); q.attribute_name = 'Mat'; sp = n('SeparateXYZ', q.outputs['Color']); sp = t.nodes[sp.node.name]; c = n.mix(n.math('MULTIPLY', cav, .45), tint, mul(tint, (.35, .32, .30))); rough, metal, h = sp.outputs[0], sp.outputs[1], n.math('MULTIPLY', big, 0.0); br, dist = 0.0, .001
    elif kind == 'Vein':                                # a body of dark stuff with magic running through it; glows where its color is bright
        w_ = n.noise(9, 3); crk = n.math('SUBTRACT', 1.0, n.ramp(n.math('ABSOLUTE', n.math('SUBTRACT', n.noise(15, 3, (1, 1, .45)), .5)), .003, .017)); on_ = n.ramp(n.noise(8, 3), .34, .46); v_ = n.math('MULTIPLY', crk, on_); c = n.mix(v_, mul(rgb('16121E')[:3], n('CombineXYZ', *[n.math('ADD', .5, w_)]*3)), tint); rough = .55; h = n.math('SUBTRACT', n.noise(22, 3), n.math('MULTIPLY', v_, .8)); br, dist = .5, .003
    elif kind in ('Hair', 'Eye'): c, rough, h = tint, .58 if kind == 'Hair' else .06, n.math('MULTIPLY', big, 0.0); br, dist = 0.0, .001
    elif kind in ('Ice', 'Shard'):                                 # clear crystal: deep blue inside, frost on the edges, fractures within
        crk = n.math('MULTIPLY', n.math('SUBTRACT', 1.0, n.ramp(n.math('ABSOLUTE', n.math('SUBTRACT', n.noise(15, 2), .5)), .0, .009)), n.ramp(n.noise(11, 2), .46, .60)); frost = n.ramp(n.math('ADD', n.noise(38, 8), n.math('MULTIPLY', edge, .35)), .52, .80); c = mul(tint, n('CombineXYZ', *[n.math('ADD', .25, n.math('MULTIPLY', n.noise(13, 5), 1.5))]*3)); c = n.mix(n.math('MULTIPLY', cav, .85), c, rgb('10264E')); c = n.mix(n.math('MULTIPLY', crk, .55), c, rgb('D6ECFF')); c = n.mix(n.math('MULTIPLY', frost, .62), c, rgb('C4DDF4')); metal = n.math('MULTIPLY', n.math('SUBTRACT', 1.0, frost), .55); rough = n.math('ADD', .10, n.math('MULTIPLY', frost, .5)); h = n.math('ADD', n.math('MULTIPLY', crk, -.35), n.math('ADD', n.noise(24, 3), n.math('MULTIPLY', frost, .25))); br, dist = .5, .003
    elif kind in ('Oak', 'Wood'):
        k = 1 if kind == 'Oak' else .6; warp = n.noise(5, 3); g = n('VectorMath', n('NewGeometry'), (1, 1, .16), operation='MULTIPLY'); g = n('VectorMath', g, n('VectorMath', n('CombineXYZ', warp, warp, 0.0), (.10, .10, .10), operation='MULTIPLY'), operation='ADD'); gr = n('TexNoise', g, None, 95*k, 5, .6); fis = n.ramp(n('TexNoise', g, None, 62*k, 4, .6), .38, .50); c = n.mix(gr, mul(tint, (.48, .44, .40)), mul(tint, (1.05, 1.0, .92))); c = n.mix(n.math('MULTIPLY', n.math('SUBTRACT', 1.0, fis), .75), c, mul(tint, (.20, .15, .11))); c = n.mix(n.math('MULTIPLY', edge, .6), c, mul(tint, (1.7, 1.6, 1.4))); c = n.mix(n.math('MULTIPLY', cav, .7), c, rgb('120A06'))
        if kind == 'Oak': c = n.mix(n.math('MULTIPLY', n.ramp(n.noise(8, 7), .46, .66), .75), c, rgb('4A5230'))         # moss in the grain
        rough = n.math('ADD', .62, n.math('MULTIPLY', gr, .25)); h = n.math('ADD', n.math('MULTIPLY', fis, .9), n.math('MULTIPLY', gr, .45)); br, dist = .85, .006*k
    elif kind == 'Scale':
        sc_ = n.vor(12, 'F1', .6); rim = n.ramp(n.vor(12, 'DISTANCE_TO_EDGE', .6), 0.0, .16); sm = n.vor(34); c = n.mix(rim, mul(tint, (.10, .11, .16)), mul(tint, n('CombineXYZ', *[n.math('ADD', .6, n.math('MULTIPLY', big, .8))]*3))); c = n.mix(n.math('MULTIPLY', edge, .7), c, mul(tint, (1.8, 1.8, 1.9))); c = n.mix(n.math('MULTIPLY', cav, .7), c, rgb('080A12')); metal = .75; rough = n.math('ADD', .30, n.math('MULTIPLY', n.math('SUBTRACT', 1.0, rim), .4)); h = n.math('ADD', n.math('MULTIPLY', n.math('SUBTRACT', rim, sc_), .9), n.math('MULTIPLY', sm, .06)); br, dist = 1.0, .06
    elif kind in ('Stone', 'Bark', 'Bone'):
        crk = n.ramp(n.vor(7, 'DISTANCE_TO_EDGE'), 0.0, .02); c = mul(tint, n('CombineXYZ', *[n.math('ADD', .40, n.math('MULTIPLY', n.math('ADD', big, fine), .62))]*3)); c = n.mix(n.math('MULTIPLY', n.math('SUBTRACT', 1.0, crk), .45), c, mul(tint, (.30, .27, .25))); c = n.mix(n.math('MULTIPLY', edge, .6), c, mul(tint, (1.6, 1.55, 1.5))); c = n.mix(n.math('MULTIPLY', cav, .75), c, rgb('14100C')); rough = .8; h = n.math('ADD', n.math('MULTIPLY', crk, .4), n.math('ADD', big, n.math('MULTIPLY', fine, .5))); br, dist = .7, .008
    else:                                               # crystal, embers: the glow itself lives in vertex alpha
        c = mul(tint, n('CombineXYZ', *[n.math('ADD', .55, n.math('MULTIPLY', big, .9))]*3)); rough = .7 if kind == 'Ember' else .14; metal = 0.0
        h = n.noise(20, 4) if kind != 'Ember' else n.ramp(n.vor(22, 'DISTANCE_TO_EDGE'), 0.0, .2); br, dist = .3, .004
    bs = t.nodes.new('ShaderNodeBsdfPrincipled'); bn = n('Bump', br, dist); bn = t.nodes[bn.node.name]; bn.inputs['Strength'].default_value = br; bn.inputs['Distance'].default_value = dist; t.links.new(h, bn.inputs['Height']); t.links.new(bev, bn.inputs['Normal']); t.links.new(bn.outputs[0], bs.inputs['Normal']); mask = n('CombineXYZ', rough, metal, ao)
    e = t.nodes.new('ShaderNodeEmission'); o = t.nodes.new('ShaderNodeOutputMaterial'); e.name = 'E'; o.name = 'OUT'; bs.name = 'BS'; rr = [t.nodes.new('NodeReroute') for _ in (0, 1)]; rr[0].name, rr[1].name = 'color', 'mask'; t.links.new(c, rr[0].inputs[0]); t.links.new(mask, rr[1].inputs[0]); return m
def wire(m, what): t = m.node_tree; o = t.nodes['OUT'].inputs[0]; t.links.new(t.nodes['BS'].outputs[0], o) if what == 'normal' else (t.links.new(t.nodes[what].outputs[0], t.nodes['E'].inputs[0]), t.links.new(t.nodes['E'].outputs[0], o))
# ---------------------------------------------------------------- pieces
def link(o): bpy.context.scene.collection.objects.link(o); return o
def paint(me, col, glow=0):
    a = me.color_attributes.get('Col') or me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.tile(np.array([*col[:3], glow], 'f'), len(me.vertices)))
def make(name, v, f, kind, col, glow=0): me = bpy.data.meshes.new(name); me.from_pydata([tuple(q) for q in v], [], f); me.update(); paint(me, col, glow); me.materials.append(surface(kind)); return link(bpy.data.objects.new(name, me))
def solid(o, *mods):
    """Apply modifiers given as (type, {settings})."""
    for t, kw in mods:
        m = o.modifiers.new(t, t)
        for k, v in kw.items(): setattr(m, k, v)
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); old = o.data; o.data = me; bpy.data.meshes.remove(old); return o
def copy(o): q = o.copy(); q.data = o.data.copy(); return link(q)
def ntri(o): return sum(len(p.vertices)-2 for p in o.data.polygons)
def lighter(o, tris): q = copy(o); r = tris/max(1, ntri(q)); return solid(q, ('TRIANGULATE', {}), ('DECIMATE', dict(ratio=min(1, r), use_collapse_triangulate=True))) if r < 1 else solid(q, ('TRIANGULATE', {}))
def outward(o): bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
class Figure:
    """A character or prop being put together. add() takes a detailed object and how many triangles its light version may use."""
    def __init__(self, name, seed=1): self.name = name; self.parts = []; self.zoom = {}; self.reach = .22; self.rng = random.Random(seed or name)
    def add(self, hi, tris=None, bone='Root', deco=(), lo=None):
        lo = lo or lighter(hi, tris or 10**9); self.parts.append((lo, [hi, *deco], bone)); return hi
    def kit(self, bone, fn, smooth=0, over={}):
        """Pieces made with the modelling kit. over renames materials, e.g. {'Metal': 'Rust'}."""
        k = Kit(3); k.rng = self.rng; fn(k)
        for m, g in k.g.items():
            o = make(self.name+m, g['v'], g['f'], over.get(m, m), (1, 1, 1)); o.data.color_attributes['Col'].data.foreach_set('color', np.array([(*c[:3], c[3] if m in GLOWS else 0) for c in g['c']], 'f').ravel()); o.data.validate(); solid(o, ('WELD', dict(merge_threshold=1e-5))); outward(o)
            hi = solid(copy(o), ('SUBSURF', dict(levels=smooth, render_levels=smooth))) if smooth else o; self.add(hi, None, bone, lo=lighter(o, max(40, ntri(o)*.52)))
    def polish(self):
        """Swaps battered metal for the clean kind, for gear that somebody looks after."""
        for q in {h.data for p in self.parts for h in p[1]}:
            new = {'S_Metal': 'Plate', 'S_Gold': 'Brass'}.get(q.materials[0].name)
            if new: q.materials[0] = surface(new)
    def finish(self, bones, out, size=2048, limit=9000, tex=None, cage=.012, gap=3):
        s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.device = 'GPU'; pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'CUDA'; pr.get_devices(); [setattr(d, 'use', d.type == 'CUDA') for d in pr.devices]; s.cycles.samples = 12; s.cycles.use_denoising = False
        for i, (lo, hi, bone) in enumerate(self.parts):
            lo.data.materials.clear(); lo.data.materials.append(bpy.data.materials.new(f'P{i}.')); lo.data.polygons.foreach_set('material_index', np.zeros(len(lo.data.polygons), 'i')); flat = hi[0].data.materials[0].name in ('S_Crystal', 'S_Shard') and len(hi[0].data.polygons) < 900; lo.data.shade_flat() if flat else lo.data.shade_smooth() if i in self.zoom else (lo.data.shade_smooth(), lo.data.set_sharp_from_angle(angle=math.radians(48)))
            for u in list(lo.data.uv_layers): lo.data.uv_layers.remove(u)
            for h in hi: h.data.shade_flat() if flat else (h.data.shade_smooth(), h.data.set_sharp_from_angle(angle=math.radians(40))); h.hide_render = True
            if isinstance(bone, list): [(lo.vertex_groups.get(b) or lo.vertex_groups.new(name=b)).add([i for i, q in enumerate(bone) if q == b], 1, 'REPLACE') for b in sorted(set(bone))]
            elif isinstance(bone, str): lo.vertex_groups.new(name=bone).add(range(len(lo.data.vertices)), 1, 'REPLACE')
            else: skin(lo, bone)
        los = [p[0] for p in self.parts]; bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in los]; bpy.context.view_layer.objects.active = los[0]; bpy.ops.object.join(); o = los[0]; o.name = self.name; n = len(o.data.polygons)
        o.data.uv_layers.new(name='UVMap'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=.0025, area_weight=.3); bpy.ops.object.mode_set(mode='OBJECT'); slot = [int(m.name.split('.')[0][1:]) for m in o.data.materials]
        if self.zoom:                                       # faces: one unbroken piece of skin, and more of the picture than their size would give them
            of = np.array([slot[p.material_index] for p in o.data.polygons]); whole = np.isin(of, [i for i, (_, w) in self.zoom.items() if w]); o.data.polygons.foreach_set('select', whole); bpy.ops.object.mode_set(mode='EDIT')
            if whole.any(): bpy.ops.uv.unwrap(method='ANGLE_BASED', margin=.002)
            bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT'); uv = o.data.uv_layers.active.data; X = np.empty(len(uv)*2, 'f'); uv.foreach_get('uv', X); k = np.repeat([self.zoom.get(q, (1, 0))[0] for q in of], [p.loop_total for p in o.data.polygons]); X = X.reshape(-1, 2)*k[:, None]; uv.foreach_set('uv', X.astype('f').ravel())
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(margin=.0025, rotate=True); bpy.ops.object.mode_set(mode='OBJECT')
        # Every pair of parts moves to its own spot in space, so one bake can do them all without layers hitting each other.
        at_ = np.zeros(len(o.data.vertices)); 
        for p in o.data.polygons: at_[list(p.vertices)] = slot[p.material_index]*gap
        def move(k): X = np.empty(len(at_)*3, 'f4'); o.data.vertices.foreach_get('co', X); X[::3] += k*at_; o.data.vertices.foreach_set('co', X); o.data.update()
        rest = np.empty(len(at_)*3, 'f4'); o.data.vertices.foreach_get('co', rest); move(1); his = [h for p in self.parts for h in p[1]]
        for i, p in enumerate(self.parts):
            for h in p[1]: h.data.transform(h.matrix_world); h.matrix_world = Matrix(); h.data.transform(Matrix.Translation((i*gap, 0, 0)))
        bpy.ops.object.select_all(action='DESELECT'); [h.select_set(True) for h in his]; bpy.context.view_layer.objects.active = his[0]; [setattr(h, 'hide_render', False) for h in his]; bpy.ops.object.join(); high = his[0]
        px = {}
        for what in ('color', 'mask', 'normal'):
            im = bpy.data.images.new(what+self.name, size, size, float_buffer=True); im.colorspace_settings.name = 'Non-Color'; im.generated_color = (.5, .5, 1, 1) if what == 'normal' else (.2, .2, .2, 1)
            for m in bpy.data.materials:
                if m.name.startswith('S_'): wire(m, what)
            for sl in o.data.materials: sl.use_nodes = True; nd = sl.node_tree.nodes.get('IMG') or sl.node_tree.nodes.new('ShaderNodeTexImage'); nd.name = 'IMG'; nd.image = im; sl.node_tree.nodes.active = nd
            bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); high.select_set(True); bpy.context.view_layer.objects.active = o; k = dict(use_selected_to_active=True, cage_extrusion=cage, max_ray_distance=cage*2.5, margin=5, use_clear=False)
            bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT', **k) if what == 'normal' else bpy.ops.object.bake(type='EMIT', **k)
            a = np.empty(size*size*4, 'f4'); im.pixels.foreach_get(a); px[what] = a.reshape(size, size, 4); bpy.data.images.remove(im)
        c, m, nn = px['color'], px['mask'], px['normal']; tex = tex or os.path.join(out, '..', 'Textures')
        for tag, a, cs in (('c', np.dstack([np.clip(c[..., :3], 0, 1)**(1/2.2), 1-m[..., :1]]), 'sRGB'), ('n', np.dstack([nn[..., :2], m[..., 2:3], m[..., 1:2]]), 'Non-Color')):
            im = bpy.data.images.new(tag, size, size, alpha=True); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(np.clip(a, 0, 1).astype('f4').ravel()); im.filepath_raw = os.path.join(tex, f'{self.name}_{tag}.png'); im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
        o.data.vertices.foreach_set('co', rest); o.data.update(); bpy.data.objects.remove(high)
        me = o.data; me.materials.clear(); me.materials.append(bpy.data.materials.get('Hero') or bpy.data.materials.new('Hero')); me.polygons.foreach_set('material_index', np.zeros(n, 'i')); shade(o, self.reach)
        if bones:
            ar = bpy.data.armatures.new(self.name+'Rig'); rig = link(bpy.data.objects.new(self.name+'Rig', ar)); bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT')
            for b, (h, t, p) in bones.items(): e = ar.edit_bones.new(b); e.head, e.tail = h, t; e.parent = ar.edit_bones[p] if p else None
            bpy.ops.object.mode_set(mode='OBJECT'); o.parent = rig; o.modifiers.new('Rig', 'ARMATURE').object = rig
        print(f'{self.name:14s}{n:6d} tris {len(self.parts):3d} parts', flush=True); assert n <= limit, f'{self.name} is over {limit} triangles'; return o
def shade(o, reach=.22, rays=24):
    """Soft contact shade between parts, in vertex color. Glow stays in alpha."""
    bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update(); tree = BVHTree.FromBMesh(bm); r = random.Random(1); D = []
    while len(D) < rays:
        d = V3((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1)))
        if .1 < d.length < 1: D.append(d.normalized())
    out = []
    for v in bm.verts:
        w = h = 0
        for d in D: q = d.dot(v.normal); d = d if q > 0 else -d; q = abs(q); hit = tree.ray_cast(v.co+v.normal*.004+d*.003, d, reach); w += q; h += q*(1-hit[3]/reach) if hit[0] else 0
        out.append(max(.2, 1-1.05*h/w)**.5)
    bm.free(); a = o.data.color_attributes['Col']; c = np.empty(len(out)*4, 'f'); a.data.foreach_get('color', c); c = c.reshape(-1, 4); g = c[:, 3].copy(); c[:, :3] = np.where(g[:, None] > .02, c[:, :3], 1)*np.array(out, 'f')[:, None]; a.data.foreach_set('color', c.ravel())
DIM = dict(Wood=.36, Bark=.30, Stone=.30, Leather=.6, Cloth=.75)          # the old colors were brightened to sit on a dark texture
def from_gear(f, k, bone=None, kinds={}, smooth=0):
    """Take over pieces made for the older Gear kit: same shapes, new surfaces."""
    for m, g in k.g.items():
        if not g['v']: continue
        o = make(f.name+m, g['v'], g['f'], kinds.get(m, m), (1, 1, 1)); o.data.color_attributes['Col'].data.foreach_set('color', np.array([(c[0]**2*k_, c[1]**2*k_, c[2]**2*k_, c[3] if m in GLOWS else 0) for k_ in [DIM.get(m, 1)] for c in g['c']], 'f').ravel()); outward(o); f.add(solid(copy(o), ('SUBSURF', dict(levels=smooth))) if smooth else o, None, bone or g['b'], lo=solid(copy(o), ('TRIANGULATE', {})))
def segdist(p, a, b): d = b-a; t = min(1, max(0, (p-a).dot(d)/d.length_squared)); return (p-(a+d*t)).length
def skin(o, bones, sharp=7):
    """Bend smoothly at the joints: each vertex follows its nearest bones."""
    g = {}
    for v in o.data.vertices:
        w = sorted(((1/(segdist(v.co, V3(h), V3(t))*BIAS.get(n.replace('Left', '').replace('Right', ''), 1)+.004)**sharp, n) for n, (h, t, _) in bones.items() if n != 'Shield' and not (n.startswith('Left') and v.co.x < -.02 or n.startswith('Right') and v.co.x > .02)), reverse=True)[:3]; s = sum(q for q, _ in w)
        for q, n in w:
            if q/s > .04: g.setdefault(n, o.vertex_groups.get(n) or o.vertex_groups.new(name=n)).add([v.index], q/s, 'REPLACE')
BIAS = dict(UpperArm=1.25, Hips=.8, Spine=.75, Chest=.62, Neck=1.1, Head=.75)
