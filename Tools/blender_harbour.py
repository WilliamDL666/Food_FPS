# V40. Blender 5.3.  blender -b --factory-startup -P Tools/blender_harbour.py
# 也可用 MCP 在独立的空白场景执行。局部 -Y 朝向街道，Z 向上。
import bpy,sys,math,random
from pathlib import Path
from math import pi, sin, cos
sys.path.insert(0,str(Path(__file__).resolve().parent))
from blender_berry_market import *
if not bpy.app.background and (bpy.data.filepath and not bpy.data.filepath.endswith("SodaHarbour.blend") or any(o.name not in ("Camera","Light","Cube") and not o.get("harbour40") for o in bpy.context.scene.objects)):
    raise RuntimeError("请在独立的空场景中运行")
for o in list(bpy.context.scene.objects): bpy.data.objects.remove(o,do_unlink=True)
mesh.__init__()
scene=bpy.context.scene
scene.name='V40 Berry Harbour'
OUT=TOON/'Playset'
STUDIO=PROJECT/'production'/'Harbour40'
STUDIO.mkdir(exist_ok=True,parents=True)
ASSETS={}
F=turn(90)
S=turn(0,90)
milk='FFF0D6'; butter='FFCC69'; mango='FFAF31'; sun='FFDA35'
aqua='45DCCD'; blue='39BEED'; sky='56E6FB'; green='4ECF89'; lime='93DD34'
ink='542539'; grape='9759BA'; berry='F34668'; blush='FF89A5'; sorbet='FF6D94'
cocoa='984531'; choco='6C322B'; copper='D87742'; pale='FFBC85'; bone='FFFCED'
from mathutils.bvhtree import BVHTree
def sugar_shadow(m,r):
    # 余弦加权半球采样，暖色接触阴影只烘到本件的颜色，不依赖 Unity 静态光照。
    bvh=BVHTree.FromPolygons([v.co[:] for v in m.vertices],[p.vertices[:] for p in m.polygons])
    shades=m.color_attributes['Sugar'].data
    samples=12
    dirs=[(cos(i*2.399963)*math.sqrt((i+.5)/samples),sin(i*2.399963)*math.sqrt((i+.5)/samples),math.sqrt(1-(i+.5)/samples)) for i in range(samples)]
    for v in m.vertices:
        n=v.normal.copy()
        if n.length_squared<.01: continue
        t=n.orthogonal().normalized()
        u=n.cross(t)
        p=v.co+n*(r*.007)
        oc=0
        for x,y,z in dirs:
            dist=bvh.ray_cast(p,t*x+u*y+n*z,r)[3]
            if dist is not None: oc+=1-dist/r
        k=min(.66,.826*oc/samples)
        if k>0:
            data=shades[v.index]
            a,b,c,d=data.color
            data.color=(a*(1-.88*k),b*(1-1.12*k),c*(1-.82*k),d)
def save(name):
    # 顶点色烘入一点底部接触遮蔽。每件一批，动态部件独立轴心。
    ob=mesh.obj('H40'+name)
    if name not in ('Glass','Roof','Canopy','Print','Fire','Shield','Scent','Lights'):
        sugar_shadow(ob.data,min(1.56,.21*max(ob.dimensions)+.19))
    ob['harbour40']=True
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    ASSETS[name]=ob
    bpy.ops.export_scene.gltf(filepath=str(OUT/(ob.name+'.glb')),use_selection=True,export_format='GLB',
        export_vertex_color='ACTIVE',export_materials='NONE',export_animations=False,export_cameras=False,export_lights=False)
    print('HARBOUR',name,len(ob.data.vertices))
def bead(p,r,c):ball(p,r,c,n=10)
def brick(p,sz,c,e=.06,rot=I):box(p,sz,c,e,rot,1)
def trim(x,y,z,r,c,base=0):
    pts=[(x-r,y,base),(x-r,y,z)]+[(x-r*cos(i*pi/18),y,z+r*sin(i*pi/18)) for i in range(1,19)]+[(x+r,y,base)]
    thread(pts,.135,c,12)
def window(x,y,z,w=1,c=mango):
    box((x,y,z),(w*1.86,.24,1.94),c,.13)
    disk((x,y,z+.93),w*.94,.23,c,F,.05)
    trim(x,y-.12,z+.93,w,milk,z-.86)
    bar((x,y-.13,z-.87),(x,y-.13,z+.88+w),.055,butter)
    brick((x,y-.11,z+.66),(w*2,.12,.105),butter)
    box((x,y-.09,z-.94),(w*2.55,.55,.32),pale,.147)
    for j in range(-2,3):
        bead((x+j*w*.383,y-.25,z-.72),(.275,.25,.24+abs(j%2)*.14),[green,aqua,berry,sun,green][j+2])
def awning(x,y,z,w,n,c):
    for j in range(n):
        u=x+w*((j+.5)/n-.5)
        col=c if j%2==0 else milk
        box((u,y,z),(w/n+.015,1.66,.27),col,.128,turn(16))
        box((u,y-.761,z-.305),(w/n+.015,.31,.42),col,.147)
        ball((u,y-.767,z-.443),(w/n*.494,.151,.207),col,n=12)
def wafer(p,sz):
    x,y,z=p; a,b,c=sz
    box(p,sz,butter,.096)
    for i in (-1,1):
        brick((x,y,z+i*c*.32),(a+.04,b+.04,.28*c),mango,.09)
    for i in range(round(a/.48)):
        u=x-a*.5+.23+i*.48
        for sign in (-1,1):bead((u,y+sign*b*.501,z),(.052,.018,.053),'DF8127')
def rail(x1,x2,y,z,col=aqua):
    n=max(1,round(abs(x2-x1)/1.4))
    for j in range(n+1):
        x=x1+(x2-x1)*j/n
        bar((x,y,z),(x,y,z+.86),.083,col)
        disk((x,y,z+.11),.138,.21,milk,edge=.046,n=12)
        bead((x,y,z+.925),.136,sun if j%3==0 else milk)
    bar((x1,y,z+.815),(x2,y,z+.815),.102,col,12,True)
    bar((x1,y,z+.408),(x2,y,z+.408),.044,milk,10,True)
def rope(a,b,height):
    pts=[]
    for i in range(33):
        t=i/32
        p=V(a).lerp(V(b),t)-Z*(height*4*t*(1-t));pts.append(p)
        if i%2:bar(p,p-Z*.129,.055,cocoa,8);bead(p-Z*.202,.128,'FFF593')
    thread(pts,.023,choco,8)
def medallion(x,y,z,r):
    disk((x,y,z),r,.19,milk,F,.085)
    disk((x,y-.103,z),r*.86,.08,blush,F)
    star((x,y-.192,z),r*.8,sun)
def lemon(p,r,rot=F):
    v=V(p); d=rot@Z
    disk(v,r,r*.24,mango,rot,.045,28)
    disk(v+d*r*.126,r*.9,r*.08,milk,rot,.016,28)
    disk(v+d*r*.16,r*.773,r*.095,sun,rot,.017,28)
    for j in range(8):
        a=TAU*j/8; q=v+d*r*.199
        bar(q,q+rot@V((r*.788*cos(a),r*.788*sin(a),0)),.033*r,milk,8)
    bead(v+d*r*.213,r*.145,milk)
def cherry(p,r):
    ball(p,r,berry)
    thread([V(p)+V((sin(i/8)*.85*r,0,(.8+i/7)*r)) for i in range(10)],r*.078,leaf,8)
    bead(V(p)+V((-.36,-.77,.478))*r,r*.132,milk)
def swirl(p,r):
    for j in range(5):ball(V(p)+Z*r*.228*j,(r*(1-.142*j),r*(1-.142*j),r*.346),bone,turn(0,j*2.4,j*23),n=20)
def burger():
    disk((0,0,.49),3.27,.94,'EC8632',edge=.39,n=48)
    for i in range(20):
        a=i*TAU/20
        ball((2.699*cos(a),2.699*sin(a),1.025+.09*sin(a*5)),(.751,.648,.248),green,n=12)
    disk((0,0,1.46),3.15,.77,choco,edge=.349,n=40)
    for j in range(10):
        a=j*TAU/10
        box((2.226*cos(a),2.226*sin(a),1.883),(1.77,1.87,.163),sun,.078,turn(0,6,j*36))
    disk((0,0,2.139),3.135,.425,'EF353E',edge=.194,n=44)
    lathe((0,0,2.256),[(0,0),(3.09,0),(3.28,.187),(3.31,.464),(3.2,.9),(2.835,1.4),(2.2,1.805),(1.42,2.058),(.65,2.173),(0,2.21)],'FF9C41',n=56)
    for n,r,z in [(6,.82,4.39),(12,1.87,4.164),(17,2.69,3.756),(21,3.125,3.25)]:
        for j in range(n):
            a=j*TAU/n+n
            ball((r*cos(a),r*sin(a),z+.045*cos(12*a)),(.166,.087,.101),milk,turn(0,r*16,360*a/TAU),10)
def shop(kind):
    col='FF7650' if kind==0 else 'FCA92F'
    for r,h,z,c in [(4.43,.43,.22,milk),(4.21,4,2.28,col),(4.4,.5,4.39,milk),(4.31,.21,4.69,mango)]:disk((0,0,z),r,h,c,edge=.159,n=48)
    for i in range(-3,4):
        a=TAU*i/9
        base=len(mesh.verts)
        window(0,-4.14,1.58,.928,'FFE178')
        awning(0,-4.52,3.58,2.992,5,berry if not kind else aqua)
        m=turn(0,0,360*i/9)
        mesh.verts[base:]=[m@v for v in mesh.verts[base:]]
    if kind==0:
        mark=len(mesh.verts);burger()
        mesh.verts[mark:]=[v*1.323+Z*4.671 for v in mesh.verts[mark:]]
    else:
        lathe((0,0,4.7),[(0,0),(4.14,0),(4.27,.233),(4.251,.531),(3.011,4.7),(2.789,4.86),(0,4.87)],'FFCF42',n=56)
        lathe((0,0,4.7),[(3.344,3.718),(3.261,4.13),(3.053,4.772),(2.959,4.922),(2.741,5.04),(0,5.06)],'C85524',n=72,wave=lambda a,i: (.29*sin(9*a)+.132*sin(15*a)) if i==0 else 0)
        swirl((0,0,9.889),1.75);cherry((0,0,12.11),.922)
    save('Flan' if kind else 'Burger')
shop(0);shop(1)
# 汽水瓶冰室
lathe((0,0,0),[(0,.03),(2.77,.03),(3.02,.16),(3.16,.45),(3.21,1.75),(3.1,3.9),(2.89,5.6),(2.52,6.36),(1.77,7.3),(1.43,8.5),(1.39,10.2),(0,10.2)],blue,n=48)
for h,r in ((.37,3.16),(4.37,3.07),(9.4,1.42),(10.19,1.45)):ring((0,0,h),r,.174,milk,n=44)
for i in range(12):
    a=i*TAU/12
    ball((2.93*cos(a),2.93*sin(a),4.65+.167*sin(4*a)),(.608,.61,.628),milk,n=12)
for j in range(38):
    a=j*2.399; z=5.24+j*.111; r=max(1.405,3.03-(z-5.24)*.497)
    bead((r*cos(a),r*sin(a),z),.13+.08*cos(j),'94FFFF')
disk((0,0,10.4),1.634,.61,berry,edge=.21,n=36)
for i in range(28):
    a=TAU*i/28
    bead((1.624*cos(a),1.624*sin(a),10.418),(.078,.089,.246),sorbet)
straw=[(0,0,10.44),(0,0,11.92),(.034,0,12.212),(.216,0,12.451),(.507,0,12.527),(1.9,0,12.527)]
thread(straw,.31,milk,18)
for x,z,o in [(0,10.989,I),(0,11.839,I),(.77,12.527,S),(1.56,12.527,S)]:disk((x,0,z),.322,.45,berry,o)
window(0,-3.11,1.609,1.371);awning(0,-3.43,3.54,4.76,9,berry)
lemon((0,-2.847,6.101),1.097)
save("Bottle")
# 街边糕点屋
for i,c in enumerate(('68CBCB','C18BE6','FD7C8A','CD7C57')):
    box((0,2,3.813),(8,4,7.92),c,.556)
    box((0,2,7.85),(8.3,4.3,.93),milk,.454)
    for j in range(10):
        bead((-3.51+.78*j,.04,7.56),(.54,.45,.42+.21*cos(4*j)),milk)
    for x in (-2.46,0,2.46):
        window(x,0,4.82,.94)
        window(x,0,1.23,.86,'FFE799')
    awning(0,-.35,3.32,8.02,13,[mango,grape,berry,choco][i])
    box((0,-.039,.115),(8.08,.43,.427),milk,.18)
    disk((0,-.941,3.36),.814,.23,[aqua,sorbet,berry,copper][i],F,.097)
    if i==0:lemon((0,-1.076,3.36),.626)
    if i==1:
        ring((0,-1.151,3.36),.409,.207,sorbet,F)
        for j in range(7):bead((.406*cos(j*.898),-1.345,3.36+.406*sin(j*.898)),.052,sun)
    if i==2:cherry((0,-1.156,3.283),.371)
    if i==3:box((0,-1.161,3.37),(.79,.28,.79),choco,.132,turn(0,45))
    swirl((0,1.744,8.14),1.471)
    save('House'+str(i))

# 奶油步道。入口分别在两端相反侧，桥面标高 3.9 米
def walkway(length,kind):
    y=1.8
    wafer((0,0,-.267),(length,3.6,.534))
    for s in (-1,1):
        rail(-length*.5+(3.11 if s==-1 else 0),length*.5-(3.11 if s==1 else 0),s*1.68,0,aqua if not kind else butter)
        for x in (-length*.5+1.59,length*.5-1.59):
            disk((x,s*1.39,-2.09),.26,3.733,butter,edge=.08,n=16)
            disk((x,s*1.39,-3.73),.38,.47,mango,edge=.08,n=16)
        dist=length*.5-1.58
        pts=[(-dist*cos(pi*i/28),s*1.402,-2.103+1.568*sin(pi*i/28)) for i in range(29)]
        thread(pts,.217,butter if not kind else copper,12)
    medallion(0,-1.89,-.203,.663)
    disk((0,1.91,-.23),.647,.19,milk,F,.058)
    star((0,2.028,-.23),.545,sun)
    save('Span'+str(kind))
walkway(13.4,0);walkway(10.4,1)
# 每步 0.195 米，Unity 使用光滑斜面行走
for i in range(20):
    x=3.8-i*.4; z=(i+1)*.195
    brick((x,0,z-.18),(.437,2.62,.36),butter if i%2==0 else 'FFBF4F',.055)
    brick((x+.191,0,z-.043),(.076,2.628,.069),milk,.033)
for s in (-1,1):
    for i in range(6):
        x=4-i*1.6; z=i*.78
        bar((x,1.265*s,z-.28),(x,1.265*s,z+.93),.085,aqua)
        bead((x,1.265*s,z+.95),.157,sun)
    for z,c,r in ((.87,aqua,.129),(-.23,mango,.192)):
        bar((4,1.265*s,z),(-4,1.265*s,z+3.9),r,c,16,True)
save('Stairs')
# 滨水引导、缆灯和柠檬渡船
rail(-2.47,2.47,0,0)
ring((0,-.152,.559),.391,.127,milk,F)
for j in range(4):
    a=j*pi*.5+.8
    thread([(.391*cos(a+t*.084),-.152,.559+.391*sin(a+t*.084)) for t in range(-4,5)],.132,berry,10)
save('Quay')
rope((-6.6,0,0),(6.6,0,0),1.359)
save('Lights')
lathe((0,0,0),[(0,-.06),(1.87,-.06),(2.277,.165),(2.36,.36),(2.36,.495),(0,.495)],berry,n=48,oval=.547)
for r,z,c in ((2.255,.26,milk),(2.274,.459,blush),(2.236,.543,milk)):ring((0,0,z),r,.11,c,n=44,oval=.548)
disk((0,0,.558),2.239,.17,butter,edge=.08,n=44,oval=.53)
for x in (-1.48,1.48):
    for s in (-1,1):
        bar((x,.789*s,.5),(x,.789*s,2.728),.079,milk)
    box((x,0,.86),(.5,1.511,.363),mango,.138)
    box((x*1.121,0,1.119),(.179,1.411,.577),butter,.089)
    for i in range(-2,3):brick((x*1.063,i*.266,1.18),(.152,.238,.432),sun,.053)
for i in range(11):
    c=(berry if i%2==0 else milk)
    for side in (-1,1):
        box(((i-5)*.364,side*.621,2.812),(.368,1.287,.14),c,.061,turn(-side*12))
        ball(((i-5)*.364,side*1.224,2.645),(.184,.124,.15),c,n=12)
for x in (-1.563,1.563):
    for s in (-1,1):bead((x,.909*s,.766),.19,milk)
for j in range(4):bead((.82*j-1.26,0,2.531),.118,sun)
save("Ferry")
lemon((0,0,0),.663)
for j in range(10):
    a=j*TAU/10
    brick((.663*cos(a),0,.663*sin(a)),(.162,.382,.104),butter,.036,turn(0,-36*j))
save('Wheel')
# 工坊的拱形山墙 / 屋顶截面。廊道宽 10.4 米
def arch(x,y,z,w,h,r,c):
    thread([(x-w,y,z)]+[(x-w*cos(pi*j/26),y,z+h*sin(pi*j/26)) for j in range(27)]+[(x+w,y,z)],r,c,12)
for a in (-1,1):
    box((a*4.966,0,2.914),(.493,.714,5.992),choco,.22)
    box((a*4.966,0,1.58),(.613,.841,3.248),copper,.24)
    bar((a*4.961,0,5.82),(a*4.961,0,6.761),.212,copper,14)
    bead((a*4.959,0,6.281),.312,butter)
arch(0,0,6.644,4.977,2.736,.223,copper)
arch(0,0,6.581,4.824,2.556,.058,butter)
rope((-4.88,0,6.371),(4.88,0,6.371),1.09)
save('Arch')
for j in range(14):
    a=(j+.5)*pi/14
    x=-4.984*cos(a); z=6.69+2.773*sin(a)
    brick((x,0,z),(pi/14*math.sqrt((4.984*sin(a))**2+(2.773*cos(a))**2)+.035,5.099,.064),'FFE3B4' if j%2==0 else 'FFBEC2',.025,turn(0,-math.degrees(math.atan2(2.773*cos(a),4.984*sin(a)))))
save('Roof')
# 可可厨房，视窗、压力表、搅拌桶
box((0,.241,3.267),(5.16,.48,6.633),cocoa,.15)
for a in (-1,1):
    for z in (1.5,4.634):
        window(a*1.201,-.046,z,.82,'FFBD71')
for z in (3.287,6.36):
    box((0,-.166,z),(5.218,.394,.26),copper,.083)
save('Wall')
def pipe(pts,r):
    thread(pts,r,copper,18)
    for p,q in ((pts[0],pts[1]),(pts[-1],pts[-2])):
        d=(V(q)-V(p)).normalized()
        rot=Z.rotation_difference(d).to_matrix()
        disk(V(p)+d*.142,r*1.26,.22,pale,rot,.05)
lathe((0,0,0),[(0,0),(1.259,0),(1.467,.24),(1.57,1.136),(1.57,3.14),(1.41,3.45),(0,3.45)],copper,n=40)
for z in (.328,2.691,3.464):ring((0,0,z),1.498,.136,pale,n=36)
disk((0,0,3.435),1.404,.125,choco,edge=.052,n=36)
for j in range(4):ring((0,0,3.523+.034*j),1.22-j*.255,.079,'9C4526',n=32)
for s in (-1,1):
    pipe([(s*1.42,0,1.43),(s*1.973,0,1.43),(s*2.163,0,1.506),(s*2.258,0,1.7),(s*2.258,0,5.481),(s*2.214,0,5.676),(s*2.043,0,5.764),(s*1.789,.86,5.764)],.217)
    for z in (2.5,4.688):disk((s*2.27,0,z),.283,.151,pale)
pipe([(0,0,5.394),(0,0,6.772),(0,.085,6.981),(0,.302,7.108),(0,1.921,7.108)],.457)
bar((0,0,3.43),(0,0,5.624),.285,choco,24)
for r,y,c in ((.56,-1.529,butter),(.449,-1.618,milk)):
    disk((0,y,2.272),r,.227,c,F,.092)
for j in range(-4,5):
    a=j*.374
    bead((.361*sin(a),-1.759,2.272+.361*cos(a)),.047,berry if j>2 else choco)
bar((0,-1.757,2.272),(.213,-1.757,2.495),.046,berry,10,True)
bead((0,-1.77,2.272),.077,cocoa)
save('Vat')
for s in (-1,1):
    brick((0,s*.647,.356),(11.7,.133,.696),aqua,.053)
    brick((0,s*.64,.651),(11.768,.147,.1),milk,.04)
    for j in range(12):
        for a in (-1,1):
            brick((-5.42+.973*j,s*.72,.372+a*.082),(.268,.083,.074),sun,.032,turn(0,38*a))
for j in range(30):
    disk((-5.655+j*.39,0,.479),.193,1.253,berry if j%2==0 else milk,F,.033,12)
save('Belt')
box((0,0,.137),(1.477,1.068,.253),choco,.074)
for j in (-1,0,1):
    for s in (-1,1):box((j*.478,s*.259,.274),(.456,.478,.246),cocoa,.084)
save('Bar')
for j in range(3):
    box((0,0,.229+.459*j),(1.581,1.107,.431),[choco,cocoa,choco][j],.115)
for y in (-.557,.557):
    for x in (-.48,0,.48):brick((x,y,1.097),(.385,.107,.29),copper,.069)
box((0,0,.68),(.208,1.167,1.441),butter,.081)
save('Cargo')

# 果冻、辣锅与棉花糖糖罐
for r,h,z,c in [(1.19,.269,.137,mango),(1.173,.116,.261,butter),(1.147,.113,.325,milk)]:
    disk((0,0,z),r,h,c,edge=.052,n=36)
for y in (-1,1):
    for j in (-1,0,1):disk((j*.292,y*1.17,.175),.089,.07,ink,F,.031,n=14)
save('Pad')
for y in (-1,1):
    for j in (-1,0,1):disk((j*.292,y*1.211,.175),.076,.043,'FFF784',F,.018,n=14)
save('Dots')
for i in range(12):
    a=i*pi/6
    ball((.615*cos(a),.615*sin(a),.154),(.374,.279,.505),'83E93C' if i%2==0 else '68D829',turn(0,18,i*30),16)
disk((0,0,.288),.686,.793,lime,edge=.28)
star((0,-.901,.235),.247,sun)
star((0,.901,.235),.247,sun)
save('Jelly')
lathe((0,0,0),[(0,0),(.787,0),(.931,.142),(1.114,.372),(1.151,1.066),(1.046,1.124),(.961,1.005),(.71,.211),(0,.209)],copper,n=40)
ring((0,0,1.037),1.086,.106,pale)
disk((0,0,.109),1.106,.218,butter,edge=.101,n=32)
disk((0,0,.981),.995,.078,'FF7230',edge=.035,n=36)
for s in (-1,1):box((s*1.267,0,.832),(.663,.413,.243),berry,.115)
for i in range(16):bead((1.114*sin(i*pi/8),1.114*cos(i*pi/8),.612),.081,butter)
medallion(0,-1.091,.612,.324)
save('Pot')
lathe((0,0,0),[(0,-.07),(1.093,-.07),(1.182,0),(1.158,.102),(.73,.193),(.31,.261),(0,.27)],copper,n=32)
bead((0,0,.346),.177,berry)
save('Lid')
for i in range(5):
    a=i*TAU/5
    bead((.806*cos(a),.806*sin(a),0),(.14,.113,.149),mango)
brick((.28,.29,.046),(.3,.321,.304),milk,.033,turn(15,22,12))
bead((-.51,.22,.07),(.157,.398,.162),green)
disk((.08,-.336,0),.089,.37,milk)
ball((.08,-.336,.164),(.261,.247,.151),cocoa,n=12)
thread([(-.45,-.12,.03),(-.333,-.35,.11),(-.22,-.43,.177)],.108,berry)
save('Soup')
for z,h,r,c in ((.094,.179,.652,blush),(.362,.53,.623,sorbet),(.645,.169,.677,milk),(1.651,.113,.614,milk),(1.795,.237,.589,blush)):
    disk((0,0,z),r,h,c,edge=.081)
for i in range(14):
    a=i*TAU/14
    ball((.584*cos(a),.584*sin(a),.347),(.075,.133,.296),milk,turn(0,0,i*360/14),n=10)
bead((0,0,1.969),.116,berry)
medallion(0,-.611,.427,.273)
thread([(0,-.3,.727),(0,-.824,.958),(0,-1.027,.967)],.155,butter)
disk((0,-1.028,.967),.207,.121,milk,F,.056)
disk((0,-1.101,.967),.13,.03,berry,F,.013)
save('Tank')
disk((0,0,1.159),.559,.968,'FFDCE5',edge=.136,n=32)
save('Glass')
for j in range(16):
    a=j*2.3
    ball((.236*cos(a),.236*sin(a),.211+.04*j),(.247,.273,.227),[blush,'FFAFDD','FFCAEB'][j%3],n=12)
save('Floss')
# 大招模型
for j in range(3):
    brick((0,0,.066+j*.118),(2.729,.92,.112),[butter,milk,mango][j],.04)
for j in range(-5,6):brick((j*.247,0,.344),(.059,.89,.047),butter,.02)
for j in range(-1,2):brick((0,j*.298,.344),(2.719,.057,.045),butter,.02)
for s in (-1,1):disk((s*1.416,.414,.141),.142,.153,sorbet,S,.044,14)
save('Fold')
box((0,0,.491),(2.15,2.124,.982),butter,.21)
for z,c in ((.267,sorbet),(.43,milk),(.956,blush)):box((0,0,z),(2.177,2.171,.22),c,.106)
for i in range(8):
    bead((-1.01+.286*i,-1.026,.877),(.152,.102,.13+sin(i)*.062),blush)
disk((0,0,1.267),.117,.549,milk)
thread([(.119*cos(i*.4),.119*sin(i*.4),1.086+.016*i) for i in range(26)],.036,sorbet,8)
save('Cake')
ball((0,0,.196),(.147,.148,.272),sun,n=16)
save('Fire')
# 双座布丁车与透明车篷分件
box((0,0,.543),(2.167,2.377,.736),mango,.317)
box((0,0,.856),(2.207,2.437,.23),milk,.114)
for s in (-1,1):
    for y in (-.79,.79):
        disk((s*1.085,y,.419),.439,.352,berry,S,.127)
        disk((s*1.281,y,.419),.233,.056,butter,S)
    bead((s*.658,-1.179,.594),.139,'FFF583')
    box((s*.486,.557,1.069),(.778,.267,.713),sorbet,.128)
medallion(0,-1.211,.523,.288)
thread([(1.034*cos(i*pi/24),0,.844+1.215*sin(i*pi/24)) for i in range(25)],.066,butter,12)
cherry((0,0,2.121),.18)
save('Bus')
lathe((0,0,.871),[(1.055,0),(1.019,.474),(.861,.946),(.669,1.083),(.327,1.155),(0,1.16)],'FFCB42',n=32,oval=1.093)
save('Canopy')
# 寿司放映机
for a in (0,2.094,4.189):bar((0,0,.822),(.431*cos(a),.431*sin(a),.045),.056,copper,12,True)
box((0,0,1),(.697,.917,.566),aqua,.115)
for s in (-1,1):
    disk((0,s*.325,1.468),.309,.226,butter,S,.05)
    for j in range(4):
        for side in (-1,1):
            disk((side*.116,s*.325+.171*cos(j*pi/2),1.468+.171*sin(j*pi/2)),.081,.038,cocoa,S,n=12)
disk((0,-.497,1.039),.198,.312,choco,F)
disk((0,-.667,1.039),.158,.062,sky,F)
save('Reel')
# 发条分身及回放影偶
ball((0,0,.758),(.51,.447,.675),'9449C6',n=20)
ball((0,-.314,.917),(.391,.154,.344),bone,n=18)
for s in (-1,1):
    bead((s*.153,-.464,.948),(.046,.036,.082),ink)
    bead((s*.241,-.441,.871),(.062,.022,.037),blush)
    ball((s*.466,-.036,.624),(.159,.183,.259),milk,turn(16,-32*s),n=12)
    ball((s*.219,-.039,.142),(.172,.224,.133),milk,n=12)
thread([(-.073,-.457,.884),(0,-.477,.84),(.073,-.457,.884)],.016,ink,8)
ring((0,0,.627),.449,.084,sun,n=18,oval=.916)
ring((0,0,1.388),.356,.184,mango)
ring((0,0,1.461),.35,.154,berry)
for j in range(12):
    a=j*pi/6;bead((.39*cos(a),.39*sin(a),1.602),.036,[sun,milk,aqua][j%3])
cherry((0,0,1.603),.115)
bar((0,.327,.823),(0,.701,.823),.074,butter)
for s in (-1,1):ring((s*.132,.679,.823),.135,.045,sun,F,n=14)
save('Decoy')
# 胶片脚印和脚底汽水泡
for s in (-1,1):
    ball((.126*s,.149*s,.022),(.098,.158,.022),aqua,n=10)
    for j in (-1,0,1):bead((.128*s+j*.062,.15*s-.166,.025),.034,sky)
save('Print')

# 技能的独立外观和关节
for j in (-1,0,1):
    box((0,j*.116,0),(1.128,.115,1.836),butter if j else milk,.055)
for s in (-1,1):
    for x in range(-3,4):
        brick((x*.162,s*.189,0),(.032,.066,1.794),mango,.014)
    for z in range(-5,6):
        brick((0,s*.189,z*.176),(1.105,.06,.029),mango,.013)
save("Waffle")
# 圆角焦糖透明盾与软边，保持中部可视
box((0,0,0),(4.36,.237,1.89),'FFC049',.111)
save("Shield")
for sign in (-1,1):
    box((sign*2.117,0,0),(.171,.242,1.818),butter,.077)
    box((0,0,sign*.906),(4.117,.234,.153),mango,.073)
    for side in (-1,1):
        bead((sign*2.106,0,side*.873),.173,milk)
medallion(0,-.081,-.779,.27)
save("Edge")
bar((0,0,0),(0,0,.72),.041,mango,10,True)
ball((0,0,.442),(.241,.225,.174),lime,n=14)
ball((.03,0,.57),(.163,.166,.137),lime,n=14)
for s in (-1,1):
    bead((s*.081,-.201,.476),(.028,.017,.041),ink)
    bead((s*.127,-.179,.423),.033,blush)
save("Wasabi")
for j in range(3):
    thread([(-.12+j*.125+.071*sin(i*.394+j),.016*i,.048*i) for i in range(17)],.021,'CEFF76',8)
save("Scent")
for j in range(4):
    a=j*TAU/4
    ball((.328*cos(a),.341*sin(a),.384),(.389,.388,.378),['FF88C1','FFC3E0','FFA7D3','FFB8D8'][j],n=14)
ball((0,0,.55),(.489,.479,.453),'FFAEDB',n=16)
save("Puff")
disk((0,0,0),.121,.054,berry,edge=.021,n=16)
disk((0,0,.026),.084,.032,milk,n=16)
save("Cap")
# 两岸的铜柱、方向灯与掌舵台
disk((0,0,.416),.166,.838,sorbet,edge=.071,n=18)
disk((0,0,.809),.197,.117,milk,edge=.056,n=18)
ball((0,0,1.001),.203,'FFEA98',n=16)
save("Beacon")
# 拐角糖果花坛，扭纹棒棒糖与细小的彩糖花
box((0,0,.364),(2.965,1.31,.773),aqua,.279)
box((0,0,.634),(3.069,1.412,.251),milk,.122)
for i in range(7):
    for j in (-1,1):
        bead((-1.054+.357*i,j*.259,.79+.099*cos(i*4+j)),(.348,.317,.322),[green,'77DD7A',aqua][(i+j)%3])
for x,z,c,s in [(-.77,2.1,sorbet,.375),(0,2.896,berry,.592),(.839,1.953,grape,.325)]:
    bar((x,0,.787),(x,0,z),.075,milk,12)
    disk((x,0,z),s,.334,c,F,.152,n=32)
    for side in (-1,1):
        thread([(x+.74*s*(i/52)*cos(i*.293),side*.17,z+.74*s*(i/52)*sin(i*.293)) for i in range(53)],.071*s,milk,8)
    for k in (-1,1):bead((x+k*.16,0,z-s-.19),(.186,.131,.103),lime)
for x,z in ((-1.026,1.138),(-.397,.965),(.586,1.088),(.959,.956)):
    for i in range(5):bead((x+.11*cos(i*1.257),-.443,z+.11*sin(i*1.257)),.084,[milk,blush][int(x>0)])
    bead((x,-.498,z),.086,sun)
save("Garden")
# 朝河道的橱窗和软篷，贴到旧街区的实墙上
box((0,.12,2.506),(4.77,.37,5.14),'FF89A6',.18)
for x in (-1.087,1.087):window(x,-.138,1.249,.823)
awning(0,-.423,3.314,4.861,9,sorbet)
box((0,.097,4.937),(4.87,.539,.514),milk,.24)
for j in range(7):
    bead((j*.668-2.02,-.031,4.744),(.406,.31,.255+.118*sin(2*j)),milk)
medallion(0,-1.253,3.359,.636)
save('Bay')
# 原件保存在一套可编辑的布景里。Glb 在原点导出，Unity 现场组装、驱动。
def place(name,x,y,z=0,yaw=0,scale=1):
    o=ASSETS[name]
    if o.get('placed40',False):
        o=o.copy();bpy.context.collection.objects.link(o)
    o['placed40']=True
    o.location=(x,y,z);o.rotation_euler[2]=deg(yaw);o.scale=V((scale,)*3)
    return o
place("Garden",-4,5);place("Bay",-1.4,10)
place("Burger",25,10); place("Bottle",-4,11);place("Flan",25,-12)
for i in range(5):place("House"+str(i%4),i*8-24,15)
place("Span0",-7,5,3.9,90);place("Span1",3,-11,3.9,90)
for x,y in ((-7,5),(3,-11)):
    for s in (-1,1):place("Stairs",x+5.8*s,y+(-4.95 if y>0 else -3.39)*s,0,0 if s==1 else 180)
for i in range(3):place('Quay',1+5*i,7)
for i in range(2):place('Lights',4+i*13.2,6,6)
place("Ferry",11,3)
for s in (-1,1):place('Wheel',11,3+s*1.223,.577,0 if s<0 else 180)
for i in range(7):
    x=-18+i*5.19
    place("Arch",x,-11,0,90)
    if i!=6:
        place('Roof',x+2.595,-11,0,90);place('Wall',x+2.595,-5.78)
place("Vat",-11,-8)
place("Belt",-9,-11.89)
for i in range(5):place('Cargo' if i==3 else 'Bar',-13.5+i*2.233,-11.89,.672)
for key,z in [('Pad',0),('Dots',0),('Jelly',.382)]:place(key,1,-2,z)
for key,z in [('Pot',0),('Soup',1.033),('Lid',1.681)]:place(key,4,-2,z)
for key,z in [('Tank',0),('Glass',0),('Floss',.668)]:place(key,7,-2,z)
for k,x,y,z in [('Fold',11,-2,0),('Cake',15,-2,0),('Fire',15,-2,1.564),('Bus',19,-2,0),('Canopy',19,-2,0),('Reel',22,-2,0),('Decoy',24,-2,0),('Print',24,-3,0)]:place(k,x,y,z)
for j,key in enumerate(('Waffle','Shield','Edge','Wasabi','Scent','Puff','Cap','Beacon')):place(key,-21+j*3.34,-2,1.1)
for a in bpy.context.screen.areas if bpy.context.screen else []:
    if a.type=='VIEW_3D':
        v=a.spaces.active
        v.shading.color_type='VERTEX';v.overlay.show_overlays=False
        v.region_3d.view_distance=46;v.region_3d.view_location=(0,0,2)
        v.region_3d.view_rotation=Euler((deg(52),0,deg(-34))).to_quaternion()
bpy.ops.object.select_all(action='DESELECT')
print('HARBOUR_OK',len(ASSETS),sum(len(o.data.vertices) for o in ASSETS.values()))
bpy.ops.wm.save_as_mainfile(filepath=str(STUDIO/'SodaHarbour.blend'),copy=True)
