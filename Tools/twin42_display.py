"""双环街区街面陈列。位置是设计坐标，变更构图后可在离线生成时微调边缘间隙。
运行时只读取 Twin42Plan，所有朝向和落脚点固定，与库存无关。宽深沿各自的局部轴。"""
from shapely import box,Point,LineString,unary_union,prepare
from shapely.affinity import rotate
from math import sin,cos,radians,hypot
# 宽、深、可触及高度。高处的招牌和吸管不参与通行计算。
sizes={
    'BerryTrolley':(2.39,1.46,2.61),'BobaTrolley':(2.39,1.46,2.61),
    'TeaWagon':(3.08,1.81,2.46),'CakeCart':(3.6,1.91,2.54),'BunCart':(3.63,1.91,2.45),
    'CakeStand':(2.98,1.73,2.39),'TeaCart':(3.58,1.91,2.54),
    'CloudMacaron':(1.658,1.61,2.17),'Stack':(1.69,1.66,2.17),
    'H40Cargo':(1.53,1.10,1.29),'H40Garden':(2.86,1.09,1.22),'H40Belt':(11.68,1.47,.732),
    'H40Tank':(1.35,1.35,1.99),'H40Quay':(5.11,.38,1.035),'Waffle':(2.19,1.09,1.28),
    'Twin42Parfait':(1.62,1.64,2.08),'Twin42Float':(3.76,1.68,2.18),
    'Twin42Cocoa':(2.67,1.42,1.56),'Twin42Rolls':(2.59,1.63,1.19),
    'Twin42Sweets':(2.64,1.32,1.71),'Twin42Lemon':(1.37,1.36,1.31),
}
# 街区 / 模型 / x,z / 正面方向 / 缩放。每一组是有主题的陈列，按色块与剪影成组。
nodes=[
 ('西站','BobaTrolley',-56.2,-3.81,-65,1.09),
 ('西站','CloudMacaron',-55.32,-1.52,-40,.63),
 ('西站','Twin42Sweets',-55.5,3.21,-95,.89),
 ('西站','BerryTrolley',-67.71,8.85,124,.99),
 ('西站','Twin42Parfait',-65.21,9.3,85,.77),
 ('西站','BunCart',-67.9,-8.44,56,.89),
 ('西站','Twin42Lemon',-59.2,-9.45,-38,.83),
 ('西连廊','CakeStand',-45.2,-3.32,-38,.84),
 ('西连廊','Stack',-47.74,-3.78,-32,.71),
 ('西连廊','BerryTrolley',-36,10.65,205,1),
 ('西连廊','Twin42Sweets',-31.94,10.49,189,.88),
 ('西连廊','Twin42Lemon',-31,3.65,-62,.84),
 ('西连廊','Twin42Rolls',-22.9,-1.76,12,.89),
 ('西连廊','Twin42Parfait',-18.5,-3.07,-15,.78),
 ('北街','Twin42Rolls',-60.7,18,-105,.97),
 ('北街','CakeCart',-61.1,25.9,139,.89),
 ('北街','Stack',-57.5,26.9,154,.76),
 ('北街','Twin42Lemon',-54.8,21.14,30,.83),
 ('北街','Twin42Sweets',-49.35,20,-13,.97),
 ('北街','BobaTrolley',-43.4,28.54,208,1),
 ('北街','CloudMacaron',-43.86,20.43,-20,.82),
 ('北弯','BunCart',-32.8,36.3,185,.93),
 ('北弯','Twin42Lemon',-28.5,37.1,158,.93),
 ('北弯','Twin42Parfait',-28,29.39,7,.84),
 ('北弯','Waffle',-21.37,26.68,-90,.87),
 ('北弯','H40Garden',-17.61,19.38,0,.88),
 ('南街','H40Cargo',-61,-17.3,-62,1),
 ('南街','CakeStand',-62.05,-24.61,46,.94),
 ('南街','Twin42Rolls',-58.3,-26.11,10,.84),
 ('南街','Twin42Cocoa',-53.56,-21.34,-180,.85),
 ('南街','BunCart',-45,-19.86,-154,.93),
 ('南街','H40Tank',-41.65,-20.65,-177,.86),
 ('南街','CloudMacaron',-40.65,-30,22,.83),
 ('南弯','H40Garden',-34.01,-36.09,41,.82),
 ('南弯','TeaWagon',-27.97,-41.8,12,.99),
 ('南弯','Stack',-24.66,-42.39,64,.92),
 ('南弯','Twin42Rolls',-29.47,-32.85,169,.92),
 ('南弯','H40Cargo',-21.43,-28.12,-95,.86),
 ('南弯','Twin42Cocoa',-17.65,-15.98,174,.72),
 ('汽水港','H40Tank',-18.68,36.54,-151,.92),
 ('汽水港','BobaTrolley',-11.7,33.64,-26,1.1),
 ('汽水港','Twin42Lemon',-8.79,34.49,25,.91),
 ('汽水港','Twin42Float',-5.43,42.09,184,.83),
 ('汽水港','Twin42Parfait',-.54,33.87,-22,.76),
 ('汽水港','H40Cargo',4.07,41.22,187,1.04),
 ('汽水港','H40Tank',5.95,42.09,218,.90),
 ('汽水港','TeaWagon',8.55,36.02,-19,.93),
 ('汽水港','Twin42Rolls',9.88,45.36,201,.83),
 ('汽水港','Twin42Lemon',16.12,37.51,20,.94),
 ('汽水港','Twin42Float',21.93,46.38,178,.86),
 ('汽水港','H40Cargo',24.86,46.52,195,1.04),
 ('A厅','Twin42Sweets',27.61,37.14,50,.82),
 ('A厅','CloudMacaron',28.94,33.89,80,.77),
 ('A厅','BobaTrolley',43.73,45.02,211,1.18),
 ('A厅','Twin42Lemon',41.22,43.55,38,1.12),
 ('A厅','H40Cargo',46.12,37.39,-56,1.13),
 ('A厅','H40Tank',47.71,36.49,-60,1.06),
 ('A厅','Twin42Float',46.68,27.19,-42,1.03),
 ('A厅','Twin42Parfait',39.35,26.5,0,.73),
 ('检票口','Twin42Lemon',17.4,12.95,-100,.89),
 ('检票口','H40Cargo',18.36,22.73,160,.91),
 ('检票口','Waffle',22.44,17.44,17,.91),
 ('工厂','H40Cargo',-16.78,-38.33,11,.91),
 ('工厂','H40Belt',-8.92,-26.49,180,.78),
 ('工厂','H40Tank',-2.88,-26.72,-140,.84),
 ('工厂','Twin42Cocoa',-9.79,-35.04,-42,.86),
 ('工厂','Waffle',.55,-32.32,-13,.82),
 ('工厂','H40Garden',4,-29.56,-112,.98),
 ('工厂','H40Cargo',7.21,-39.4,-4,.91),
 ('工厂','Twin42Cocoa',8.8,-45.59,18,.94),
 ('工厂','H40Tank',12.08,-46.06,26,1.11),
 ('工厂','H40Cargo',16,-36.49,154,.92),
 ('工厂','H40Belt',20.39,-44.94,0,.67),
 ('工厂','H40Tank',26.86,-44.64,-37,.93),
 ('B厅','H40Cargo',30.43,-27.88,136,.97),
 ('B厅','Twin42Sweets',37.23,-44.39,12,.94),
 ('B厅','H40Tank',42.07,-43.17,-22,1.12),
 ('B厅','BunCart',46.08,-38.2,-30,.97),
 ('B厅','Twin42Rolls',43.59,-29.1,-119,.84),
 ('装箱口','Twin42Cocoa',17.22,-13.29,-90,.69),
 ('装箱口','H40Cargo',21.61,-21.74,-7,.93),
 ('装箱口','H40Tank',28.8,-16.47,138,.94),
 ('中庭','Twin42Rolls',-6.5,6.03,39,.78),
 ('中庭','Twin42Sweets',6.7,-5.46,141,.79),
 ('中庭','BerryTrolley',-8,-6.03,-139,.8),
 ('中庭','H40Garden',-3,11.44,176,.86),
 ('中庭','Twin42Lemon',5.89,11.53,-10,.82),
 ('中庭','H40Garden',3,-11.73,10,.85),
 ('中庭','Twin42Lemon',-6,-11.53,-10,.79),
 ('中庭','CakeStand',9.08,6.71,136,.86),
 ('中庭','Twin42Parfait',17.69,3.28,-115,.88),
 ('中庭','Stack',17.82,-3.66,-65,.84),
 ('东廊','TeaCart',32.4,-3.35,-149,.94),
 ('东廊','CloudMacaron',28.43,-4.39,-158,.8),
 ('东廊','H40Garden',36.27,-10.83,27,.94),
 ('东廊','Twin42Parfait',41.73,-4.49,-124,1),
 ('东廊','Twin42Sweets',47.46,2.03,68,1.03),
 ('东廊','Twin42Rolls',53.3,-.69,-100,.83),
 ('东廊','BobaTrolley',45.98,8.68,119,1),
 ('东廊','H40Tank',48.47,16.45,99,.84),
 ('东廊','H40Cargo',59.29,23.89,-97,.96),
 ('东廊','H40Garden',59.7,29.56,-97,.91),
 ('东廊','Twin42Sweets',53.44,29.68,82,.8),
 ('东廊','Twin42Cocoa',45.57,-9.58,53,.96),
 ('东廊','H40Tank',48.85,-16,105,.75),
 ('东廊','H40Cargo',55.14,-23,64,1),
 ('东廊','CakeCart',59.81,-28.68,-80,.8),
 ('东廊','H40Tank',59.12,-32.4,-32,.87),
 ('东廊','Waffle',54.42,-35.87,13,.81),
 ('东站','Twin42Parfait',62.36,9.18,-118,.78),
 ('东站','TeaWagon',70.4,8.46,-148,.95),
 ('东站','Stack',72.83,7.5,-174,.75),
 ('东站','BobaTrolley',69.47,-8.38,-8,1),
 ('东站','Twin42Lemon',66.57,-8.48,-32,1.06)
]

def footprint(p):
    x,z=p["x"],p["z"]
    a,b=p["width"]*.5,p["depth"]*.5
    return rotate(box(x-a,z-b,x+a,z+b),-p["yaw"])
def place_all(surface,tracks,pickup,sites,spawns,show=False):
    # 确保主引导线左右有足够的通行宽度，给两个任务圈和每个可拿道具留出操作空间。
    paths=unary_union([LineString(a) for a in tracks])
    safe=surface.buffer(-.49,quad_segs=2).difference(paths.buffer(1.48,quad_segs=3))
    start=unary_union([Point(x,z).buffer(1.9) for x,z in spawns])
    avoid=unary_union([Point(x,z).buffer(3.18,quad_segs=5) for x,z in pickup]+[Point(x,z).buffer(7.71,quad_segs=8) for x,z in sites]+[start])
    safe=safe.difference(avoid)
    prepare(safe)
    result=[];used=[];miss=[]
    steps=sorted([(i*.35,j*.35) for i in range(-8,9) for j in range(-8,9) if hypot(i,j)<8.3],key=lambda t:hypot(*t))
    for district,key,px,pz,yaw,k in nodes:
        ok=False
        for scale in [k,round(k*.84,3)]:
            w,d,h=(round(s*scale,3) for s in sizes[key])
            for dx,dz in steps:
                x,z=round(px+dx,3),round(pz+dz,3)
                obj=dict(area=district,id=key,x=x,z=z,yaw=yaw,scale=scale,width=w,depth=d,height=h)
                shape=footprint(obj)
                if not safe.covers(shape):continue
                if any(g.intersects(shape) for g in used):continue
                used.append(shape.buffer(.34,quad_segs=2))
                result.append(obj);ok=True;break
            if ok:break
        if not ok:miss.append((district,key,px,pz))
    free=surface.difference(unary_union([footprint(item) for item in result])).buffer(-.70,quad_segs=3)
    assert free.covers(paths)
    assert all(free.contains(Point(s)) for s in spawns+sites+pickup)
    if show:print('展示模型',len(result),'跳过装饰',len(miss),miss)
    return result
