# V42 共用轮廓。设计时使用 shapely 2.2。运行与打包读取导出的 JSON，无 Python 依赖。
from pathlib import Path
import math,sys,json
w=Path(__file__).parent
dest=w.parent/'Assets/Resources/Toon/Playset/Twin42Plan.json'
import shapely as sh
from shapely import Polygon,Point,LineString as L,box,unary_union as U
def room(x0,y0,x1,y1,b=2):
 return Polygon([(x0,y0+b),(x0+b,y0),(x1-b,y0),(x1,y0+b),(x1,y1-b),(x1-b,y1),(x0+b,y1),(x0,y1-b)])
def path(pts,width):return L(pts).buffer(width/2,quad_segs=2,cap_style='flat',join_style='bevel')
def smooth(g,k=.68):return g.buffer(-k,quad_segs=2).buffer(k,quad_segs=2).simplify(.12,preserve_topology=True)
def bridge(g,k=.60):return g.buffer(k,quad_segs=2).buffer(-k,quad_segs=2).simplify(.14,preserve_topology=True)
x0=(-64,0);x1=(64,0);A=(37,34);B=(37,-34)
frame=box(-84,-60,84,60)
# 01 / 两个集合区，南北各一条主道，经中庭走第二入口
spawnW=room(-76,-12,-53,12,4)
spawnE=room(54,-11,76,11,3)
north=[x0,(-64,17),(-56,25),(-40,25),(-32,33),(-16,33),(-7,39),(8,39),(22,42),(29,42),A]
south=[x0,(-64,-17),(-56,-25),(-42,-25),(-30,-37),(-20,-37),(-13,-30),(1,-30),(12,-41),(31,-41),B]
middleW=[x0,(-45,0),(-38,7),(-28,7),(-21,0),(-14,0)]
middleE=[x1,(58,-6),(47,-6),(38,-7),(28,-7),(21,0),(12,0)]
circ=room(-20,-13,20,13,5)
clock=room(-7,-4.5,7,4.5,2.6)
cutA=[(-14,0),(-12,6),(-9,9),(15,9),(15,20),(30,20),(30,30),A]
cutB=[(-14,0),(-12,-6),(-9,-9),(15,-9),(15,-19),(37,-19),B]
eastA=[x1,(56,8),(50,8),(50,15),(57,22),(57,32),(47,32),A]
eastB=[x1,(56,-8),(50,-8),(50,-15),(57,-22),(57,-34),(47,-34),B]
rotateA=[(-24,33),(-24,22),(-13,22),(-13,9)]
rotateB=[(-24,-37),(-24,-18),(-13,-18),(-13,-9)]
# Single continuous walkable surface
wa=[spawnW,spawnE,path(north[:8],10.8),path(north[7:10],10),room(-55,18,-35,31),room(-33,26,-21,39),room(-12,32,11,53,4),
    path(south[:8],10.4),path(south[7:-1],9),room(-55,-31,-36,-18),room(-34,-44,-18,-31),
    room(-16,-40,4,-25,1.5),room(8,-46,26,-34,2),
    path(middleW,10.5),path(middleE,10.5),circ,
    path(cutA[3:-1],8),path(cutB[3:],8),path(rotateA,8),path(rotateB,8),
    path(eastA[:7],9),path(eastB[:7],9),room(26,-45,32,-41,.7),room(43,-12.5,57,12.5,2.5),room(47,-6,64,6,2),
    room(22,25,52,49,4),room(7,36,26,48,2),room(27,-47,50,-25,2),room(4,-48,20,-33,2.2)]
# four recessed cake bays
cakes=[(-50,36),(-50,-36),(66,18),(66,-18)]
for s in [1,-1]:
 wa+=[room(-54,26 if s>0 else -40,-46,40 if s>0 else -26,1.5),
      path([(54,18*s),(66,18*s)],7),room(62,14 if s>0 else -22,70,22 if s>0 else -14,1.5)]
# two additional optional neutral pickups
bonus=[(2,17),(-1,-17)]
for s in [1,-1]:
 offset=2 if s==1 else -1
 wa+=[room(offset-5,10 if s>0 else -21,offset+5,21 if s>0 else -10,2)]
boxes=[(-71,0),(71,0)]
lockers=boxes
# cover · short serial walls are different from freestanding decoration
obs=[clock,room(20,25,26,35,1),room(47,39,55,52,1),room(32,42,38,45.5,1),room(-4,42.5,4,48,1.4),room(19,-37.5,28.5,-24,.8),room(43.5,-49,54,-40,1),room(45,-32,52,-23,1),room(-7,-41,2,-34,1.5),room(13,-37,24,-30,1),room(16,-52,21,-46,1.2),room(55,-3,60,3,1.2)]
ground=smooth(bridge(U(wa).difference(U(obs)),.85),.63)
floor=ground.buffer(-.45,quad_segs=3)
named={'W':x0,'E':x1,'A':A,'B':B,'N':(-24,33),'S':(-24,-37),'MA':(-13,9),'MB':(-13,-9),'I':(15,9),'J':(15,-9)}
named.update({i:c for i,c in zip(['N1','S1','N2','S2','Q','R','W1','E1'],cakes+bonus+boxes)})
viaDeck=north[:7]+[(-3,37),(6,37),(14,42)]+north[8:]
routes={'A主路':viaDeck,'B主路':south,'A内路':middleW+cutA[1:],'B内路':middleW+cutB[1:],'东A':eastA, '东B':eastB,
        'A转B':rotateA+[(-13,-9)]+cutB[3:],'B转A':rotateB+[(-13,9)]+cutA[3:],
        '东中':middleE}

def bake_edges(g,plan):
    # Unity 的 XZ 纹理坐标原点为左下。每米 8 个样本，R 为到沿街建筑的距离，G 为柔和采光。
    import numpy as np
    sh.prepare(g)
    v=np.arange(960)[:,None]/8-60+.0625
    u=np.arange(1344)[None,:]/8-84+.0625
    def field(x,z):
        return sh.contains_xy(g,x,z).astype('float32')
    light=np.zeros((960,1344),np.float32)
    for i in range(1,13):
        t=i/12
        light+=field(u-t*4.5,v+t*2.2)/12
    # 无符号距离场，按米编码。只在可走地面内采样。
    src=field(u,v)
    d=np.where(src>.5,48.,0.)
    for _ in range(35):
        for offset,axis,cost in [(1,0,1),(-1,0,1),(1,1,1),(-1,1,1)]:
            np.minimum(d,np.roll(d,offset,axis)+cost,out=d)
        for sx in [-1,1]:
            for sy in [-1,1]:
                np.minimum(d,np.roll(d,(sy,sx),(0,1))+1.414214,out=d)
    dist=np.clip((d-.5)/48,0,1)
    # B 存储固定摊位的接触阴影，和陈列、实际通行轮廓使用相同的坐标。
    # 只计算每个物件周围的采样窗。柔和的下缘加短投影，不需要百余个透明投影面。
    shade=np.zeros_like(light)
    def imprint(x,z,w,d,angle,h):
        r=math.hypot(w,d)*.5+3
        a=slice(max(0,int((x+84-r)*8)),min(1344,int((x+84+r)*8)))
        b=slice(max(0,int((z+60-r)*8)),min(960,int((z+60+r)*8)))
        c,s=math.cos(math.radians(angle)),math.sin(math.radians(angle))
        dx=u[:,a]-x
        dz=v[b]-z
        radius=min(.39,.32*d,.32*w)
        def smudge(xx,zz,spread,shrink):
            du=np.maximum(0,abs(xx*c-zz*s)-w*.5*shrink+radius)
            dv=np.maximum(0,abs(xx*s+zz*c)-d*.5*shrink+radius)
            return np.exp(-np.square(np.maximum(0,np.sqrt(du**2+dv**2)-radius)/spread))
        edge=smudge(dx,dz,.29,.97)*.50+smudge(dx,dz,.591,.977)*.21
        cast=np.zeros_like(edge)
        for k in range(1,6):
            off=min(2.8,h)*k/5
            cast=np.maximum(cast,smudge(dx-.413*off,dz+.213*off,.26+.089*off,.97)*(1-.12*off))
        shade[b,a]=np.maximum(shade[b,a],np.minimum(1,edge+.456*cast))
    for v1 in plan['stalls']:imprint(v1['x'],v1['z'],v1['width'],v1['depth'],v1['yaw'],v1['height'])
    for index,pickup in enumerate(plan['pickup']):
        size=1.29 if index<6 else 1.48
        imprint(pickup['x'],pickup['y'],1 if index<2 else size,2.6 if index<2 else size,0,1.9 if index<2 else .76)
    for x,z,n in [(-55,0,10.87),(20,42,12.15),(23,-41.75,8.77)]:
        for side in (-1,1):imprint(x,z+side*(n*.5-.28),.61,.61,0,2.6)
    rg=np.stack([dist,light,shade],axis=-1)
    dest.with_name("Twin42Edges.bytes").write_bytes(np.rint(rg*255).astype('uint8').tobytes())

def export():
    assert floor.geom_type == 'Polygon'
    assert all(floor.contains(Point(v)) for v in named.values())
    assert all(floor.covers(L(v)) for v in routes.values())
    assert all(ground.contains(Point(v).buffer(7)) for v in [A,B])
    g=sh.orient_polygons(ground, exterior_cw=False)
    vertices=[]
    index={}
    def add(xz):
        key=tuple(round(k,4) for k in xz)
        if key not in index:
            index[key]=len(vertices)
            vertices.append({'x':key[0],'y':key[1]})
        return index[key]
    rings=[{'ids':[add(u) for u in ring.coords[:-1]]} for ring in [g.exterior,*g.interiors]]
    triangles=[]
    for t in sh.constrained_delaunay_triangles(g).geoms:
        a,b,c=[add(u) for u in t.exterior.coords[:-1]]
        # Unity 中 XZ 面的上法线为顺时针
        triangles.extend([a,c,b] if t.exterior.is_ccw else [a,b,c])
    tracks=[viaDeck[1:],south[1:],middleW[1:]+cutA[1:],middleW[1:]+cutB[1:],
            rotateA[1:]+[(-13,-9)]+cutB[3:],rotateB[1:]+[(-13,9)]+cutA[3:],
            [(-13,-9)]+rotateB[-2::-1]+south[5:],[(-13,9)]+rotateA[-2::-1]+viaDeck[5:],
            eastA[1:],eastB[1:],middleE[1:]]
    pts=lambda seq:[{'x':x,'y':y} for x,y in seq]
    for p in tracks:assert floor.covers(L(p)),p
    payload={'vertices':vertices,'triangles':triangles,'rings':rings,
             'pickup':pts(boxes+cakes+bonus),'paths':[{'p':pts(z)} for z in tracks]}
    from twin42_display import place_all
    spawns=[(s*x,z) for s in [-1,1] for x,z in [(64,-3.2),(64,3.2),(66,0),(64,6.15),(64,-6.15)]]
    payload['stalls']=place_all(ground,tracks+[north,south,middleW,eastA,eastB,middleE,rotateA,rotateB],
                               boxes+cakes+bonus,[A,B],spawns,True)
    # 开口仅在外圈。相同标记控制码头围栏、传送带和两侧的防越界扶手。
    ext=rings[0]['ids']
    windows=[]
    for a,b in zip(ext,ext[1:]+ext[:1]):
        u,v=vertices[a],vertices[b]
        x,z=(u['x']+v['x'])*.5,(u['y']+v['y'])*.5
        sector=0
        if abs(v['x']-u['x'])>5 and abs(v['y']-u['y'])<.05:
            if z>47 and x>-10:sector=1
            if z<-45 and x>6:sector=2
        windows.append(sector)
        if sector:print('码头' if sector==1 else '生产线',round(u['x'],1),round(v['x'],1),round(z,1))
    payload['openings']=windows
    dest.write_text(json.dumps(payload,ensure_ascii=False,separators=(',',':')),'utf8')
    bake_edges(g,payload)
    print(dest,len(vertices),len(triangles)//3)
    for i,r in enumerate([g.exterior,*g.interiors]):
        print(i,tuple(round(t,1) for t in r.bounds),round(r.length))
if __name__=='__main__':export()
