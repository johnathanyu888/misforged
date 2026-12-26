import sys,bpy,os
OUT_,A,B,*who=sys.argv[sys.argv.index('--')+1:]; sys.path[:0]=[OUT_,A]; sys.argv=sys.argv[:sys.argv.index('--')+1]+[B,OUT_]; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); import view, characters as ch; from sculpt import *
view.setup((620,760),20)
light='LO' in who; who=[w for w in who if w!='LO']
for w in who:
    fn,_,kw=ch.WHO[w]; f=ch.Person(w,**kw); fn(f)
    for lo,hi,b in f.parts:
        for o in hi: o.hide_render=light; o.data.shade_smooth(); o.data.set_sharp_from_angle(angle=.7)
        lo.hide_render=not light
        if light: lo.data.shade_smooth(); lo.data.set_sharp_from_angle(angle=.84)
    for m in bpy.data.materials:
        if m.name.startswith('S_'):
            t=m.node_tree; wire(m,'normal'); t.links.new(t.nodes['color'].outputs[0],t.nodes['BS'].inputs['Base Color']); a=t.nodes.get('AL') or t.nodes.new('ShaderNodeAttribute'); a.name='AL'; a.attribute_name='Col'; t.links.new(t.nodes['color'].outputs[0],t.nodes['BS'].inputs['Emission Color']); mm=t.nodes.get('MM') or t.nodes.new('ShaderNodeMath'); mm.name='MM'; mm.operation='MULTIPLY'; mm.inputs[1].default_value=3; t.links.new(a.outputs['Alpha'],mm.inputs[0]); t.links.new(mm.outputs[0],t.nodes['BS'].inputs['Emission Strength']); sp=t.nodes.get('SP') or t.nodes.new('ShaderNodeSeparateXYZ'); sp.name='SP'; t.links.new(t.nodes['mask'].outputs[0],sp.inputs[0]); t.links.new(sp.outputs[0],t.nodes['BS'].inputs['Roughness']); t.links.new(sp.outputs[1],t.nodes['BS'].inputs['Metallic'])
    at,d=((0,-.03,1.57) if w!='Goblin' else (0,-.24,1.11),1.0) if not os.environ.get('BODY') else ((0,0,.93),4.3)
    for i,p in enumerate(((0,-1,.02),(.8,-.6,.08),(-.75,.65,.15))): view.shot(f'{OUT_}/hp_{w}{i}.png',tuple(a+b*(1 if d==1 else d) for a,b in zip(at,p)),at)
    print(w,sum(ntri(p[0]) for p in f.parts),'tris'); [bpy.data.objects.remove(o) for o in list(bpy.data.objects) if o.type=='MESH']
