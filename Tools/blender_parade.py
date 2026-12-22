"""V39 七味巡游。使用 Blender 5.3 空场景，沿用 V38 的装饰与局部坐标。"""
import sys, math, bpy
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent))
from blender_treats import *
scene.name="V39 七味巡游"
red='EB293E';pink='FF81BA';melon='FF5D37';pine='127760';deep='392459';blue='267DE6';sky='64E8F9'
hazel='733139';pale='FFEDAE';rust='C95231';taro='794EC6';indigo='383784'
def B(z,y,w,l,h,c,e=.012,t=0,x=0):
    box((x,-z,y),(w,l,h),c,e,turn(t),detail=3)
def C(z,y,r,d,c,x=0):
    disk((x,-z,y),r,d,c,forward,.009,36)
def D(x,z,y,r,h,c):
    disk((x,-z,y),r,h,c,side,.008,32)
def piping(z,y,r,t,c):
    ring((0,-z,y),r,t,c,forward,36)
def tube(points,w,c):
    thread([(x,-z,y) for x,z,y in points],w,c,10)
def dotside(z,y,x,r,c,b):
    for s in (-1,1):
        D(s*x,z,y,r,.013,b)
        D(s*(x+.008),z,y,r*.78,.008,c)
        smile((s*(x+.012),-z,y),r*.82,turn(0,0,s*90),blush,True)
def foot(c,edge,angle,depth,wide=.067):
    B(-.013,-.056,wide,.078,depth,c,.024,angle)
    B(-.013-depth*.4*math.sin(math.radians(angle)),-.045-depth*.43,wide+.019,.093,.035,edge,.016,angle)
def tomato():
    # 番茄挤酱瓶。大肚、收腰、窄小波纹盖与新叶。
    lathe((0,0,.015),[(0,-.066),(.037,-.065),(.071,-.043),(.083,.003),(.088,.056),(.086,.093),(.072,.128),(.05,.145),(.034,.165),(.029,.196),(0,.197)],red,forward,40)
    C(.04,.015,.089,.083,cream)
    for z in [.003,.077]:piping(z,.015,.089,.004,lemon)
    C(.176,.015,.045,.048,lemon)
    for k in range(14):
        a=k*TAU/14
        B(.178,.015+.044*sin(a),.006,.033,.006,amber,.002,x=.044*cos(a))
    C(.204,.015,.034,.02,cream)
    lathe((0,-.21,.015),[(0,0),(.026,0),(.021,.018),(.013,.052),(0,.055)],red,forward,26)
    for j in range(6):
        a=TAU*j/6
        drop((cos(a)*.047,-.055+sin(a)*.049,.098),(.024,.052,.009),grass if j%2 else lime,turn(0,0,60*j-90))
    disk((0,-.055,.093),.058,.026,pine)
    foot(hazel,red,16,.114)
    emit("Shell_P9")
    dotside(.043,.014,.09,.037,melon,pine)
    for s in (-1,1):
        for i in range(3):drop((s*.077,-.111,.036-.018*i),(.005,.006,.009),lemon)
    emit("Charm_P9")
def boba_body():
    # 贝壳青大杯。空心提环、压纹封口膜、棕糖小珠和长条纹吸管。
    p=(0,-.091,0)
    lathe(p,[(0,-.102),(.058,-.101),(.073,-.09),(.091,.053),(.098,.085),(0,.09)],mint,n=42,oval=1.14)
    disk((0,-.091,.078),.101,.033,cream,edge=.012,n=40,oval=1.14)
    disk((0,-.091,.096),.095,.016,straw,edge=.006,n=40,oval=1.14)
    disk((0,-.091,-.005),.088,.082,tea,edge=.008,n=44,oval=1.155)
    for j in range(15):
        a=j*TAU/15
        drop((.086*sin(a),-.091+.101*cos(a),-.023+.012*cos(4*a)),.012,cocoa,n=12)
    for j in range(3):piping(.21+j*.013,.034,.047,.006,[berry,cream,aqua][j])
    C(.222,.034,.043,.145,aqua)
    for j in range(6):C(.247+.019*j,.034,.033,.02,cream if j%2 else straw)
    C(.366,.034,.039,.025,blush)
    C(.38,.034,.028,.007,wine)
    foot(aqua,cream,10,.133)
    # 手提环在杯后形成空腔。
    tube([(0,.017,.046),(0,-.054,.065),(0,-.101,.041),(0,-.113,.011),(0,-.091,-.047),(0,-.029,-.053)],.018,aqua)
    emit("Shell_SMG7")
    dotside(.089,.005,.088,.032,cream,berry)
    for s in (-1,1):
        for j in range(4):
            drop((s*.08,-.133+.018*j,.056),(.015,.007,.011),snow)
    emit("Charm_SMG7")
def corn():
    # 复古爆米花车，台阶式机箱、条纹雨棚、两个辐条轮。
    B(.129,.035,.155,.365,.128,red,.024)
    B(.129,-.022,.174,.388,.037,wine,.017)
    B(.1,.068,.173,.342,.062,pale,.015)
    B(.101,.091,.191,.355,.022,amber,.011)
    for s in (-1,1):
        for j in range(9):
            z=-.04+j*.036
            B(z,.037,.013,.034,.079,red if j%2==0 else cream,.005,x=.081*s)
            drop((.089*s,-z,.071),(.015,.019,.023),cream if j%2 else berry)
    for x in (-.064,.064):
        bar((x,.039,.092),(x,-.244,.092),.009,lemon,10,True)
    B(.365,.033,.121,.168,.085,lemon,.023)
    for j in range(4):
        B(.305+j*.04,.033,.131,.014,.095,[melon,pale,red,wine][j],.006)
    C(.455,.033,.043,.024,cream)
    C(.47,.033,.029,.014,amber)
    foot(red,lemon,13,.149)
    emit("Shell_AR9")
    for s in (-1,1):
        for z,r in ((.064,.061),(.262,.04)):
            D(s*.092,z,-.021,r,.021,deep)
            D(s*.105,z,-.021,r*.81,.016,lemon)
            D(s*.114,z,-.021,r*.59,.01,red)
            for j in range(6):
                a=j*TAU/6
                bar((s*.12,-z,-.021),(s*.12,-z+r*.62*cos(a),-.021+r*.62*sin(a)),.0038,cream)
            D(s*.124,z,-.021,r*.22,.013,amber)
    bar((-.132,-.064,-.021),(-.132,-.079,.047),.009,amber,12,True)
    D(-.151,.079,.047,.012,.045,aqua)
    emit("Charm_AR9")
def sushi():
    # 日式海苔圆鼓和三色卷轴。
    C(.109,.009,.106,.314,indigo)
    for z,r,d,col in [(-.041,.109,.036,deep),(-.061,.092,.019,mint),(-.075,.077,.014,pine),(.232,.109,.022,melon),(.272,.118,.056,deep),(.295,.107,.025,mint)]:
        C(z,.009,r,d,col)
    for s in (-1,1):
        D(s*.089,.113,-.007,.097,.094,pine)
        D(s*.138,.113,-.007,.091,.017,deep)
        D(s*.149,.113,-.007,.079,.016,cream)
        D(s*.16,.113,-.007,.051,.014,melon)
        for j in range(9):
            a=j*TAU/9
            drop((s*.16,-.113+.065*cos(a),-.007+.065*sin(a)),(.008,.01,.013),pale)
    disk((0,-.172,.086),.125,.028,deep,edge=.012,n=40)
    ring((0,-.172,.099),.115,.008,lemon,n=40)
    foot(deep,melon,2,.154)
    emit("Shell_LMG2")
    for s in (-1,1):
        for j in range(3):
            a=j*TAU/3
            drop((s*.17,-.113+.024*cos(a),-.007+.024*sin(a)),.019,[lemon,lime,red][j])
        for j in range(3):
            B(.235,.045-.026*j,.017,.059,.013,mint,.005,18,x=s*.102)
    emit("Charm_LMG2")
    # 独立旋转的三根粗卷筒。模型原点放在中心，沿玩家视线转动。
    C(.125,0,.025,.27,deep)
    for k,col in enumerate((melon,mint,lemon)):
        a=k*TAU/3
        x=.055*cos(a);y=.055*sin(a)
        C(.154,y,.041,.306,pine,x)
        C(.152,y,.042,.212,col,x)
        for j in [0,1,2,3]:C(.066+j*.054,y,.043,.009,cream,x)
        C(.284,y,.044,.044,deep,x)
        C(.309,y,.038,.013,cream,x)
        C(.318,y,.022,.015,col,x)
        C(.326,y,.012,.005,hazel,x)
    for z in (.016,.26):
        piping(z,0,.093,.011,deep)
        piping(z+.008,0,.094,.005,lemon)
    emit("Roller39")

def haw():
    # 长尾喜鹊、糖串和蓝莓望远镜。前端只留一根细糖棒。
    B(.016,.014,.097,.366,.093,wine,.033)
    B(.284,.041,.072,.71,.051,red,.019)
    B(.412,.011,.062,.573,.031,amber,.014)
    C(.645,.046,.026,.541,berry)
    for j in range(7):
        C(.704+j*.031,.046,.027,.014,cream)
    C(.937,.046,.044,.103,wine)
    for j in range(3):C(.898+j*.04,.046,.046,.012,lemon)
    C(.991,.046,.036,.015,amber)
    C(1,.046,.022,.009,red)
    for s in (-1,1):
        for j in range(3):
            tube([(s*.031,-.026,.01),(s*.035,-.144,.025-j*.024),(s*.03,-.224,.048-j*.031)],.019,[wine,amber,red][j])
        for j in range(7):drop((s*.038,-.234-j*.06,.041),.007,pale,n=10)
    B(-.214,.018,.08,.044,.115,red,.021,7)
    foot(deep,lemon,17,.142,.061)
    for z in (-.025,.121):B(z,.089,.066,.046,.079,amber,.011)
    C(.028,.137,.047,.285,indigo)
    for z,r,d,col in [(-.113,.066,.046,wine),(-.132,.063,.018,lemon),(-.141,.054,.008,deep),(-.147,.044,.007,blue),(.156,.064,.074,red),(.191,.067,.02,lemon),(.204,.057,.015,deep),(.214,.047,.007,blue)]:
        C(z,.137,r,d,col)
    for j in range(3):piping(-.073+j*.078,.137,.048,.005,lemon)
    for s in (-1,1):D(s*.047,.034,.137,.033,.027,lemon)
    drop((.013,.153,.15),(.012,.003,.008),snow)
    drop((-.018,.153,.13),(.006,.004,.006),sky)
    emit("Shell_DMR3")
    dotside(.034,.137,.058,.025,red,cream)
    for s in (-1,1):
        for j in range(3):candyStar((s*.048,-.071-.037*j,.018),.014,lemon,turn(0,0,90*s))
    emit("Charm_DMR3")
def steam():
    # 两层竹蒸笼配对称的竹节和红绳。
    for j in range(2):
        y=-.061+j*.094
        p=(0,-.046,y)
        disk(p,.123,.093,cake if j else amber,edge=.014,n=40)
        for k in range(20):
            a=TAU*k/20
            box(V(p)+radial(.12,a),(.012,.04,.065),[tea,cake,pale][k%3],.005,turn(0,0,18*k),1)
        for d in (-.037,.037):ring((0,-.046,y+d),.124,.009,rust,n=36)
    disk((0,-.046,.09),.126,.028,pale,n=44)
    for s in (-1,1):
        x=s*.057
        C(.237,.016,.055,.255,toffee,x)
        for j in range(4):
            C(.148+.056*j,.016,.056,.043,cake,x)
            C(.161+.056*j,.016,.058,.009,pale,x)
        C(.369,.016,.061,.042,rust,x)
        C(.393,.016,.056,.017,amber,x)
        C(.404,.016,.044,.012,hazel,x)
        C(.411,.016,.028,.012,toffee,x)
    foot(rust,pine,8,.167)
    emit("Shell_FS12")
    for s in (-1,1):
        D(s*.132,.046,-.012,.044,.017,red)
        candyStar((s*.144,-.046,-.01),.029,lemon,turn(0,0,90*s))
        for j in (1,-1):
            tube([(s*.14,.046,-.031),(s*.14,.046+j*.024,-.073),(s*.14,.046+j*.034,-.103)],.006,red)
    emit("Charm_FS12")
def whip():
    # 有波浪形裱花边、珍珠糖衣和渐收螺旋的糖霜挤花袋。
    lathe((0,0,.002),[(0,-.12),(.058,-.11),(.096,-.067),(.106,.055),(.079,.167),(.052,.27),(.028,.35),(0,.355)],lav,forward,42)
    for k in range(8):
        pts=[]
        for j in range(29):
            t=j/28;a=TAU*k/8+2.35*t
            radius=.109-.081*t
            pts.append((cos(a)*radius,.026+t*.323,.002+sin(a)*radius))
        tube(pts,.013,[pink,cream,taro,snow][k%4])
    for z,r,col in [(-.084,.091,berry),(-.066,.097,pink),(.256,.057,taro),(.329,.045,lemon)]:
        piping(z,.002,r,.011,col)
    C(.339,.002,.047,.028,lemon)
    C(.362,.002,.04,.025,amber)
    C(.382,.002,.029,.03,pale)
    for s in (-1,1):
        drop((s*.044,.115,.039),(.042,.028,.061),pink,turn(0,s*46),n=18)
        drop((s*.059,.133,.052),(.024,.018,.036),berry,turn(0,s*46),n=16)
    C(-.127,.012,.033,.069,berry)
    disk((0,-.068,.097),.078,.025,taro,n=32)
    foot(taro,pink,21,.158)
    emit("Shell_BR5")
    for s in (-1,1):
        for j in range(7):
            z=-.05+j*.033
            drop((s*(.099-max(z-.03,0)*.23),-z,.011+.028*sin(j*.89)),.012,snow if j%2 else berry)
    dotside(.022,-.007,.107,.043,straw,cream)
    emit("Charm_BR5")
def emblems():
    # 沿着局部 XY 平面外的正面朝向，运行时旋转到镜头方向。
    for i in range(3):drop(((i-1)*.27,0,.075*i),(.23,.19,.24),[aqua,sky,mint][i])
    for p,q in [((.15,-.23,.52),(-.16,-.23,.03)),((-.16,-.23,.03),(.16,-.23,.03)),((.16,-.23,.03),(-.14,-.23,-.41))]:
        bar(p,q,.083,lemon,10,True)
    emit("Parade0")
    box((0,0,0),(.66,.17,.66),rust,.08,turn(0,45))
    for i in range(-2,3):
        for sign in (-1,1):bar(turn(0,45)@V((-.3,-.095,i*.137)) if sign==1 else turn(0,45)@V((i*.137,-.095,-.3)),
            turn(0,45)@V((.3,-.095,i*.137)) if sign==1 else turn(0,45)@V((i*.137,-.095,.3)),.029,lemon,8,True)
    emit("Parade1")
    for i in range(3):
        drop(((i-1)*.224,0,.002),(.17,.114,.34 if i==1 else .25),lemon,turn(0,(i-1)*27))
        drop(((i-1)*.346,0,.344 if i==1 else .232),.093,berry)
    box((0,0,-.234),(.76,.175,.15),amber,.055)
    candyStar((0,-.156,-.053),.165,red)
    emit("Parade2")
    for s in [-1,1]:
        drop((s*.182,0,.125),(.16,.13,.37),lime if s==1 else grass,turn(0,s*37))
        bar((0,-.126,-.112),(s*.308,-.126,.344),.037,pale,10,True)
    ball((0,0,-.172),.224,lime)
    smile((0,-.218,-.172),.191,I)
    emit("Parade3")
    candyStar((0,0,0),.507,red)
    candyStar((0,-.14,0),.385,lemon)
    candyStar((0,-.27,0),.206,snow)
    emit("Parade4")
    for i in range(3):drop(((i-1)*.242,0,.098 if i==1 else .018),(.24,.14,.285 if i==1 else .207),[pink,cream,lav][i])
    smile((0,-.132,.031),.26,I)
    candyStar((.263,-.14,.22),.158,lemon)
    emit("Parade5")
for fn in (tomato,boba_body,corn,sushi,haw,steam,whip,emblems):fn()
print("V39 PARADE",len(outs),sum(j for i,j in outs),flush=True)

