# V36 · 糖果拼装街 ｜ 在独立的 Blender 场景中用 MCP 运行，不依赖图片平面。
import bpy,sys,math
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from blender_berry_market import *
from math import atan2, degrees
from mathutils import Quaternion
mesh.__init__()
scene=bpy.context.scene
if scene.name not in ('Scene','SugarLaneV36') or (scene.name=='Scene' and (bpy.data.filepath or len(scene.objects)>3)):
    raise RuntimeError("请在单独的新文件中打开糖果街")
scene.name='SugarLaneV36'
for ob in list(scene.objects):
    if ob.name in ['Light','Camera','Cube'] or ob.get('candy36'):
        bpy.data.objects.remove(ob,do_unlink=True)
OUT=TOON/'Playset'
OUT.mkdir(exist_ok=True)
bpy.context.preferences.filepaths.save_version=0
cherry='FF5379'
coral='FF637E'
red='F92F50'
blush='FF94B2'
straw='FF7098'
jam='C9345A'
van='FFEACE'
frost='FFF6E7'
mint='68E6C1'
leaf='3FC796'
aqua='36CADA'
lime='8CDF68'
lemon='FFD243'
cookie='FFB34F'
corn='FFCB6C'
gold='FFBF2C'
cream='FFF1D9'
berry='8C355E'
boba='69354A'
mauve='B389E3'
peach='FF9772'
front=turn(90)
exports=[]
def mark(ob):
    ob['candy36']=True
    return ob
def piece(name,location=(0,0,0),yaw=0,scale=1,material=satin):
    ob=mark(mesh.obj(name,material))
    ob.location=location
    ob.rotation_euler[2]=deg(yaw)
    ob.scale=(scale,)*3
    exports.append(ob)
    return ob
def clone(ob,loc,yaw=0,scale=1):
    dup=ob.copy()
    dup.location=loc
    dup.scale=(scale,)*3
    dup.rotation_euler[2]=deg(yaw)
    bpy.context.collection.objects.link(dup)
    return dup
def starlet(p,r,col,rot=I,depth=.32,flower=False):
    loop=[]
    count=10
    for j in range(60):
        a=TAU*j/60
        d=.942+.082*cos(a*5) if flower else .804+.166*cos(a*5)+.033*cos(a*10)
        loop.append(V((sin(a)*d,0,cos(a)*d)))
    grid=[[V(p)+rot@(q*k+Y*y*depth)*r for q in loop] for k,y in [(0,.28),(.85,.28),(.95,.19),(1,0),(.97,-.39),(.90,-.73),(.75,-.91),(0,-1)]]
    mesh.surface(grid,col)
def pt(theta,r,z):return V((r*sin(theta),-r*cos(theta),z))
def arcturn(theta):return turn(0,0,degrees(theta))
def bend(u,v,z,theta,rad):
    if rad==0:return arcturn(theta)@V((u,-v,z))
    return pt(theta+u/rad,rad+v,z)
def rectpath(w,h,r,n=7):
    r=min(w*.499,h*.499,r)
    pts=[]
    for a,x,z in [(0,1,1),(pi/2,-1,1),(pi,-1,-1),(pi*1.5,1,-1)]:
        for j in range(n+1):
            b=a+j*pi/2/n
            pts.append(((w*.5-r)*x+r*cos(b),(h*.5-r)*z+r*sin(b)))
        if x*z>0:
            for j in range(1,9):pts.append(((1-2*j/9)*(w/2-r)*z,(h/2)*z))
    return pts
def oval(center,w,h,e,d,col,theta=0,rad=0,frame=0):
    # 圆角门窗沿糖果屋立面逐点弯曲，边条为独立封闭管面。
    x,y,z=center
    radius=min(e,w*.48,h*.48)
    ed=min(.11,d*.45,e*.45)
    loop=[]
    if frame:
        for j in range(13):
            a=TAU*j/12
            loop.append((frame*(1+cos(a)),d*(.5+.5*sin(a))))
    else:loop=[(ed,0),(.22*ed,.19*d),(0,.46*d),(.13*ed,.72*d),(.48*ed,.91*d),(ed,d)]
    grid=[]
    for inset,bump in loop:
        pts=rectpath(w-inset*2,h-inset*2,max(.001,radius-inset))
        grid.append([bend(x+u,y+bump,z+k,theta,rad) for u,k in pts])
    if not frame:
        for k in [.81,.62,.44,.24,.08,0]:
            pts=rectpath(w-ed*2,h-ed*2,radius-ed)
            grid.append([bend(x+u*k,y+d,z+k*v,theta,rad) for u,v in pts])
    mesh.surface(grid,col)
def window(a,r,z,w,h,flowers=False):
    oval((0,.004,z),w,h,w*.47,.24,van,a,r,.105*w)
    oval((0,.017,z),w*.815,h-w*.178,w*.34,.074,'FFAB4A',a,r)
    if flowers:
        oval((0,.123,z-.02),.065,h-.285,.032,.064,cookie,a,r)
        oval((0,.109,z-h*.38),w+.07,.364,.16,.485,leaf,a,r)
        for j,c in enumerate([mint,lemon,coral,mint]):
            ball(bend((j-1.5)*w*.204,.32,z-h*.38+.235,a,r),(.28,.299,[.175,.235,.228,.189][j]),c,n=20)
def drips(r,z,col,amp=.47,n=15):
    # 连续起伏的奶油檐口
    lathe((0,0,z),[(r-.37,0),(r+.028,0),(r+.125,.046),(r+.185,.205),(r+.188,.307),(r+.127,.442),(r,.522),(r-.327,.578),(0,.578)],col,n=n*12,
      wave=lambda a,j: -amp*(.5+.5*cos(a*n+1.25))*(.83+.18*sin(3*a))*max(0,1-j/6))
def awning(r,z,theta,w,n,c):
    for j in range(n):
        tint=c if j%2==0 else frost
        a=theta+(j-(n-1)/2)*w/n/r
        step=w/n
        grid=[]
        for t in range(12):
            k=t/11
            row=[]
            for idx in range(15):
                u=idx/14*2-1
                row.append(bend(u*step*.505,.035+.922*sin(k*pi*.5)+.036*(1-u*u),z+.889*cos(k*pi*.5)-.027*u*u,a,r))
            grid.append(row)
        mesh.surface(grid,tint,False)
        ball(pt(a,r+.915,z),(.62*step,.155,.335),tint,arcturn(a),n=24)
def tinyCake(p,r,c):
    p=V(p)
    for y,h,k,tint in [(.155,.31,1,corn),(.37,.158,1,c),(.606,.33,1,corn),(.81,.202,1.032,frost)]:
        disk(p+Z*y*r,k*r,h*r,tint,edge=.054*r,n=32)
    ball(p+Z*1.08*r,.22*r,c,n=20)
def fruit(p,r):
    p=V(p)
    lathe(p,[(r*(cos(a)*(.94+.13*sin(a))),r*sin(a)*1.12) for a in [pi*(i/26-.5) for i in range(27)]],red,n=52)
    for i in range(5):
        a=i*TAU/5
        ball(p+pt(a,.505,1.01)*r,(.329*r,.655*r,.197*r),leaf,arcturn(a)@turn(23),n=24)
    for j in range(4):
        phi=(j-1.4)*.461
        for i in range(9):
            a=(i+.5*(j%2))*TAU/9
            ball(p+pt(a,cos(phi)*(.94+.13*sin(phi)),sin(phi)*1.12)*r,(.076*r,.062*r,.117*r),lemon,arcturn(a)@turn(-degrees(phi),-19),n=12)
def smile(p,r,rot):
    for s in (-1,1):ball(p+rot@V((.37*s,0,.099))*r,(.091*r,.05*r,.127*r),boba,rot,16)
    thread([p+rot@V((.335*sin(.22*j),0,.051-.352*cos(.22*j)))*r for j in range(-5,6)],.049*r,boba,8)
def medallion(p,rot,r,tea=False):
    mat=lemon if tea else cherry
    if tea:starlet(p,r,mat,rot,.18,True)
    else:disk(p,r,r*.286,mat,rot@front,.112*r,44)
    p=V(p)
    q=p-rot@Y*.175*r
    if tea:
        for z,w,h,c in [(-.059,1.06,1.15,frost),(-.09,.835,.942,'EDA875'),(.45,1.33,.226,cherry)]:
            offset=0 if c==frost else .047 if c=='EDA875' else .095
            box(q+rot@V((0,-offset,z))*r,(r*w,r*.169,h*r),c,r*.08,rot)
        for j in [-1,0,1]:
            ball(q+rot@V((j*.261,-.147,-.367+.082*(j%2)))*r,r*.092,boba,n=14)
        smile(q+rot@V((0,-.144,.072))*r,r*.361,rot)
        bar(q+rot@V((0,-.109,.451))*r,q+rot@V((.115,-.109,.842))*r,r*.104,coral,16,True)
    else:
        for j in range(5):box(q+rot@Z*((j-2.63)*.196*r),(1.067*r,.118*r,.212*r),[corn,frost,red,corn,frost][j],.05*r,rot)
        ball(q+rot@Z*.422*r,r*.209,red,n=18)
# 左侧草莓奶油工坊
r=4.31
disk((0,0,3.52),r,7.071,cherry,edge=.216,n=100)
for z,h,k,c in [(.225,.48,.063,jam),(3.942,.351,.16,van),(4.251,.155,.049,blush)]:
    disk((0,0,z),r+k,h,c,edge=h*.43,n=92)
for j in range(10):window(.156+j*TAU/10,r,5.413,1.81,1.961,True)
drips(r,6.815,frost,.537,14)
disk((0,0,7.219),4.12,.321,straw,edge=.155,n=80)
fruit((2.342,-1.694,8.049),1.39)
for a in [.731,1.63,2.5,3.4,4.9,5.55]:
    q=pt(a,3.07,7.524)
    ball(q,(.629,.629,.551),frost,n=22)
    ball(q+Z*.36,(.373,.356,.49),van,n=20)
ang=.843
oval((0,.035,1.328),3.233,2.46,.829,.204,van,ang,r,.146)
oval((0,.054,1.345),2.755,1.956,.611,.099,'CE5739',ang,r)
oval((0,.25,.788),3.28,.211,.085,.43,cherry,ang,r)
for j in range(-2,3):
    oval((j*.541,.219,.341),.547,.681,.158,.242,red,ang,r)
for j in [-1,1]:
    tinyCake(bend(.616*j,.37,.92,ang,r),.499 if j==1 else .413,coral)
    ball(bend(j*.663,.291,2.067,ang,r),.178,'FFEC9F',n=16)
awning(r,3.031,.542,7.51,9,cherry)
medallion(pt(.365,5.456,3.283),arcturn(.365),.771)
disk(pt(.365,4.465,2.267),.509,.166,lemon,arcturn(.365)@front,.071,36)
smile(pt(.365,4.554,2.267),.418,arcturn(.365))
piece("JamBakery",(-10.74,21,0))


# 右侧奶茶屋，杯身、杯盖、连续弯吸管和饼干步道。
r=4.452
lathe((0,0,0),[(0,0),(4.171,0),(4.203,.15),(4.44,4.68),(4.47,7.11),(0,7.11)],mint,n=96)
for i in range(12):
    a=-.843+i*TAU/12
    if i!=1:window(a-.137,4.45,5.403,1.725,1.831)
    window(a+.075,4.264,1.77,1.79,2.41)
    for j in range(2):
        ball(pt(a-.019+j*.205,4.385,3.92-j*.803),(.354,.314,.348),boba,arcturn(a),n=22)
disk((0,0,7.056),4.786,1.004,van,edge=.287,n=96)
disk((0,0,7.622),4.361,.547,blush,edge=.221,n=88)
ball((0,0,7.768),(4.232,4.232,.625),straw,n=56)
def bendy(base,r,scale=1):
    def seg(k):
        if k<2:return V((.12*k,0,k*.65))
        a=(k-2)*pi/6
        if k<=5:return V((.24+1.285*(1-cos(a)),0,1.3+1.286*sin(a)))
        return V((1.525+(k-5)*.62,0,2.586))
    for i in range(8):
        vs=[]
        for j in range(6):
            a=i+j/5
            d=(seg(a+.0001)-seg(a-.0001)).normalized()
            vs.append([V(base)+seg(a)*scale+(Y*cos(k*TAU/36)+d.cross(Y)*sin(k*TAU/36))*r for k in range(36)])
        mesh.surface(vs,straw if i%2==0 else frost)
    tip=V(base)+seg(8)*scale
    disk(tip,r,.04,straw,turn(0,90),.018,32)
    disk(tip+X*.022,r*.687,.021,jam,turn(0,90),n=32)
bendy((-3.056,-.164,8.068),.621,1.116)
medallion(pt(-.431,4.742,5.582),arcturn(-.431)@turn(0,12),1.094,True)
piece("BobaPalace",(10.84,21.372,0))
for j in range(8):
    x=4.419+j*.532
    box((x,0,(j+1)*.242),(.632,2.421,(j+1)*.484),cookie,.128,detail=3)
    box((x,0,(j+1)*.484-.17),(.677,2.48,.355),corn,.115,detail=3)
    for k in (-.37,0,.37):ball((x+k,-1.236,(j+1)*.484-.187),(.043,.023,.045),cookie,n=10)
    if j%2==0:
        disk((x,1.081,(j+1)*.484+.594),.093,1.222,leaf,n=20)
        ball((x,1.081,(j+1)*.484+1.27),.19,lemon,n=18)
bar((4.414,1.077,1.711),(8.391,1.077,5.35),.096,leaf,16,True)
piece('BiscuitStairs',(0,17.975,0))
# 夹心桥单元，三股绞合的奶油及拱形扶手
L=13.418
box((0,0,4.229),(L,2.432,.427),cookie,.157,detail=3)
box((0,0,4.782),(L,2.055,.815),cookie,.114)
box((0,0,5.211),(L,2.428,.587),corn,.157,detail=3)
for sideSign in (-1,1):
    q=sideSign*1.087
    for j in range(3):
        thread([((k/200-.5)*L,q+.135*cos(k*.494+TAU*j/3),4.74+.134*sin(k*.494+TAU*j/3)) for k in range(201)],.176,van,14)
    for j in range(23):
        ball(((j-11)*.558,sideSign*1.208,5.296),(.061,.018,.058),cookie,n=12)
    for s in [-1,1]:
        disk((s*5.197,sideSign*1.345,4.792),.625,.26,coral,front,.119,44)
        disk((s*5.197,sideSign*1.481,4.792),.477,.092,straw,front,.04,40)
        for ax in [0,90]:
            box((s*5.197,sideSign*1.54,4.792),(.513,.099,.157),jam,.046,turn(0,ax))
    rt=turn(0,0,0 if sideSign==-1 else 180)
    starlet((0,sideSign*1.483,4.821),.897,van,rt,.32,True)
    starlet((0,sideSign*1.725,4.821),.657,lemon,rt)
    for j in range(-3,4):
        pts=[]
        for k in range(2):
            s=2*k-1
            def pt2(x,z):return (j*1.713+x,q,z)
            if k==0:pts.append(pt2(-.681,5.432))
            for step in range(10):
                a=pi-(k+step/9)*pi/2
                pts.append(pt2(s*.295+.386*cos(a),5.986+.386*sin(a)))
            if k==1:pts.append(pt2(.681,5.432))
        thread(pts,.143,mint,16)
piece("TwistBridge",(0,21.738,0))
def miniTea(p,r,c):
    x,y,z=p
    lathe(p,[(0,0),(.766*r,0),(.835*r,.064*r),(r,1.467*r),(0,1.489*r)],c,n=26)
    for j in range(8):
        a=j*TAU/8
        ball(V(p)+pt(a,.866,.357+.116*sin(3*j))*r,.125*r,boba,n=12)
    ball((x,y,z+1.492*r),(.937*r,.938*r,.571*r),c,n=20)
    disk((x,y,z+1.492*r),r*1.022,.16*r,van,edge=.07*r,n=28)
    bar((x,y,z+1.861*r),(x+r*.144,y,z+r*2.562),.146*r,[mint,coral,lemon][int(round(x*10))%3],14,True)
def cart(tea):
    box((0,0,.573),(3.15,1.364,1.127),mint,.185,detail=3)
    box((0,0,1.158),(3.32,1.49,.216),van,.092)
    box((0,0,.115),(3.157,1.414,.201),leaf,.088)
    for s in (-1,1):
        for s2 in (-1,1):
            disk((s*1.365,s2*.55,1.912),.071,1.546,corn,n=16)
            if tea:
                disk((s*1.138,s2*.71,.264),.343,.241,coral,front,.089,28)
                disk((s*1.138,s2*.833,.264),.169,.034,corn,front,n=24)
    for j in range(7):
        x=(j-3)*.491
        tint=(straw if tea else mint) if j%2==0 else frost
        for s in (-1,1):
            box((x,s*.481,2.732),(.51,1.164,.205),tint,.095,turn(-s*20),3)
            ball((x,s*.991,2.549),(.251,.115,.234),tint,n=20)
        if not tea:box((x*.88,-.657,.601),(.431,.128,.898),tint,.061)
    for i in [-1,0,1]:
        ball((i*.866,-.537,2.379),.124,'FFF493',n=16)
    if tea:
        for j in [-1,0,1]:miniTea((j*.795,0,1.258),.336,['FFA884',blush,'FAC16F'][j+1])
        medallion((0,-.739,.677),turn(0,9),.496,True)
        for i in [-1,1]:
            for k in [0,1]:disk(((.794+k*.318)*i,-.694,.593+.273*k),.091,.061,lemon if k==1 else cookie,front,.025,18)
    else:
        for i in [-1,1]:
            tinyCake((i*.668,0,1.243),.56,straw)
            box((i*.68,0,1.263),(1.324,.84,.096),gold,.047)
cart(True)
piece("TeaWagon",(5.181,11.434,.115),-7,.945)
cart(False)
piece("CakeStand",(.733,36.32,0),0,1.619)
# 近景的千层切角，用软圆边，弧形奶油覆顶
def dessert():
    # 圆角扇形千层，一侧为逐渐收窄的切面，另一侧是弧形外皮。
    arc=[]
    for j in range(17):
        a=-.42+.84*j/16
        arc.append((1.761*cos(a)-.889,1.761*sin(a)))
    outline=[(-.889,0)]+arc
    def wedge(z,h,c,margin,icing=False):
        loop=[]
        for j,(u,v) in enumerate(outline):
            p=V((u,v,0))
            a,b=[V((*outline[i%len(outline)],0)) for i in (j-1,j+1)]
            ang=atan2(a.x-u,v-a.y)
            end=atan2(u-b.x,b.y-v)
            while end<ang:end+=TAU
            for k in range(8):
                t=ang+(end-ang)*k/8
                loop.append((p,V((cos(t),sin(t),0))))
            t=end
            n=V((cos(t),sin(t),0))
            for k in range(32 if j in (0,len(outline)-1) else 2):
                q=k/(32 if j in (0,len(outline)-1) else 2)
                loop.append((p.lerp(b,q),n))
        grid=[]
        for t,rad in [(0,0),(0,.93),(.11,.984),(.4,1),(.8,1),(.94,.988),(1,.938),(1,0)]:
            row=[]
            for p,n in loop:
                drop=0
                if icing:
                    drop=(.58+.42*cos(p.x*14+p.y*8))*(.105+.043*sin(p.x*8-p.y*5))*(1-t)
                pos=(p+n*margin)*rad+Z*(z+t*h-drop)
                row.append(pos)
            grid.append(row)
        mesh.surface(grid,c)
    for y,h,c in [(0,.291,corn),(.272,.196,cherry),(.456,.139,frost),(.581,.25,cookie)]:
        wedge(y,h,c,.093)
    wedge(.775,.269,frost,.129,True)
    ball((-.123,-.011,1.034),(.388,.261,.128),van,n=32)
    fruit((-.026,-.016,1.189),.333)
dessert()
slice=piece("BerrySlice",(-2.219,10.171,0),44,1.004)
clone(slice,(-3.84,40.636,0),-14,1.466)
for i,c in enumerate([coral,mint,lemon]):
    z=i*.649
    disk((0,0,z+.186),.921,.391,c,edge=.175,n=44)
    disk((0,0,z+.505),.811,.277,van,edge=.167,n=40)
    for j in range(13):
        ball(pt(TAU*j/13,.701,z+.494),(.225,.236,.155),van,turn(0,0,360*j/13),n=14)
disk((0,0,2.083),.896,.349,lemon,edge=.151,n=44)
piece('CloudMacaron',(2.28,12.39,0),0,.785)


def attach(name,data,loc):
    ob=mark(bpy.data.objects.new(name,data))
    scene.collection.objects.link(ob)
    ob.location=loc
    return ob
def light(name,pos,target,watts,size,c):
    data=bpy.data.lights.new(name,'AREA')
    data.energy=watts
    data.size=size
    data.color=c
    ob=attach(name,data,pos)
    ob.rotation_euler=(V(target)-V(pos)).to_track_quat('-Z','Y').to_euler()
cam=attach("Sweet Camera",bpy.data.cameras.new("Sweet Lens"),(0,0,1.8))
cam.rotation_euler[0]=pi/2
cam.data.lens=1344*36/1672
cam.data.shift_y=(630-470.5)/1672
scene.camera=cam
scene.render.resolution_percentage=100
scene.render.resolution_x=1672
scene.render.resolution_y=941
if not scene.world: scene.world=bpy.data.worlds.new("Sugar Evening")
scene.world.color=(.6,.35,.53)
scene.world.use_nodes=True
bg=next(n for n in scene.world.node_tree.nodes if n.type=='BACKGROUND')
bg.inputs[0].default_value=(.82,.61,.79,1)
bg.inputs[1].default_value=.62
light("Honey key",(-5,5,18),(0,18,0),4790,9,(1,.95,.83))
light("Pearl fill",(11,4,10),(0,18,2),2720,11,(.66,.846,1))
light("Warm edge",(1,29,16),(0,15,3),8020,8,(1,.786,.699))
light("Sky",(0,43,19),(0,37,0),4290,15,(1,.77,.9))
light("Sunset",(-2,49,25),(0,66,9),5600,17,(1,.689,.94))
light("Left Rim",(-17,11,10),(0,16,2),1400,8,(1,.73,.69))
light("Key Glint",(5,1,8),(-2,12,1),463,5,(1,.894,.68))
try:scene.render.engine='CYCLES'
except TypeError:pass
scene.view_settings.exposure=-.604
scene.cycles.samples=8
scene.cycles.max_bounces=3
scene.cycles.use_denoising=True
try:scene.view_settings.view_transform='Khronos PBR Neutral'
except TypeError:pass


# 拼块街道、奶油色路缘和黄昏商铺。道路光路和近景模型分别保存。
def pavement():
    for s in [-1,1]:
        for j in range(30):
            y=-.5+j*1.899
            box((s*5.349,y,.125),(.46,1.89,.245),straw if j%2==0 else frost,.058,detail=1)
            box((s*10.112,y,.091),(9.121,1.902,.266),'FFB4BF',.034,detail=1)
    for j in range(18):
        y=4.829+j*2.853
        box((.128,y,.014),(.328,1.102,.02),van,.009,detail=1)
    for i in range(5):
        box((0,21.337+i*1.162,.012),(10.45,.58,.014),van,.006,detail=1)
    box((0,23,-.324),(41,79,.568),'D45B81',.09)
    for j in range(19):
        for k in range(-1,2):
            u=3.474*k
            v=1.951+j*3.086
            box((u,v,-.116),(3.471,3.08,.239),['F57E9B','F987A6','FA86A2'][(j+k+2)%3],.046,detail=1)
            if k<1:
                disk((u+1.93,v,.005),.304,.017,'EA7394',edge=.007,n=36)
                disk((u+1.93,v,.012),.282,.011,['F57E9B','F987A6','FA86A2'][(j+k+2)%3],edge=.005,n=36)
                box((u+1.701,v,.017),(.322,.32,.016),'F783A1',.007,detail=1)
    for s in [-1,1]:
        for y in [15,19.5,27.5,32,37,43]:
            disk((s*6.126,y,.485),.236,.552,coral,edge=.064,n=22)
            ball((s*6.126,y,.898),.229,van,n=20)
pavement()
piece("PuzzleLane")
# 后排小店
def row(c,alt):
    box((0,0,4.878),(7.363,6.74,9.762),c,.46)
    for x in [-2.356,0,2.356]:
        # 直立面门窗
        for z in [5.72,8.014]:
            oval((x,3.331,z),1.54,1.783,.699,.172,van,0,0,.109)
            oval((x,3.359,z),1.327,1.569,.602,.065,'FFB355')
            box((x,-3.459,z),(.086,.092,1.51),alt,.04,detail=1)
            box((x,-3.484,z-.749),(1.63,.463,.287),leaf,.126,detail=1)
            for j in [-1,0,1]:
                ball((x+j*.43,-3.519,z-.559),(.291,.219,.24+.115*(j==0)),[straw,mint,lemon][j+1],n=12)
        oval((x,3.38,1.806),1.928,3.247,.613,.155,van,0,0,.111)
        oval((x,3.374,1.806),1.711,3.011,.515,.057,'FFAB62')
        box((x,-3.466,1.182),(2.142,.501,.226),alt,.098,detail=1)
    for x in [-3.396,3.396]:disk((x,-3.23,1.96),.226,3.868,alt,edge=.1,n=14)
    for j in range(11):
        x=(j-5)*.662
        tint=alt if j%2==0 else van
        box((x,-3.824,3.736),(.683,1.219,.193),tint,.094,turn(23),2)
        ball((x,-4.343,3.485),(.339,.161,.294),tint,n=14)
        ball((x,-3.289,9.351),(.414,.238,.328+.162*(j%2)),van,n=14)
    box((0,0,9.57),(7.465,6.944,.452),van,.204)
    box((0,0,9.922),(7.37,6.84,.541),alt,.238)
row(blush,cherry)
left=piece('StrawberryRow',(-11.739,30.011,0),90)
row('BD94E7',mauve)
right=piece('LilacRow',(11.739,30.011,0),-90)
for j in range(1,6):
    for s in [-1,1]:
        clone(left if s*(-1)**j<0 else right,(s*11.748,30.011+j*7.436,0),-90*s)
# 透视空间中的真实珠灯，发光部分另存。
for index,(depth,height,w,sag,n) in enumerate([(16.33,8.893,6.361,1.994,12),(28.983,5.878,8.84,1.99,23),(43.351,7.435,8.76,1.469,22),(53.282,7.833,8.86,2.416,25)]):
    def cable(t):return V((t*w,depth,height-sag*(1-t*t)))
    thread([cable(i/36) for i in range(-36,37)],.031,berry,10)
    if index==0:
        for sign in (-1,1):
            bar(cable(sign),V((sign*7.93,depth,10.353)),.031,berry,10)
    rad=.231 if index==0 else .147
    for j in range(n):
        p=cable((j+.5)/n*2-1)
        disk(p-Z*.069,rad*.38,.152,berry,n=12)
    piece("Festoon"+str(index))
    for j in range(n):
        p=cable((j+.5)/n*2-1)-Z*(.097+rad)
        ball(p,rad,'FFDF82',n=22 if index==0 else 12)
    piece("Bulb"+str(index),material=lamp)
# 圆润的软糖天际线
for j in range(-5,6):
    h=[10,15,13,18,15,21,14,15,13,14,15][j+5]
    x=j*4.65
    y=62+6*math.cos(j*2.33)
    col=['FFB1C3','ED98CB','DE9CDB','A36AD3','EFA2E4'][j%5]
    disk((x,y,h*.5+4.6),3.63,h-9.2,col,edge=1.325,n=32)
    if j==0:
        for k in range(3):
            ball((x+k*.544,y,h-.724+1.473*k),(4.233-k*.93,3.706-k*.786,1.485),'FFF3F3',turn(0,-15),n=24)
        ball((x+1.35,y,h+3.112),(1.011,1.21,1.735),frost,turn(0,-27),n=18)
    elif j%2==1:
        disk((x,y,h-.117),3.843,1.151,'F7B7CF',edge=.516,n=32)
        disk((x,y,h+1.579),3.861,2.44,col,edge=1.133,n=32)
piece('SundaeSkyline')
for i in range(-2,3):clone(left if i%2 else right,(i*7.45,59,0),0,1.012)
for i in [-1,1]:
    for j in [-1,0,1]:
        rad=1.38 if j!=0 else 2.122
        ball((i*11.62+j*1.953,51,22.84+.811*(j==0)),(rad,rad,rad),'FFF1E6',n=24)
piece('SherbetClouds',material=material('SkyCream',.52))
# 背景使用渐变天空，场景和预览不使用参考图作背景。
wall=material("DuskHoney",.95)
grid=[]
for j in range(37):
    f=j/36
    grid.append([V((x,y,-33+104*f)) for x,y in [(-122,-72),(-122,91),(122,91),(122,-72)]])
mesh.surface(grid,van,False)
for i,p in enumerate(mesh.verts):
    t=max(0,min(1,(p.z-1.8)/41))
    stops=[(0,'FFCC8B'),(.395,'FFA1B2'),(.81,'CD80ED'),(1,'B779E8')]
    for (k,a),(l,b) in zip(stops,stops[1:]):
        if k<=t<=l:
            mesh.cols[i]=tuple(((l-t)*u+(t-k)*v)/(l-k) for u,v in zip(linear(a),linear(b)))
            break
sky=mark(mesh.obj("Sugar Sunset",wall))
sky.visible_shadow=False
sky.visible_diffuse=False
scene.world.color=(.66,.448,.63)
bg.inputs[1].default_value=.468
for screen in bpy.data.screens:
    for a in screen.areas:
        if a.type=='VIEW_3D':
            a.spaces.active.region_3d.view_perspective='CAMERA'
            a.spaces.active.shading.color_type='VERTEX'
            a.spaces.active.overlay.show_overlays=False
bpy.ops.object.select_all(action='DESELECT')


def export_lane():
    import json
    ops=bpy.ops.export_scene.gltf
    # 本工程沿用 Unity glTFast 的轴映射。复制件只记录相对变换，避免再次占用网格内存。
    catalog=[]
    for ob in scene.objects:
        if ob.type!='MESH' or ob==sky:continue
        asset=next((o for o in exports if o.data==ob.data),None)
        if not asset:continue
        x,y,z=ob.location
        catalog.append(dict(asset=asset.name,x=-x,y=z,z=-y,angle=-degrees(ob.rotation_euler[2]),size=ob.scale.x))
    for ob in exports:
        bpy.ops.object.select_all(action='DESELECT')
        ob.select_set(True)
        bpy.context.view_layer.objects.active=ob
        mat=ob.matrix_world.copy()
        ob.matrix_world=Matrix.Identity(4)
        bpy.context.view_layer.update()
        try:
            ops(filepath=str(OUT/(ob.name+'.glb')),use_selection=True,export_format='GLB',
                export_vertex_color='ACTIVE',export_materials='NONE',export_animations=False,export_cameras=False,export_lights=False)
        finally:
            ob.matrix_world=mat
            bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    (OUT/'LaneLayout.json').write_text(json.dumps(dict(items=catalog),indent=1),encoding='utf-8')
    print('CANDY_LANE',len(catalog),len(exports))
def organize():
    # 在大纲视图中按用途整理，另留两个近景相机便于核对厚度与转角。
    from mathutils import Vector as V
    for name,pos,target,lens in [
        ("Cake Window",(1.84,9.62,2.84),(-5.41,18.89,3.18),34),
        ("Tea Corner",(1.04,5.32,2.06),(4.32,14.33,2.74),29)]:
        lensdata=bpy.data.cameras.new(name)
        ob=bpy.data.objects.new(name,lensdata)
        scene.collection.objects.link(ob)
        ob['candy36']=True
        ob.location=pos
        ob.rotation_euler=(V(target)-V(pos)).to_track_quat('-Z','Y').to_euler()
        lensdata.lens=lens
    def group(ob):
        if ob.type=='CAMERA':return '01 · 构图相机'
        if ob.type=='LIGHT':return '02 · 柔光灯组'
        key=ob.name.split('.')[0]
        if key in ('JamBakery','BobaPalace','BiscuitStairs','TwistBridge'):return '03 · 双店与夹心桥'
        if key in ('TeaWagon','CakeStand','BerrySlice','CloudMacaron'):return '04 · 近景和摊车'
        if key.startswith(('Festoon','Bulb')):return '05 · 灯串'
        if key in ('StrawberryRow','LilacRow','PuzzleLane'):return '06 · 街道与店铺'
        return '07 · 天空和远景'
    for ob in list(scene.objects):
        key=group(ob)
        col=bpy.data.collections.get(key)
        if col is None:
            col=bpy.data.collections.new(key)
            scene.collection.children.link(col)
        for source in list(ob.users_collection):
            if source!=col:source.objects.unlink(ob)
        if ob.name not in col.objects:col.objects.link(ob)
        if ob.type=='MESH' and ob.name!='Sugar Sunset' and '.' not in ob.name and not ob.asset_data:
            ob.asset_mark()
            ob.asset_data.description='V36 草莓奶茶街 · '+key[5:]
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                v=area.spaces.active
                v.shading.color_type='VERTEX'
                v.shading.light='STUDIO'
                v.shading.show_cavity=True
                v.shading.cavity_type='WORLD'
                v.shading.show_specular_highlight=True
                v.region_3d.view_perspective='CAMERA'
                v.region_3d.view_camera_zoom=16

def finish(path):
    organize()
    scene.cycles.samples=36
    scene.cycles.use_denoising=True
    scene.render.image_settings.file_format='PNG'
    scene.render.filepath='//V36_CandyLane.png'
    bpy.ops.wm.save_as_mainfile(filepath=str(path))
if __name__=='__main__' and bpy.app.background:
    export_lane()
    finish(Path(sys.argv[-1]).resolve())

