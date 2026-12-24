"""V43 打击反馈用的立体小件 + 看得见手指的第一人称手套。
blender -b --factory-startup --python-exit-code 1 -P Tools/blender_hitbits.py -- [只看不导出时加 preview.png]
小件都在单位尺寸附近（直径约 1），运行时按需要缩放；白色件由着色器染色。局部坐标：Blender -Y = 游戏前方，+X = 游戏左侧。"""
import sys, math
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
argv = sys.argv; sys.argv = sys.argv[:1] + ['--', 'library']
from blender_berry_market import *
sys.argv = argv
OUT = TOON / 'Playset'
extra = argv[argv.index('--') + 1:] if '--' in argv else []
bpy.context.preferences.filepaths.save_version = 0
objs = []
W = 'FFFFFF'

def save(name):
    ob = mesh.obj(name)
    ob.data.materials.clear()
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.gltf(filepath=str(OUT / (name + '.glb')), use_selection=True, export_format='GLB',
                              export_vertex_color='ACTIVE', export_materials='NONE', export_animations=False)
    ob.data.materials.append(satin); objs.append(ob)
    print('HITBIT', name, len(ob.data.vertices), flush=True)

def soft_star(r, col, depth=.3):
    tips = [V((sin(i * pi / 5), 0, cos(i * pi / 5))) * (r if i % 2 == 0 else r * .56) for i in range(10)]
    line = []
    for j, b in enumerate(tips):
        a = b.lerp(tips[j - 1], .3); d = b.lerp(tips[(j + 1) % 10], .3)
        for t in (0, .5): line.append(a * (1 - t) ** 2 + b * (2 * t * (1 - t)) + d * t * t)
    mesh.surface([[v * k + Y * h * depth for v in line] for k, h in [(0, .62), (.5, .55), (.9, .3), (1, 0), (.9, -.3), (.5, -.55), (0, -.62)]], col)

# ---------------- 食物碎块（自带颜色）
ball((0, 0, 0), .5, '3B1C1A', n=14); ball((.16, -.3, .28), (.13, .06, .1), 'C89678', n=8); save('Bit_Boba')

for k, (p, r) in enumerate([((0, 0, 0), .32), ((.27, .05, .08), .25), ((-.25, .08, .1), .26), ((.02, -.24, .13), .24), ((.03, .2, .22), .25), ((0, 0, -.26), .2)]):
    ball(p, r, ['FFF6D2', 'FFFBE8', 'FFEFB8'][k % 3], n=10)
ball((0, -.03, -.36), (.16, .16, .12), 'F2962B', n=8); save('Bit_Popcorn')

box((0, 0, -.12), (.95, .55, .42), 'FFFBF1', .2); box((0, 0, .14), (1.05, .6, .2), 'FF7A45', .09)
for x in (-.28, 0, .28): box((x, 0, .245), (.07, .58, .03), 'FFD0B0', .012, turn(0, 0, 14), 1)
save('Bit_Sushi')

ball((0, 0, 0), .5, 'E0142F', n=14); ball((-.17, -.31, .24), (.12, .06, .09), 'FFC6C0', n=8)
for j in range(5):
    a = TAU * j / 5; ball((.13 * cos(a), .13 * sin(a), .47), (.11, .05, .05), '6F1E22', turn(0, 0, j * 72), n=8)
save('Bit_Haw')

lathe((0, 0, 0), [(0, -.3), (.36, -.27), (.5, -.08), (.42, .16), (.2, .34), (.12, .42), (0, .44)], 'FFF6E0', n=16,
      wave=lambda a, i: .05 * cos(8 * a) if 2 <= i <= 4 else 0)
for j in range(6):
    a = TAU * j / 6; ball((.13 * cos(a), .13 * sin(a), .4), (.09, .05, .12), 'FFE6B4', turn(0, 0, j * 60), n=8)
save('Bit_Dumpling')

lathe((0, 0, 0), [(0, -.32), (.42, -.3), (.5, -.16), (.34, -.03), (.38, .06), (.24, .17), (.26, .24), (.12, .36), (0, .52)], 'FF8FC2', n=16,
      wave=lambda a, i: .035 * cos(5 * a + i))
save('Bit_Cream')

lathe((0, 0, 0), [(0, -.44), (.24, -.4), (.4, -.2), (.38, .02), (.22, .26), (.08, .5), (0, .62)], 'E8201C', n=14)
ball((-.16, -.27, -.05), (.07, .04, .12), 'FFB3A0', n=8); save('Bit_Ketchup')

# ---------------- 通用件（白色，运行时染色）
soft_star(.56, W); save('Bit_Star')

lathe((0, 0, 0), [(0, -.5), (.26, -.2), (.3, .12), (0, .56)], W, turn(8, 5), n=5, oval=.55); save('Bit_Shard')

for p, r in [((0, 0, 0), .34), ((.3, .02, -.04), .25), ((-.3, .03, -.02), .26), ((.12, -.05, .24), .25), ((-.14, .04, .23), .22), ((.02, .24, .02), .24), ((0, -.24, .02), .24)]:
    ball(p, r, W, n=10)
save('Bit_Puff')

lathe((0, 0, 0), [(0, -.5), (.13, -.44), (.15, 0), (.13, .44), (0, .5)], W, n=8); save('Bit_Sprinkle')

# 漫画爆炸尖刺：底在原点，尖朝 +Z（运行时让它从中心往外伸）
lathe((0, 0, 0), [(0, 0), (.13, .04), (.16, .2), (.09, .62), (0, 1)], W, n=6, oval=.6); save('Bit_Ray')

# 溅射水花冠：法线朝 +Z，贴着命中面弹开
lathe((0, 0, 0), [(0, .02), (.3, .02), (.4, .16), (.5, .42), (.44, .4), (.32, .16), (.18, .06), (0, .06)], W, n=32,
      wave=lambda a, i: (.2 * cos(8 * a) + .06 * cos(3 * a + 1)) if i in (3, 4) else 0)
for j in range(8):
    a = TAU * j / 8; ball((.53 * cos(a), .53 * sin(a), .66 + .06 * cos(3 * a + 1)), (.055, .055, .07), W, n=8)
save('Bit_Crown')

# ---------------- 第一人称手套：掌 + 三根包住枪身的手指 + 大拇指 + 螺纹袖口
glove, pad, cuff, knit, knit2 = 'FFFAED', 'FFB4C6', '43DFBE', '4EB4F0', '3A93DC'
def paw(left):
    # out = 玩家看得见的一侧（枪的左侧 = Blender +X）
    ball((0, .004, -.012), (.057, .062, .046), glove, n=20)
    ball((0, .03, -.03), (.045, .05, .036), glove, n=16)
    if left:   # 左手托枪：拇指搭在左侧，四指从下面绕到右侧
        thread([(.036, .03, -.006), (.066, .008, .022), (.071, -.022, .05), (.064, -.04, .066)], .0185, glove, 12)
        ball((.0655, -.037, .062), (.013, .017, .017), pad, n=10)
        for k in range(3):
            y = .03 - .034 * k
            thread([(-.03, y, -.024), (-.062, y - .004, 0), (-.072, y - .007, .03), (-.062, y - .009, .052)], .0172, glove, 12)
        ball((.03, -.012, -.05), (.021, .025, .012), pad, n=12)
    else:      # 右手握把：手指从前面绕到左侧，玩家正好看见三节指头
        for k in range(3):
            z = .022 - .033 * k
            thread([(-.03, -.048, z), (.012, -.066, z), (.05, -.05, z - .002), (.064, -.016, z - .004)], .0178, glove, 12)
            ball((.0655, -.017, z - .004), (.012, .016, .0135), pad, n=10)
        thread([(-.03, .026, .012), (-.05, .008, .04), (-.046, -.022, .056)], .0185, glove, 12)
    d = V((.34 if left else -.2, .84, -.5)).normalized()
    rt = Z.rotation_difference(d).to_matrix()
    q = 1 if left else .82   # 右臂离镜头近，收细一点
    ring(d * .062, .05 * q, .015 * q, cuff, rt, 24)
    ring(d * .084, .05 * q, .013 * q, glove, rt, 24)
    for k in range(9): disk(d * (.112 + .05 * k), (.05 + .0012 * k) * q, .053, knit if k % 2 == 0 else knit2, rt, .015, 20)
    save('PawL' if left else 'PawR')
paw(True); paw(False)

if extra:   # 预览：排成一排渲染
    for i, ob in enumerate(objs):
        big = ob.name.startswith('Paw'); s = 6 if big else 1
        ob.scale = (s, s, s); ob.location = ((i % 8) * 1.5, 0, -(i // 8) * 1.9)
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 13; cam.location = (5.6, -12, 2.4); cam.rotation_euler = (deg(80), 0, deg(2))
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 3; sun.rotation_euler = (deg(40), deg(20), 0); sc.collection.objects.link(sun)
    sc.world = bpy.data.worlds.new('w'); sc.world.color = (.35, .28, .42)
    for e in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT', 'BLENDER_WORKBENCH'):
        try: sc.render.engine = e; break
        except TypeError: pass
    sc.render.resolution_x, sc.render.resolution_y = 1400, 620
    sc.view_settings.view_transform = 'Standard'
    sc.render.filepath = extra[0]; bpy.ops.render.render(write_still=True)
print('HITBITS_DONE', len(objs), flush=True)
