"""草莓切片外带盒。使用独立后台场景，分件和轴心与 TwinSupply 的合盖动作一致。"""
import sys, bpy
from pathlib import Path
if not bpy.app.background:
    raise RuntimeError('外带盒需要独立的 Blender 后台进程。')
sys.path.insert(0,str(Path(__file__).resolve().parent))
from blender_twins import *

scene.name='莓果夜市 · 草莓外带盒'
# 下盒留空，摆入原来的切片。底脚圆角和翻折边分开做。
box((0,0,.062),(.975,.708,.116),berry,.055)
box((0,0,.115),(.89,.627,.075),'FFD9A7',.029)
for i in (-1,1):
    box((0,i*.319,.276),(.98,.094,.434),'FF81A1',.045)
    box((i*.443,0,.275),(.1,.646,.433),'FF89A4',.047)
    box((0,i*.366,.094),(.877,.025,.052),peach,.012)
    box((i*.49,0,.099),(.022,.564,.063),peach,.01)
    # 奶油色拉带，金色扣件，桃心糖。
    for j in (-1,1):
        box((j*.338,i*.364,.276),(.076,.023,.425),milk,.01)
        disk((j*.338,i*.378,.228),.053,.024,aqua,turn(90),.012,24)
        ball((j*.338,i*.391,.229),(.035,.017,.035),seafoam,n=14)
        box((i*.492,j*.206,.27),(.012,.054,.386),milk,.006)
    disk((i*.492,0,.261),.108,.034,berrydark,turn(0,90),.014)
    disk((i*.513,0,.261),.088,.035,straw,turn(0,90),.016)
    sweet_star((i*.535,0,.263),.062,sugar,turn(0,0,90))
    # 正反面的可爱浮雕，背面同样可读。
    def stamp(x,y,z):return Vec((x,i*(.365+y),z))
    C=turn(90,0,0)
    disk(stamp(0,.009,.255),.19,.04,'E14D75',C,.019,36)
    disk(stamp(0,.031,.255),.182,.058,toast,C,.023,36)
    disk(stamp(0,.054,.255),.156,.044,milk,C,.021,36)
    ring(stamp(0,.076,.255),.147,.008,'FFF9DB',C,36)
    # 圆三角的莓果和三片薄荷叶
    lathe(stamp(0,.076,.256),[(0,-.116),(.04,-.10),(.081,-.057),(.108,.006),(.108,.04),(.093,.074),(.05,.085),(0,.086)],'F04264',n=28,oval=.53)
    for s in (-1,1):
        ball(stamp(s*.038,.13,.266),(.0095,.008,.016),coco,n=12)
        ball(stamp(s*.065,.122,.238),(.018,.012,.0085),'FFADAE',n=12)
        ball(stamp(s*.042,.111,.345),(.059,.024,.023),shrub,turn(0,s*19),n=14)
        for x,y,z in [(.02,.113,.175),(.052,.107,.203),(.079,.115,.285)]:
            ball(stamp(x*s,y,z),(.006,.004,.009),straw,turn(0,s*22),8)
    ball(stamp(0,.112,.364),(.022,.022,.048),aqua,turn(0,11),14)
    thread([stamp(.018*cos(t*pi/8),.133,.243-.012*sin(t*pi/8)) for t in range(9)],.005,coco,8)
    for side in (-1,1):
        for j in range(3):
            bead(stamp(side*(.222+.023*(j%2)),.004,.146+j*.101),(.016,.014,.016),sugar if j%2==0 else peach,10)
# 折页轴
for x in (-.264,.264):
    bar((x-.066,-.349,.49),(x+.066,-.349,.49),.038,berrydark,16,True)
base_mesh=save_piece('BoxBase')
# 盒盖局部下表面位于原点，绕后边转动。
box((0,0,.05),(1.045,.77,.111),toast,.054)
box((0,0,.088),(1.055,.78,.104),milk,.051)
box((0,0,.128),(.992,.715,.06),'FFE2AD',.03)
box((0,0,.154),(.839,.59,.048),'FFF2CD',.023)
for s in (-1,1):
    for j in range(10):
        bead((-.4375+.0972*j,.368*s,.061),(.06,.031,.049+.011*(j%2)),milk,12)
    for j in range(7):
        bead((.5*s,-.3+.1*j,.06),(.031,.06,.055),milk,12)
    box((s*.336,0,.17),(.079,.666,.034),berry,.016)
    box((s*.336,0,.188),(.027,.615,.012),peach,.004)
    disk((s*.209,0,.186),.077,.053,berry,edge=.024)
    disk((s*.209,0,.209),.066,.045,straw,edge=.022)
    for j in range(3):
        ball(((.087*j-.087),.192*s,.178),(.022,.022,.013),[aqua,berry,straw][j],n=12)
# 圆角提手
pts=[(-.209,0,.22),(-.209,0,.319)]
pts+=[(-.116-.093*cos(a*pi/20),0,.319+.093*sin(a*pi/20)) for a in range(1,11)]
pts+=[(.116+.093*sin(a*pi/20),0,.319+.093*cos(a*pi/20)) for a in range(11)]
pts+=[(.209,0,.22)]
thread(pts,.0425,berry,16)
bar((-.119,0,.412),(.119,0,.412),.047,'FF9DAD',20,True)
for i in (-1,0,1):bar((i*.076-.017,0,.412),(i*.076+.017,0,.412),.048,milk,18)
# 奶油内衬和翻盖后的心形糖章，文字信息留给本地化界面。
box((0,0,-.004),(.889,.603,.022),'FFE8B4',.011)
box((0,0,-.014),(.835,.551,.018),'FFF6CE',.009)
for sign in (-1,1):
    for j in range(11):
        box((-.365+.073*j,sign*.245,-.024),(.041,.012,.007),'FFB55A',.003)
    for j in range(6):
        box((sign*.387,-.18+.072*j,-.024),(.012,.039,.007),'FFB55A',.003)
    for j in range(3):
        bead((sign*(.271+.027*(j%2)),-.117+.109*j,-.026),(.022,.022,.010),[aqua,peach,straw][j],10)
disk((0,0,-.026),.197,.019,straw,edge=.009,n=28)
disk((0,0,-.035),.177,.019,peach,edge=.009,n=28)
disk((0,0,-.045),.158,.015,berry,edge=.007,n=26)
box((0,0,-.055),(.072,.236,.027),milk,.014)
box((0,0,-.057),(.236,.072,.027),milk,.014)
lid=save_piece('BoxLid')
# 编辑场景中包含同一套三维切片模型，开盖和合盖时均可查看。
before=set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=str(dest/'Twin42Slice.glb'))
cake=next(m for m in bpy.data.objects if m not in before and m.type=='MESH')
cake.data.materials.clear();cake.data.materials.append(satin)
cake.data.color_attributes[0].name='Sugar'
cake.name='草莓切片'
for n,z,s in [(1,.267,.536),(6,.267,.536),(12,.153,.272),(44,.153,.272),(51,.267,.536)]:
    cake.location=(0,0,z);cake.scale=(s,)*3
    cake.keyframe_insert(data_path='location',frame=n)
    cake.keyframe_insert(data_path='scale',frame=n)
pivot=bpy.data.objects.new('盒盖轴 · 30 fps',None)
scene.collection.objects.link(pivot);pivot.location=(0,-.36,.49)
lid.parent=pivot;lid.location=(0,.36,0)
scene.frame_start=1;scene.frame_end=54;scene.render.fps=30
for n,a in [(1,98),(8,98),(18,0),(20,3.1),(23,0),(39,0),(51,98),(54,98)]:
    pivot.rotation_euler.x=deg(a);pivot.keyframe_insert(data_path='rotation_euler',frame=n)
scene.frame_set(24)
# 浅粉色摄影台与两盏柔光灯，仅用于编辑预览。
bpy.ops.mesh.primitive_plane_add(size=120,location=(0,0,-.001))
floor=bpy.context.object;floor.name='粉色摄影台'
paper=bpy.data.materials.new('摄影台');paper.diffuse_color=linear('F6B2C6');floor.data.materials.append(paper)
paper.use_nodes=True
back=next(n for n in paper.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
back.inputs['Base Color'].default_value=linear('F4A4BC')
back.inputs['Roughness'].default_value=.65
world=bpy.data.worlds.new('奶油天光');world.color=(.51,.38,.55);scene.world=world
world.use_nodes=True
shade=next(n for n in world.node_tree.nodes if n.type=='BACKGROUND')
shade.inputs[0].default_value=(.59,.51,.71,1)
shade.inputs[1].default_value=.65
scene.view_settings.view_transform='Khronos PBR Neutral'
scene.view_settings.exposure=-.26
def aim(ob,p,t):
    ob.location=p;ob.rotation_euler=(Vec(t)-Vec(p)).to_track_quat('-Z','Y').to_euler()
for label,loc,col,watts,r in [('柔光',(-2,1.4,3.1),(1,.89,.81),168,2.4),('边光',(1,-2,2.3),(1,.78,.86),142,1.7),('补光',(2.5,1.5,1.1),(.68,.91,1),66,2.2)]:
    src=bpy.data.lights.new(label,'AREA');src.energy=watts;src.shape='DISK';src.size=r;src.color=col
    obj=bpy.data.objects.new(label,src);scene.collection.objects.link(obj);aim(obj,loc,(0,0,.4))
cam=bpy.data.cameras.new('外带盒');camera=bpy.data.objects.new('外带盒',cam);scene.collection.objects.link(camera)
cam.type='ORTHO';cam.ortho_scale=2.47
aim(camera,(-1.59,3.28,2.55),(0,-.063,.616));scene.camera=camera
scene.render.resolution_x=1280;scene.render.resolution_y=1024;scene.render.resolution_percentage=100
scene.render.engine='CYCLES';scene.cycles.samples=16;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=6
for area in bpy.context.screen.areas if bpy.context.screen else []:
    if area.type=='VIEW_3D':
        view=area.spaces.active
        view.region_3d.view_perspective='CAMERA'
        view.shading.color_type='VERTEX'
        view.overlay.show_overlays=False
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(studio/'草莓外带盒.blend'),compress=True)
print('Takeaway',len(base_mesh.data.vertices),len(lid.data.vertices))
