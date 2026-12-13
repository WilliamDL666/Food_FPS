# V31 / V33：夜市街具 + 楼面零件（Blender 5.x 无界面）
# Run:  blender.exe -b -P Tools/blender_street_kit.py -- Assets/Resources/Toon/FoodScenes
# 约定：Z 向上，底面中心在原点，真实米制；"正面"朝 Blender -Y（贴墙的零件背面在 +Y，紧贴墙面 y = 0）。
import bpy, math, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fallguys_style

OUT = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else os.path.join(os.getcwd(), 'kit_out')
os.makedirs(OUT, exist_ok=True)
R = math.radians
def lin(c): return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)
_m = {}
def mat(key, rgb, rough=.4, emit=0.0):
    if key in _m: return _m[key]
    m = bpy.data.materials.new('Kit_' + key); m.use_nodes = True; b = m.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value = (*lin(rgb), 1); b.inputs['Roughness'].default_value = rough
    if emit: b.inputs['Emission Color'].default_value = (*lin(rgb), 1); b.inputs['Emission Strength'].default_value = emit
    _m[key] = m; return m
def fin(o, m, bevel=0.0, sub=0):
    o.data.materials.clear(); o.data.materials.append(m)
    if bevel: md = o.modifiers.new('b', 'BEVEL'); md.width = bevel; md.segments = 3
    if sub: md = o.modifiers.new('s', 'SUBSURF'); md.levels = sub; md.render_levels = sub
    for p in o.data.polygons: p.use_smooth = True
    o.parent = ROOT; return o
def box(loc, s, m, rnd=.25, rot=(0, 0, 0), sub=1):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=[R(a) for a in rot]); o = bpy.context.object; o.scale = s
    bpy.ops.object.transform_apply(scale=True); return fin(o, m, bevel=min(s) * rnd * .5, sub=sub)
def cyl(loc, r, d, m, rot=(0, 0, 0), v=32, r2=None):
    if r2 is None: bpy.ops.mesh.primitive_cylinder_add(vertices=v, radius=r, depth=d, location=loc, rotation=[R(a) for a in rot])
    else: bpy.ops.mesh.primitive_cone_add(vertices=v, radius1=r, radius2=r2, depth=d, location=loc, rotation=[R(a) for a in rot])
    return fin(bpy.context.object, m, bevel=min(r, d) * .15)
def sph(loc, s, m):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=1, location=loc); o = bpy.context.object; o.scale = s
    bpy.ops.object.transform_apply(scale=True); return fin(o, m)

PINK, CREAM, MINT, LEMON, SKY, BERRY, CHOCO, WHITE = (1, .55, .7), (1, .95, .88), (.5, .9, .78), (1, .86, .38), (.55, .8, 1), (.9, .25, .4), (.42, .25, .18), (.97, .97, 1)

def foodcart():   # 2.2 × 1.1 × 2.9 m 小吃车（车身 1.1 m 高 = 半身掩体）
    body = mat('cartBody', CREAM); trim = mat('cartTrim', PINK); dark = mat('cartDark', (.25, .18, .22), .5)
    box((0, 0, .65), (2.2, 1.1, .9), body, .3)
    box((0, -.56, .7), (2.22, .04, .16), trim, .2, sub=0)
    box((0, 0, 1.13), (2.3, 1.2, .07), mat('cartTop', WHITE, .25), .3)
    for sx in (-.75, .75): cyl((sx, -.58, .24), .23, .1, dark, rot=(90, 0, 0))
    for sx in (-1.05, 1.05): cyl((sx, .45, 1.75), .04, 1.25, trim)
    for i in range(8):   # 波浪边条纹遮阳棚
        m = trim if i % 2 == 0 else mat('cartWhite', WHITE)
        box((-1.1 + .31 * i + .155, -.05, 2.42), (.31, 1.5, .07), m, .2, rot=(-8, 0, 0), sub=0)
        sph((-1.1 + .31 * i + .155, -.82, 2.36), (.16, .06, .12), m)
    box((0, .45, 2.78), (1.6, .07, .45), trim, .3)                 # 招牌板
    for k, c in enumerate([BERRY, LEMON, MINT]): sph((-.6 + .6 * k, -.2, 1.3), (.15, .15, .15), mat('cartFood%d' % k, c, .3))

def lantern():    # 红灯笼 0.6 m
    red = mat('lanRed', (.95, .2, .22), .35, .6); gold = mat('lanGold', (1, .78, .3), .3)
    sph((0, 0, .38), (.3, .3, .34), red)
    for z in (.06, .7): cyl((0, 0, z), .17, .07, gold)
    for i in range(6): bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=.008, depth=.66, location=(.3 * math.cos(i * 1.047), .3 * math.sin(i * 1.047), .38)); fin(bpy.context.object, gold)
    cyl((0, 0, -.12), .03, .2, mat('lanTassel', (1, .5, .2)))

def acunit():     # 空调外机 0.9 × 0.4 × 0.65（背面贴墙 y=0）
    shell = mat('acShell', (.95, .95, .97), .35); grill = mat('acGrill', (.6, .65, .75), .5)
    box((0, -.2, .33), (.9, .4, .62), shell, .25)
    cyl((-.12, -.41, .33), .22, .03, grill, rot=(90, 0, 0))
    for i in range(4): box((-.12, -.425, .18 + i * .1), (.44, .01, .015), shell, 0, sub=0)
    box((.3, -.41, .33), (.18, .02, .4), mat('acPanel', PINK), .3, sub=0)
    for sx in (-.3, .3): box((sx, -.25, -.04), (.05, .5, .05), grill, 0, sub=0)

def awning():     # 店面遮阳棚 3.0 m 宽、伸出 1.2 m（背面贴墙）
    for i in range(10):
        m = mat('awA', PINK) if i % 2 == 0 else mat('awB', WHITE)
        box((-1.5 + .3 * i + .15, -.6, 0), (.3, 1.25, .06), m, .2, rot=(-14, 0, 0), sub=0)
        sph((-1.5 + .3 * i + .15, -1.22, -.16), (.15, .05, .11), m)
    box((0, -.04, .16), (3.05, .08, .1), mat('awBar', CHOCO), .3, sub=0)

def balcony():    # 阳台 3.0 × 0.9（背面贴墙），栏杆 1 m + 两盆花
    slab = mat('balSlab', CREAM); railm = mat('balRail', MINT); pot = mat('balPot', (.95, .5, .4)); leaf = mat('balLeaf', (.4, .82, .4))
    box((0, -.45, .0), (3.0, .9, .14), slab, .3)
    box((0, -.88, .55), (3.0, .05, .06), railm, 0, sub=0)
    for i in range(11): cyl((-1.45 + i * .29, -.88, .28), .02, .5, railm, v=8)
    for sx in (-1.0, .9): cyl((sx, -.5, .25), .16, .3, pot, r2=.12); sph((sx, -.5, .5), (.22, .22, .18), leaf)

def menuboard():  # 菜单立牌 0.6 × 1.1
    wood = mat('mbWood', (.85, .62, .4)); board = mat('mbBoard', (.22, .3, .28), .6); chalk = mat('mbChalk', WHITE, .5)
    box((0, 0, .6), (.6, .06, .8), board, .2)
    for s in (-1, 1): box((s * .32, .1, .5), (.05, .3, 1.0), wood, .2, rot=(s * 0, 15, 0), sub=0)
    for i in range(4): box((-.05 + (i % 2) * .06, -.035, .85 - i * .14), (.35 - (i % 2) * .1, .005, .03), chalk, 0, sub=0)

def shopsign():   # 圆角招牌底板 2.4 × 0.7（字由游戏里 TextMesh 写）
    box((0, -.05, .35), (2.4, .1, .7), mat('ssBase', PINK), .45)
    box((0, -.1, .35), (2.25, .02, .55), mat('ssFace', CREAM), .4, sub=0)
    for sx in (-1.25, 1.25): sph((sx, -.1, .35), (.1, .06, .1), mat('ssBulb', LEMON, .3, 1.5))

KIT = {'FoodCart': foodcart, 'Lantern': lantern, 'ACUnit': acunit, 'Awning': awning, 'Balcony': balcony, 'MenuBoard': menuboard, 'ShopSign': shopsign}
for name, build in KIT.items():
    bpy.ops.wm.read_factory_settings(use_empty=True); _m.clear()
    ROOT = bpy.data.objects.new('Kit_' + name, None); bpy.context.collection.objects.link(ROOT)
    build()
    fallguys_style.apply(ROOT, bevel_mul=1.3)
    path = os.path.join(OUT, name + '.glb')
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', export_apply=True, export_yup=True)
    print('EXPORTED', name, os.path.getsize(path))
print('KIT_DONE')
