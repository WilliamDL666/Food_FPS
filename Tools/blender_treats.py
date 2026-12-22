"""V38 甜点柜。空场景和 Blender 5.3。可用 MCP 运行或 -b --factory-startup -P Tools/blender_treats.py。"""
import sys,bpy,math
from pathlib import Path
if bpy.data.filepath or any(o.name not in {'Camera','Cube','Light'} for o in bpy.context.scene.objects):
    raise RuntimeError('请使用干净的空场景')
sys.path.insert(0,str(Path(__file__).parent))
argv=sys.argv
sys.argv=sys.argv[:1]+['--','library']
from blender_berry_market import *
sys.argv=argv
scene=bpy.context.scene
scene.name='V38 珍珠摇滚'
for ob in list(scene.objects):
    if ob.name=='Cube':bpy.data.objects.remove(ob,do_unlink=True)
output=TOON/'Playset'
output.mkdir(parents=True,exist_ok=True)
outs=[]
# 单件局部坐标便于独立动起来。导出后再组合成工作台上的完整样品。
def emit(key,loc=(0,0,0)):
    ob=mesh.obj(key)
    ob.data.materials.clear()
    for old in bpy.context.selected_objects:old.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    opt=bpy.ops.export_scene.gltf.get_rna_type().properties
    def enum(prop,value):return next(i.identifier for i in opt[prop].enum_items if i.identifier==value)
    bpy.ops.export_scene.gltf(filepath=str(output/(key+'.glb')),use_selection=True,
        export_vertex_color=enum('export_vertex_color','ACTIVE'),export_materials=enum('export_materials','NONE'),export_animations=False)
    ob.data.materials.append(satin)
    ob.location=loc
    outs.append((key,len(ob.data.vertices)))
    return ob
cream='FFF2D4';snow='FFFBF4';blush='FF8095';berry='F32860';straw='FF517C'
mint='46DEC0';aqua='0FB5B3';lemon='FFD343';amber='FB923D';cake='FFBA67';cocoa='632844'
lav='B38AFA';violet='7643C7';lime='91DF46';grass='25B86D';tea='FFB473';toffee='CB623C';wine='9D2152'
forward=turn(90);side=turn(0,90);rear=turn(-90);faceSide=turn(0,0,127)
def drop(p,r,c,rot=I,n=12):ball(p,r,c,rot,n=n)
def candyStar(p,r,col,rot=I):
    outline=[]
    tips=[V((math.sin(i*math.pi/5),0,math.cos(i*math.pi/5)))*(1.12 if i%2==0 else .606) for i in range(10)]
    for j,b in enumerate(tips):
        a=b.lerp(tips[j-1],.28); d=b.lerp(tips[(j+1)%10],.28)
        for t in (0,.3333,.6667):outline.append(a*(1-t)**2+b*(2*t*(1-t))+d*t*t)
    mesh.surface([[V(p)+rot@(v*k+Y*h)*r for v in outline] for k,h in [(0,.13),(.88,.13),(1,.012),(.985,-.14),(.82,-.23),(0,-.29)]],col)
def smile(c,R,d=faceSide,cheek=blush,blink=False):
    def at(x,y,z):return V(c)+d@V((x*R,y*R,z*R))
    for sideX in [-1,1]:
        drop(at(sideX*.54,.1,-.09),(.146*R,.067*R,.084*R),cheek,d)
        if blink and sideX==1:
            for z in (-.075,.075):bar(at(.265,-.007,.1),at(.405,.035,.10+z),.038*R,cocoa,10,True)
        else:
            drop(at(sideX*.343,.012,.104),(.081*R,.073*R,.119*R),cocoa,d,16)
            drop(at(sideX*.343-.025,-.053,.146),R*.033,snow,d,10)
    pts=[at(.159*math.sin(a),-.008,-.01-.137*math.cos(a)) for a in [(-.5+i/10)*2.52 for i in range(11)]]
    thread(pts,R*.033,cocoa,8)
def icingLine(p,r,t,c,rot=I,n=32):ring(p,r,t,c,rot,n=n)
def radial(r,angle,h=0):return V((r*math.cos(angle),r*math.sin(angle),h))
def fluted(y,h,r,accent,N=19):
    for k in range(N):
        a=TAU*k/N
        drop((r*math.cos(a),y+r*math.sin(a),h),(.0042,.0042,.0054),accent if k%2 else cream,n=9)
def bead(p,r,c):
    drop(p,r,c,n=16)
    drop(V(p)+V((.42,.58,.668))*r,(r*.19,r*.17,r*.12),snow,turn(-29,24),9)
def dots(p,r,seed=0):
    for j in range(14):
        a=j*TAU/14
        drop(V(p)+radial(r,a),(.004,.0017,.0017),[mint,berry,lemon,snow,lav][(seed+j)%5],turn(0,0,51*j),9)
def basic(code,idx,shade,edge,mid,end):
    # 蛋白糖边、金线、糖粒和搪瓷吊牌扣。两侧都有细节。
    for j in (-1,1):
        rim=turn(0,0,j*90)
        count=6 if end>.27 else 4
        for k in range(count):
            a=.041-(.057+end)*k/(count+.55)
            if a<-.151 or a>-.027:
                drop((j*.061,a,.074),(.006,.009,.0055),[shade,edge,cream,lemon][(k+idx)%4],turn(27*k,0),10)
        icingLine((j*.077,-.119,.029),.023,.0028,lemon,side,24)
        for k in range(8):
            a=k*TAU/8
            drop((j*.078,-.119+math.cos(a)*.024,.029+math.sin(a)*.024),.0022,snow,n=8)
        for k in range(3):
            x=j*.064
            box((x,.027+.012*k,.024),(.009,.006,.03-.004*k),edge if k==1 else cream,.003,turn(-24),1)
        # 珍珠花边，星星两侧留白
        if end>.215:
            for u in range(2):
                y=-end+.072+.024*u
                candyStar((j*.068,y,.048 if u==0 else .032),.010-u*.003,cream if u==0 else lemon,rim)
    for j in range(10):
        a=TAU*j/10
        drop((.041*math.cos(a),.101,.031+.041*math.sin(a)),.003,lemon if j%2 else cream,n=9)
    icingLine((0,.111,.031),.031,.0035,shade,rear,28)
    for a in (-.018,-.008):
        icingLine((0,-end+.07+a,.048),.068,.0026,edge,forward)
    # 吊牌挂在草莓色小扣上
    for s in (-1,1):
        icingLine((s*.059,.042,-.009),.011,.0037,lemon,side,22)
    # 顶部烘焙细节。留白处嵌糖珠和波浪形糖霜，预留公仔的空间。
    if idx!=4:
        for u in (-1,1):
            start=.045
            finish=-end+.095
            pts=[(u*(.039+.003*math.cos(i*.98)),start+(finish-start)*i/32,.098) for i in range(33)]
            thread(pts,.0036,cream if (idx%2) else blush,8)
            for i in range(11):
                h=V(pts[i*3])+V((u*.009,0,.0003))
                drop(h,(.003,.006,.003),[edge,shade,lemon,cream][(i+idx)%4],turn(0,0,42*math.cos(i*3)),9)
        if idx not in [0,5,6]:
            disk((0,.015,.101),.031,.006,edge,edge=.002,n=28)
            icingLine((0,.015,.105),.027,.0024,cream)
            candyStar((0,.015,.106),.02,lemon,turn(-90))
    # 公仔底托
    p=(0,-mid,.1)
    if code!='DMR3':
        r=[.069,.067,.073,.091,0,.093,.065][idx]
        disk(p,r,.014,shade,edge=.006,n=36)
        icingLine((0,-mid,.106),r*.94,.004,edge)
        fluted(-mid,.101,r*.96,edge,24)
def pendant(idx,key,base,edge):
    icingLine((0,0,-.003),.009,.0027,amber,forward,18)
    icingLine((0,0,-.016),.008,.0023,lemon,side,18)
    center=(0,0,-.043)
    if idx in [0,1,4,6]:
        candyStar(center,.029,edge)
        candyStar((0,-.006,-.043),.022,lemon)
        smile((0,-.012,-.042),.016,I,berry,idx==1)
    else:
        disk(center,.024,.012,edge,forward,.005,24)
        disk((0,-.006,-.043),.019,.006,base,forward,.003,24)
        for n in range(8):drop((.02*math.cos(n*TAU/8),-.005,-.043+.02*math.sin(n*TAU/8)),.0027,cream,n=9)
        smile((0,-.009,-.043),.021,I,blush,True)
    # 正反两面可看，背面用小爱心色点
    for j in (-1,1):drop((j*.004,.007,-.043),(.005,.003,.008),straw,turn(0,32*j),12)
    return emit('Tag_'+key,(.063,.042,-.017))
def creamy_top():
    # 滚花冰淇淋和一颗樱桃
    pts=[]
    for i in range(114):
        t=i/113
        a=t*TAU*3.36+.85
        pt=radial(.046*(1-t)**.7,a,.017+t*.07+max(0,t-.84)**2*.66)
        pts.append(pt)
    grid=[]
    for j,p in enumerate(pts):
        t=j/113;rad=(.021+.004*math.cos(t*TAU))*(1-min(1,max(0,(t-.83)*5.88)))**.54
        tang=(pts[min(113,j+1)]-pts[max(0,j-1)]).normalized();nx=tang.cross(Z).normalized(); ny=tang.cross(nx)
        grid.append([p+(nx*math.cos(a)+ny*math.sin(a))*rad*(1+.1*math.sin(6*a)) for a in [i*TAU/24 for i in range(24)]])
    mesh.surface(grid,cream)
    disk((0,0,.015),.061,.034,snow,edge=.014,n=32)
    dots((0,0,.031),.06,1)
    for j in range(13):
        a=j*2.23
        p=radial(.053-.002*j,a,.037+j*.0037)
        drop(p,(.005,.002,.0026),[mint,blush,lemon,lav][j%4],turn(20,14,j*60))
    bead((.019,.012,.083),.02,berry)
    thread([(.019,.012,.098),(.021,.012,.11),(.028,.008,.117)],.0022,grass)
    drop((.012,.009,.11),(.014,.006,.003),lime,turn(0,21,-14))
def boba():
    # 壶底、杯头的大小珍珠、甜甜圈杯盖、小熊耳、后侧果冻反光片
    disk((0,0,.003),.053,.011,cream,edge=.004,n=44)
    icingLine((0,0,.004),.051,.0025,amber)
    for z,r,t,c in [(.102,.059,.003,cream),(.107,.061,.006,straw),(.113,.067,.0066,cream),(.122,.06,.0045,blush)]:
        icingLine((0,0,z),r,t,c,n=48)
    lathe((0,0,.119),[(.0,-.01),(.064,-.01),(.066,-.003),(.064,.003),(.058,.011),(.046,.017),(.02,.02),(0,.02)],straw,n=48)
    for j in range(20):
        a=TAU*j/20
        drop(radial(.062,a,.122),(.004,.004,.003),snow if j%2 else blush,n=9)
    for s in (-1,1):
        v=faceSide@V((s*.041,.004,.136))
        drop(v,(.021,.014,.018),straw,faceSide,n=20)
        drop(v+faceSide@V((0,-.011,.003)),(.013,.004,.01),cream,faceSide,16)
    d=faceSide@V((0,-.058,.081))
    smile(d,.053)
    for n in range(4):
        a=TAU*(.015+.061*n)
        drop(radial(.06,a,.061+.006*math.sin(n*2)),.0028,snow,n=9)
    # 小封签
    candyStar((.048,.039,.117),.014,lemon,faceSide)
    # 奶盖下的透明摇杯。杯底留出完整的珍珠视窗。
    lathe((0,0,0),[(0,.069),(.045,.069),(.054,.079),(.056,.096),(.051,.103),(0,.103)],'FFCC8C',n=40)
    for j in range(13):
        a=j*TAU/13
        drop(radial(.048,a,.077),(.01,.01,.018+.004*math.cos(3*j)),cream,n=12)
def note(col,duet):
    # 糖果八分音符，厚度和白色小高光从斜侧也能看得见。
    for j in ([-1,1] if duet else [0]):
        x=j*.015;h=j*.004
        drop((x,0,-.014+h),(.013,.007,.009),col,turn(0,-28,0),16)
        drop((x-.004,-.0065,-.01+h),(.003,.0018,.002),cream,n=10)
        bar((x+.008,0,h-.014),(x+.008,0,h+.019),.0038,col,12,True)
    if duet:
        box((.008,0,.018),(.036,.008,.011),col,.003,turn(0,-14))
    else:
        thread([(.009,0,.019),(.013,0,.014),(.02,0,.012),(.023,0,.006),(.023,0,.004)],.0043,col,10)
    candyStar((-.014,0,.01),.0068,lemon)
def straw_part():
    c=[(0,0,0),(0,0,.014),(.002,-.001,.024),(.006,-.004,.032),(.013,-.009,.039),(.02,-.014,.043),(.033,-.024,.046),(.046,-.034,.049)]
    for i in range(len(c)-1):
        p=V(c[i]);q=V(c[i+1])
        bar(p,q,.0118,blush if i%2==0 else cream,24)
        if i<5:drop(q,.01193,blush if i%2==0 else cream,n=18)
    up=(V(c[-1])-V(c[-2])).normalized()
    rot=Z.rotation_difference(up).to_matrix()
    disk(V(c[-1])+up*.0006,.008,.001,wine,rot,.0004,24)
    icingLine(c[-1],.0095,.0023,straw,rot,32)
    disk((0,0,.001),.018,.008,lemon,edge=.003,n=30)

def roll():
    # 回转寿司。饭粒、三文鱼纹、玉子烧、海苔和鱼籽
    for i in range(6):
        a=i*TAU/6
        R=turn(0,0,60*i)
        def at(x,y,z):return R@V((x,y+.065,z))
        box(at(0,0,.019),(.054,.045,.026),snow,.011,R,2)
        for n in range(4):drop(at((n-1.5)*.011,.02,.018),(.005,.004,.007),cream,R,n=9)
        typ=i%3
        if typ==2:
            disk(at(0,0,.033),.025,.027,'315965',R,.004,20,.84)
            for j in range(9):
                drop(at(.015*math.cos(j*.785),.011*math.sin(j*.785),.046),.0064,'FF6D2B',n=10)
            drop(at(0,0,.048),.008,amber,n=10)
        else:
            box(at(0,0,.037),(.059,.05,.016),lemon if typ else 'FF795A',.007,R,2)
            if typ:
                box(at(0,0,.028),(.014,.052,.039),'34495D',.004,R,2)
            else:
                for n in (-1,0,1):box(at(n*.014,0,.044),(.004,.041,.004),cream,.0015,R@turn(0,0,21),1)
    drop((0,0,.026),(.024,.024,.025),lime,n=16)
    drop((0,0,.049),(.012,.012,.012),grass,n=14)
    smile(faceSide@V((0,-.024,.029)),.024)
def basket():
    disk((0,0,.018),.093,.04,cake,edge=.008,n=42)
    disk((0,0,.04),.084,.009,'DE7E33',edge=.004,n=42)
    for h in (.004,.032):icingLine((0,0,h),.092,.004,amber,n=42)
    for i in range(12):
        a=i*TAU/12
        box(radial(.093,a,.019),(.007,.012,.021),cream,.003,turn(0,0,i*30),1)
    for i in range(4):
        a=TAU*i/4
        p=radial(.05,a,.044)
        drop(p+Z*.008,(.038,.038,.027),cream,n=20)
        for j in range(8):
            u=j*TAU/8
            drop(p+radial(.013,u,.031),(.016,.009,.013),snow,turn(0,23,j*45),n=10)
        drop(p+Z*.044,.01,blush if i==2 else cake,n=10)
        if i<2:smile(p+faceSide@V((0,-.036,.011)),.03,faceSide,blush,i==0)
def tomato():
    drop((0,0,.033),(.061,.066,.047),berry,n=32)
    for i in range(8):
        a=TAU*i/8
        drop(radial(.025,a,.061),(.022,.017,.016),'FF4348',turn(0,0,45*i),14)
        drop(radial(.026,a,.076),(.029,.011,.005),lime if i%2 else grass,turn(0,16,45*i),12)
    drop((0,0,.08),.014,grass,n=12)
    for k,z in enumerate([.086,.091,.106]):
        disk((0,0,z),.022 if k==0 else .019 if k==1 else .015,.009 if k!=2 else .029,cream if k==0 else amber if k==1 else lemon,edge=.003,n=24)
    drop((.017,.039,.065),(.013,.006,.004),snow,turn(-40,7,-36),14)
    smile(faceSide@V((0,-.061,.033)),.05,faceSide,blush,True)
    icingLine((0,0,.005),.04,.004,lemon)
def pop_bucket():
    lathe((0,0,0),[(.0,0),(.052,0),(.065,.052),(.06,.055),(.056,.045),(0,.043)],berry,n=40)
    for i in range(18):
        a=i*TAU/18
        drop(radial(.056,a,.029),(.011,.012,.031),cream if i%2 else straw,turn(0,14,i*20))
    icingLine((0,0,.051),.065,.005,lemon,n=42)
    d=faceSide@V((0,-.068,.03))
    disk(d,.021,.008,lemon,faceSide@forward,.003)
    candyStar(d+faceSide@V((0,-.005,0)),.017,cream,faceSide)
    for i in range(22):
        a=2.4*i;r=.054*math.sqrt((i+.1)/22)
        p=radial(r,a,.082-r*.38)
        for j in range(3):
            drop(p+radial(.009,a+TAU*j/3,.004*j),(.013,.012,.012),[cake,lemon,cream,snow][(i+j)%4],n=9)
def ears():
    icingLine((0,0,.033),.056,.007,cream)
    for j in (-1,1):
        drop((j*.035,0,.038),(.023,.016,.028),blush,turn(0,29*j,0),16)
        drop((j*.035,.012,.039),(.012,.005,.021),cream,turn(0,29*j,0),14)
    candyStar((0,.024,.053),.022,lemon,turn(0,0,180))
def build():
    recipes=[
        ('P9',berry,lemon,.055,.247,tomato),
        ('SMG7',aqua,blush,.108,.338,boba),
        ('AR9',straw,lemon,.102,.372,pop_bucket),
        ('LMG2',violet,mint,.172,.391,roll),
        ('DMR3',berry,lemon,.014,.625,ears),
        ('FS12',toffee,cream,.046,.342,basket),
        ('BR5',lav,berry,.068,.265,creamy_top)]
    for i,(code,shade,edge,mid,end,fn) in enumerate(recipes):
        group=bpy.data.objects.new(code,None)
        scene.collection.objects.link(group)
        group.location=(.65*((i%4)-1.5),.94*(i//4),0)
        def attach(k,loc=(0,0,0)):
            obj=emit(k,loc)
            obj.parent=group
            return obj
        basic(code,i,shade,edge,mid,end)
        if code=='DMR3':
            for u in range(5):
                icingLine((0,-.5+u*.089,.106),.046,.004,cream if u%2 else lemon,turn(90,0,0),n=24)
                drop((.036,-.5+u*.089,.13),(.006,.009,.008),snow,n=9)
        if code=='BR5':
            for j in range(28):
                a=TAU*j/28
                drop(V((0,-mid,.123))+radial(.056,a),(.006,.007,.024),lav if j%2 else violet,turn(0,8,j*360/28),10)
            icingLine((0,-mid,.142),.058,.005,blush)
        attach('Pin_'+code)
        z=.103 if i not in (4,6) else .154 if i==4 else .14
        fn()
        attach('Pet_'+code,(0,-mid,z))
        tag=pendant(i,code,shade,edge)
        tag.rotation_euler.z=deg(103);tag.parent=group
        if i==1:
            note(mint,True)
            attach('MintNote',(.132,-mid,z+.134))
            note(straw,False)
            attach('PinkNote',(-.124,-mid,z+.118))
            straw_part()
            attach('SipStraw',(0,-mid,z+.139))
            lathe((0,0,0),[(.052,.003),(.0525,.008),(.0615,.101),(.0615,.108)],'FFCE9D',n=56)
            glass=attach('SipWindow',(0,-mid,z))
            gm=material('茶色透明糖衣',0)
            bs=next(n for n in gm.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
            bs.inputs['Alpha'].default_value=.23
            glass.data.materials[0]=gm
            bead((0,0,0),.0105,'512234')
            drop((.0075,.0014,.0066),(.0016,.0014,.0012),'AD596C',n=9)
            beadob=attach('SipPearl',(.037,-mid,z+.016))
            for k in range(1,14):
                clone=beadob.copy();group.users_collection[0].objects.link(clone)
                clone.location=V((0,-mid,z))+radial(.038,(k%9)*TAU/9+(k//9)*.31,.016+.022*(k//9))
        if i==2:
            for j in range(4):drop(radial(.008,j*TAU/4,j*.002),(.012,.013,.014),[cake,lemon,cream,snow][j],n=14)
            attach('PopFlake',(0,-mid,z+.096))
        if i==5:
            disk((0,0,0),.094,.018,cake,edge=.007,n=40)
            icingLine((0,0,.007),.088,.005,amber,n=38)
            icingLine((0,0,.01),.079,.003,cream,n=36)
            for j in range(-6,7):
                span=math.sqrt(.075**2-(j*.011)**2)
                for a in (-1,1):box((j*.011 if a<0 else 0,0 if a<0 else j*.011,.009 if a<0 else .012),
                    (.008,span*2,.005) if a<0 else (span*2,.008,.005),cream if a<0 else cake,.002,detail=1)
            drop((0,0,.021),(.028,.018,.013),amber,n=20)
            candyStar((0,0,.033),.016,straw,turn(-90))
            attach('SteamCap',(0,-mid,z+.095))
        if i in (0,4,5,6):
            if i==0:
                candyStar((0,0,0),.012,lemon)
                attach('SugarSpark',(0,-mid,z+.138))
            if i==5:
                for a in (-1,1):drop((a*.006,0,0),(.009,.009,.009),snow,n=10)
                drop((0,0,.007),(.011,.011,.009),snow,n=12)
                attach('SteamCloudlet',(0,-mid,z+.153))
    print('V38 PETS',len(outs),sum(i[1] for i in outs),flush=True)
if __name__=='__main__':build()

