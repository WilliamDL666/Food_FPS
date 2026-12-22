# Blender 5.x，无界面执行。基于本项目已有的顶点色造型库，产出可编辑模型库和运行时 GLB。
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import blender_berry_market as kit
from blender_berry_market import *
OUT = TOON/'Playset'
OUT.mkdir(exist_ok=True)
bpy.context.preferences.filepaths.save_version=0
objects=[]
def save(name):
    ob=mesh.obj(name)
    ob.data.materials.clear()
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    bpy.ops.export_scene.gltf(filepath=str(OUT/(name+'.glb')),use_selection=True,
        export_format='GLB',export_vertex_color='ACTIVE',export_materials='NONE',export_animations=False)
    ob.data.materials.append(satin)
    objects.append(ob)
    print('PLAYSET',name,len(ob.data.vertices),flush=True)

# +Z 向上，-Y 为店铺正面。形状以小尺寸及中距离识别为先。
van='FFF0CB'
icing='FFFAED'
coral='FF567D'
berry='EC2357'
peach='FF9696'
candy='FFADC6'
pool='43DFBE'
aqua='21BDCB'
honey='FFA341'
wafer='FFC059'
choc='733850'
iris='A277EC'
grape='603E99'
lime='ABE64E'
front=turn(90)
back=turn(-90)
side=turn(0,90)

def button(p,r,col,rot=front):
    p=V(p)
    disk(p,r,.37*r,col,rot,.16*r,24)
    for a in (0,90):
        box(p+rot@Z*(.17*r),(r*.99,r*.24,r*.12),choc if col==wafer else berry,.053*r,rot@turn(0,0,a),1)

def badge(p,r,c=gold,rot=I):
    # 五角星搪胶件，前后圆边
    pts=[]
    for i in range(10):
        a=i*pi/5
        d=1.12 if i%2==0 else .61
        pts.append(V((sin(a)*d,0,cos(a)*d)))
    loop=[]
    for i,b in enumerate(pts):
        u=b.lerp(pts[i-1],.26)
        v=b.lerp(pts[(i+1)%10],.26)
        for t in (0,.25,.5,.75):
            loop.append(u*(1-t)**2+b*(2*t*(1-t))+v*t*t)
    mesh.surface([[V(p)+rot@(q*k+Y*y)*r for q in loop] for k,y in [(0,.16),(.86,.16),(.96,.12),(1,0),(.97,-.15),(.9,-.21),(.71,-.25),(0,-.27)]],c)
def face(p,r,rot=I):
    p=V(p)
    def at(x,y,z):return p+rot@V((x,y,z))*r
    for j in (-1,1):
        ball(at(j*.35,0,.06),(.085*r,.07*r,.129*r),ink,rot,14)
        ball(at(j*.35-.022,-.064,.103),r*.026,white,n=8)
        ball(at(j*.55,.05,-.105),(.118*r,.054*r,.058*r),coral,rot,10)
    thread([at(.14*sin(i*.4),-.06,-.018-.104*cos(i*.4)) for i in range(-3,4)],r*.034,ink,8)
def milk(p,r,token=False):
    p=V(p)
    lathe(p,[(0,0),(.67*r,0),(.76*r,.06*r),(.77*r,.15*r),(.95*r,1.37*r),(.92*r,1.48*r),(0,1.48*r)],'F6A963',n=32)
    disk(p+Z*1.46*r,1.045*r,.27*r,van,edge=.104*r,n=32)
    ball(p+Z*(1.57*r),(.905*r,.905*r,.394*r),candy,n=24)
    bar(p+Z*1.68*r,p+V((.36,0,2.42))*r,.145*r,coral,16,True)
    for i in range(3,6,2):bar(p+V((.05*i,0,1.68+.105*i))*r,p+V((.05*i+.048,0,1.78+.105*i))*r,.15*r,white)
    for i in range(11):
        a=TAU*i/11
        ball(p+V((cos(a)*.771,sin(a)*.771,.26+.1*sin(5*i)))*r,.141*r,choc,n=12)
    for k in range(4):
        rot=turn(0,0,90*k)
        face(p+rot@V((0,-.881,.92))*r,r*.792,rot)
def cake(p,r,c=coral):
    p=V(p)
    for z,h,k,col in [(.15,.3,1,wafer),(.36,.14,1,van),(.53,.2,1,c),(.77,.28,1,wafer),(.96,.19,1.04,white)]:
        disk(p+Z*z*r,k*r,h*r,col,edge=.075*r,n=24)
    berries(p+Z*1.31*r,r*.32)
def macarons(p,r):
    for i,c in enumerate([coral,pool,gold]):
        for z,h,k,col in [(.165,.33,1,c),(.39,.17,.968,van),(.635,.33,1,c)]:
            disk(V(p)+Z*(r*(z+.8*i)),k*r,h*r,col,edge=.158*r,n=28)

def kiosk(i):
    c=[pool,coral,iris][i]
    band=[aqua,berry,grape][i]
    box((0,0,.55),(3.61,1.62,1.10),c,.17)
    box((0,0,.16),(3.64,1.65,.25),band,.11)
    box((0,0,1.065),(3.79,1.78,.173),van,.081)
    for s in (-1,1):
        for x in (-1.62,1.62):
            disk((x,s*.648,1.90),.065,1.58,wafer,n=12)
            disk((x,s*.648,1.22),.10,.16,band,n=12)
        for x in [-1.285,-.82,.82,1.285]:
            box((x,s*.795,.568),(.234,.085,.697),van,.038)
        disk((0,s*.805,.605),.424,.104,band,front,.048)
        disk((0,s*.865,.605),.369,.077,icing,front,.032)
        badge((0,s*.922,.60),.293,gold,turn(0,0,180 if s==1 else 0))
    for k in range(9):
        x=(k-4)*.438
        co=van if k%2 else c
        for s in (-1,1):
            box((x,s*.526,2.761),(.453,1.217,.169),co,.077,turn(-17*s))
            ball((x,s*1.05,2.52),(.226,.129,.247),co,n=16)
    box((0,0,2.557),(3.855,2.04,.096),band,.04)
    for x in [-1.22,-.615,0,.615,1.22]:
        ball((x,0,2.422),.099,van,n=12)
    for j,x in enumerate([-.955,0,.955]):
        p=(x,0,1.149)
        if i==0:milk(p,.294)
        elif i==1:cake(p,.349,[rose,pool,iris][j])
        elif j==1:macarons(p,.285)
        else:burger(p,.357)
    save(['TeaCart','CakeCart','BunCart'][i])
for i in range(3):kiosk(i)
# 独立可拆拼装桥，长轴 Y，长 20/3 对应主街一段。
def bridge():
    L=20/3
    box((0,0,-.174),(2.46,L,.366),wafer,.081)
    for s in [-1,1]:
        x=1.147*s
        box((x,0,-.178),(.269,L,.154),icing,.075)
        box((x,0,.297),(.162,L,.702),wafer,.071)
        box((x,0,-.042),(.223,L,.282),honey,.081)
        box((x,0,.618),(.251,L,.287),wafer,.09)
        for strand in range(3):
            phase=strand*TAU/3
            thread([(x+s*(.099+.072*cos(k*TAU/16+phase)),(k/96-.5)*L,
                    .273+.081*sin(k*TAU/16+phase)) for k in range(97)],.112,van,10)
        for j in range(4):
            y=(j-1.5)*L/4
            for d in [-.53,0,.53]:
                ball((x+s*.123,y+d,.625),(.035,.063,.062),honey,n=10)
            pts=[(x,y-.664,.742)]
            for i in range(2):
                for k in range(9):
                    a=pi-(i+k/8)*pi/2
                    pts.append((x,y+.389*(2*i-1)+.275*cos(a),1.081+.275*sin(a)))
            pts.append((x,y+.664,.742))
            thread(pts,.114,pool,14)
        for y in (-2.6,2.6):
            button((s*1.373,y,.323),.357,coral,turn(0,90*s))
        disk((s*1.414,0,.341),.617,.135,van,side,.062,32)
        badge((s*1.511,0,.344),.511,gold,turn(0,0,s*90))
    for j in range(9):
        box((0,(j-4)*L/9,.002),(2.162,.051,.018),honey,.008,detail=1)
    save('WaferLink')
bridge()


# 建筑模块，宽 10、深 3，正面圆柱街角，窗台和雨棚是实物而非贴图。
def shop(i):
    c=[coral,pool,iris][i]
    deep=[berry,aqua,grape][i]
    box((0,1.81,3.25),(10,3.78,6.5),c,.76)
    for h,col,s in [(.31,deep,.58),(.81,candy if i!=1 else van,.36),(5.54,deep,.4),(5.87,van,.47)]:
        box((0,1.775,h),(10.1,4.04,s),col,.19)
    for x in (-3.27,0,3.27):
        box((x,-.105,3.6),(2.21,.37,2.69),deep,.18)
        box((x,-.19,3.62),(2.07,.41,2.58),van,.2)
        box((x,-.32,3.64),(1.71,.308,2.16),'FFB354',.148)
        box((x,-.504,3.67),(.104,.126,2.221),wafer,.05,detail=1)
        box((x,-.464,2.41),(2.551,.81,.375),deep,.173)
        for j in range(5):
            ball((x+(j-2)*.431,-.653,2.696),(.306,.298,.281+.217*(j%2)),[pool,gold,candy,leaf,green][(j+i)%5],n=12)
    for j in range(9):
        x=(j-4)*1.085
        col=van if j%2 else c
        box((x,-.514,1.718),(1.108,1.236,.33),col,.158,turn(14))
        ball((x,-1.079,1.542),(.551,.226,.422),col,n=14)
    disk((0,-1.29,1.74),.857,.276,deep,front,.121,32)
    disk((0,-1.442,1.74),.72,.145,icing,front,.069,32)
    if i==0:
        cake((0,-1.587,1.397),.421)
        for j in range(10):
            ball(((j-4.5)*.972,-.154,6.046),(.60,.42,.49+.244*sin(j*2.9)),van,n=14)
        berries((0,1.197,7.91),1.963)
        for j in (-1,1):
            ball((j*3.292,.868,6.544),(.974,.834,.93),icing,n=18)
            ball((j*3.292,.868,7.131),.512,coral,n=18)
    elif i==1:
        milk((0,-1.575,1.299),.377)
        for j in range(7):ball(((j-3)*1.335,-.153,.89+.18*sin(j*2.66)),.326,choc,n=14)
        disk((0,2.412,6.302),4.994,.92,van,edge=.436,n=48,oval=.549)
        ball((0,2.412,6.643),(4.568,2.373,1.227),candy,n=28)
        for j in range(9):
            bar((0+.206*j,1.551,7.27+.525*j),(.206*(j+1),1.551,7.27+.525*(j+1)),.492,icing if j%2 else coral,24)
        disk((1.854,1.551,11.995),.334,.046,berry,turn(0,21))
    else:
        badge((0,-1.591,1.74),.542)
        donut((0,1.456,7.48),2.76,turn(69))
        for j in (-1,1):macarons((j*3.67,1.05,6.222),.876)
    save(['Shortcake','BobaHouse','DonutLoft'][i])
for i in range(3):shop(i)

def cake_island():
    for h,t,c in [(.48,.96,wafer),(.89,.286,coral),(1.36,.69,wafer),(1.69,.235,icing),(2.111,.79,wafer),(2.51,.242,van)]:
        box((0,0,h),(8.144,11.133,t),c,.196)
    for s in [-1,1]:
        for j in range(13):
            ball((s*3.995,(j-6)*.817,2.39),(.218,.536,.244+.152*sin(2.46*j)),van,n=12)
        for j in range(9):
            ball(((j-4)*.861,s*5.51,2.38),(.492,.188,.31+.153*sin(j*3.412)),van,n=12)
        for j in range(6):
            ball(((j-2.5)*1.147,s*5.555,1.44),(.168,.104,.073),coral,turn(0,j*80),n=10)
    save('LayerCake')
cake_island()
macarons((0,0,0),1)
save('Stack')
# 饭团技能的饼干外壳，保留中心海苔饭团徽记。
box((0,0,.699),(2.39,.65,1.398),coral,.216)
for s in (-1,1):
    box((0,s*.231,.699),(2.38,.227,1.396),van,.099)
    box((0,s*.303,.699),(2.351,.196,1.372),wafer,.09)
    for j in range(6):
        for k in range(3):
            box(((j-2.5)*.362,s*.387,.699+(k-1)*.391),(.271,.068,.287),honey,.032,detail=1)
    disk((0,s*.429,.712),.464,.092,gold,front,.042)
    for j in range(6):
        box((0,s*.489,.477+.081*j),(.713-.09*j,.096,.167),white,.043)
    box((0,s*.54,.495),(.211,.057,.247),ink,.026)
    for j in [-1,1]:ball((j*.135,s*.537,.731),(.034,.027,.049),choc,n=10)
save('Waffle')
for i in range(11):
    a=TAU*i/11
    ball((cos(a)*.628,sin(a)*.533,.245+.172*(i%3)),(.481,.422,.442),[candy,iris,'FF88CB','E7A2FF'][i%4],n=16)
ball((.04,0,.677),(.693,.683,.71),'FFAFE0',n=18)
save('Floss')
for i in range(4):
    x=i-1.5
    ball((x*.821,0,0.112+.281*sin(i*2)),(.834,.641,.574+.345*sin(i*1.165)), 'FFEAF7',n=14)
save('Puff')
# 拼合的街灯与街角路缘
thread([(i*.5,0,-.855+.855*(i/20)**2) for i in range(-20,21)],.032,choc,8)
for j in range(-8,9):
    x=j*1.133
    z=-.855+.855*(x/10)**2
    disk((x,0,z-.077),.089,.168,berry,n=10)
    ball((x,0,z-.273),.196,'FFF695',n=12)
save('Garland')
for j in range(10):
    box(((j-4.5)*1.002,0,.116),(.998,.291,.23),van if j%2 else coral,.089,detail=1)
save('Curb')
# 远景轮廓
for i in range(3):
    co=[candy,'C695EE','89E4D1'][i]
    disk((0,0,6.9),5,13.8,co,edge=2.154,n=24)
    disk((0,0,12.92),5.195,1.261,van,edge=.541,n=24)
    ball((0,0,13.28),(4.898,4.898,3.4),[coral,iris,pool][i],n=20)
    for j in range(7):
        a=j*TAU/7
        for z in (7,10):
            ball((4.889*sin(a),-4.889*cos(a),z),(.61,.392,.975),'FFDE90',turn(0,0,360*j/7),n=10)
    ball((0,0,16.584),1.061,[pool,gold,coral][i],n=12)
    save('Bonbon'+str(i))


# 七种掌心尺寸食物玩具。各件共用原游戏的动画坐标系，圆章、食材和糖果外壳可分别替换。
def shell(code,L,c,b,flavor):
    length=L+.03
    mid=L*.5-.071
    box((0,-mid,.036),(.124,length,.123),c,.053,detail=4)
    box((0,-mid,.056),(.128,length+.002,.044),b,.021,detail=3)
    box((0,-mid,.071),(.131,length-.009,.056),van,.026,detail=3)
    box((0,-mid,.072),(.136,length-.028,.017),icing,.008)
    for j in range(8):
        y=-mid+length*(j-3.5)/10
        for s in [-1,1]:
            ball((s*.051,y,.053),(.016,length*.06,.022+.009*sin(1.88*j)),van,n=12)
    for k in range(3):
        disk((0,-L+.077-.03*k,.048),[.071,.065,.058][k],[.036,.034,.048][k],[b,van,c][k],front,.014,32)
    disk((0,-L+.003,.048),.035,.013,flavor,front,.005,28)
    badge((0,-L-.004,.048),.021,gold)
    # 软胶底座和背面主题印章
    box((0,.015,-.048),(.077,.085,.132),b,.032,turn(12),3)
    box((0,.028,-.109),(.092,.086,.033),c,.016,turn(12))
    disk((0,.091,.031),.048,.025,b,back,.011,32)
    disk((0,.104,.031),.036,.012,van,back,.005)
    badge((0,.111,.031),.027,gold,turn(0,0,180))
    for s in [-1,1]:
        button((s*.064,.008,.027),.014,coral,turn(0,90*s))
        for j in range(3):
            box((s*.063,-L*.56-.023*j,.015),(.014,.011,.031),b,.005,turn(-24),1)
        badge((s*.067,-.071,.032),.024,gold,turn(0,0,s*90))
    save("Shell_"+code)
    # 斜侧的搪胶小圆章
    for s in (-1,1):
        rot=turn(0,0,90*s)
        disk((s*.069,-.119,.029),.026,.009,icing,side,.004)
        disk((s*.076,-.119,.029),.022,.01,flavor,side,.004)
        face((s*.081,-.119,.029),.022,rot)
    save('Charm_'+code)
    if code=='DMR3':
        # 蓝莓糖镜和柠檬软边
        disk((0,-.014,.123),.068,.147,gold,back,.022,40)
        for yy in [-.073,.056]:
            disk((0,yy,.123),.076,.024,wafer,back,.011,40)
        disk((0,.069,.123),.071,.009,van,back,.004,40)
        for j in range(10):
            a=j*TAU/10
            box((sin(a)*.058,.075,.123+cos(a)*.058),(.029,.008,.017),gold,.003,turn(0,36*j))
        ball((0,.074,.123),(.049,.018,.049),'9D5CCD',n=32)
        ball((.014,.09,.139),(.014,.002,.008),'FCDCFB',turn(0,-21),n=14)
        ball((.023,.089,.124),.004,icing,n=10)
        for s in [-1,1]:
            ball((s*.015,.022,.188),(.025,.015,.011),pool,turn(0,-33*s),n=16)
    elif code=='SMG7':
        milk((0,-.108,.091),.067)
    elif code=='AR9':
        for j in range(14):
            a=TAU*j/14
            ball((.061*cos(a),-.102+.061*sin(a),.101),(.016,.016,.046),coral if j%2==0 else van,n=12)
        for j in range(18):
            a=j*2.4
            rr=.058*sqrt((j+.5)/18)
            ball((rr*cos(a),-.102+rr*sin(a),.165-.031*j/18),(.022,.023,.02),[van,gold,icing][j%3],n=12)
    elif code=='P9':
        ball((0,-.055,.103),(.059,.077,.045),berry,n=26)
        for j in range(6):
            a=j*TAU/6
            ball((.024*sin(a),-.055+.024*cos(a),.143),(.012,.024,.007),green,turn(0,0,-60*j),n=12)
        bar((0,-.055,.141),(.004,-.055,.155),.006,leaf,10,True)
        face((0,.018,.111),.037,turn(0,0,180))
    elif code=='FS12':
        for z in [.086,.123]:disk((0,-.046,z),.095,.038,bun,edge=.01,n=32)
        for j in range(4):
            a=TAU*j/4
            x=.049*cos(a)
            y=-.046+.049*sin(a)
            ball((x,y,.155),(.039,.039,.029),van,n=18)
            for k in range(6):
                u=k*TAU/6
                ball((x+.009*sin(u),y+.009*cos(u),.177),(.006,.006,.009),icing,n=8)
    elif code=='LMG2':
        disk((0,-.172,.104),.107,.025,iris,edge=.012,n=32)
        for j in range(6):
            a=TAU*j/6
            x=.065*cos(a)
            y=-.172+.065*sin(a)
            box((x,y,.13),(.057,.047,.028),icing,.013,turn(0,0,60*j))
            box((x,y,.148),(.062,.049,.018),[coral,peach,honey][j%3],.008,turn(0,0,60*j))
        ball((0,-.172,.131),.021,lime,n=14)
    else:
        disk((0,-.068,.092),.068,.044,iris,edge=.015,n=22)
        for j in range(3):
            disk((0,-.068,.122+j*.026),.068-j*.015,.039,icing,edge=.019,n=26)
        for j in range(12):
            a=j*TAU/12
            ball((.051*cos(a),-.068+.051*sin(a),.147),(.008,.005,.005),palette[j%5],turn(0,0,j*111),n=10)
        ball((0,-.066,.194),.017,berry,n=16)
    save('Top_'+code)
for data in [('DMR3',.625,coral,pool,berry),('SMG7',.338,pool,coral,wafer),('P9',.247,berry,coral,peach),('AR9',.372,coral,gold,'FFB132'),('FS12',.342,wafer,coral,peach),('LMG2',.391,iris,pool,candy),('BR5',.265,pool,iris,candy)]:
    shell(*data)
ball((0,0,0),.047,'FB2043',n=24)
ball((.023,.026,.029),(.009,.007,.004),icing,turn(-29,20),n=12)
save('Haw')
box((0,0,-.032),(.084,.086,.122),pool,.026)
box((0,0,-.082),(.093,.099,.03),coral,.013)
for s in (-1,1):
    badge((s*.044,0,-.027),.022,gold,turn(0,0,90*s))
save('Pod')
disk((0,0,0),.055,.047,coral,edge=.017,n=28)
ring((0,0,0),.055,.005,gold)
save("Twist")
# 公仔手套固定在手掌动画定位点上，手臂随动作平移。
for sign in [-1,1]:
    ball((0,0,0),(.055,.062,.052),icing,n=24)
    ball((sign*.039,-.028,.024),(.026,.036,.027),van,turn(13),n=18)
    for k in range(3):
        ball((sign*.031,.018-.023*k,.024),(.022,.016,.026),icing,turn(0,-sign*23),n=14)
    d=V((-sign*.27,.87,-.51)).normalized()
    rt=Z.rotation_difference(d).to_matrix()
    disk(d*.066,.057,.043,'73C7FA',rt,.017,24)
    disk(d*.083,.056,.013,pool,rt,.005,24)
    disk(d*.343,.048,.513,'369EDC',rt,.021,24)
    save("PawL" if sign==1 else "PawR")

# 两端的圆角糖果门套和沿街甜品橱窗。
def showcase():
    box((0,.031,1.31),(3.32,.41,2.62),pool,.192)
    box((0,-.136,1.459),(3.029,.242,1.974),van,.112)
    box((0,-.221,1.451),(2.81,.144,1.771),'FFB573',.067)
    for k in range(-2,3):
        box((k*.687,-.293,2.673),(.704,.874,.199),icing if k%2 else coral,.095,turn(18))
        ball((k*.687,-.673,2.484),(.342,.163,.298),icing if k%2 else coral,n=14)
    box((0,-.316,.648),(3.14,.576,.252),van,.119)
    for k in range(-1,2):cake((k*.811,-.389,.77),.353,[coral,pool,iris][k+1])
    box((0,-.328,1.499),(2.86,.318,.093),icing,.044)
    for k in range(6):
        ball(((k-2.5)*.42,-.38,1.756),(.185,.111,.195),[coral,van,pool,gold,candy,lime][k],n=12)
    save("BakeWindow")
showcase()
for sign in [-1,1]:
    box((sign*1.279,0,1.283),(.192,.281,2.573),coral,.09)
    box((sign*1.279,0,.256),(.272,.36,.512),van,.11)
box((0,0,2.677),(2.81,.365,.318),van,.129)
for i in range(-4,5):
    ball((i*.299,-.176,2.678),.078,coral if i%2 else pool,n=12)
save("Arch")
# Blender 工程里的三组展架为浏览用途，GLB 在各自局部原点导出。
for i,ob in enumerate(objects):
    if i<17:
        ob.location=((i%4)*15,(i//4)*14,0)
    else:
        ob.scale=(16,)*3
        j=i-17
        ob.location=((j%6)*13,60+(j//6)*12,3)
for screen in bpy.data.screens:
    for a in screen.areas:
        if a.type=='VIEW_3D':
            v=a.spaces.active
            v.shading.color_type='VERTEX'
            v.overlay.show_floor=False
            v.overlay.show_axis_x=False
            v.overlay.show_axis_y=False
            v.region_3d.view_location=(30,46,2)
            v.region_3d.view_distance=105
            v.region_3d.view_rotation=Euler((.55,0,.065)).to_quaternion()
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(Path(args[0]).resolve()))
print('PLAYSET_OK',len(objects))

