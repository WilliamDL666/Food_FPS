"""V37 甜品街零件。仅在全新的 Blender 场景执行，导出 Unity 顶点色 GLB。"""
from pathlib import Path
import sys, bpy
# 命令行和 MCP 共用基础造型库，省略参数时也只导出本版九件。
if bpy.data.filepath or any(o.name not in {'Camera','Cube','Light'} for o in bpy.context.scene.objects):
    raise RuntimeError('请使用新的空场景')
sys.path.insert(0,str(Path(__file__).parent))
original_args=sys.argv
sys.argv=sys.argv[:1]+["--","library"]
import blender_berry_market as kit
from blender_berry_market import *
sys.argv=original_args
scene=bpy.context.scene
scene.name='V37 糖果工坊'
for ob in list(scene.objects):
    if ob.name=='Cube':bpy.data.objects.remove(ob,do_unlink=True)
out=TOON/'Playset'
out.mkdir(parents=True,exist_ok=True)
pieces=[]
straw='FF4A77'
syrup='CA3059'
milk='FFF1D7'
spearmint='52E5C0'
mintD='17BAAA'
wafer='FFB646'
cocoa='713852'
lilac='B78CFA'
front=turn(90)
side=turn(0,90)
def emit(name,loc):
    ob=mesh.obj(name)
    ob.data.materials.clear()
    for o in bpy.context.selected_objects:o.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    props=bpy.ops.export_scene.gltf.get_rna_type().properties
    def enum(prop,pick):
        return next(i.identifier for i in props[prop].enum_items if i.identifier==pick)
    bpy.ops.export_scene.gltf(filepath=str(out/(name+'.glb')),use_selection=True,
        export_vertex_color=enum('export_vertex_color','ACTIVE'),
        export_materials=enum('export_materials','NONE'),export_animations=False)
    ob.data.materials.append(satin)
    ob.location=loc
    pieces.append((name,len(ob.data.vertices),len(ob.data.polygons)))
def swirl(x,y,h,r=.127):
    disk((x,y,h/2),r,h,milk,edge=.027,n=20)
    for s in range(2):
        pts=[]
        for i in range(83):
            a=TAU*6*i/82+pi*s
            pts.append((x+r*cos(a),y+r*sin(a),.19+(h-.39)*i/82))
        thread(pts,.029,straw,8)
    for z in [.17,h-.17]:
        disk((x,y,z),r*1.53,.23,mintD,edge=.055,n=16)
        ring((x,y,z),r*1.52,.024,spearmint,n=18)
        ball((x,y-r*1.47,z),.057,gold,n=10)
def swing():
    for x in [-1.45,1.45]:
        for y in [-1.45,1.45]:
            swirl(x,y,5.76)
            disk((x,y,.086),.264,.165,wafer,edge=.044,n=16)
    for i,c in enumerate([wafer,milk,straw,milk,wafer]):
        box((0,0,5.72+i*.063),(3.33,3.33,.084),c,.04,detail=2)
    for i in range(14):
        a=(i-6.5)*.227
        for s in (-1,1):
            ball((a,s*1.64,5.773),(.15,.073,.138+.034*sin(i*2.6)),milk,n=12)
            ball((s*1.64,a,5.773),(.073,.15,.138+.034*cos(i*2.6)),milk,n=12)
    for j in [-1,1]:
        box((.55,j*1.45,6.35),(1.52,.32,.704),straw,.135,detail=3)
        box((.55,j*1.45,6.649),(1.53,.34,.139),milk,.062)
        for i in range(4):
            ball((.07+i*.31,j*1.625,6.3),.066,wafer,n=10)
    box((1.45,0,6.5),(.33,3.24,1.002),spearmint,.139,detail=3)
    box((1.45,0,6.94),(.376,3.27,.199),milk,.093)
    for s in [-1,1]:
        for j in range(6):ball((1.45+.161*s,(j-2.5)*.49,6.436),(.08,.18,.186),milk,n=12)
    emit('SugarDeck',(-5,4,0))
def button(p,r,c,rot):
    disk(p,r,.133,c,rot,.052,n=26)
    q=V(p)+rot@V((0,0,.068))
    ring(q,r*.81,.031,milk,rot,n=24)
    for t in [0,90]:box(q,(r*.91,r*.255,.072),milk,.034,rot@turn(0,0,t))
def bridge():
    L=20/3
    box((0,0,-.174),(2.46,L,.366),wafer,.081)
    for s in [-1,1]:
        x=1.147*s
        for z,h,w,c in [(-.178,.154,.269,milk),(.297,.702,.162,wafer),(-.042,.282,.223,honey),(.618,.287,.251,wafer)]:box((x,0,z),(w,L,h),c,.068)
        for j in range(3):
            phase=j*TAU/3
            thread([(x+s*(.099+.072*cos(k*TAU/16+phase)),(k/96-.5)*L,.273+.081*sin(k*TAU/16+phase)) for k in range(97)],.112,milk,10)
        for j in range(4):
            y=(j-1.5)*L/4
            for d in [-.53,0,.53]:ball((x+s*.123,y+d,.625),(.035,.063,.062),honey,n=10)
            pts=[(x,y-.664,.742)]
            for i in range(2):
                for k in range(9):
                    a=pi-(i+k/8)*pi/2
                    pts.append((x,y+.389*(2*i-1)+.275*cos(a),1.081+.275*sin(a)))
            pts.append((x,y+.664,.742))
            thread(pts,.114,spearmint,14)
        for y in [-2.58,2.58]:button((s*1.39,y,.323),.354,straw,turn(0,90*s))
    for j in range(9):box((0,(j-4)*L/9,.002),(2.162,.051,.018),honey,.008,detail=1)
    emit('LaceLink',(0,3,.4))
def drink(x,y,z,color):
    disk((x,y,z+.184),.133,.338,color,edge=.037,n=20)
    ball((x,y,z+.337),(.135,.135,.09),milk,n=14)
    ring((x,y,z+.336),.131,.018,milk)
    bar((x,y,z+.362),(x+.068,y,z+.561),.028,straw,12,True)
    for i in range(7):
        t=TAU*i/7
        ball((x+.121*sin(t),y+.121*cos(t),z+.087+.033*cos(i*3.9)),.03,cocoa,n=8)
def cart(tea):
    c=spearmint if tea else straw
    trim=mintD if tea else syrup
    box((0,0,.654),(2.188,1.086,.945),c,.137,detail=3)
    box((0,0,.275),(2.19,1.088,.18),trim,.078)
    box((0,0,1.10),(2.308,1.233,.158),milk,.074,detail=3)
    box((0,0,1.02),(2.239,1.16,.074),wafer,.032)
    for s in [-1,1]:
        # 玩家从车尾靠近。两侧均做浮雕和包边。
        box((1.09*s,0,.673),(.065,.856,.501),trim,.03,detail=3)
        box((1.128*s,0,.673),(.04,.777,.43),milk,.018)
        star((1.188*s,0,.676),.183,gold,turn(0,0,s*90))
        for j in [-1,1]:
            disk((1.15*s,.288*j,.678),.047,.039,straw,side,n=12)
            disk((.796*j,.534*s,.253),.251,.178,straw,front,.054,24)
            disk((.796*j,.633*s,.253),.168,.067,milk,front,.029,20)
            disk((.796*j,.677*s,.253),.093,.052,wafer,front,.025,18)
            for angle in [0,90]:
                box((.796*j,.707*s,.253),(.105,.02,.032),cocoa,.009,turn(0,angle))
            disk((.984*j,.439*s,1.75),.052,1.22,wafer,edge=.015,n=12)
            disk((.984*j,.439*s,1.28),.088,.204,trim,edge=.026,n=14)
            disk((.984*j,.439*s,2.231),.096,.165,milk,edge=.021,n=14)
        disk((0,.55*s,.681),.309,.092,trim,front,.04)
        disk((0,.6*s,.681),.258,.066,milk,front,.026)
        if tea:star((0,.66*s,.68),.18,wafer)
        else:berries((0,.656*s,.65),.125)
        for j in (-1,1):
            for k in range(3):ball(((.456+k*.188)*j,.545*s,.686+.056*cos(k*3)),.057,[gold,milk,Blush][k],n=10)
    for j in range(7):
        x=(j-3)*.354
        co=milk if j%2 else straw if tea else 'FF7298'
        for s in (-1,1):
            box((x,s*.327,2.405),(.364,.716,.139),co,.063,turn(-s*18))
            ball((x,s*.65,2.222),(.182,.127,.194),co,n=16)
    for x in [-.61,0,.61]:ball((x,0,2.219),.109,gold,n=14)
    box((0,0,2.669),(1.628,.257,.479),trim,.115,detail=3)
    box((0,0,2.669),(1.48,.32,.377),c,.094,detail=3)
    for s in (-1,1):
        for j in (-1,1):disk((.656*j,.176*s,2.662),.046,.033,milk,front,n=12)
    for j in range(4):
        x=(j-1.5)*.438
        if tea:drink(x,0,1.162,[honey,pink,lilac,wafer][j])
        else:
            disk((x,0,1.213),.152,.067,milk,edge=.025)
            for n in range(3):ball((x+.023*n,0,1.315+n*.18),.106,[red,rose,straw][n],n=14)
            bar((x,0,1.211),(x+.058,0,1.855),.017,wafer,10,True)
    emit('BobaTrolley' if tea else 'BerryTrolley', (1.7 if tea else -1.7,-2,0))
def sign(tea):
    disk((0,0,0),.621,.22,straw if not tea else mintD,front,.084,n=36)
    disk((0,-.126,0),.531,.09,milk,front,.042,n=36)
    if tea:
        box((0,-.208,0),(.489,.18,.613),'FBA756',.087)
        box((0,-.254,.249),(.625,.14,.118),straw,.049)
        bar((0,-.21,.264),(.059,-.21,.432),.045,straw,14,True)
        for j in range(5):ball((.127*((j%3)-1),-.296,-.171+.123*(j//3)),.054,cocoa,n=12)
    else:
        box((0,-.219,-.111),(.611,.153,.403),wafer,.072)
        for j in range(2):box((0,-.281,-.17+j*.135),(.62,.091,.072),straw,.035)
        box((0,-.237,.098),(.662,.183,.104),milk,.045)
        berries((0,-.252,.222),.113)
    emit('MilkMark' if tea else 'CakeMark',(4.35,2 if tea else 0,1))
Blush='FFADC6'
swing()
bridge()
for isTea in [False,True]:cart(isTea);sign(isTea)
print('SUGAR37',pieces)
def counter(i):
    theme=[spearmint,straw,wafer][i]
    edge=[mintD,syrup,'DF6931'][i]
    box((0,0,1.21),(4.016,5.016,2.431),theme,.21,detail=3)
    box((0,0,.143),(4.086,5.086,.272),edge,.099)
    box((0,0,1.062),(4.119,5.121,.174),milk,.083)
    for s in (-1,1):
        for n in range(9):
            x=(n-4)*.527
            co=milk if n%2 else theme
            box((x,s*.72,2.569),(.537,1.58,.232),co,.089,turn(0))
            ball((x,s*2.586,2.393),(.275,.231,.267),co,n=16)
            ball((x*.778,s*2.51,.57),(.086,.044,.086),milk if n%2 else edge,n=12)
        # 车道两侧都能看到圆角陈列格和甜品。
        for j in (-1,1):
            y=j*1.2
            box((s*2.014,y,1.767),(.125,2.119,1.11),milk,.059,detail=3)
            box((s*2.07,y,1.767),(.107,1.962,.931),edge,.051,detail=3)
            box((s*2.123,y,1.30),(.311,2.07,.19),wafer,.087)
            for n in [-1,0,1]:
                yy=y+n*.539
                if i==0:drink(s*2.172,yy,1.401,[Blush,lilac,wafer][n+1])
                elif i==1:ring((s*2.14,yy,1.617),.142,.067,[milk,straw,gold][n+1],side,n=20)
                else:ball((s*2.173,yy,1.61),(.105,.134,.183),milk,n=14)
            box((s*2.008,y,.592),(.103,1.87,.568),edge,.049)
            for k in (-1,0,1):
                disk((2.073*s,y+.48*k,.594),.114,.069,milk,side,n=14)
        for n in range(9):ball((s*2.182,(n-4)*.542,2.454),(.179,.283,.178),theme if n%2==0 else milk,n=12)
    box((0,0,2.512),(4.401,5.283,.201),milk,.091)
    for n in range(9):box(((n-4)*.526,0,2.644),(.533,5.341,.159),milk if n%2 else theme,.076)
    for s in [-1,1]:
        for j in [-1,1]:
            disk((s*1.956,j*2.415,1.227),.127,2.45,milk,edge=.05,n=14)
            for k in range(7):disk((s*1.956,j*2.415,.16+k*.341),.131,.153,edge,edge=.03,n=14)
    emit(['MintFreezer','SugarDonut','HoneyCase'][i],(-5.7+i*5.71,11,0))
for i in range(3):counter(i)

