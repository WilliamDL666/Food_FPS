# Blender 双环街区的甜品专柜、沿街陈列和两处场景橱窗。坐标在 blender_twins.py 中统一翻转。
# 作为项目建模脚本的一部分载入，共用表面构造函数和颜色盘。
def dollop(p,s=1,c=milk):
    # 螺旋裱花袋
    vv=Vec(p)
    rows=[]
    for i in range(16):
        t=i/15
        row=[]
        for j in range(20):
            a=j*TAU/20
            r=s*(.994-t**1.7)*(.88+.126*sin(a*5+t*4.2))
            row.append(vv+Vec((cos(a)*r+t**4*s*.32,sin(a)*r,s*(t*1.46-.087))))
        rows.append(row)
    mesh.surface(rows,c)
def smallberry(p,r):
    v=Vec(p)
    ball(v,(r,r*.95,r*1.066),berry,turn(0,-11),n=17)
    for k in range(5):
        R=turn(0,0,72*k)
        ball(v+Z*r*.91+R@X*r*.398,(r*.593,r*.264,r*.221),shrub,R@turn(0,14),10)
    for j in range(15):
        a=TAU*(j%8+.485*(j//8))/8
        q=v+Vec((cos(a)*r*.944,sin(a)*r*.916,r*(-.284+.564*(j//8))))
        ball(q,(r*.086,r*.073,r*.137),straw,turn(0,16),n=8)
def macaroon(p,r,c):
    p=Vec(p)
    for sign in [-1,1]:
        disk(p+Z*(sign*r*.253),r,.369*r,c,edge=.172*r,n=22)
        for i in range(16):
            a=TAU*i/16
            bead(p+Vec((r*.846*cos(a),r*.846*sin(a),sign*.14*r)),(r*.143,r*.143,r*.106),c,8)
    disk(p,r*.953,r*.218,milk,edge=r*.093,n=22)
    for i in range(15):
        a=TAU*i/15
        bead(p+Vec((r*.836*cos(a),r*.836*sin(a),0)),(r*.205,r*.205,r*.125),sugar,8)
def cookie_face(p,R,s=1):
    def P(x,y,z):return Vec(p)+R@Vec((x*s,-y*s,z*s))
    for sign in [-1,1]:
        puff(P,R,sign*.24,0,0,(.057*s,.04*s,.088*s),coffee,10)
        puff(P,R,sign*.34,-.01,-.109,(.079*s,.031*s,.046*s),peach,10)
    thread([P(.119*cos(j*pi/8),.01,-.063-.086*sin(j*pi/8)) for j in range(9)],.024*s,coffee,8)
def strawpipe(p,length,r=.064):
    p=Vec(p)
    for i in range(5):
        a=p+Vec((.066*i,0,length*i/6))
        b=p+Vec((.066*(i+1),0,length*(i+1)/6+.008))
        bar(a,b,r,berry if i%2==0 else milk,14)
    end=p+Vec((.33,0,length*5/6))
    ball(end,r,milk,n=13);bar(end,end+X*.261,r,milk,14)
    bar(end+X*.248,end+X*.448,r,berry,14)
    ring(end+X*.446,r*.864,r*.134,milk,turn(0,90),16)
    disk(end+X*.44,r*.78,.016,dip,turn(0,90),.004,14)
def boba_mug(p,s,paint):
    def P(x,y,z):return Vec(p)+Vec((x,y,z))*s
    lathe(P(0,0,0),[(0,.01*s),(.52*s,.01*s),(.563*s,.12*s),(.735*s,1.28*s),(.65*s,1.36*s),(0,1.36*s)],paint,n=26)
    ring(P(0,0,.103),.535*s,.060*s,seafoam,n=22)
    disk(P(0,0,1.325),.79*s,.168*s,sugar,edge=.052*s,n=28)
    bead(P(0,0,1.44),(.646*s,.646*s,.294*s),pale,19)
    for j in range(25):
        a=(j%13+.6*(j//13))*TAU/13;r=.585+j//13*.041
        bead(P(r*cos(a),r*sin(a),.271+j//13*.251+.028*sin(j*4)),.118*s,coco,10)
    for k in (0,180):
        R=turn(0,0,k)
        cookie_face(P(0,0,.961)+R@Vec((0,-.671*s,0)),R,s)
    strawpipe(P(.029,0,1.50),.788*s,.101*s)
def street_goods():
    # 奶茶芭菲
    boba_mug((0,0,.017),1,aqua)
    smallberry((-.283,-.143,1.719),.219)
    dollop((.164,.154,1.709),.201)
    save_piece("Parfait")
    # 半片柠檬马卡龙
    macaroon((0,0,.317),.676,aqua)
    macaroon((.046,0,.89),.598,straw)
    disk((-.15,0,1.319),.329,.144,milk,turn(90,0,18),.062,21)
    disk((-.15,-.068,1.319),.30,.059,straw,turn(90,0,18),.022,21)
    for i in range(6):
        a=TAU*i/6
        bar((-.149,-.108,1.319),(-.149+.264*cos(a),-.108+.089*sin(a),1.319+.274*sin(a)),.017,milk,6)
    ball((.19,0,1.272),(.25,.12,.081),shrub,turn(0,-34),12)
    save_piece('Lemon')
    # 小汽艇，船身双色奶油裱花，软糖帆与汽水罐头
    for z,w,d,h,c in [(.181,3.423,1.364,.36,lagoon),(.408,3.67,1.602,.441,sea),
                         (.637,3.89,1.765,.292,aqua),(.828,3.847,1.695,.213,sugar)]:
        box((0,0,z),(w,d,h),c,min(.2,h*.462),I,2)
    for k in range(2):
        R=turn(0,0,180*k)
        for j in [-1,0,1]:
            q=R@Vec((j*1.08,-.891,.526))
            disk(q,.246,.079,peach,R@turn(90),.034,18)
            ring(q-R@Y*.035,.219,.068,milk,R@turn(90),18)
            disk(q-R@Y*.051,.139,.049,bluebell,R@turn(90),.022,16)
    boba_mug((.827,.002,.879),.87,peach)
    disk((-.472,0,.919),.265,.16,toast,edge=.05,n=16)
    for i in range(9):
        bar((-.463,.02,.918+i*.276),(-.463,.02,.928+(i+1)*.276),.078,berry if i%2 else milk,10)
    bead((-.464,.02,3.488),.156,straw,12)
    for j in range(6):
        # 厚度可见的软帆
        x=-.468-.116-j*.195
        top=3.174-.262*j;bottom=1.382-.024*j
        brick((x,-.096-.17*sin(j*pi*.2),(top+bottom)*.5),(.239,.162,top-bottom),peach if j%2 else milk,.077)
    sweet_star((-1.02,-.397,1.99),.402,straw)
    bead((-1.413,.075,1.107),.204,lav,11)
    save_piece('Float')
    # 成组可可方砖，整套模具占据同一个落脚点
    for x,z,yaw,c in [(-.66,.386,1,caramel),(.672,.386,-3,coco),(-.317,1.088,9,brown)]:
        R=turn(0,0,yaw)
        q=Vec((x,0,z))
        box(q,(1.344,1.294,.74),c,.127,R,2)
        for i in [-1,1]:
            for j in [-1,1]:
                box(q+R@Vec((i*.317,j*.298,.36)),(.582,.547,.184),coffee if c==coco else brown,.086,R,2)
        for j in [-1,1]:
            box(q+R@Vec((0,j*.651,.022)),(1.28,.08,.19),syrup if c==coco else peach,.044,R,2)
            sweet_star(q+R@Vec((0,.714*j,.016)),.261,straw,R@turn(0,0,180 if j>0 else 0))
    smallberry((-.397,.139,1.631),.21)
    save_piece('Cocoa')
    # 奶油旋卷，清楚区别于能拿走的切片
    for x,z,c,fill in [(-.611,.442,toast,peach),(.602,.441,berry,milk),(-.063,1.138,straw,milk)]:
        q=Vec((x,0,z))
        R=turn(90)
        disk(q,.52,1.33,c,R,.109,22)
        for s in [-1,1]:
            disk(q+Y*.641*s,.423,.105,milk,R,.048,22)
            a=[]
            for k in range(28):
                t=k*TAU/16;r=.026+.0122*k
                a.append(q+Vec((r*cos(t),.708*s,r*sin(t))))
            thread(a,.053,fill if fill!=milk else berry,7)
    save_piece('Rolls')
    # 法式甜点陈列，薄荷糖砖底座
    brick((0,0,.17),(2.603,1.264,.345),dip,.147)
    brick((0,0,.53),(2.591,1.268,.588),peach,.18)
    brick((0,0,.876),(2.704,1.347,.243),sugar,.11)
    for x,c in [(-.821,lav),(0,berry),(.821,aqua)]:
        macaroon((x,0,1.145),.397,c)
        dollop((x,0,1.319),.24)
        if c==berry:smallberry((x,0,1.68),.174)
        for s in [-1,1]:sweet_star((x,s*.662,.53),.171,straw,turn(0,0,180 if s==1 else 0))
    save_piece("Sweets")

def wharf(P,R,w,index):
    c,trim=[(aqua,sea),(toast,caramel)][index-1]
    brick(P(0,.028,.157),(w+.05,.488,.393),trim,.116,R)
    brick(P(0,.06,.383),(w+.04,.454,.153),c,.065,R)
    n=max(2,round(w/2.9))
    for i in range(n+1):
        x=w*(i/n-.5)
        end=i in [0,n]
        r=.26 if end else .158
        disk(P(x,.097,1.13),r,2.291,trim,edge=.054,n=11)
        for k in [.38,1.023,1.89]:disk(P(x,.097,k),r+.046,.145,milk,edge=.045,n=14)
        puff(P,R,x,.096,2.238,(r+.067,)*3,'FFF48D',13)
        if i>0:
            x0=w*((i-1)/n-.5)
            bar(P(x0,.07,1.038),P(x,.07,1.038),.085,c,10)
            bar(P(x0,.07,.741),P(x,.07,.741),.052,trim,8)
            for k in range(4):
                dx=(x-x0)/4
                bar(P(x0+dx*k,.071,2.084),P(x0+dx*(k+1),.071,2.084),.093,berry if k%2 else milk,10)
            if i%2==1:
                center=(x+x0)*.5
                if index==1:float_ring(P,R,center,.83,.394)
                else:sweet_star(P(center,.319,.753),.395,straw,R)
    for side in [-1,1]:
        x=side*(w*.5-.04)
        brick(P(x,-1.57,3.34),(.41,3.5,6.86),trim,.196,R)
        for i in range(13):
            disk(P(x,.116,.287+i*.52),.289,.527,peach if i%2 else milk,edge=.034,n=14)
        brick(P(x,-1.39,6.805),(.67,3.76,.383),milk,.181,R)
        puff(P,R,x,.116,6.873,.438,'FFF48D',13)
    points=[P(w*(i/32-.5),.236,6.26-1.096*sin(pi*i/32)) for i in range(33)]
    thread(points,.048,coffee,7)
    for i in range(2,32,3):
        a=points[i]
        bar(a,a-Z*.16,.071,coffee,7)
        bead(a-Z*.26,.183,'FFF48D',11)
def backdrop():
    # 街区底托，鸟瞰时边缘有完整的外圈
    box((0,-1,-1.876),(157.84,111.55,2.93),lav,1.295,I,4)
    box((0,-1,-1.036),(157.71,111.463,1.474),milk,.706,I,3)
    # 栈桥正对运河。码头的边缘保留水面
    # 河道两端采用连续浮台，挡住远景与水面之间的接缝。
    for side,x in enumerate((14.08,-53.82)):
        for i in range(5):
            y=-48.60-i*3.15
            brick((x,y,.03),(4.51,3.214,1.28),seafoam if i%2 else aqua,.22)
            brick((x,y,.651),(4.56,3.252,.31),milk,.148)
            for level in range(2):
                biscuit_color=[apricot,peach,berry,shrub][(side+level+i)%4]
                brick((x,y,1.499+level*1.383),(3.745,2.991,1.44),biscuit_color,.217)
            dollop(Vec((x,y,3.485)),.855)
            if i%2:smallberry((x,y,4.354),.566)
    for j in range(16):
        x=-50+4.42*j
        brick((x,-62,-.23),(4.47,3.38,.698),aqua if j%2==0 else seafoam,.196)
        brick((x,-60.55,.175),(4.47,.341,.22),milk,.101)
        if j%2==0:
            disk((x,-60.4,.763),.154,1.26,peach,edge=.056,n=11)
            bead((x,-60.4,1.427),.244,'FFF48D',11)
    # 巧克力生产线的隔层
    brick((-25,54,-.638),(61,18,1.133),caramel,.224)
    for j in range(20):
        x=-52+2.757*j
        brick((x,56,.226),(2.762,3.661,.64),coffee if j%2 else brown,.111)
        if j%2==0:
            for z in [2.49,4.667]:
                brick((x,57,z),(2.877,1.121,2.217),coco,.183)
                brick((x,56.37,z),(2.54,.501,1.88),brown,.186)
    for i in range(5):
        a=Vec((-7-9*i,53,0))
        for k in [0,1]:
            bar(a+Y*.25+Z*(3.475+k),a+Y*.25+Z*(3.475+k)-X*9,.281,toast if k else peach,13)
            disk(a+Y*.25+Z*(3.475+k),.389,.42,sugar,turn(0,90),.046,15)
    save_piece("Terraces")
    # 街道两侧的糖柱与手工砖路缘。根据实际边线布置，不额外产生互动点。
    chunks=[];length=0
    for j,poly in enumerate(rings):
        if mesh.faces:seal("Kerbs",chunks);length=0
        for i,a in enumerate(poly):
            b=poly[(i+1)%len(poly)]
            width=(b-a).length
            if length+width>28:seal("Kerbs",chunks);length=0
            length+=width
            if width<2.25 or (j==0 and plan["openings"][i]!=0):continue
            r,n,R=edge_frame(a,b)
            mid=(a+b)*.5
            P=place(mid,n,R)
            k=theme(j,mid)
            base=THEMES[k][0]
            if k==2:base=toast
            count=max(2,round(width/1.02))
            for s in range(count):
                x=width*((s+.5)/count-.5)
                brick(P(x,.872,.065),(width/count+.018,.327,.171),base if s%2 else milk,.078,R)
            if width>6 and (j+i)%3==1:
                for side in [-1,1]:
                    x=side*(width/2-.466)
                    for h in range(6):
                        disk(P(x,.56,.303+.531*h),.116,.569,berry if h%2 else milk,edge=.033,n=10)
                    bead(P(x,.56,3.548),.347,'FFF48D',13)
                    disk(P(x,.56,3.207),.239,.248,base,edge=.054,n=11)
    save_piece("Kerbs",chunks)
    # 西站与两个前厅的糖果路标，果酱门楣、饼干缆绳与立体薄荷扶手
    for x,z,n,k in [(-55,0,10.87,0),(20,42,12.15,1),(23,-41.75,8.77,2)]:
        q=Vec((-x,-z,5.5))
        R=turn(0,0,90)
        c=[aqua,aqua,berry][k]
        for y in [-1,1]:
            pt=q+Y*y*(n*.5-.28)
            for h in range(9):
                disk(pt-Z*(5.22-h*.575),.221,.578,berry if h%2 else milk,edge=.019,n=13)
            disk(pt-Z*5.12,.351,.727,c,edge=.139,n=15)
        brick(q+Z*.923,(1.243,n+.12,.277),toast,.13)
        for i in range(7):
            span=n/7
            a=q+Y*(span*(i-3))
            path=[a+Vec((0,-span*.418,.84)),a+Vec((0,-span*.418,1.484))]
            path+=[a+Vec((0,-cos(j*pi/8)*span*.418,1.484+.384*sin(j*pi/8))) for j in range(9)]
            path+=[a+Vec((0,span*.418,.84))]
            thread(path,.121,c,10)
        for s in [-1,1]:
            for j in range(18):
                if j in [8,9]:continue
                ball(q+X*(s*.699)+Y*((j-8.5)*n/18),(n/26,.171,.178),pale,turn(35*s,0,90),11)
            for j in [-1,1]:
                pos=q+X*(s*.702)+Y*(j*(n*.41))
                disk(pos,.534,.201,berry,turn(0,90),.095,20)
                disk(pos+X*s*.109,.403,.153,peach,turn(0,90),.06,18)
                bar(pos+X*s*.21-Y*.18,pos+X*s*.21+Y*.18,.065,dip,8,True)
                bar(pos+X*s*.21-Z*.18,pos+X*s*.21+Z*.18,.065,dip,8,True)
    # 餐桌上方垂落的糖纸彩旗和灯球
    for x,z,axis in [(-58.7,0,0),(-44,25,0),(-41,-24,0),(-25,32,0),(-19,0,0),
                     (-3,37,0),(-4,-30,0),(6,9,0),(-6,-9,0),(52,9,1),(43,-6,0),(67,0,0)]:
        pts=strand(x,z,7.61 if x==-58.7 else 5.776,axis,30,1.11)
        if not pts:continue
        thread(pts,.033,coco,7)
        for j in range(1,30,2):
            a=pts[j]
            bar(a,a-Z*.16,.057,coffee,8)
            bead(a-Z*.293,.204,'FFF48D',12)
    save_piece('Railings')
def float_goods():
    # 沿两座码头移动的汽水船，活动物件本身不改变通行和补给。
    for j,col in enumerate([berry,aqua]):
        for z,w,d,h,c in [(.292,5.14,2.09,.622,lagoon),(.62,5.41,2.32,.593,col),(.887,5.644,2.44,.236,milk)]:
            box((0,0,z),(w,d,h),c,.321,I,3)
        for sign in [-1,1]:
            for k in [-1,0,1]:
                pos=Vec((k*1.58,sign*1.16,.64))
                disk(pos,.336,.169,peach,turn(90),.067,16)
                ring(pos,.312,.091,sugar,turn(90),18)
                sweet_star(pos+Y*sign*.113,.242,straw,turn(0,0,180 if sign==1 else 0))
        boba_mug((.822,.09,.961),1.72,ice if j==0 else peach)
        macaroon((-1.04,-.03,1.336),.911,straw)
        macaroon((-1.06,.018,2.057),.822,peach)
        dollop((-1,.046,2.354),.411)
        smallberry((-1.17,-.047,2.825),.32)
        save_piece('Cruise'+str(j))
def market_addons():
    street_goods()
    backdrop()
    float_goods()

def preview_street():
    # 摄影场景与 Unity 共用陈列表。重复的小车链接同一网格，修改单份即可预览同类实例。
    templates={ob.name:ob for ob in groups}
    def template(key):
        if key not in templates:
            before=set(bpy.data.objects)
            bpy.ops.import_scene.gltf(filepath=str(dest/(key+'.glb')))
            new=[a for a in bpy.data.objects if a not in before]
            for ob in new:ob['twin42']=True
            ob=next(ob for ob in new if ob.type=='MESH')
            ob.data.materials.clear();ob.data.materials.append(satin)
            if ob.data.color_attributes:ob.data.color_attributes[0].name='Sugar'
            ob.name='原型 '+key
            templates[key]=ob
        return templates[key]
    entries=list(plan['stalls'])
    entries.extend([dict(id='Twin42Cruise0',x=34,z=54,yaw=180,scale=1.24,area='汽水运河'),
                    dict(id='Twin42Cruise1',x=4,z=56,yaw=180,scale=1.04,area='汽水运河')])
    def add_model(key,x,z,yaw,scale,area,height=0):
        entries.append(dict(id=key,x=x,z=z,yaw=yaw,scale=scale,area=area,h=height))
    for i in range(9):
        add_model('H40Bottle' if i==4 else 'H40Burger' if i==7 else 'H40House'+str(i%4),
                  -12+8.75*i,65.68+(i%2)*.42,180,1.04,'运河岸',-.31)
    for side in [-1,1]:
        add_model('H40House3' if side==1 else 'H40House1',20+side*36.47,57.14,-side*90,1.46,'运河岸',-.23)
        add_model('H40House0',20+side*37.31,66.21,180,1.24,'运河岸',-.18)
    for i in range(5):
        x=5.56+10.91*i
        add_model('H40Belt',x,-50.62,0,.936,'工厂',.29)
        add_model('H40Vat',x,-55.45,0,1.12,'工厂',.14)
        add_model('H40Flan' if i==3 else 'H40House'+str(i%4),x,-61.52,0,1.31,'工厂',1.13)
    for x,z,r,sz,h in [(-38,7,90,.864,.1),(-45,24.9,90,1.04,.2),(-41,-24.51,90,.974,-.17),(56.54,-7.69,0,1.17,-.1)]:
        add_model("TwistBridge",x,z,r,sz,'夹心桥',h)
    for key,x,y,z,r,s in [('JamBakery',-74.47,.27,20.61,132,1.56),('JamBakery',-49,6.96,12.08,195,1.02),
                         ('BobaPalace',-41,7.3,-12.87,-15,1.09),('Shortcake',-65,-.3,-35.71,46,1.49),
                         ('H40Flan',-11.23,5.51,-23.32,-36,.91),('H40Burger',-2.4,6.82,27,177,.853),
                         ('DonutLoft',39,7.59,6.8,-138,.879),('BobaPalace',31.87,8.06,-13.59,149,.86),
                         ('Shortcake',70,-.1,31.62,-105,1.67),('BobaPalace',72,-.1,-32,-79,1.82),
                         ('Shortcake',82,-.52,-1,-90,2.26),('DonutLoft',-83,-.28,5,94,1.94)]:
        add_model(key,x,z,r,s,'甜品建筑',y)
    for i,entry in enumerate(entries):
        key=entry['id']
        ob=template(key).copy()
        scene.collection.objects.link(ob)
        ob.name=entry['area']+' %03d '%i+key
        ob.location=(-entry['x'],-entry['z'],entry.get('h',.008))
        ob.rotation_euler=turn(0,0,-entry['yaw']).to_euler()
        ob.scale=(entry['scale'],)*3
        ob['twin42']=True
        ob['display_index']=i
    for k in set(e['id'] for e in entries):
        ob=template(k)
        ob.hide_set(True);ob.hide_render=True
    for key in ['Twin42Float','Twin42Parfait','Twin42Lemon','Twin42Cocoa','Twin42Rolls','Twin42Sweets']:
        ob=template(key)
        ob.hide_set(True);ob.hide_render=True
    for s in range(20):
        y=-49.3-.55*s
        flat([(-52,y,0),(13,y,0),(13,y-.56,0),(-52,y-.56,0)],aqua if s%2 else ice)
    ob=mesh.obj("汽水港 · 河面预览");ob['twin42']=True

def west_shop(P,R,w,tea,idx):
    """草莓铺与奶茶杯，面向西站斜街。低处只占用店面，挑檐下沿在 2.5 米以上。"""
    color,edge,under=(aqua,seafoam,sea) if tea else (berry,peach,berrydark)
    def medal(x,y,z,r,c):
        disk(P(x,y,z),r,.143,c,R@turn(90),min(.069,r*.32),32)
    def panel(x,y,z,dx,dy,dz,c,a=.06):
        box(P(x,y,z),(dx,dy,dz),c,a,R,3)
    def ribbon(y,z,w,h,c):
        panel(0,y,z,w,.576,h,c,h*.473)
    # 可可展示柜内壁与圆角门框
    panel(0,.089,2.876,w-.029,.397,5.73,color,.196)
    panel(0,.172,1.456,w*.72,.312,2.64,under,.154)
    panel(0,.243,1.55,w*.664,.321,2.328,coffee if tea else 'B85736',.159)
    panel(0,.389,1.746,w*.625,.074,1.644,'DF7842',.036)
    for s in (-1,1):
        panel(s*w*.325,.44,1.31,.285,.261,2.184,pale,.129)
        panel(s*w*.327,.394,.284,.566,.433,.571,milk,.175)
    rad=w*.325
    edge_pts=[P(-rad,.44,1.729)]
    edge_pts+=[P(-rad*cos(i*pi/20),.44,1.739+.897*sin(i*pi/20)) for i in range(21)]
    edge_pts.append(P(rad,.44,1.729))
    thread(edge_pts,.145,pale,16)
    for j in range(6):
        panel((j-2.5)*w*.102,.301,.451,w*.108,.562,.911,edge if j%2 else color,.144)
    panel(0,.447,.945,w*.63,.549,.214,milk,.105)
    for s in (-1,0,1):
        x=s*w*.177
        if tea:
            disk(P(x,.488,1.366),.269,.61,[peach,toast,'FFB5C4'][s+1],edge=.081,n=18)
            ring(P(x,.49,1.616),.261,.055,sugar,n=18)
            bead(P(x,.479,1.67),(.263,.263,.151),pale,14)
            bar(P(x,.479,1.72),P(x-.08,.48,1.997),.059,[berry,aqua,straw][s+1],10)
            for m in (-1,0,1):puff(P,R,x+m*.133,.732-.041*abs(m),1.193+.019*m,.062,coco,9)
        else:
            for i,(layer,h) in enumerate([(toast,.19),(milk,.097),(berry,.131),(toast,.139),(sugar,.124)]):
                disk(P(x,.48,1.119+i*.127),.331+(i%2)*.017,h,layer,edge=.044,n=22)
            dollop(P(x,.48,1.676),.176)
            smallberry(P(x-.071,.498,1.934),.149)
        puff(P,R,x,.472,2.238,(.154,.124,.171),'FFDA62',13)
    # 两侧的水果糖或黑糖珍珠浮雕
    for side in (-1,1):
        for k in range(4):
            x=side*(w*.421+.107*(-1)**k)
            puff(P,R,x,.30,.549+k*.551,(.206,.158,.239),coffee if tea else [apricot,peach,toast,milk][k],13)
    # 软糖篷布的斜面与圆瓣
    teeth=9
    for i in range(teeth):
        x=(i-(teeth-1)*.5)*(w+.03)/teeth
        tint=milk if i%2 else (peach if tea else berry)
        box(P(x,.711,2.991),((w+.242)/teeth,1.424,.477),tint,.223,R@turn(21),3)
        puff(P,R,x,1.292,2.781,(w/teeth*.523,.238,.327),tint,18)
    ribbon(.434,3.333,w+.173,.353,milk)
    panel(0,.186,4.55,w-.051,.547,2.422,color,.267)
    for side in [-1,1]:
        x=side*w*.224
        # 高拱窗与薄荷窗台
        for y,dx,layer in [(.437,1.579,pale),(.515,1.246,under),(.551,1.166,'FFB04D')]:
            panel(x,y,4.417,dx,.133,1.339,layer,.063)
            puff(P,R,x,y,4.94,(dx*.498,.097,dx*.395),layer,18)
        panel(x,.625,4.723,.059,.065,1.285,toast,.029)
        panel(x,.612,4.791,1.143,.083,.068,toast,.03)
        panel(x,.631,3.948,1.767,.436,.313,shrub if not tea else edge,.137)
        for u in [-1,0,1]:
            puff(P,R,x+.402*u,.65,4.139,(.233,.194,.217),[straw,peach,shrub][u+1],15)
    ribbon(.361,5.804,w+.13,.564,milk)
    # 奶盖杯口、珍珠和条纹吸管 / 波浪奶油与大草莓
    if tea:
        panel(0,.154,6.082,w-.21,.467,.69,pale,.221)
        puff(P,R,0,.154,6.293,(1.931,.914,.413),milk,23)
        path=[P(-.433+.312*t,.37,6.33+1.127*t) for t in (0,.333,.667,1)]
        ctr=P(.281,.37,7.415)
        path+=[ctr+R@Vec((-.394*cos(a),0,.398*sin(a))) for a in (.37,.785,1.15,1.57)]
        path+=[P(x,.37,7.81) for x in (.629,.994,1.342)]
        for i in range(len(path)-1):
            bar(path[i],path[i+1],.227,berry if i in (0,2,3,6,7,9) else milk,22)
            if i in (3,4,5,6):bead(path[i],.227,berry if i in (3,6) else milk,16)
        for j in range(5):puff(P,R,(j-2)*.803,.367,5.524,(.144,.159,.144),coffee,12)
    else:
        lace(lambda x,y,z:P(x,y+.426,z),R,w,5.963,sugar,idx)
        for u in (-1,1):dollop(P(u*1.495,.306,6.013),.554)
        smallberry(P(0,.449,6.655),1.025)
    # 奶油饼干商标。底纹、主图、笑脸糖牌分层。
    sign=(-1 if tea else 1)*w*.389
    medal(sign,1.494,3.42,.723,toast if tea else berrydark)
    for i in range(8):
        a=i*pi*.25
        medal(sign+.374*cos(a),1.577,3.42+.374*sin(a),.213,milk)
    medal(sign,1.591,3.42,.507,milk)
    if tea:
        panel(sign,1.735,3.389,.523,.114,.56,apricot,.054)
        panel(sign,1.76,3.68,.642,.123,.116,berry,.052)
        bar(P(sign,1.774,3.691),P(sign+.061,1.774,3.858),.066,berry,9)
        for x,z in [(-.147,-.131),(.147,-.06),(.086,-.167),(-.073,.041)]:medal(sign+x,1.807,3.4+z,.061,coffee)
    else:
        for j,t in enumerate([toast,berry,toast,peach]):
            panel(sign,1.711,3.18+j*.108,.714,.136,.111,t,.045)
        puff(P,R,sign,1.734,3.621,(.245,.118,.12),sugar,16)
        puff(P,R,sign,1.806,3.724,.108,berry,17)
    medal(sign,1.418,2.415,.354,toast)
    cookie_face(P(sign,1.516,2.439),R,.658)
    for s in (-1,1):bar(P(sign+s*.113,1.406,2.761),P(sign+s*.113,1.401,2.84),.033,coco,8)
