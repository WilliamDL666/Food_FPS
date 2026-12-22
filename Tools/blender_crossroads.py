# V41. Blender 5.3.  blender -b --factory-startup -P Tools/blender_crossroads.py
# 也可用 MCP 在独立的空白场景执行。局部 -Y 朝向街道，Z 向上。
import bpy,sys,math,random
from pathlib import Path
from math import pi, sin, cos
sys.path.insert(0,str(Path(__file__).resolve().parent))
from blender_berry_market import *
if not bpy.app.background and (bpy.data.filepath and not bpy.data.filepath.endswith("CandyCrossroads.blend") or any(o.name not in ("Camera","Light","Cube") and not o.get("crossroads41") for o in bpy.context.scene.objects)):
    raise RuntimeError("请在独立的空场景中运行")
for o in list(bpy.context.scene.objects): bpy.data.objects.remove(o,do_unlink=True)
mesh.__init__()
scene=bpy.context.scene
scene.name='V41 Candy Crossroads'
OUT=TOON/'Playset'
STUDIO=PROJECT/'production'/'Crossroads41'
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
    ob=mesh.obj('Cross41'+name)
    if name not in ('Glass','Roof','Canopy','Print','Fire','Shield','Scent','Lights'):
        sugar_shadow(ob.data,min(1.56,.21*max(ob.dimensions)+.19))
    ob['crossroads41']=True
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

# 街角甜铺：统一占地 4.6 × 1.8，双面展示，不依赖单面贴图。
def patisserie(i,base,rim,trim):
    box((0,0,1.61),(4.6,1.8,3.22),base,.365)
    box((0,0,.188),(4.682,1.91,.362),milk,.169)
    box((0,0,3.163),(4.765,1.984,.498),rim,.205)
    for face in (-1,1):
        y=face*.87
        for a in (-1,1):
            x=a*1.044
            box((x,y,1.692),(1.87,.155,2.25),trim,.075)
            box((x,y+face*.038,1.665),(1.599,.146,1.913),'FFBC6A',.069)
            bar((x,y+face*.122,.782),(x,y+face*.122,2.612),.051,milk)
            brick((x,y+face*.16,1.873),(1.588,.1,.093),milk)
            box((x,y+face*.107,.801),(1.805,.485,.241),milk,.099)
            for k in range(4):
                p=V((x-.559+.369*k,y+face*.198,1.045))
                disk(p,.162,.157,rim,edge=.064,n=12)
                bead(p+Z*.128,(.185,.177,.128),[milk,aqua,'FF92C7',milk][(i+k)%4])
                bead(p+Z*.23,.055,berry)
        for j in range(9):
            x=-2.072+.518*j
            c=trim if j%2==0 else milk
            box((x,face*1.124,2.837),(.523,.584,.256),c,.118,turn(-face*15))
            bead((x,face*1.362,2.658),(.265,.141,.172),c)
            bead((x,face*.862,3.257),(.316,.259,.212+.143*sin(j*3)),milk)
    for j in range(5):
        x=-1.812+.9*j
        bead((x,0,3.448),(.514,.757,.331),milk)
        if j in (1,3):cherry((x,0,3.833),.275)
    if i==0:
        lemon((0,0,3.862),.665)
        lemon((0,.06,3.862),.665,turn(-90))
    if i==1:
        ring((0,0,3.83),.526,.21,blush,F)
        for j in range(9):bead((.529*cos(j*.698),-.195,3.83+.529*sin(j*.698)),.065,[aqua,sun,milk][j%3])
    if i==2:
        swirl((0,0,3.684),.574);cherry((0,0,4.294),.204)
    save('Shop'+str(i))
patisserie(0,aqua,butter,'2DAEB9')
patisserie(1,'ED6180',berry,sorbet)
patisserie(2,cocoa,copper,'A34D34')
# 拼接糕饼墙，两面都有夹心与挤花。
for j,col in enumerate((sorbet,'5ADBBF','C77E61')):
    box((0,0,1.318),(4.0,1.168,2.64),col,.254)
    for h,co in ((.259,milk),(.763,butter),(1.438,milk),(2.038,butter),(2.594,milk)):
        box((0,0,h),(4.029,1.211,.236),co,.114)
    for k in range(8):
        x=-1.748+k*.5
        for s in (-1,1):
            bead((x,s*.566,2.501),(.317,.133,.276+.106*cos(k*3.2)),milk)
            bead((x,s*.597,1.817),(.065,.038,.063),'FFC25E')
        if k in (1,6):
            bead((x,0,2.691),(.346,.422,.161),milk)
            cherry((x,0,2.938),.179)
    save('Slice'+str(j))
# 圆形马卡龙售货亭，顶层用淋酱与颗粒突出方向。
for k,col in enumerate(('8C7CF4','F56493','27C9C0')):
    for r,z,h,c in [(2.12,.24,.467,butter),(2.026,1.48,2.531,col),(2.154,2.872,.322,milk),(2.192,3.19,.457,col)]:
        disk((0,0,z),r,h,c,edge=min(h*.463,.209),n=40)
    for j in range(8):
        a=j*45
        m=turn(0,0,a);d=m@V((0,-1,0))
        box(d*1.956+Z*1.568,(1.397,.193,1.98),milk,.094,m)
        box(d*2.017+Z*1.578,(1.217,.17,1.736),'FFBC55',.083,m)
        bar(d*2.102+Z*.728,d*2.102+Z*2.39,.052,butter)
        box(d*2.093+Z*1.743,(1.165,.12,.089),butter,.042,m)
        for j2 in (-1,0,1):
            bead(d*2.041+Z*.677+(m@X)*j2*.376,(.24,.226,.227),[green,lime,blush][j2])
    for j in range(20):
        a=TAU*j/20
        bead((2.09*cos(a),2.09*sin(a),2.808),(.373,.368,.297+.151*cos(a*7)),milk)
    disk((0,0,3.313),1.911,.521,milk,edge=.24,n=40)
    disk((0,0,3.611),1.818,.489,col,edge=.231,n=40)
    swirl((0,0,3.833),1.071)
    cherry((0,0,5.041),.514)
    save('Round'+str(k))
# 通道灯楣
for k,c in enumerate((aqua,blush,copper)):
    for sign in (-1,1):
        x=sign*2.359
        for j in range(7):disk((x,0,.261+.477*j),.206,.488,c if j%2==0 else milk,edge=.027,n=16)
        disk((x,0,.185),.335,.37,butter,edge=.135)
    box((0,0,3.488),(5.265,.68,.843),c,.304)
    for j in range(11):
        x=-2.277+.4554*j
        bead((x,0,3.131),(.272,.33,.211),milk)
        bead((x,-.321,3.571),.074,sun)
    medallion(0,-.398,3.452,.61)
    save('Gate'+str(k))
# 手持道具与状态符号
for n in ('Aid','Vapour','Guard','Signal','Rush','Pulse'):
    c=dict(Aid='FF4E73',Vapour=aqua,Guard='67DDCA',Signal=grape,Rush='FFAD31',Pulse='FF6744')[n]
    disk((0,0,0),.477,.128,c,F,.06,32)
    ring((0,-.037,0),.432,.041,milk,F)
    if n=='Aid':
        for r in (0,90):box((0,-.116,0),(.508,.102,.171),milk,.049,turn(0,r))
    elif n=='Guard':
        for y in (-.08,-.172):box((0,y,0),(.421,.116,.421),butter if y>-.1 else milk,.056,turn(0,45))
        star((0,-.237,0),.171,c)
    elif n=='Vapour':
        for x,z,r in ((-.174,-.045,.132),(0,.044,.197),(.174,-.045,.135),(0,-.084,.134)):bead((x,-.126,z),r,milk)
    elif n=='Rush':
        for z in (-.117,.117):
            for s in (-1,1):bar((0,-.12,z+.072),(s*.193,-.121,z-.058),.062,milk,10,True)
    elif n=='Pulse':star((0,-.168,0),.297,milk)
    else:
        ring((0,-.124,0),.223,.033,milk,F);bead((0,-.143,0),.094,milk)
    save(n)
# 软糖蒸汽壶，中心是可见的气体升降腔
disk((0,0,.173),.689,.358,aqua,edge=.159)
disk((0,0,.415),.62,.137,milk,edge=.041)
for i in range(8):
    a=TAU*i/8
    p=V((.55*cos(a),.55*sin(a),0))
    bar(p+Z*.43,p+Z*1.221,.054,butter)
for j in range(3):
    for i in range(4):
        a=i*TAU/4+j
        bead((.252*cos(a),.252*sin(a),.576+j*.245),(.242,.248,.235),milk if j%2==0 else 'A1F4F4')
disk((0,0,1.297),.711,.225,blush,edge=.104)
disk((0,0,1.475),.486,.226,milk,edge=.109)
disk((0,0,1.676),.255,.252,aqua,edge=.077)
for i in range(4):
    a=i*pi/2
    bead((.569*cos(a),.569*sin(a),1.311),.096,sun)
save('Kettle')
# 浅橱窗。背面埋入原墙，台面只突出约三十厘米。
for i,color in enumerate((aqua,berry,copper)):
    box((0,0,1.995),(3.37,.26,2.635),milk,.118)
    box((0,-.135,1.972),(3.183,.085,2.426),choco,.041)
    box((0,-.186,1.937),(3.063,.068,2.311),'FFB652',.032)
    for y in (.925,1.756):
        box((0,-.184,y),(3.271,.436,.178),milk,.082)
        for j in range(4):
            x=(j-1.5)*.733
            cream=(blush,aqua,butter,berry,grape)[(i+j)%5]
            z=y+.144
            disk((x,-.228,z),.298,.09,pale,edge=.041,n=14)
            if j%2==int(y):
                for lift,t in enumerate([cream,milk,cream]):
                    disk((x,-.22,z+.136+lift*.136),.259 if lift!=1 else .238,.141,t,edge=.055,n=14)
            else:
                disk((x,-.227,z+.143),.232,.238,color,edge=.045,n=14)
                bead((x,-.238,z+.318),(.268,.217,.151),milk)
                cherry((x,-.256,z+.457),.08)
    for j in range(9):
        x=(j-4)*.393
        t=milk if j%2==0 else color
        box((x,-.235,3.17),(.402,.554,.342),t,.115,turn(12))
        bead((x,-.399,2.981),(.203,.152,.156),t)
    medallion(0,-.462,3.231,.442)
    save("Display"+str(i))
# 吊灯串、地面四方糖砖与圆角踢脚线。
rope((-2.165,0,0),(2.165,0,0),.324)
for j in range(5):
    x=(j-2)*.77
    bar((x,0,-.23),(x,0,-.52),.026,cocoa)
    disk((x,0,-.536),.163,.118,blush if j%2 else aqua,edge=.039,n=12)
    bead((x,0,-.642),(.138,.138,.157),'FFF2AF')
save("Festoon")
for i,col in enumerate(('91ECD9','FF9FB5','F1B278')):
    for j in range(4):
        for k in range(4):
            box(((j-1.5)*1.033,(k-1.5)*1.033,0),(1.033,1.033,.081),col if (j+k)%2 else 'FFE8C7',.04)
    save('Tiles'+str(i))
for i,(k,o) in enumerate(ASSETS.items()):
    o.location=((-1+i%3)*6.25,12.5-i//3*5.85,1 if 12<=i<18 else 0)
for a in bpy.context.screen.areas if bpy.context.screen else []:
    if a.type=='VIEW_3D':
        v=a.spaces.active;v.shading.color_type='VERTEX';v.overlay.show_overlays=False
        v.region_3d.view_distance=38;v.region_3d.view_location=(0,-10,1)
        v.region_3d.view_rotation=Euler((deg(55),0,deg(-26))).to_quaternion()
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(STUDIO/'CandyCrossroads.blend'),copy=True)
