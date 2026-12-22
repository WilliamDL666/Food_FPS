# 双环街区。Blender 5.3 / MCP 或 blender -b --factory-startup -P Tools/blender_twins.py -- twins
# Blender 平面 (-x, -z) 经 GLTFast 变为 Unity (x,z)。场地边界和碰撞均来自 Twin42Plan。
import bpy,sys,os,json,math,random
from pathlib import Path
root=Path(__file__).resolve().parents[1]
if not bpy.app.background and not bpy.context.scene.get('twin42'):
    raise RuntimeError('请为双环街区使用独立的空场景，并设置场景属性 twin42。')
if bpy.app.background and '--' not in sys.argv:sys.argv+=['--','twins']
sys.path.insert(0,str(root/'Tools'))
from blender_berry_market import *
from mathutils import Vector as Vec
from mathutils.geometry import tessellate_polygon
scene=bpy.context.scene
if any(not ob.get('twin42') for ob in scene.objects):raise RuntimeError('存在非街区物件，请使用独立场景')
scene.name='莓果夜市 · 双环街区 V42'
scene['twin42']=True
for ob in list(scene.objects):
    if ob.get('twin42'): bpy.data.objects.remove(ob,do_unlink=True)

mesh.__init__()
dest=root/'Assets/Resources/Toon/Playset'
studio=root/'production/Twin42'
studio.mkdir(parents=True,exist_ok=True)
plan=json.loads((dest/'Twin42Plan.json').read_text('utf8'))
xy=[Vec((-p['x'],-p['y'],0)) for p in plan['vertices']]
rings=[[xy[i] for i in r['ids']] for r in plan['rings']]
rng=random.Random(12042)
milk='FFF0D8';pale='FFD8AE';sugar='FFF8E9';toast='FFB858';syrup='EC8134'
caramel='B95330';coffee='873F3B';coco='6F3741';brown='BD6745'
berry='F84D74';peach='FF8590';apricot='FF9A65';berrydark='C63D62';dip='933858'
aqua='47D9BF';sea='179B9C';lagoon='136988';ice='7CE6EE';bluebell='5DA9DD';seafoam='A6F6D6'
lav='B68BF1';violet='8451B8';jam='643D80';straw='FDCF48';shrub='5AD5A0'
THEMES=[(berry,berrydark,peach,milk,dip),(aqua,sea,seafoam,milk,lagoon),(brown,coco,toast,milk,coffee),
        (lav,violet,'FFACE0',milk,jam),(bluebell,lagoon,ice,milk,lagoon),(apricot,caramel,straw,milk,brown)]
groups=[]
def seal(name,parts):
    if not mesh.faces:return
    ob=mesh.obj('Twin42'+name+('_%02d'%len(parts) if parts else ''))
    ob['twin42']=True
    groups.append(ob)
    parts.append(ob)

def save_piece(name,parts=None):
    if parts is None:parts=[]
    seal(name,parts)
    bpy.ops.object.select_all(action='DESELECT')
    for part in parts:part.select_set(True)
    ob=parts[0]
    bpy.context.view_layer.objects.active=ob
    bpy.ops.export_scene.gltf(filepath=str(dest/('Twin42'+name+'.glb')),use_selection=True,export_format='GLB',
        export_vertex_color='ACTIVE',export_materials='NONE',export_animations=False,export_cameras=False,export_lights=False)
    return ob
def flat(vs,c):
    k=len(mesh.verts)
    mesh.verts.extend([Vec(v) for v in vs])
    mesh.cols.extend([linear(c)]*len(vs))
    mesh.faces.append(tuple(range(k,k+len(vs))))
def bead(p,r,c,n=9):ball(p,r,c,n=n)
def brick(p,sz,c,e=.06,rot=I):box(p,sz,c,e,rot,1)
def hz(j,p):
    if j==0:
        # 外墙比街道矮，远景保留天空
        return 7.2
    return [7,3.5,8.6,8.4,3.05,8.0,7.5,6.9,4.4,7.7,8.35][j]
def theme(j,p):
    x,z=-p.x,-p.y
    if j==1:return 4
    if j==4 or j==8:return 1
    if j==7:return 0
    if x<-51:return 0 if z>-14 else 5
    if x>52:return 4
    if z>=27:return 1 if x>=-15 else 5
    if z<=-25:return 2 if x>=-20 else 0
    if abs(x)<23 and abs(z)<18:return 3
    if x>18:return 1 if z>1 else 2
    return 0 if z<0 else 5
def winding(poly):
    return sum(a.x*b.y-b.x*a.y for a,b in zip(poly,poly[1:]+poly[:1]))>0
def unit(v):
    return v.normalized()
def edge_frame(a,b):
    r=unit(b-a);n=Vec((-r.y,r.x,0))
    # 本地 X 反向，-Y 朝街面
    return r,n,turn(0,0,math.degrees(math.atan2(-r.y,-r.x)))
def place(v,n,rot):
    return lambda x,out,h:v+rot@Vec((x,-out,h))
def sweet_star(p,r,c,R=I):
    # 圆尖五角星与扁奶油背板
    center=Vec(p)
    pairs=[]
    for j in range(10):
        a=j*pi/5;d=r*(.97 if j%2==0 else .585)
        pairs.append(Vec((d*sin(a),0,d*cos(a))))
    pts=[]
    for j,q in enumerate(pairs):
        a=q.lerp(pairs[j-1],.216);b=q.lerp(pairs[(j+1)%10],.216)
        for t in [0,.333,.666]:
            pts.append(a*(1-t)*(1-t)+2*t*(1-t)*q+b*t*t)
    surf=[]
    for d,s in [(.10,.01),(.075,.91),(.036,.994),(-.047,1),(-.105,.96),(-.135,.85),(-.175,.43),(-.18,.001)]:
        surf.append([center+R@(a*s+Y*d*r) for a in pts])
    mesh.surface(surf,c)
def puff(P,R,x,y,z,size,c,n=10):
    ball(P(x,y,z),size,c,R,n)
def lace(P,R,w,h,c,idx,small=False):
    # 三次曲面形成一条连续的波浪滴边
    n=max(3,int(w/(.68 if small else 1.21)))
    cols=n*6+1
    layer=[]
    for y,k in [(0,.04),(.171,.04),(.275,.20),(.32,.78),(.298,.94),(.205,1),(-.015,.89)]:
        row=[]
        for j in range(cols):
            t=j/(cols-1)
            drip=.36+(.5+.5*cos(TAU*t*n))**1.16*(.18+.22*(.5+.5*cos(t*pi*4+idx)))
            row.append(P(w*(t-.5),y*(.9 if small else 1.2),h-k*drip*(.65 if small else 1.13)))
        layer.append(row)
    mesh.surface(layer,c,False)
def panes(P,R,x,h,w,c,tray=True):
    # 拱窗中的细节尽量靠外墙侧
    if not tray:return
    strip=min(w*.99,1.5)
    brick(P(x,.313,h-.86),(strip+.18,.48,.324),c,.146,R)
    for k in [-1,0,1]:
        x0=x+k*strip*.27
        puff(P,R,x0,.315,h-.67,(strip*.218,.22,.193),shrub,10)
        if k:puff(P,R,x0,.307,h-.47,(.156,.161,.155),straw if k==1 else berry,10)
def port(P,R,w,idx,y):
    rr=R@turn(90)
    n=2 if w>3.98 else 1
    for k in range(n):
        x=(k-(n-1)*.5)*w*.43
        disk(P(x,.171,y),.865,.22,lagoon,rr,.102,20)
        disk(P(x,.296,y),.731,.127,'7CE6EE',rr,.049,24)
        ring(P(x,.362,y),.712,.124,milk,rr,24)
        for j in range(8):
            a=j*pi*.25
            if j%2==0:puff(P,R,x+.708*cos(a),.44,y+.708*sin(a),.058,syrup,8)
        bar(P(x,.383,y-.67),P(x,.383,y+.67),.052,milk,8)
        bar(P(x-.67,.383,y),P(x+.67,.383,y),.057,milk,8)
        puff(P,R,x-.28,.381,y+.28,(.122,.036,.165),sugar,8)
    for j in (0,1):
        points=[P(w*(i/24-.5),.24,y-1.125-.169*j+.084*sin(i*pi/4)) for i in range(25)]
        thread(points,.064,seafoam if j else milk,7)
def float_ring(P,R,x,z,r):
    rr=R@turn(90)
    disk(P(x,.203,z),r*1.28,.182,lagoon,rr,.084,22)
    ring(P(x,.283,z),r,.213*r,milk,rr,32)
    for j in range(4):
        theta=j*pi*.5
        pts=[P(x+r*cos(theta+a),.29,z+r*sin(theta+a)) for a in [-.175,-.0875,0,.0875,.175]]
        thread(pts,r*.262,berry,10)
    sweet_star(P(x,.351,z),r*.476,straw,R)
def duct(P,R,x,z,w,h,idx):
    # 两圈管接头和流糖表盘，按楼层错开
    length=max(.9,w*.34)
    line=[P(x-length,.225,z),P(x-.27,.225,z)]
    for j in range(1,6):
        a=j*pi/10
        line.append(P(x-.27+.27*sin(a),.225,z+.27*(1-cos(a))))
    line.append(P(x,.225,z+h))
    thread(line,.132,toast,10)
    for a in [.45,h-.2]:disk(P(x,.23,z+a),.178,.16,milk,edge=.036,n=12)
    q=x-length*.85
    disk(P(q,.22,z),.381,.234,coco,R@turn(90),.08,16)
    disk(P(q,.34,z),.307,.147,'FFE3AF',R@turn(90),.06,16)
    bar(P(q,.439,z),P(q+.157,.439,z+.124),.039,berry,10,True)
def biscuit(P,R,w,y,c,accent):
    brick(P(0,.12,y),(w-.23,.343,1.33),accent,.16,R)
    brick(P(0,.247,y),(w-.42,.256,1.117),c,.113,R)
    n=max(1,round(w/1.2))
    for i in range(n):
        for j in [-1,1]:
            x=(i-(n-1)*.5)*(w-.5)/n
            puff(P,R,x,.385,y+.243*j,(.077,.034,.077),accent,8)
def window(P,R,x,z,width,c,arched=True):
    col,shade,light,frost,depth=c
    w=width
    if arched:
        rad=w*.49
        brick(P(x,.034,z-.19),(w,.125,1.14),depth,.06,R)
        disk(P(x,.052,z+.36),rad,.114,depth,R@turn(90),.03,16)
        brick(P(x,.145,z-.18),(w*.86,.12,1.04),'FFB45D',.05,R)
        disk(P(x,.151,z+.34),rad*.875,.12,'FFCD79',R@turn(90),.025,18)
        pt=[P(x-rad,.20,z-.75)]+[P(x-rad*cos(k*pi/12),.20,z+.32+rad*sin(k*pi/12)) for k in range(13)]+[P(x+rad,.20,z-.75)]
        thread(pt,.122,'FFE3AD',9)
    else:
        brick(P(x,.078,z),(w,.16,1.52),shade,.076,R)
        brick(P(x,.162,z),(w-.14,.08,1.34),pale,.035,R)
    brick(P(x,.236,z+.085),(.088,.075,1.61),frost,.033,R)
    brick(P(x,.232,z+.23),(w,.075,.08),frost,.03,R)
    brick(P(x,.216,z-.78),(w+.32,.48,.20),light,.09,R)
    if arched:panes(P,R,x,z,w,light,z<2.7 or col in [berry,aqua,lav])
def shop(P,R,w,k,h,idx):
    col,shade,light,frost,depth=THEMES[k]
    width=min(4.8,w-.28)
    brick(P(0,.08,1.53),(width,.13,2.39),shade,.06,R)
    brick(P(0,.16,1.53),(width-.31,.1,2.11),depth,.04,R)
    brick(P(0,.23,1.71),(width-.48,.08,1.55),'D37549' if k!=2 else '9A5143',.03,R)
    brick(P(0,.17,.58),(width+.12,.29,.81),light,.13,R)
    brick(P(0,.30,.98),(width+.26,.64,.18),frost,.089,R)
    for j in [-1,1]:
        brick(P(j*(width/2-.06),.23,1.68),(.22,.32,2.19),frost,.091,R)
    n=max(5,round(width/.68)//2*2+1)
    for j in range(n):
        x=(j-(n-1)*.5)*(width+.34)/n
        cc=frost if j%2 else [berry,aqua,peach,'B48AE9',sea,apricot][k]
        brick(P(x,.58,2.89),((width+.52)/n,1.16,.36),cc,.17,R@turn(20))
        puff(P,R,x,1.051,2.697,((width+.40)/n*.53,.194,.282),cc,14)
    for j in [-1,0,1]:
        q=j*(width-.93)/3
        if k in (1,4):
            disk(P(q,.348,1.35),.225,.56,[peach,ice,toast][j+1],edge=.068,n=14)
            disk(P(q,.35,1.652),.256,.08,milk,edge=.033,n=15)
            bar(P(q,.35,1.665),P(q+.046,.35,1.868),.044,berry,8)
            for i in [-1,0,1]:puff(P,R,q+.119*i,.551-.044*abs(i),1.24+.032*i,.057,coffee,8)
        else:
            for z,r,t,c in [(1.24,.297,.321,toast),(1.31,.302,.069,berry if k!=2 else coffee),(1.449,.312,.136,milk)]:
                disk(P(q,.328,z),r,t,c,edge=.052,n=15)
            puff(P,R,q,.32,1.619,(.137,.137,.138),[berry,shrub,berry][j+1],11)
        puff(P,R,q,.459,2.504,(.171,.143,.157),'FFF48D',11)
        bar(P(q,.461,2.577),P(q,.461,2.764),.035,coco,7)
    if h>5.5:
        n=2 if width>3.4 else 1
        if k==1 and idx%2:port(P,R,w,idx,4.86)
        elif k==2 and width>3.4:duct(P,R,width*.33,4.31,width,1.82,idx);window(P,R,-width*.20,4.72,1.26,THEMES[k],True)
        else:
            for u in range(n):window(P,R,(u-(n-1)/2)*width*.5,4.81,min(1.36,width*.32),THEMES[k],k!=2)
def tile(P,R,w,k,h,idx):
    col,shade,light,frost,depth=THEMES[k]
    if k==2:
        n=max(2,round(w/1.45)); dx=(w-.26)/n
        for i in range(n):
            x=(i-(n-1)*.5)*dx
            for j in range(2):
                brick(P(x,.045,.97+j*1.18),(dx-.074,.19,1.115),coffee if (i+j)%3 else coco,.091,R)
                brick(P(x,.15,.97+j*1.18),(dx-.24,.179,.92),[brown,'D78356',caramel][(i+j+idx)%3],.084,R)
        brick(P(0,.082,2.97),(w-.28,.267,.27),toast,.105,R)
        if idx%3==0:duct(P,R,w*.284,.862,w,2.031,idx)
    elif k==1 and idx%4<2:
        port(P,R,w,idx,1.89)
    elif h<4 or w<3 or idx%6==0:
        if k==1:float_ring(P,R,0,1.64,.84)
        else:
            biscuit(P,R,w,1.69,light,shade)
            sweet_star(P(0,.422,1.71),.552,straw,R)
    else:
        n=max(1,int(w/2.34))
        for i in range(n):window(P,R,(i-(n-1)*.5)*(w-.12)/n,1.76,min(1.55,(w-.52)/n*.63),THEMES[k],True)
    if h>5.93:
        if k==2 and idx%3:duct(P,R,w*.25,4.3,w,1.77,idx);biscuit(P,R,w,h-1.19,toast,caramel)
        elif k==1 and idx%3:float_ring(P,R,0,4.8,.876)
        elif idx%4==2:
            biscuit(P,R,w,4.9,light,shade)
            sweet_star(P(0,.53,4.92),.671,straw,R)
        else:
            if w<3.67:window(P,R,0,4.76,1.32,THEMES[k],True)
            else:
                for j in [-1,1]:window(P,R,j*w*.23,4.66,min(w*.3,1.49),THEMES[k],idx%3!=1)
def shell(j,poly):
    h=hz(j,poly[0])
    # 边界上的曲面从地面延伸到糖霜顶。所有边共用倒角顶点。
    N=len(poly)
    chunks=[];length=0;name='Wall%02d'%j
    for i,a in enumerate(poly):
        b=poly[(i+1)%N]
        if length+(b-a).length>17.5 and length>=8:
            seal(name,chunks);length=0
        length+=(b-a).length
        r,n,R=edge_frame(a,b)
        hint=(a+b)*.5
        if j==0 and plan['openings'][i]:
            wharf(place(hint,n,R),R,(b-a).length,plan['openings'][i])
            continue
        k=theme(j,hint)
        col,shade,light,frost,depth=THEMES[k]
        def corner(idx):
            prev,current,nxt=poly[(idx-1)%N],poly[idx%N],poly[(idx+1)%N]
            av=(unit(current-prev)+unit(nxt-current)).normalized()
            normal=Vec((-av.y,av.x,0))
            return normal/max(.7,n.dot(normal))
        na=corner(i);nb=corner(i+1)
        # 宽檐和下沉底座，避免墙脚的浮动感
        prof=[(-.16,0,depth),(.09,0,depth),(.11,.105,shade),(.32,.105,shade),(.39,0,light),
              (min(3.20,h-.5),0,col),(min(3.32,h-.43),.11,light),
              (h-.45,.11,col),(h-.34,.21,light),(h-.13,.21,frost),(h,.055,frost),(h,-.62,frost)]
        for (za,oa,_),(zb,ob,colour) in zip(prof,prof[1:]):
            if zb<za:continue
            flat([a+na*oa+Z*za,a+na*ob+Z*zb,b+nb*ob+Z*zb,b+nb*oa+Z*za],colour)
        width=(b-a).length
        if width<2.4:continue
        panes=max(1,int(width/4.65+.3))
        if j in (1,4):panes=1
        for li in range(panes):
            v=a+(b-a)*((li+.5)/panes)
            P=place(v,n,R)
            section=width/panes
            palette=theme(j,v)
            if j in (9,10) and abs(v.x-55.02)<.4 and abs(abs(v.y)-10.02)<.4:
                west_shop(P,R,section,j==9,i+j)
                lace(P,R,section+.12,h-.034,milk,i+j)
                continue
            if j!=7 and h>5.8 and (i+li+j)%5==1:
                other=[3,4,5,0,1,0][palette]
                brick(P(0,.016,(h-.46)*.5+.15),(section-.019,.264,h-.62),THEMES[other][0],.123,R)
                palette=other
            idx=i+li+j
            if j==7 and section>2.8:
                shop(P,R,section,0,h,idx)
                if section>3.4:
                    for s in (-1,1):
                        puff(P,R,s*.65,.593,3.382,(.61,.591,.202),milk,12)
                        smallberry(P(s*.65,.607,3.76),.377)
                else:
                    sweet_star(P(0,.366,3.355),.368,straw,R)
            elif j==8 and section>3.3:shop(P,R,section,1,h,idx)
            elif section>3.14 and h>4 and (idx%4==1 or (idx%4==2 and palette in (0,5))):shop(P,R,section,palette,h,idx)
            else:tile(P,R,section,palette,h,idx)
            if h>5.7:
                lace(P,R,section+.12,h-.034,milk,idx)
                if j!=7 and section>3 and h>6.66:lace(P,R,section+.12,3.525,THEMES[palette][2] if idx%2 else milk,idx,True)
            if section>4 and j not in [1,4]:
                for side in [-1,1]:
                    X0=side*(section*.5-.093)
                    brick(P(X0,.09,h*.48),(.17,.24,h*.9),THEMES[palette][2],.071,R)
    if j:
        if chunks:seal(name,chunks)
        top=[v+Z*(h-.02) for v in poly]
        cap=THEMES[theme(j,sum(poly,Vec((0,0,0)))/len(poly))][2]
        for tri in tessellate_polygon([top]):
            flat([top[k] for k in tri],cap)
    # 保持每个环的资产文件名，独立网格交给运行时逐段剔除。
    return save_piece(name,chunks)
def globe(p,rad,col):
    bead(p,rad,col,16)
    ring(Vec(p)+Z*rad*.77,rad*.64,rad*.08,milk,n=18)
def fizz(x,z,h,s):
    a=Vec((-x,-z,h));T=lambda X,Y,H:a+Vec((X,Y,H))*s
    # 透明感汽水杯与大吸管
    lathe(a,[(r*s,k*s) for r,k in [(0,.01),(1.48,.01),(1.66,.17),(1.94,3.41),(1.81,3.54),(0,3.56)]],aqua,n=32)
    ring(T(0,0,.37),1.66*s,.12*s,seafoam,n=30)
    disk(T(0,0,3.48),2.11*s,.43*s,milk,edge=.2*s,n=32)
    bead(T(0,0,3.6),(1.8*s,1.8*s,.96*s),pink,22)
    for i in range(9):
        phi=i*TAU/9
        for j in range(2):
            r=1.73+j*.116
            bead(T(cos(phi)*r,sin(phi)*r,1+j*1.04+(.18 if i%2 else -.09)),.243*s,coffee if j==0 else milk)
    for k in range(6):
        bar(T(.1+k*.18,0,4.06+k*.49),T(.28+k*.18,0,4.59+k*.49),.284*s,berry if k%2==0 else milk,18)
    bar(T(1.22,0,7.03),T(2.86,0,7.03),.276*s,berry,18,True)
    for k in range(3):
        q=T(-2.23+.25*k,(-1)**k*.53,3.91+k*.74)
        globe(q,s*(.45-.07*k),[ice,milk,straw][k])
        ring(q,s*(.41-.07*k),s*.031,milk,turn(90),16)
def clock():
    C=Vec((0,0,8.88))
    brick(C-Z*1.03,(6.14,5.4,2.48),peach,.48)
    brick(C+Z*1.19,(6.14,5.4,2.67),berry,.51)

    brick(C+Z*2.95,(6.6,5.85,.84),milk,.38)
    disk(C+Z*3.58,2.60,.8,straw,edge=.34,n=28)
    for a in range(4):
        rr=turn(0,0,90*a)
        n=rr@(-Y)
        c=C+Z*1.4+n*(2.73 if a%2==0 else 3.09)
        rot=rr@turn(90)
        disk(c,1.31,.3,straw,rot,.09,32)
        disk(c+n*.186,1.08,.102,sugar,rot,.041,28)
        for k in range(12):
            q=k*pi/6
            bead(c+n*.251+rr@Vec((.93*cos(q),0,.93*sin(q))),.067,jam)
        hub=c+n*.318
        bar(hub,hub+Z*.75,.073,coffee,9,True)
        bar(hub,hub+rr@Vec((.48,0,-.22)),.091,coffee,10,True)
        bead(hub+n*.06,.127,berry)
    berries(C+Z*5.01,1.48)
    # 双侧奶油钟，地面轮廓完全留给通行
def cocoa():
    for x,z,h in [(20,-30,8.05),(31,-12.6,8.6),(-2,-35.9,8.03)]:
        a=Vec((-x,-z,h))
        brick(a+Z*.58,(4.4,2.36,1.2),coffee,.27)
        for i in range(2):
            t=a+X*(i*2.15-1.03)
            hh=2.95+1.33*i
            disk(t+Z*(hh*.5+.70),.735,hh,caramel,edge=.12,n=20)
            for j in [1.16,hh*.54+.83,hh+.68]:
                disk(t+Z*j,.822,.286,milk,edge=.061,n=20)
            for j in range(2):
                bead(t+Z*(hh+1+j*.58)+X*(j*.35),(.67-j*.19,.57,.48),pale if not j else milk,13)
    for x,z,h in [(13,-34.7,6.72),(-8,-39.1,7.36)]:
        a=Vec((-x,-z,h))
        R=turn(-6,12,0)
        brick(a,(3.54,.91,4.78),coffee,.24,R)
        for i in range(3):
            for j in range(4):
                brick(a+R@Vec(((i-1)*1.08,-.42,(j-1.5)*1.1)),(.99,.33,.99),brown,.141,R)
        brick(a+R@Vec((0,0,-1.13)),(3.7,1,2.46),berry,.16,R)
        star(a+R@Vec((0,-.62,-1.18)),.89,straw,R)
def strand(x,z,base,horizontal,count,sag):
    # 两端找到最近的街面边界，低屋顶处补上带扣的糖棒支架。
    q=Vec((-x,-z,base))
    axis=X if horizontal else Y
    def cross(u,v):return u.x*v.y-u.y*v.x
    def anchor(ray):
        hits=[]
        for j,poly in enumerate(rings):
            for i,a in enumerate(poly):
                b=poly[(i+1)%len(poly)]
                den=cross(ray,b-a)
                if abs(den)<1.e-5:continue
                t=cross(a-q,b-a)/den
                u=cross(a-q,ray)/den
                if t>.01 and -.0001<=u<=1.0001:
                    hits.append((t,j,i))
        if not hits:return None
        t,j,i=min(hits)
        p=q+ray*(t+.023)
        h=hz(j,rings[j][0])
        if not j and plan['openings'][i]:h=2.09
        if base>h-.15:
            bar(p-Z*(base-h+.235),p+Z*.284,.109,caramel,9,True)
            bead(p+Z*.298,.152,straw,10)
        bead(p,.174,toast,9)
        return p
    a,b=anchor(-axis),anchor(axis)
    if a is None or b is None or (a-b).length<3.8:return []
    return [a.lerp(b,i/count)-Z*(sag*sin(pi*i/count)) for i in range(count+1)]

def festival():
    for x,z,base in [(-46,25,6),(-45,-25,6),(-33,7,6),(18,42,5.2),(8,-41,5.5),(35,34,7.6),(33,-34,7.6),(33,-7,6)]:
        pts=strand(x,z,base,False,20,1.1)
        if not pts:continue
        thread(pts,.031,coffee,6)
        for i in range(1,20,2):
            p=pts[i]-Z*.08
            bar(p,p-Z*.14,.071,caramel,7)
            bead(p-Z*.228,.168,'FFF3AC' if i%3 else 'FFB7B2',10)
    for x,z,h in [(-61,-18,7.25),(-61,18,7.25),(58,27,6.2),(58,-28,6.2)]:
        pts=strand(x,z,h,True,20,1.45)
        if not pts:continue
        thread(pts,.035,coco,6)
        for j,p in enumerate(pts[1:-1:2]):
            v=Z*.35
            disk(p-v,.24,.43,[straw,berry,milk][j%3],edge=.1,n=10)
            bead(p-v-Z*.23,.11,milk,8)

def extras():
    # 中庭与两侧地标
    clock()
    fizz(0,45.2,4.42,.97)
    fizz(35,43.75,3.05,.63)
    cocoa()
    # 两个出口的龙门牌在 4.6 米以上，不占路面。
    for x,z,n,k in [(-55,0,10.87,0),(20,42,12.15,1),(23,-41.75,8.77,2)]:
        c=THEMES[5] if k==0 else THEMES[k]
        q=Vec((-x,-z,5.5));R=turn(0,0,90)
        brick(q,(1.15,n,1.44),c[1],.32)
        brick(q+Z*.64,(1.3,n+.26,.46),milk,.202)
        brick(q-Z*.58,(1.29,n+.23,.36),c[2],.165)
        for j in range(-4,5):
            if j==0:continue
            for sg in [-1,1]:
                a=q+X*(sg*.593)+Y*(j*(n-.79)/9)
                bead(a,(.16,.218,.22),straw if j%2 else c[2],10)
        for sg in [-1,1]:
            c0=q+X*(sg*.57)
            disk(c0,.97,.26,milk,turn(0,90),.12,21)
            sweet_star(c0+X*(sg*.188),.84,straw,turn(0,0,90*sg))
    for x,z,hh,k in [(-52,31.9,6.45,0),(-32,17.5,7.9,5),(-51,-34,7.16,5),(57.5,0,3.45,4),(41,1.22,8.38,2),(-29,-17,7.3,0)]:
        v=Vec((-x,-z,hh));c=THEMES[k]
        brick(v,(3.7,3.6,1.24),c[2],.41)
        disk(v+Z*.63,1.84,.52,milk,edge=.21,n=21)
        if k in [0,5]:berries(v+Z*1.78,1.17)
        else:donut(v+Z*1.86,1.58,turn(90),frost=c[0])
    # 钟塔两端饰以奶油果粒，中线留给钟盘
    for j in range(4):
        R=turn(0,0,90*j)
        n=R@(-Y)
        front=4.55 if j%2==0 else 6.70
        P=place(n*front,n,R)
        for u in (-1,1):
            x=u*(3.23 if j%2==0 else 1.97)
            dollop(P(x,.073,6.86),.583)
            smallberry(P(x,.069,7.412),.421)
        dollop(P(0,.02,6.86),.31)
    save_piece('Sights')
    festival()
    save_piece('Strings')
def streetscape():
    for i in range(60):
        t=TAU*i/60
        x,z=124*cos(t),100*sin(t)
        y=rng.uniform(10,24)
        col=[lav,'F78DAF','FA9E9F',aqua,'BF98F0','9BB5F4'][i%6]
        p=Vec((x,z,0))
        disk(p+Z*(y*.45),6.24,y,col,edge=1.6,n=16)
        disk(p+Z*(y*.93),6.65,1.85,milk,edge=.8,n=16)
        bead(p+Z*y,(6.37,6.37,4.65),col,14)
        if i%3==0:bead(p+Z*(y+4.44),2.48,peach,12)
    # 远景糖云的轮廓落在屋檐上方
    for i in range(30):
        a=TAU*i/30
        R=turn(0,0,i*12+90);v=Vec((131*cos(a),124*sin(a),32+8*sin(4*a)))
        s=1+(.4*cos(3*a))
        for x,z,r in [(-7,0,3.415),(0,2.6,5.8),(6.5,.5,3.717),(1,-.4,3.7)]:
            ball(v+R@Vec((x*s,0,z*s)),(1.35*s*r,.81*s*r,r*s),'FFE2EF',R,18)
    # 让西站上空也能看见独立的棉花糖云，离开主街时保留天空。
    for x,z,h,s in [(-33,9,17.841,1),(-23,-10.5,20.91,.93),(-29,-4,24.6,.73)]:
        for shift,t,r in [(-2.13,0,1.11),(-.51,1.06,1.78),(1.81,.487,1.469),(.5,.132,1.739)]:
            ball((-x,-z+shift*s,h+t*s),(r*s,r*s*1.381,r*s),milk,I,20)
    save_piece('Horizon')
def parts():
    # 可见的双格售卖柜。正面、背面同样可读，拾取和库存由游戏逻辑管理。
    brick((0,0,.18),(2.57,.96,.34),jam,.16)
    brick((0,0,.93),(2.45,.86,1.44),lav,.17)
    for s in [-1,1]:
        for j in [-1,1]:
            brick((.58*j,.42*s,1.066),(1.11,.12,1.03),jam,.055)
            brick((.58*j,.475*s,1.04),(.94,.087,.85),lagoon if j==-1 else berry,.04)
    brick((0,0,1.79),(2.64,1,.27),milk,.13)
    for i in range(7):
        brick(((i-3)*.38,0,1.992),(.40,1.126,.325),peach if i%2==0 else milk,.15)
    save_piece('Locker')
    for k,name in [(1,'Tea'),(2,'Toast')]:
        c=THEMES[k]
        disk((0,0,.098),.885,.196,c[1],edge=.07)
        disk((0,0,.514),.77,.789,c[0],edge=.12)
        ring((0,0,.202),.746,.074,c[2])
        ring((0,0,.76),.747,.072,c[2])
        disk((0,0,.94),.87,.21,milk,edge=.081)
        for j in range(10):
            a=TAU*j/10;bead((.779*cos(a),.779*sin(a),.484),.07,straw)
        save_piece(name)
    # 生命切片底座和白盘
    disk((0,0,.064),.726,.13,sea,edge=.048)
    disk((0,0,.275),.616,.38,aqua,edge=.075)
    disk((0,0,.509),.731,.146,sugar,edge=.07)
    ring((0,0,.588),.654,.048,seafoam)
    for side in [-1,1]:
        for q in [0,90]:
            brick((0,side*.635,.268),(.101,.060,.284),milk,.026,turn(0,q))
    save_piece('Saucer')
    # 任务蛋糕与可吃的切片有不同的轮廓。三角蛋糕的糖霜、海绵层和果酱各有独立圆边。
    def wedge(z0,z1,c,s=1.):
        pts=[Vec((.492,-.34,0)),Vec((.536,-.18,0)),Vec((.536,.18,0)),Vec((.492,.34,0)),
             Vec((.392,.397,0)),Vec((-.51,.082,0)),Vec((-.563,.035,0)),Vec((-.563,-.035,0)),
             Vec((-.51,-.082,0)),Vec((.392,-.397,0))]
        r=min(.031,(z1-z0)*.32)
        layers=[[p*s*m+Z*h for p in pts] for m,h in [(.93,z0),(.99,z0+.36*r),(1,z0+r),(1,z1-r),(.99,z1-.36*r),(.93,z1)]]
        for a,b in zip(layers,layers[1:]):
            for i in range(len(pts)):
                flat([a[i-1],a[i],b[i],b[i-1]],c)
        flat(layers[0][::-1],c);flat(layers[-1],c)
    wedge(0,.137,toast)
    wedge(.127,.209,berry)
    wedge(.2,.284,milk)
    wedge(.269,.413,toast)
    wedge(.4,.532,sugar,1.04)
    for i in range(6):
        x=.36-.145*i
        for s in [-1,1]:
            bead((x,s*(.076+(x+.48)*.336),.436),(.102,.046,.058+.01*(i%3)),sugar,10)
    for i in range(12):
        t=i*TAU/12
        bead((.115+.144*cos(t),.144*sin(t),.55),(.107,.107,.071),milk,12)
    bead((.093,0,.71),(.198,.185,.206),berry,18)
    for j in range(2):
        for i in range(8):
            t=(i+.5*j)*TAU/8
            bead((.093+.184*cos(t),.174*sin(t),.665+.098*j),(.021,.021,.035),straw)
    for i in range(5):
        a=i*72.0
        ball(Vec((.095,0,.901))+turn(0,0,a)@Vec((.083,0,0)),(.128,.043,.036),shrub,turn(0,15,a),10)
    save_piece('Slice')
    # 珍珠接力
    disk((0,0,.41),.357,.77,apricot,edge=.08,n=28)
    disk((0,0,.362),.36,.414,'FFCCA0',edge=.036,n=32)
    for i in range(24):
        t=TAU*i/12+.21*(i//12)
        bead((.335*cos(t),.335*sin(t),.137+.157*(i//12)+.013*sin(i*2)),.081,coco)
    ring((0,0,.756),.363,.052,milk)
    bead((0,0,.776),(.379,.379,.198),peach,22)
    disk((.048,0,1.042),.074,.531,aqua,turn(0,17),n=18)
    ring((.124,0,1.287),.067,.013,seafoam,turn(0,17))
    disk((.124,0,1.288),.057,.009,lagoon,turn(0,17))
    save_piece('Cup')
    # 奶盖是奶油顶的脆皮饼干，带糖星
    brick((0,0,.312),(.863,.468,.616),syrup,.123)
    for s in [-1,1]:
        bead((s*.196,0,.579),(.296,.251,.229),syrup,17)
        for j in [-1,1]:
            brick((0,s*.153,.364),(.775,.186,.591),straw,.09)
            bead((j*.169,s*.153,.576),(.246,.107,.182),straw,16)
            bead((j*.139,s*.25,.319),(.042,.034,.064),coco)
            bead((j*.203,s*.244,.233),(.072,.027,.037),peach)
    for i in range(8):
        t=TAU*i/8
        bead((.31*cos(t),.136*sin(t),.72),(.164,.138,.115),milk,14)
    bead((0,0,.782),(.304,.218,.153),sugar,14)
    bead((0,0,.929),.11,berry,15)
    save_piece('Cap')
    # 双面烤漆路牌。字由游戏中同一套中文字体绘制。
    brick((0,0,0),(4.2,.32,1.18),jam,.158)
    brick((0,0,0),(4.095,.358,1.064),milk,.152)
    brick((0,0,0),(3.945,.39,.933),jam,.151)
    for s in [-1,1]:
        for j in [-1,1]:
            bead((s*1.856,.18*j,0),.045,straw)
    save_piece('Board')
def preview_ground():
    for i in range(0,len(plan['triangles']),3):
        tri=[xy[k] for k in plan['triangles'][i:i+3]]
        x,z=-(sum(tri,Vec((0,0,0)))/3).xy
        flat(tri[::-1], 'FFAFBB')
    base=mesh.obj('双环街区 · 地面预览')
    base['twin42']=True
    for i,p in enumerate(plan['pickup']):
        name='Locker' if i<2 else 'Saucer' if i<6 else 'Tea' if i==6 else 'Toast'
        part=bpy.data.objects['Twin42'+name]
        copy=part.copy()
        copy.name='补给 '+str(i+1)
        scene.collection.objects.link(copy);copy.location=(-p['x'],-p['y'],0)
        if i>=2:
            snack=bpy.data.objects['Twin42'+('Slice' if i<6 else 'Cup' if i==6 else 'Cap')]
            piece=snack.copy();scene.collection.objects.link(piece)
            piece.location=copy.location+Z*(.665 if i<6 else 1.13)
    for name in ['Locker','Saucer','Tea','Toast','Slice','Cup','Cap','Board']:
        t=bpy.data.objects['Twin42'+name]
        t.hide_set(True);t.hide_render=True
    preview_street()
    # 区域环
    for j in (-1,1):
        ring((-37,-34*j,.035),7,.098,'FFF6A2',n=72)
    o=mesh.obj("两座任务台")
    o['twin42']=True
    # 导出后的编辑场景中令 X 向右、Y 为北，正视图与规划图一致。
    flip=turn(0,0,180)
    for obj in list(scene.objects):
        obj.location=flip@obj.location
        obj.rotation_euler=(flip @ obj.rotation_euler.to_matrix() @ turn(0,0,90 if obj.name in ['补给 1','补给 2'] else 0)).to_euler()
    scene.world=bpy.data.worlds.get('TwinSky') or bpy.data.worlds.new('TwinSky')
    scene.world.color=(.58,.47,.72)
    scene.world.use_nodes=True
    bg=next(n for n in scene.world.node_tree.nodes if n.type=='BACKGROUND')
    bg.inputs[0].default_value=(.88,.78,1.,1.)
    bg.inputs[1].default_value=.72
    for n,rot,power,tint in [('果酱阳光',(28,-24,-45),2.45,(1,.84,.70)),('冷色补光',(-33,14,34),1.34,(.77,.87,1.0))]:
        data=bpy.data.lights.get(n) or bpy.data.lights.new(n,'SUN')
        data.energy=power; data.color=tint; data.angle=.26;data.use_shadow=power>2
        lampObj=bpy.data.objects.new(n,data);lampObj['twin42']=True
        scene.collection.objects.link(lampObj);lampObj.rotation_euler=turn(*rot).to_euler();lampObj.location=(4,7,42)
    def camera(name,pos,look,width=0):
        cam=bpy.data.cameras.get(name) or bpy.data.cameras.new(name)
        obj=bpy.data.objects.new(name,cam);obj['twin42']=True
        scene.collection.objects.link(obj);obj.location=pos
        obj.rotation_euler=(Vec(look)-Vec(pos)).to_track_quat('-Z','Y').to_euler()
        if width:cam.type='ORTHO';cam.ortho_scale=width
        else:cam.lens=23
        cam.clip_end=480
        return obj
    scene.camera=camera('全景鸟瞰',(0,-46,174),(0,0,0),171)
    camera('西站 · 夹心桥',(-66.8,0,1.89),(-49,0,4.24))
    camera('汽水港',(-11,39,2),(5,44,4))
    camera('奶茶游船',(29,45,2.88),(35,54,2.18))
    camera('可可生产线',(35,-40,2.16),(39,-49,3.12))
    camera('工厂',(-11,-31,2),(1,-32,3.9))
    camera('钟楼',(-18,4,2),(0,0,5))
    scene.render.resolution_x=1920;scene.render.resolution_y=1280
    scene.render.resolution_percentage=100
    for area in bpy.context.screen.areas if bpy.context.screen else []:
        if area.type=='VIEW_3D':
            space=area.spaces.active
            space.region_3d.view_rotation=turn(24,0,0).to_quaternion()
            space.region_3d.view_location=(0,0,2)
            space.region_3d.view_distance=141
            space.clip_end=650
            space.shading.color_type='VERTEX'
            space.overlay.show_overlays=False
# 附属模块运行在同一批网格和调色盘中。
street_file=root/'Tools/twin42_sweets.py'
exec(compile(street_file.read_bytes(),str(street_file),'exec'))
def build():
    for j,p in enumerate(rings):
        shell(j,p)
    extras();streetscape();parts();market_addons();preview_ground()
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.wm.save_as_mainfile(filepath=str(studio/'双环街区.blend'),compress=True)
    print('Twin42 objects',len(groups),sum(len(o.data.vertices) for o in groups),len(scene.objects))
if __name__=='__main__':build()
