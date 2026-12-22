# Blender 5.3 无界面构建。-b -P Tools/blender_berry_market.py -- models 或 cover [输出.png] [宽度] [采样]
# 同一套顶点色模型用于菜单布景、街道、人物特写和第一人称。每个 GLB 一张网格，一个材质。
import bpy
import os
import random
import sys
from functools import lru_cache
from math import pi, cos, sin, sqrt, radians as deg
from pathlib import Path
from mathutils import Vector as V, Euler, Matrix

PROJECT = Path(__file__).resolve().parents[1]
TOON = PROJECT / 'Assets/Resources/Toon'
OUT = TOON / 'Market'
args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['models']
if __name__ == "__main__" or bpy.app.background:
    bpy.ops.wm.read_factory_settings(use_empty=True)
else:
    args=["library"]  # MCP 导入只注册造型函数，不重置编辑器里的场景。
TAU = 2*pi
Z = V((0, 0, 1))
X = V((1, 0, 0))
Y = V((0, 1, 0))
cream, white, ink, plum = 'FFF1C9', 'FFFBF1', '231535', '512A60'
mint, teal, jade = '63FAD3', '14BDC0', '107D91'
pink, red, rose = 'FF91A8', 'E73155', 'FF4B76'
gold, honey, bun, dark = 'FFCE44', 'EF7926', 'EFA14C', '733138'
green, leaf, lilac, blue = '94DC41', '2DB57C', 'AC8BFF', '5283EC'
palette = [mint, gold, rose, blue, white]

@lru_cache(None)
def linear(h):
    return tuple(((int(h[i:i+2], 16) / 255 + .055) / 1.055)**2.4 for i in (0, 2, 4)) + (1,)

def turn(a=0, b=0, c=0):
    return Euler((deg(a), deg(b), deg(c))).to_matrix()

def material(name, glow):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bs = next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    bs.inputs['Roughness'].default_value = .31
    bs.inputs['Specular IOR Level'].default_value = .39
    attr = m.node_tree.nodes.new('ShaderNodeVertexColor')
    attr.layer_name = 'Sugar'
    m.node_tree.links.new(attr.outputs[0], bs.inputs['Base Color'])
    if glow:
        m.node_tree.links.new(attr.outputs[0], bs.inputs['Emission Color'])
        bs.inputs['Emission Strength'].default_value = glow
    return m

satin = material('Sugar', 0)
lamp = material('Lantern', 4.0)

class Batch:
    def __init__(self):
        self.verts, self.faces, self.cols = [], [], []

    def surface(self, grid, col, wrap=True):
        n = len(grid[0])
        st = len(self.verts)
        for i, row in enumerate(grid):
            self.verts.extend(row)
            self.cols.extend([linear(col)] * n)
            if i:
                for j in range(n if wrap else n-1):
                    a, b = st + (i - 1)*n + j, st + (i - 1)*n + (j+1)%n
                    self.faces.append((a, b, b+n, a+n))

    def obj(self, name, mat=satin):
        m = bpy.data.meshes.new(name)
        m.from_pydata(self.verts, [], self.faces)
        m.update()
        m.polygons.foreach_set('use_smooth', [True]*len(m.polygons))
        colors = m.color_attributes.new(name='Sugar', type='FLOAT_COLOR', domain='POINT')
        colors.data.foreach_set('color', [c for rgba in self.cols for c in rgba])
        m.materials.append(mat)
        ob = bpy.data.objects.new(name, m)
        bpy.context.collection.objects.link(ob)
        self.__init__()
        return ob

mesh = Batch()
I = Matrix.Identity(3)
def lathe(p, rings, col, rot=I, n=24, oval=1, wave=None):
    grid = []
    for i, (r, h) in enumerate(rings):
        row = []
        for j in range(n):
            a = TAU*j/n
            z = h + (wave(a, i) if wave else 0)
            row.append(V(p)+rot@V((r*cos(a), r*oval*sin(a), z)))
        grid.append(row)
    mesh.surface(grid, col)

def ball(p, r, col, rot=I, n=20):
    x, y, z = (r, r, r) if isinstance(r, (int,float)) else r
    angles = [pi*(i/(n//2)-.5) for i in range(n//2+1)]
    lathe(p, [(x*cos(a), z*sin(a)) for a in angles], col, rot, n, y/x)

def disk(p, r, h, col, rot=I, edge=.012, n=24, oval=1):
    e = min(edge, r*.48, h*.45)
    rings = [(0, -h/2)]
    for sign in (-1,1):
        for k in range(4):
            a = (-1 + k/3 if sign<0 else k/3)*pi/2
            rings.append((r-e + e*cos(a), sign*(h/2-e)+e*sin(a)))
    lathe(p, rings+[(0,h/2)], col, rot, n, oval)

def ring(p, r, t, col, rot=I, n=28, oval=1):
    lathe(p, [(r+t*cos(a*pi/4), t*sin(a*pi/4)) for a in range(9)], col, rot, n, oval)

def bar(a, b, r, col, n=12, cap=False):
    d = V(b)-V(a)
    if d.length < .000001: return
    rot = Z.rotation_difference(d).to_matrix()
    lathe((V(a)+V(b))*.5, [(0,-d.length/2),(r,-d.length/2),(r,d.length/2),(0,d.length/2)], col, rot, n)
    if cap:
        for p in [a, b]:
            ball(p,r,col,n=n)

def thread(points, r, col, n=10):
    grid = []
    u = Y
    for i, p in enumerate(points):
        d = (V(points[min(i+1,len(points)-1)])-V(points[max(i-1,0)])).normalized()
        if abs(u.dot(d))>.99: u=X
        v=d.cross(u).normalized()
        u=v.cross(d)
        grid.append([V(p)+r*(u*cos(TAU*j/n)+v*sin(TAU*j/n)) for j in range(n)])
    mesh.surface(grid,col)
    for p in [points[0], points[-1]]: ball(p,r,col,n=n)

def box(p, size, col, edge=.03, rot=I, detail=2):
    # 六个面共享一致的圆角轮廓，避免平面上的过渡法线向外鼓。
    e = min(min(size)*.48, edge)
    h = V(size)/2 - V((e,e,e))
    for k in range(3):
        for sign in (1,-1):
            a,b = (k+1)%3,(k+2)%3
            def ticks(axis):
                return [s*(h[axis]+e*j/detail) for s in (-1,1) for j in (range(detail,-1,-1) if s<0 else range(detail+1))]
            grid=[]
            for y in ticks(b):
                row=[]
                for x in ticks(a):
                    q = V((0,0,0))
                    q[k],q[a],q[b] = sign*(h[k]+e),sign*x,y
                    c=V([min(h[i],max(-h[i],q[i])) for i in range(3)])
                    row.append(V(p)+rot@(c+e*(q-c).normalized()))
                grid.append(row)
            mesh.surface(grid, col, False)

def star(p,r,col,rot=I):
    # 柔软的五角糖霜
    for i in range(5):
        a = -TAU*i/5
        d = rot@V((sin(a),0,cos(a)))
        bar(V(p)+d*r*.18,V(p)+d*r*.79,r*.235,col,12,True)
    ball(p,r*.54,col,n=14)

def berries(p,r):
    x,y,z=p
    ball(p,(r,r,r*1.17),red,n=20)
    for j in range(7):
        a=j*TAU/7
        ball((x+.4*r*cos(a),y+.4*r*sin(a),z+r),(r*.61,r*.24,r*.14),leaf,turn(0,12,j*360/7),n=12)
        for h in [-.4,.19,.68]:
            angle = a+h*.44
            t=r*sqrt(1-(h/1.17)**2)
            ball((x+t*cos(angle),y+t*sin(angle),z+r*h),(r*.074,r*.074,r*.12),cream,n=8)

def burger(p,r):
    p=V(p)
    disk(p+Z*(.09*r),r*.95,r*.22,bun,edge=r*.10,n=44)
    disk(p+Z*(.28*r),r*.98,r*.22,dark,edge=r*.08,n=44)
    disk(p+Z*(.41*r),r*.94,.095*r,red,edge=.045*r,n=36)
    for j in range(8):
        a=j*TAU/8
        ball(p+V((.79*cos(a),.79*sin(a),.488))*r,(.33*r,.45*r,.092*r),green,turn(10,5,45*j),n=20)
    for j in range(4):
        a=TAU*(j+.28)/4
        box(p+V((.88*cos(a),.88*sin(a),.42))*r,(.46*r,.48*r,.056*r),gold,.025*r,turn(0,37,360*(j+.28)/4+6))
    lathe(p,[(0,r*.53),(.94*r,.53*r),(1.022*r,.59*r),(r*1.03,r*.67)]+[(r*1.03*cos(j*pi/28),r*(.67+.52*sin(j*pi/28))) for j in range(1,15)],'F99732',n=56)
    rng=random.Random(7)
    for j in range(32):
        a,h = j*2.39996,sqrt((j+.5)/33)*.95
        v=V((1.03*h*cos(a),1.03*h*sin(a),.67+.52*sqrt(1-h*h)))
        ball(p+v*r,(.069*r,.029*r,.02*r),cream,turn(0,35*h,a*180/pi)@turn(0,0,rng.random()*180),n=12)

def donut(p,r,rot=I,frost=rose):
    p=V(p)
    ring(p,.665*r,.34*r,bun,rot,n=44)
    lathe(p,[(r*(.665+.36*cos(i*pi/13)),r*(.045+.36*sin(i*pi/13))) for i in range(14)],frost,rot,64,
          wave=lambda a,i: r*(.048*sin(9*a)+.045*cos(6*a)-.05)*max(0,1-i/4))
    for j in range(25):
        a=TAU*j/25
        b=pi*(.5+.24*sin(8*j))
        c=p+rot@V(((.665+.36*cos(b))*cos(a),(.665+.36*cos(b))*sin(a),.054+.36*sin(b)))*r
        ball(c,(.086*r,.032*r,.032*r),palette[j%5],rot@turn(0,90-180*b/pi,360*j/25)@turn(0,0,33*j),n=10)

def export(name):
    obj = mesh.obj(name)
    # glTF 的顶点色按线性空间保存，共用一个米白色表面。
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    OUT.mkdir(exist_ok=True)
    obj.data.materials.clear()
    bpy.ops.export_scene.gltf(filepath=str(OUT/(name+'.glb')),use_selection=True,
        export_format='GLB', export_vertex_color='ACTIVE', export_materials='NONE', export_animations=False)
    print('MARKET',name,len(obj.data.vertices))
    bpy.data.objects.remove(obj,do_unlink=True)


HATS = ['Burger','Onigiri','Pudding','Sushi','Cupcake','Donut']
COATS = [teal,'597EF7','7757CD','FF7144','FA4471','A053D9']
def hat(kind, p=(0,0,0), r=1):
    p=V(p)
    def at(x,y,z): return p+V((x,y,z))*r
    if kind=='Burger':
        burger(p,r)
    elif kind=='Donut':
        donut(at(0,0,.28),r,turn(9,-7),rose)
        berries(at(.22,-.22,.69),.26*r)
    elif kind=='Pudding':
        disk(at(0,0,.04),r,.12*r,cream,edge=.04*r,n=40)
        lathe(p,[(a*r,h*r) for a,h in [(0,.08),(.86,.08),(.895,.14),(.72,.81),(.65,.84),(0,.84)]],gold,n=40)
        lathe(p,[(a*r,h*r) for a,h in [(.772,.65),(.74,.8),(.67,.88),(0,.88)]],dark,n=64,
              wave=lambda a,i: -.2*r*(.5+.5*cos(a*9))**5 if not i else 0)
        berries(at(0,0,1.02),.21*r)
    elif kind=='Onigiri':
        for i in range(10):
            q=i/9
            ball(at(0,0,.2+.83*q),((.92-.65*q)*r,.58*r,.25*r),white,n=24)
        box(at(0,-.55,.35),(.6*r,.12*r,.69*r),ink,.06*r)
        for i in range(13):
            a=(i*.618)%1
            ball(at((-.6+.1*i)*(.7+a*.3),-.569,.65+.36*a),(.032*r,.024*r,.048*r),honey,turn(0,i*22),n=10)
    elif kind=='Sushi':
        box(at(0,0,.23),(1.77*r,1.32*r,.5*r),white,.22*r,detail=5)
        box(at(0,0,.62),(2*r,1.51*r,.36*r),'FF6B50',.167*r,detail=5)
        for s in (-1,1):
            for i in range(3):
                box(at(s*(.32+i*.23),0,.62),(.063*r,1.52*r,.377*r),cream,.03*r,turn(0,0,10*s))
        box(at(0,0,.43),(.46*r,1.57*r,.85*r),ink,.16*r,detail=4)
    else:
        disk(at(0,0,.19),.87*r,.42*r,rose,edge=.1*r,n=36)
        for i in range(22):
            a=i*TAU/22
            bar(at(.73*cos(a),.73*sin(a),.05),at(.88*cos(a),.88*sin(a),.46),.08*r,pink,12,True)
        for i in range(4):
            ring(at(0,0,.52+i*.19),(.71-i*.18)*r,.22*r,[mint,white,pink,cream][i],n=36)
        berries(at(0,0,1.35),.245*r)

def smile(p,r,expression):
    p=V(p)
    def at(x,y,z): return p+V((x,y,z))*r
    for s in (-1,1):
        if expression==1 and s==1:
            thread([at(.42,-.17,.17),at(.25,-.19,.075),at(.41,-.17,.005)],.042*r,ink)
        else:
            ball(at(.34*s,-.17,.065),(.092*r,.076*r,.174*r),ink,n=24)
            ball(at(.34*s-.018,-.241,.135),(.031*r,.017*r,.043*r),white,n=14)
        ball(at(.59*s,-.149,-.105),(.13*r,.032*r,.066*r),pink,n=18)
    if expression==2:
        ball(at(0,-.185,-.14),(.094*r,.055*r,.09*r),ink)
    else:
        thread([at(.112*sin(a/6),-.211,-.09-.066*cos(a/6)) for a in range(-8,9)],.025*r,ink)

def chef(i, posed=False):
    # 与游戏现有六顶招牌帽及英雄一一对应。模型正面朝 -Y。
    col=COATS[i]
    accent=[red,teal,rose,teal,mint,gold][i]
    for s in [-1,1]:
        foot=V((s*.445,.04,.215))
        if posed and s==-1: foot=V((-.65,-.27,.38))
        bar(foot,(s*.27,0,1),.21,plum,20)
        ball(foot,(.31,.44,.226),col,turn(0,0,s*15),n=26)
        ball(foot+V((0,-.032,-.09)),(.33,.46,.126),cream,turn(0,0,s*15),n=26)
        ball(foot+V((s*.06,-.213,.104)),(.244,.256,.104),accent,n=20)
    ball((0,0,1.765),(1,.827,1.403),col,n=52)
    ball((0,-.137,1.073),(.75,.693,.625),cream,n=36)
    ball((0,-.139,1.076),(.646,.715,.483),accent,n=32)
    box((0,-.848,1.07),(.42,.064,.346),cream,.032)
    star((0,-.892,1.07),.135,honey)
    for s in [-1,1]:
        ball((s*.392,-.735,1.338),.074,gold)
        hand=V((s*1.017,-.6,1.236))
        elbow=V((s*1.06,-.045,1.32))
        if posed and i==0:
            hand=V((s*.70,-1.125,1.196+s*.156))
            elbow=V((s*1.05,-.46,1.275))
        elif posed and s==1:
            hand=V((1.295,-.395,2.24))
            elbow=V((1.172,-.089,1.705))
        bar((s*.69,0,1.79),elbow,.222,col,20,True)
        bar(elbow,hand,.205,col,20)
        d = (hand-elbow).normalized()
        disk(hand-d*.235,.244,.135,accent,Z.rotation_difference(d).to_matrix(),.039)
        ball(hand,(.271,.26,.292),white,n=26)
        ball(hand+V((-.19*s,-.059,.137)),.137,white)
        for k in [-1,0,1]:
            ball(hand+V((k*.105,-.176,.04)),(.077,.09,.167),cream,n=14)
    ring((0,0,1.662),.897,.174,accent,turn(0,-5),48,.835)
    ring((0,0,1.627),.946,.098,accent,turn(0,6),48,.84)
    for a in [15,65]:
        ball((.83+.15*sin(deg(a)),-.603,1.463-.25*cos(deg(a))),(.14,.104,.36),accent,turn(0,-a,0))
    ball((.776,-.65,1.58),.176,accent)
    ball((.788,-.8,1.608),.085,gold)
    ball((0,-.648,2.243),(.809,.21,.586),jade if i==0 else plum,n=42)
    ball((0,-.69,2.24),(.781,.21,.558),white,n=48)
    smile((0,-.712,2.24),.91,[0,2,0,1,0,1][i])
    disk((0,0,2.931),.736,.141,accent,edge=.064,n=48)
    ring((0,0,2.941),.723,.027,cream,n=40)
    hat(HATS[i], (0,0,2.966), .858)

def lantern(pos, r, col=red):
    x,y,z=pos
    ball(pos,(r,r,r*1.26),col,n=20)
    for s in [-1,1]:
        disk((x,y,z+s*r*1.18),.513*r,.21*r,plum,edge=.03*r,n=14)
        ring((x,y,z+s*r*1.07),.535*r,.065*r,gold,n=16)
    for i in [-2,-1,0,1,2]:
        ring((x,y,z+r*i*.37),r*sqrt(1-(.37*i/1.26)**2),r*.034,'C83647',n=20)
    bar((x,y,z-r),(x,y,z-r*1.8),.051*r,gold)
    ball((x,y,z-r*1.88),(.145*r,.145*r,.35*r),gold,n=10)


def setprop(obj, pos, rot, scale=1):
    obj.location=pos
    obj.rotation_mode="XYZ"
    obj.rotation_euler=rot.to_euler()
    obj.scale=(scale,)*3
    return obj

def cover():
    scene=bpy.context.scene
    rng=random.Random(537)
    def aim(o,p): o.rotation_euler=(V(p)-o.location).to_track_quat('-Z','Y').to_euler()
    bpy.ops.object.camera_add(location=(0,-11.75,2.85))
    cam=bpy.context.object
    scene.camera=cam
    cam.data.lens=44
    aim(cam,(0,0,1.94))
    cam.data.dof.use_dof=True
    cam.data.dof.focus_distance=10.66
    cam.data.dof.aperture_fstop=.44
    cam.data.dof.aperture_blades=7
    scene.world=bpy.data.worlds.new('黄昏')
    scene.world.color=(.20,.115,.38)
    # 屋顶的三位招牌食客
    for k,x,y,z,s,a in [(1,-.47,.62,.02,.708,-13),(5,3.31,.82,.02,.71,10),(0,1.516,-.77,.05,1,9)]:
        chef(k,True)
        setprop(mesh.obj(HATS[k]),(x,y,z),turn(0,-5 if k==0 else 4,a),s)
    # 直接复用美食模型的静态网格，不加载动画。
    bpy.ops.import_scene.gltf(filepath=str(TOON/'FoodGuns'/'SMG7.glb'),import_pack_images=False)
    top=bpy.data.objects.get('AnimRoot')
    top.animation_data_clear()
    setprop(top,(.758,-1.94,1.01),turn(0,-13,0)@turn(-2,0,85),5.18)
    # 糖果路面和路缘
    box((0,11,-.28),(28,36,.47),'5D446F',.05)
    for j in range(-4,17):
        for k in range(-7,8):
            x=k*1.634+.817*(j%2)
            box((x,j*1.22,-.055),(1.62,1.21,.103),rng.choice(['BC6D86','CE7782','D08088','DA898C']),.025,detail=1)
    for s in [-1,1]:
        for i in range(9):
            box((s*4.4,i*1.5,.19),(.65,1.484,.39),[rose,cream][i%2],.08)
    for i in range(165):
        x,y=rng.uniform(-5.4,5.4),rng.uniform(-4,6)
        box((x,y,.012),(.114,.05,.023),rng.choice(palette),.011,turn(0,0,i*117),1)
    mesh.obj('街面')
    # 两侧糖果店，层层退远的挑檐、奶油帘、圆窗
    for s in [-1,1]:
        for j in range(4):
            x,y=s*(6.16+j*.43),j*4.15+1.54
            col=[rose,teal,blue,honey][(j+(1 if s<0 else 0))%4]
            box((x,y,3.2),(3.25,4,6.5),plum,.16)
            box((x,y,2.24),(3.38,4,4.5),col,.18)
            box((x,y-2,2.35),(2.88,.09,2.55),ink,.068)
            box((x-s*1.65,y,2.14),(.36,3.69,2.93),ink,.093)
            for a in range(4):
                t = y-1.56+a*.83
                for b in range(2):
                    box((x-s*1.79,t,1.8+b*1.32),(.115,.754,1.18),['FF9A5C','FEA456','FFE3A1','ED6E5B'][(a+b)%4],.047)
                for u in range(2):
                    ball((x-s*1.905,t+u*.36,1.17),(.122,.137,.312),rng.choice(palette))
            for a in range(10):
                t=y-1.8+a*.4
                stripe=cream if a%2 else col
                box((x-s*2.01,t,3.38),(1.218,.4,.12),stripe,.047,turn(0,-s*22))
                ball((x-s*2.55,t,3.11),(.094,.204,.207),stripe)
            box((x-s*1.952,y,.8),(.7,4.3,.173),cream,.05)
            box((x-s*1.76,y,4.765),(.22,3.6,.91),col,.1)
            for a in range(7): ball((x-s*1.891,y-1.56+a*.52,4.993),.073,cream)
            lantern((x-s*2.10,y-1.4,2.73),.33)
            for a in range(6): ball((x-s*1.671,y-1.57+.64*a,5.72),(.123,.254,.49),gold)
            if j%2: donut((x-s*1.962,y,4.75),.782,turn(74,0,-s*48),pink)
            else: burger((x-s*1.66,y,4.36),.823)
    for i in range(40):
        x=rng.uniform(-18,18)
        y=rng.uniform(17,36)
        h=rng.uniform(1.5,6.4)
        col=rng.choice(['634880','985284','C7688C','A45473','834A97'])
        box((x,y,h/2),(2.34,2,h),col,.126,detail=1)
        for j in range(12):
            box((x-.75+.515*(j%4),y-1,h-2.4+.83*(j//4)),(.30,.08,.54),rng.choice([honey,cream,col]),.038,detail=1)
    mesh.obj('甜品街')
    # 远景霞光
    sky=bpy.data.materials.new('晚霞')
    sky.use_nodes=True
    tree=sky.node_tree
    tex=tree.nodes.new('ShaderNodeTexCoord')
    sep=tree.nodes.new('ShaderNodeSeparateXYZ')
    ramp=tree.nodes.new('ShaderNodeValToRGB')
    ramp.color_ramp.elements.remove(ramp.color_ramp.elements[1])
    for j,(k,c) in enumerate([(0,'FFDC99'),(.295,'FF9F67'),(.46,'FA4D81'),(.64,'7338A9'),(1,'342057')]):
        e=ramp.color_ramp.elements.new(k) if j else ramp.color_ramp.elements[0]
        e.color=linear(c)
    em=tree.nodes.new('ShaderNodeEmission')
    em.inputs[1].default_value=1.9
    for a,b in [(tex.outputs['Generated'],sep.inputs[0]),(sep.outputs[2],ramp.inputs[0]),(ramp.outputs[0],em.inputs[0]),(em.outputs[0],tree.nodes.get('Material Output').inputs[0])]:
        tree.links.new(a,b)
    box((0,40,8),(84,.35,27),cream)
    mesh.obj('Sky',sky)
    # 成串灯泡和糖纸
    for j,(y,h,sag) in enumerate([(2.3,5.39,.96),(5.8,5.8,1.04),(9.8,6.4,2.39),(14,7.28,2.4)]):
        def cable(x): return (x,y+.16*x,h-sag*(1-(x/5)**2)+x*(.09 if j%2 else -.14))
        thread([cable(k*.25) for k in range(-23,24)],.018,ink,8)
        for k in range(-9,10):
            x=k*.574
            p=V(cable(x))
            bar(p,p-Z*.127,.041,ink)
            if k in (-6,0,6) and j in (0,2):
                lantern(p-Z*.427,.257)
        mesh.obj('灯笼')
        for k in range(-9,10):
            if k in (-6,0,6) and j in (0,2): continue
            ball(V(cable(k*.574))-Z*.175,.096,[gold,'FFDF9E','FF8854'][k%3],n=16)
        mesh.obj('夜市串灯',lamp)
    for i in range(35):
        x,y,z=rng.uniform(-5,5),rng.uniform(.1,4),rng.uniform(.4,5.7)
        box((x,y,z),(.061,.023,.186),rng.choice(palette),.01,turn(i*33,i*39,i*71))
    for x,y,z,r in [(3.16,.302,3.63,.34),(-.4,.12,3.68,.246),(.188,-1.2,3.36,.14),(2.96,-1.47,2.49,.17)]:
        star((x,y,z),r,gold,turn(5,28,11))
    mesh.obj('糖纸')
    def light(p,target,power,col,sz):
        bpy.ops.object.light_add(type='AREA',location=p)
        o=bpy.context.object
        o.data.energy=power
        o.data.color=linear(col)[:3]
        o.data.shape='DISK'
        o.data.size=sz
        aim(o,target)
    light((-3,-5,7),(1,0,1.93),760,'FFF0E5',4.7)
    light((5.5,-5,3.3),(1,0,1.5),303,'C3DFFF',3.7)
    light((3,2.4,5),(1,0,1.73),1520,'FF9E55',3.6)
    light((-3,.5,4.7),(1,0,2),765,'FE699C',2.6)
    light((1,9,7),(0,4,0),1650,'FF9580',5)
    scene.render.engine='CYCLES'
    prefs=bpy.context.preferences.addons['cycles'].preferences
    for kind in ['OPTIX','CUDA']:
        if kind not in [x[0] for x in prefs.get_device_types(bpy.context)]: continue
        prefs.compute_device_type=kind
        prefs.refresh_devices()
        for dev in prefs.devices: dev.use = dev.type==kind
        if any(dev.use for dev in prefs.devices):
            scene.cycles.device='GPU'
            break
    scene.cycles.max_bounces=5
    scene.cycles.samples=int(args[3]) if len(args)>3 else 48
    scene.cycles.use_denoising=True
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
    scene.render.resolution_x=int(args[2]) if len(args)>2 else 2560
    scene.render.resolution_y=scene.render.resolution_x*9//16
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'
    scene.render.image_settings.color_mode='RGB'
    scene.render.filepath=args[1] if len(args)>1 else str(OUT/'MarketDusk.png')
    bpy.ops.render.render(write_still=True)

if args[0]=='cover':
    cover()


# 迷你甜品公仔。原点是装饰底座。正脸向后，玩家能在手套上方看见。
def token(i):
    coats = [red, 'F9889B', honey, jade, rose, 'FFDC90', lilac]
    hue = coats[i]
    # 糖果珐琅底托、双层包边和小铆钉
    disk((0,0,.105),.935,.23,ink,edge=.097,n=28)
    disk((0,0,.23),.996,.175,gold,edge=.061,n=32)
    ring((0,0,.295),.918,.055,cream)
    disk((0,0,.32),.838,.125,hue,edge=.044)
    for j in range(12):
        a=j*TAU/12
        ball((.94*cos(a),.94*sin(a),.206),.053,white,n=8)
    if i==2:
        # 爆米花纸筒与溢出的玉米花
        lathe((0,0,0),[(.56,.33),(.75,1.26),(.71,1.36),(0,1.36)],cream,n=28)
        for j in range(8):
            a=j*pi/4
            box((.643*cos(a),.643*sin(a),.846),(.05,.26,.988),red,.024,turn(0,11,j*45))
        ring((0,0,1.302),.735,.079,red)
        for j in range(14):
            a=j*2.39996
            d=.67*sqrt(j/14)
            ball((d*cos(a),d*sin(a),1.733-.48*d),(.25,.294,.252),[gold,cream,'FFEC86'][j%3],n=12)
    elif i==3:
        hat('Onigiri',(0,0,.37),.86)
        disk((0,0,.46),.631,.231,ink)
    elif i==6:
        for j in range(3):
            disk((0,0,.52+j*.315),.806,.362,[pink,white,lilac][j],edge=.158)
        berries((.13,.04,1.475),.311)
    else:
        ball((0,0,.964),(.804,.756,.692),hue,n=28)
        if i in (0,4):
            for j in range(6):
                a=j*TAU/6
                ball((.31*cos(a),.31*sin(a),1.586),(.414,.134,.084),green,turn(0,12,j*60),n=12)
            bar((0,0,1.6),(.102,0,1.895),.072,leaf,12,True)
            if i==4:
                for s in (-1,1):
                    ball((s*.27,-.424,1.638),(.283,.137,.185),gold,turn(0,-16*s),n=14)
                ball((0,-.52,1.625),.13,red,n=14)
        elif i==1:
            disk((0,0,1.418),.758,.15,cream,edge=.064)
            ring((0,0,1.467),.744,.071,mint)
            bar((0,0,1.3),(.295,0,2.01),.104,mint)
            for j in range(6):
                a=j*TAU/6
                ball((.601*cos(a),.601*sin(a),.541),.148,plum,n=14)
            star((-.571,-.44,1.43),.201,gold)
        else:
            for j in range(9):
                a=TAU*j/9
                ball((.27*cos(a),.27*sin(a),1.49),(.374,.134,.133),cream,turn(0,26,j*40),n=12)
            ball((0,0,1.609),.178,cream,n=14)
    z=.92 if i!=3 else .796
    y=-[.714,.714,.68,.501,.714,.714,.798][i]
    ball((0,y,z),(.554,.116,.383),white,n=24)
    smile((0,y-.012,z),.535,[0,1,0,2,0,1,0][i])

def sweets(j,at,r):
    x,y,z=at
    if j==0:
        for i in range(3):
            disk((x,y,z+r*(.165+.299*i)),r,.32*r,[rose,cream,pink][i],edge=.095*r,n=16)
        berries((x,y,z+1.06*r),.31*r)
    elif j==1:
        lathe(at,[(0,0),(r*.56,0),(r,.83*r),(.923*r,.87*r),(0,.84*r)],red,n=18)
        for k in range(3):
            ball((x+r*(k-1)*.46,y,z+.83*r),r*.387,[cream,green,gold][k],n=10)
        for k in range(2): bar((x,y,z+.5*r),(x+r*(.61+k*.43),y,z+2*r),r*.054,dark,8)
    else:
        lathe(at,[(0,0),(r*.611,0),(r*.85,r*1.67),(0,r*1.67)],'E6A161',n=16)
        for k in range(5):
            ball((x+r*.637*cos(k*TAU/5),y+r*.637*sin(k*TAU/5),z+.37*r),.138*r,ink,n=8)
        disk((x,y,z+1.686*r),r*.902,.215*r,cream,n=14)
        bar((x,y,z+1.78*r),(x+r*.34,y,z+2.52*r),r*.115,teal,8)

def display(j):
    # 2.4 m 宽橱窗贴在旧掩体立面，台面仍是原高度。
    color=[rose,red,teal][j]
    box((0,0,.5),(2.4,.077,1),plum,.034,detail=1)
    box((0,-.035,.54),(2.29,.076,.79),[dark,'813139',jade][j],.03,detail=1)
    for s in [-1,1]:
        box((s*1.147,-.07,.531),(.106,.134,.88),color,.032,detail=1)
        box((s*1.037,-.079,.54),(.032,.03,.816),gold,.014,detail=1)
    for h in [.103,.901]:
        box((0,-.11,h),(2.382,.167,.13),color,.041)
        box((0,-.197,h+.021),(2.281,.02,.03),cream,.008,detail=1)
    for i in range(6):
        x=(i-2.5)*.349
        disk((x,-.116,.192),.17,.042,cream,n=12)
        sweets(j,(x,-.135,.206),.141)
        box((x,-.237,.147),(.168,.018,.081),gold,.009,detail=1)
        ball((x,-.104,.819),.041,cream,n=8)
    for k in range(12):
        ball(((k-5.5)*.18,-.124,.78),(.092,.063,.117),cream if k%2 else color,n=10)

def window():
    # 欧包形窗框 + 对开百叶 + 窗台花箱
    box((0,0,0),(2.46,.125,1.943),dark,.05)
    box((0,-.05,0),(2.33,.136,1.831),cream,.052)
    for s in [-1,1]:
        box((s*.544,-.134,0),(.99,.06,1.65),plum,.026)
        for h in [-.309,.546]:
            box((s*.544,-.17,h),(.89,.032,.864 if h<0 else .43),'FFB574' if s<0 else 'FFDA92',.016)
        for k in range(4):
            box((s*.542,-.203,.154+k*.166),(.968,.06,.135),[rose,pink][k%2],.023,turn(-20))
    box((0,-.156,-.937),(2.58,.446,.126),cream,.046)
    box((0,-.33,-.872),(2.12,.232,.315),jade,.047)
    box((0,-.44,-.741),(2.22,.111,.085),mint,.027)
    for i in range(8):
        x=(i-3.5)*.25
        ball((x,-.36,-.65+.086*sin(i*2)),(.183,.14,.176),[green,leaf][i%2],n=10)
        ball((x,-.49,-.6+.117*sin(i*2)),.075,[cream,pink,gold][i%3],n=8)

def cart():
    # 车体正面朝本地 +Z，半身掩体、车轮、伞盖、价签和灯泡为同一网格。
    box((0,0,.657),(2.19,1.087,.876),honey,.073)
    box((0,0,1.115),(2.286,1.154,.098),cream,.046)
    for s in [-1,1]:
        for x in [-.81,.81]:
            disk((x,.55*s,.26),.26,.126,ink,turn(90),n=22)
            disk((x,.614*s,.26),.176,.021,red,turn(90),n=20)
            ring((x,.635*s,.26),.164,.025,cream,turn(90))
            ball((x,.647*s,.26),.057,gold,n=12)
        box((0,.542*s,.734),(2.212,.052,.441),red,.022)
        for i in range(9): box(((i-4)*.235,s*.571,.74),(.116,.024,.386),rose,.011,turn(0,-15),1)
        disk((0,.585*s,.734),.303,.064,gold,turn(90),n=28)
        star((0,.644*s,.734),.19,cream)
        box((s*1.009,.405,1.777),(.076,.079,1.32),red,.03)
        lantern((s*1.035,-.411,1.93),.163)
        box((0,s*.223,1.197),(1.885,.396,.065),dark,.029)
        for i in range(6):
            sweets(1 if s==1 else i%3,((i-2.5)*.31,s*.23,1.227),.136)
    for i in range(10):
        x=(i-4.5)*.241
        c=cream if i%2 else red
        box((x,0,2.352),(.242,1.441,.166),c,.05,turn(6))
        ball((x,-.669,2.214),(.125,.083,.159),c,n=16)
        ball((x,-.554,2.103),.046,gold,n=12)
    box((0,-.108,2.661),(1.813,.125,.582),red,.052)
    box((0,-.172,2.661),(1.696,.056,.47),plum,.023)
    for s in [-1,1]:
        for i in range(3): ball((s*.766,-.202,2.535+i*.128),.037,gold,n=10)
        for j in range(11): ball(((j-5)*.14,-.194,2.661+s*.232),.025,cream,n=8)

def marquee(j):
    col=[rose,red,teal][j]
    box((0,0,0),(2.54,.12,.814),plum,.055)
    box((0,-.048,0),(2.48,.102,.738),col,.049)
    box((0,-.102,0),(2.29,.086,.575),ink,.037)
    for i in range(13):
        for s in [-1,1]: ball(((i-6)*.18,-.102,s*.326),.035,cream,n=8)
    for s in [-1,1]:
        for h in [-.2,0,.2]: ball((s*1.178,-.1,h),.035,gold,n=8)
    sweets(j,(.925,-.201,-.155),.148)
    star((-.942,-.19,0),.111,gold)

def pendant():
    bar((0,0,0),(0,0,-.251),.024,plum)
    lathe((0,0,-.234),[(.352,-.249),(.354,-.207),(.174,-.027),(.098,.06),(0,.06)],rose,n=24)
    ring((0,0,-.479),.346,.028,gold)
    ball((0,0,-.48),.164,'FFF3A2',n=16)

def models():
    for i,name in enumerate(HATS):
        chef(i)
        export('Chef_'+name)
        hat(name,r=.382)
        export('Hat_'+name)
    for i,code in enumerate(['P9','SMG7','AR9','LMG2','DMR3','FS12','BR5']):
        token(i)
        export('Charm_'+code)
    for j in range(3):
        display(j)
        export('Display'+str(j))
        marquee(j)
        export('Marquee'+str(j))
    window()
    export('Window')
    cart()
    export('Cart')
    pendant()
    export('Pendant')
    lantern((0,0,-.284),.225)
    export('Lantern')

if args[0]=='models':
    models()


def toppings():
    # 第二层造型以原模型坐标制作，布丁色彩和糖霜亮面不随室内的彩灯变黄。
    rough = random.Random(35)
    def dot(x,d,h,r,c):
        ball((x,-d,h),r,c,n=12)

    # 番茄酱瓶，双层挤酱和罗勒叶。
    for z,col in [(.109,cream),(.114,gold)]:
        thread([(.016*sin(i*.48),-.115-.002*i,z) for i in range(37)],.0038,col)
    for s in [-1,1]:
        ball((s*.012,-.153,.117),(.011,.019,.005),green,turn(0,s*18,24*s),n=14)
    export('Top_P9')

    # 奶茶杯的嵌线、星糖、珍珠和夹心饼干。
    for r,h,col in [(.062,.101,mint),(.062,.108,cream)]:
        ring((0,-.145,h),r,.003,col,n=40)
    for i in range(14):
        a=TAU*i/14
        dot(.055*cos(a),.145+.055*sin(a),.116,.0053,[plum,white,gold][i%3])
    for k in range(5):
        a=TAU*k/5
        dot(.037*cos(a),.145+.036*sin(a),.132,.0068,plum)
    rot=turn(78,15,28)
    p=V((.035,-.165,.144))
    for i in [-1,0,1]: disk(p+rot@Z*i*.005,.022,.0058,cream if i==0 else dark,rot,.002,n=22)
    star(p+rot@Z*(-.008),.011,gold,turn(-8,-11,28))
    export('Top_SMG7')

    # 红白纸桶顶的奶油玉米，随原顶盖弹动。
    for i in range(19):
        angle=i*2.4
        d=.041*sqrt(i/19)
        p=V((d*cos(angle),-.104+d*sin(angle)*1.3,.189-d*.52))
        for j in range(3):
            ball(p+V((.006*cos(j*2.1),.006*sin(j*2.1),.003*j)),(.009,.01,.01),
                rough.choice([cream,'FFEC82',white]),n=10)
    export('Top_AR9')

    # 回转寿司，三文鱼纹理与饭团装饰。
    box((0,-.052,.128),(.068,.066,.016),'FD6942',.008,turn(0,0,10))
    for j in [-1,0,1]:
        box((j*.021,-.052,.135),(.005,.065,.003),cream,.001,turn(0,0,14))
    for i in range(12):
        dot(rough.uniform(-.027,.027),rough.uniform(.029,.071),.138,(.0021,.003,.0014),ink)
    box((0,-.05,.13),(.012,.071,.019),ink,.003,turn(0,0,9))
    for j in range(3):
        dot(.018-j*.006,.047,.142+j*.002,.006,green)
    export('Top_LMG2')

    # 山楂糖衣上一片带白瓤的柑橘糖。
    rot=turn(-90)
    center=V((0,.023,.128))
    disk(center,.035,.011,'FF9B22',rot,.004,n=40)
    disk(center+Y*.006,.031,.004,cream,rot,.002,n=36)
    disk(center+Y*.009,.028,.003,gold,rot,.001,n=36)
    for j in range(4):
        d=V((.028*cos(j*pi/4),0,.028*sin(j*pi/4)))
        bar(center+Y*.011-d,center+Y*.011+d,.0016,white,8)
    dot(0,-.036,.128,.005,cream)
    for j in [-1,1]:
        ball((j*.013,.021,.161),(.019,.005,.009),green,turn(0,-j*24,0),n=14)
    export('Top_DMR3')

    # 竹笼盖上的豆沙包褶与葱花。
    for j in [-1,1]:
        p=V((.03*j,-.042,.113))
        ball(p,(.019,.019,.017),cream,n=18)
        for k in range(8):
            a=k*pi/4
            ball(p+V((.009*cos(a),.009*sin(a),.013)),(.011,.004,.004),white,turn(0,31,k*45),n=10)
        for k in range(3):
            box(p+V((.004*k-.004,.001*k,.017)),(.004,.007,.003),leaf,.001,turn(0,0,k*61),1)
    export('Top_FS12')

    # 裱花袋的草莓、奶油花和糖针。
    for i in range(6):
        d=.073+i*.017
        for j in range(6):
            a=TAU*j/6
            dot(.013*cos(a),d+.007*sin(a),.073+.007*sin(i*.76),(.012,.007,.009),pink if j%2 else white)
    berries((0,-.117,.096),.019)
    for i in range(21):
        dot(rough.uniform(-.017,.017),rough.uniform(.077,.151),.083,(.003,.004,.002),palette[i%5])
    export('Top_BR5')

if args[0] in ('models','toppings'):
    toppings()


# 门店内墙挂板、甜点纹章与训练营饼干。只有装饰网格，保留原关卡的游戏逻辑。
def panels(j):
    bg=[rose,'F35331','00BCAD'][j]
    border=[plum,dark,jade][j]
    # 左边为食物浅浮雕，右边给场景文字留出位置。
    box((0,0,0),(2.39,.13,1.31),border,.052)
    box((0,-.042,0),(2.30,.12,1.22),cream,.054)
    box((0,-.086,0),(2.215,.098,1.128),ink,.043)
    for side in [-1,1]:
        box((side*1.05,-.10,.668),(.12,.11,.13),bun,.026)
        ball((side*1.05,-.182,.639),.036,gold,n=8)
    # 挂旗沿、圆牌、价格签
    front=turn(90)
    for k in range(13):
        x=.172*(k-6)
        box((x,-.177,.522),(.173,.111,.155),bg if k%2==0 else white,.039,detail=1)
        ball((x,-.175,.459),(.087,.052,.081),bg if k%2==0 else white,n=8)
    disk((-.603,-.137,-.065),.406,.058,bg,front,n=32)
    ring((-.603,-.171,-.065),.365,.019,cream,front)
    sweets(j,(-.603,-.182,[-.251,-.244,-.301][j]),[.23,.216,.198][j])
    for h in [.051,-.207]:
        box((.428,-.14,h),(1.06,.024,.018),border,.005,detail=1)
        ball((-.102,-.174,h+.104),.033,bg,n=8)
        ball((.905,-.174,h+.104),.031,gold,n=8)
    export('Board'+str(j))
    # 圆形墙章
    disk((0,0,0),.706,.109,border,front,n=32)
    disk((0,-.047,0),.663,.072,cream,front,n=32)
    disk((0,-.083,0),.575,.061,bg,front,n=32)
    for i in range(20):
        a=TAU*i/20
        ball((.617*cos(a),-.082,.617*sin(a)),.027,bg,n=8)
    sweets(j,(0,-.161,[-.29,-.318,-.392][j]),[.382,.359,.333][j])
    for s in [-1,1]:
        star((s*.87,-.062,.183),.154,gold)
        star((s*.783,-.084,-.158),.086,bg)
    export('Seal'+str(j))

def cookie():
    # 夹心威化饼干与圆形蛋黄，正反面都有糖霜。
    box((0,0,1),(.566,.17,1.068),cream,.067)
    for side in [-1,1]:
        y=.081*side
        box((0,y,1),(.604,.074,1.105),bun,.035)
        box((0,y*1.36,1),(.513,.043,1.008),honey,.021)
        box((0,y*1.43,1),(.481,.045,.973),[rose,teal][int(side<0)],.022)
        for k in range(8):
            for s in [-1,1]:
                ball((s*.263,.12*side,.548+.128*k),.021,cream,n=8)
        for h in [.61,1.39]:
            for k in [-1,0,1]:
                ball((k*.133,.134*side,h),.022,cream,n=8)
        disk((0,.134*side,1.035),.2,.037,cream,turn(90))
        star((0,.164*side,1.035),.157,gold)
    ball((0,0,1.793),(.215,.21,.215),gold,n=20)
    disk((0,-.182,1.8),.157,.066,cream,turn(90))
    for s in [-1,1]:
        ball((.062*s,-.218,1.818),(.018,.013,.033),ink,n=10)
        ball((.102*s,-.218,1.767),(.025,.012,.012),pink,n=8)
    ball((0,-.22,1.776),(.024,.009,.016),dark,n=12)
    export('Biscuit')

if args[0] in ('models','panels'):
    for j in range(3):
        panels(j)
if args[0] in ('models','panels','biscuit'):
    cookie()
