import bpy,numpy as np,math
from mathutils import Vector
def setup(res=(800,900),samples=24):
    sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.device='GPU'; pr=bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type='CUDA'; pr.get_devices(); [setattr(d,'use',d.type=='CUDA') for d in pr.devices]; sc.cycles.samples=samples; sc.cycles.use_denoising=False
    w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.10,.12,.18,1); w.node_tree.nodes['Background'].inputs[1].default_value=1.2
    for p,e,c in (((-1.2,-1.6,2.6),40,(1,.85,.7)),((1.5,-.3,2.0),25,(.6,.7,1))):
        l=bpy.data.lights.new('l','AREA'); l.energy=e; l.size=.6; l.color=c; o=bpy.data.objects.new('l',l); sc.collection.objects.link(o); o.location=p; o.rotation_euler=(Vector((0,-.05,1.57))-Vector(p)).to_track_quat('-Z','Y').to_euler()
    sc.render.resolution_x,sc.render.resolution_y=res; sc.view_settings.view_transform='Standard'
def shot(path,p,at=(0,-.05,1.565),lens=85):
    sc=bpy.context.scene; c=bpy.data.cameras.new('c'); c.lens=lens; o=bpy.data.objects.new('c',c); sc.collection.objects.link(o); sc.camera=o; o.location=p; o.rotation_euler=(Vector(at)-Vector(p)).to_track_quat('-Z','Y').to_euler(); sc.render.filepath=path; bpy.ops.render.render(write_still=True)
