"""V44 街头互动装置：扭蛋机 / 爆米花车 / 弹簧礼盒 / 柠檬汽水泉 / 饼干木琴 / 小鸭打靶台 / 气球，以及旧图的汽水桶、冰柜。
blender -b --factory-startup --python-exit-code 1 -P Tools/blender_toys_v44.py -- [preview.png]
每个会动的零件单独导出，原点就是转轴；PIVOT 与 StreetToy.cs 里的坐标一致（Unity = -x, z, -y）。
六种装置的占地和高度与被替换的陈列相同（见 Tools/twin42_display.py 的 sizes），不改掩体、寻路和视线。"""
import sys, math
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
argv = sys.argv; sys.argv = sys.argv[:1] + ['--', 'library']
from blender_berry_market import *
sys.argv = argv
OUT = TOON / 'Playset'
extra = argv[argv.index('--') + 1:] if '--' in argv else []
bpy.context.preferences.filepaths.save_version = 0
milk, sugar, toast, syrup = 'FFF0D8', 'FFF8E9', 'FFB858', 'EC8134'
coco, brown = '6F3741', 'BD6745'
berry, peach, apricot, dip = 'F84D74', 'FF8590', 'FF9A65', '933858'
aqua, sea, ice, sky, foam = '47D9BF', '179B9C', '7CE6EE', '5DA9DD', 'A6F6D6'
lav, violet, jam, straw, shrub = 'B68BF1', '8451B8', '643D80', 'FFCF3F', '5AD5A0'
objs = {}

def save(name):
    ob = mesh.obj('Toy44' + name); ob.data.materials.clear()
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.gltf(filepath=str(OUT / ('Toy44' + name + '.glb')), use_selection=True, export_format='GLB',
                              export_vertex_color='ACTIVE', export_materials='NONE', export_animations=False)
    ob.data.materials.append(satin); objs[name] = ob
    c = [v.co for v in ob.data.vertices]
    print('TOY44', name, len(c), 'w%.2f d%.2f z%.2f..%.2f' % (max(v.x for v in c) - min(v.x for v in c), max(v.y for v in c) - min(v.y for v in c), min(v.z for v in c), max(v.z for v in c)), flush=True)

front = turn(90)          # 圆盘朝正面（-Y）
def dot(p, r, c, n=10): ball(p, r, c, n=n)
def face(p, r, rot=I, blush=True):
    p = V(p); at = lambda x, y, z: p + rot @ V((x, y, z)) * r
    for j in (-1, 1):
        ball(at(j * .36, 0, .06), (.095 * r, .07 * r, .14 * r), ink, rot, 14)
        ball(at(j * .36 - .024, -.066, .11), r * .03, white, n=8)
        if blush: ball(at(j * .58, .04, -.11), (.12 * r, .054 * r, .06 * r), berry, rot, 10)
    thread([at(.14 * sin(i * .4), -.05, -.02 - .1 * cos(i * .4)) for i in range(-3, 4)], r * .034, ink, 8)
def sweet_star(p, r, c, rot=I, d=.3):
    tips = [V((sin(i * pi / 5), 0, cos(i * pi / 5))) * (r if i % 2 == 0 else r * .56) for i in range(10)]; line = []
    for j, b in enumerate(tips):
        a, e = b.lerp(tips[j - 1], .3), b.lerp(tips[(j + 1) % 10], .3)
        for t in (0, .33, .66): line.append(a * (1 - t) ** 2 + b * (2 * t * (1 - t)) + e * t * t)
    mesh.surface([[V(p) + rot @ (v * k + Y * h * d * r) for v in line] for k, h in [(0, .62), (.5, .58), (.86, .4), (1, 0), (.86, -.4), (.5, -.58), (0, -.62)]], c)
def feet(w, d, r, c, z=.07):
    for x in (-1, 1):
        for y in (-1, 1): ball((x * w, y * d, z), (r, r, z), c, n=12)
def drip(w, y, z, c, n, s=.09, seed=0):   # 正面一排奶油滴
    for i in range(n):
        x = (i - (n - 1) / 2) * w / n; h = s * (1.1 + .55 * sin(i * 2.3 + seed))
        ball((x, y, z - h * .4), (w / n * .56, s * .62, h), c, n=12)
def bow(p, r, c, c2, rot=I):
    for s in (-1, 1):
        ball(V(p) + rot @ V((s * r * .62, 0, r * .12)), (r * .62, r * .3, r * .42), c, rot @ turn(0, -s * 18), 16)
        ball(V(p) + rot @ V((s * r * .66, -r * .16, r * .12)), (r * .34, r * .22, r * .2), c2, rot @ turn(0, -s * 18), 12)
    ball(p, (r * .3, r * .34, r * .32), c, rot, 14)

# ================================================================ 扭蛋机 1.35 × 1.35 × 1.99
feet(.42, .4, .13, jam)
box((0, 0, .5), (1.2, 1.14, .78), berry, .17, I, 3)
box((0, 0, .15), (1.27, 1.21, .13), dip, .06); box((0, 0, .87), (1.27, 1.21, .1), milk, .05)
box((0, -.555, .52), (.96, .08, .58), milk, .05)
for x in (-.58, .58):
    sweet_star((x + (.03 if x > 0 else -.03), 0, .52), .2, straw, turn(0, 0, 90))
box((-.23, -.6, .335), (.38, .07, .25), jam, .06); ring((-.23, -.63, .335), .14, .026, straw, front, 20)      # 出蛋口
box((-.23, -.68, .185), (.44, .2, .07), straw, .03); 
disk((.24, -.605, .52), .2, .05, peach, front, .02)                                                         # 旋钮底盘
for i in range(8): dot((.24 + .165 * cos(TAU * i / 8), -.635, .52 + .165 * sin(TAU * i / 8)), .02, straw, 8)
box((-.23, -.605, .66), (.2, .05, .11), straw, .03); box((-.23, -.632, .66), (.028, .02, .075), ink, .008)   # 投币口
disk((0, 0, .95), .5, .1, straw, edge=.04); ring((0, 0, .99), .47, .045, milk)
for i in range(4):                                                                                        # 四根糖棒骨架
    a = deg(45 + 90 * i)
    thread([(cos(a) * .56 * cos(t), sin(a) * .56 * cos(t), 1.36 + .43 * sin(t)) for t in [deg(k) for k in range(-52, 60, 12)]], .03, milk, 8)
disk((0, 0, 1.76), .4, .1, berry, edge=.045); ball((0, 0, 1.77), (.36, .36, .16), berry, n=22); drip(.62, -.33, 1.76, milk, 5, .06)
ring((0, 0, 1.73), .38, .03, straw); sweet_star((0, 0, 1.905), .1, straw, d=.5)
save('Gacha')
caps = [berry, straw, aqua, lav, apricot, sky, shrub]
k = 0
for (z, r, n) in [(-.28, .22, 6), (-.12, .37, 11), (.09, .37, 11), (.25, .2, 6)]:
    for i in range(n):
        a = TAU * (i + .5 * (k % 2)) / n + z; p = V((r * cos(a), r * sin(a), z)); R = turn(38 * sin(i * 2.1), 38 * cos(i * 1.7), 0)
        lathe(p, [(.112 * cos(t), .112 * sin(t)) for t in [deg(q) for q in range(0, 91, 18)]], caps[(i * 3 + k) % 7], R, 14)
        lathe(p, [(.112 * cos(t), .112 * sin(t)) for t in [deg(q) for q in range(-90, 1, 18)]], sugar, R, 14)
        ring(p, .112, .011, white, R, 14)
    k += 1
save('GachaBalls')
ball((0, 0, 0), (.53, .53, .43), ice, n=32); save('GachaGlass')
disk((0, -.03, 0), .135, .07, straw, front, .03); box((0, -.085, 0), (.25, .07, .075), berry, .03); dot((0, -.125, 0), .035, milk); save('GachaKnob')
lathe((0, 0, 0), [(.2 * cos(t), .2 * sin(t)) for t in [deg(q) for q in range(-90, 1, 10)]] + [(.17, 0), (0, -.02)], sugar, n=24); ring((0, 0, -.01), .2, .017, straw); save('CapA')
lathe((0, 0, 0), [(0, .02), (.17, 0)] + [(.2 * cos(t), .2 * sin(t)) for t in [deg(q) for q in range(0, 91, 10)]], berry, n=24); ring((0, 0, .012), .2, .015, peach)
for i in range(6): dot((.15 * cos(TAU * i / 6), .15 * sin(TAU * i / 6), .125), .026, milk, 8)
save('CapB')

# ================================================================ 爆米花车 1.35 × 1.35 × 1.99
def corn(p, r, seed):
    for i in range(5):
        a = seed * 1.7 + TAU * i / 5; ball(V(p) + V((cos(a) * .55, sin(a) * .55, .18 * sin(i * 2 + seed))) * r, r * (.52 + .08 * sin(i + seed)), ['FFF6D2', 'FFFBE8', 'FFEBA6'][(i + seed) % 3], n=8)
    ball(V(p) + Z * r * .3, r * .55, 'FFFBE8', n=8); ball(V(p) - Z * r * .25 - Y * r * .3, r * .24, 'F2962B', n=6)
for x in (-.56, .56):                                                                                    # 车轮
    R = turn(0, 90); disk((x, .1, .27), .26, .1, jam, R, .04); ring((x, .1, .27), .225, .036, straw, R, 24)
    for q in range(4): box((x, .1, .27), (.12, .42, .035), milk, .015, turn(q * 45, 0, 0))
    dot((x * 1.09, .1, .27), .06, berry)
ball((0, -.42, .1), (.09, .09, .1), jam, n=12)
box((0, 0, .5), (.98, 1.02, .64), berry, .12, I, 3)
for i in range(5):                                                                                       # 红白条
    x = (i - 2) * .2
    if i % 2 == 0: box((x, 0, .5), (.105, 1.065, .56), sugar, .03)
box((0, -.535, .5), (.5, .06, .36), straw, .07); box((0, -.555, .5), (.43, .05, .29), milk, .06); face((0, -.585, .5), .2)
box((0, 0, .855), (1.2, 1.2, .1), straw, .045); drip(1.1, -.6, .85, milk, 8, .055)
for x in (-1, 1):
    for y in (-1, 1):
        bar((x * .5, y * .5, .88), (x * .5, y * .5, 1.56), .038, sugar, 12)
        for q in range(4): ring((x * .5, y * .5, .98 + q * .16), .036, .016, berry, turn(12), 12)
thread([(-.62, .3, .8), (-.68, .42, .84), (-.66, .58, .86)], .035, straw, 8)
save('Popcorn')
for i, (x, y, z) in enumerate([(cos(a) * r, sin(a) * r, z) for r, z, n in [(.36, .07, 11), (.27, .17, 8), (.13, .26, 5), (0, .33, 1)] for a in [TAU * j / n + r * 9 for j in range(n)]]): corn((x, y, z), .115, i)
ball((0, 0, .02), (.4, .4, .18), 'FFE9A8', n=20); save('PopcornHeap')
lathe((0, 0, 0), [(0, -.17), (.13, -.16), (.19, -.06), (.2, .05), (.17, .06), (0, .02)], 'C9D3E6', n=22); ring((0, 0, .05), .19, .018, white); bar((.19, 0, .03), (.31, 0, .05), .02, coco, 8, True); save('PopcornKettle')
for i in range(8):                                                                                       # 扇贝顶棚
    a = TAU * i / 8 + TAU / 16
    pts = []
    for t in range(6):
        s = t / 5; r = .67 * s; zz = .2 * (1 - s) ** 1.5
        pts.append([V((r * cos(a + g * TAU / 16), r * sin(a + g * TAU / 16), zz)) for g in (-1, -.5, 0, .5, 1)])
    mesh.surface(pts, berry if i % 2 else sugar, False)
    b = V((.62 * cos(a), .62 * sin(a), -.03)); ball(b, (.085, .2, .085), berry if i % 2 else sugar, turn(0, 0, math.degrees(a)), 12)
disk((0, 0, -.01), .6, .05, straw, edge=.02); corn((0, 0, .27), .13, 3); ring((0, 0, .18), .1, .03, straw); save('PopcornRoof')

# ================================================================ 弹簧礼盒 1.53 × 1.10 × 1.29
feet(.58, .37, .1, jam, .05)
box((0, 0, .5), (1.42, 1.0, .88), aqua, .13, I, 3); box((0, 0, .93), (1.24, .82, .06), jam, .02)
box((0, 0, .5), (.24, 1.05, .9), straw, .05); box((0, 0, .44), (1.47, .3, .24), straw, .05)
for x in (-.46, .46):
    for z, s in ((.72, .07), (.2, .06)): dot((x, -.485, z), (s, .04, s), foam)
    dot((x * 1.18, -.485, .44), (.045, .03, .045), berry)
disk((0, -.54, .46), .235, .07, milk, front, .03); face((0, -.585, .46), .23)
save('Jack')
box((0, -.5, .07), (1.53, 1.1, .16), sea, .07, I, 3); box((0, -.5, .08), (.27, 1.115, .17), straw, .05); box((0, -.5, .08), (1.545, .28, .17), straw, .05)
bow((0, -.5, .235), .2, berry, peach); save('JackLid')
thread([(.17 * cos(t * .42), .17 * sin(t * .42), t / 90) for t in range(91)], .034, straw, 8); save('JackSpring')
ball((0, 0, .3), (.33, .3, .32), sugar, n=24)                                                              # 兔子头
for s in (-1, 1):
    R = turn(0, s * 14); ball(V((s * .14, .02, .72)), (.085, .06, .24), sugar, R, 16); ball(V((s * .142, -.028, .72)), (.045, .035, .17), peach, R, 12)
    ball((s * .27, -.1, .02), (.11, .1, .09), sugar, n=12)
face((0, -.285, .3), .3); ball((0, -.3, .31), (.04, .03, .03), berry, n=10)
lathe((0, 0, .58), [(0, .3), (.03, .28), (.13, 0), (0, -.02)], lav, turn(0, 0), 16); ring((0, 0, .585), .125, .025, straw); dot((0, 0, .88), .045, straw)
bow((0, -.24, -.02), .16, berry, peach); lathe((0, 0, -.06), [(0, .06), (.3, .02), (.34, -.02), (.28, -.05), (0, -.03)], lav, n=24, wave=lambda a, i: .025 * sin(a * 8) if i in (1, 2, 3) else 0); save('JackHead')

# ================================================================ 柠檬汽水泉 1.37 × 1.36 × 1.31
disk((0, 0, .08), .6, .16, sea, edge=.07, n=32); lathe((0, 0, .12), [(0, 0), (.5, 0), (.62, .1), (.67, .22), (.63, .25), (.57, .2), (0, .17)], aqua, n=36)
ring((0, 0, .355), .64, .036, foam, n=36); disk((0, 0, .31), .575, .03, 'BFFBF2', n=32)
for i in range(9): a = TAU * i / 9; dot((.68 * cos(a) * .95, .68 * sin(a) * .95, .22), .05, straw if i % 2 else milk)
lathe((0, 0, .7), [(0, -.4), (.2, -.38), (.4, -.27), (.49, -.05), (.45, .18), (.3, .33), (.17, .39), (0, .4)], straw, n=30, wave=lambda a, i: .008 * sin(a * 9 + i))
for s in (-1, 1): ball((s * .27, .12, 1.0), (.2, .085, .03), shrub, turn(0, s * 24, s * 25), 14)
face((0, -.475, .7), .29); lathe((0, 0, 1.08), [(0, 0), (.13, 0), (.15, .035), (.13, .07), (.09, .07), (0, .03)], milk, n=20)
save('Fizz')
disk((0, 0, .06), .23, .07, straw, edge=.03, n=28); disk((0, 0, .1), .195, .02, 'FFF6B8', n=28)
for i in range(8): a = TAU * i / 8; ball((.115 * cos(a), .115 * sin(a), .11), (.06, .032, .014), 'FFE261', turn(0, 0, math.degrees(a)), 8)
ball((0, 0, .13), (.09, .09, .05), sugar, n=12); dot((0, 0, .185), .055, berry, 12); save('FizzCap')
lathe((0, 0, 0), [(.05, 0), (.075, .1), (.06, .3), (.085, .5), (.07, .7), (.1, .86), (.13, .95), (0, 1.0)], ice, n=16, wave=None)
for i in range(3): thread([(.075 * cos(t * .5 + i * TAU / 3), .075 * sin(t * .5 + i * TAU / 3), t / 18) for t in range(17)], .018, sugar, 6)
for i in range(7): a = TAU * i / 7; ball((.13 * cos(a), .13 * sin(a), .95), (.075, .075, .06), sugar, n=10)
save('FizzJet')

# ================================================================ 饼干木琴 2.64 × 1.32 × 1.71
box((0, 0, .1), (2.56, 1.24, .16), coco, .07); box((0, .02, .42), (2.4, 1.08, .56), brown, .12, I, 3)
for i in range(4):
    x = (i - 1.5) * .57; box((x, -.525, .42), (.47, .06, .38), toast, .05); 
    for a in (-1, 1):
        for b in (-1, 1): dot((x + a * .14, -.558, .42 + b * .1), .026, brown, 8)
    sweet_star((x, -.565, .42), .085, [berry, straw, aqua, lav][i], d=.4)
box((0, 0, .74), (2.58, 1.2, .1), milk, .045); drip(2.5, -.59, .735, milk, 14, .06)
for y, z in ((-.36, .85), (.3, 1.05)): bar((-1.18, y, z), (1.18, y, z), .035, straw, 12, True)
for x in (-1.2, 1.2):
    box((x, -.03, .93), (.1, .98, .16), coco, .05, turn(17)); 
box((0, .56, 1.12), (2.42, .12, .76), violet, .06, I, 3); box((0, .52, 1.16), (2.2, .08, .56), jam, .05)
for i in range(3): thread([(-1.02 + .17 * j, .475, 1.05 + i * .13 + .035 * sin(j * .8)) for j in range(13)], .011, milk, 6)
for x, z, c in ((-.8, 1.2, berry), (-.3, 1.1, straw), (.25, 1.26, aqua), (.75, 1.14, peach)):
    ball((x, .455, z), (.07, .03, .055), c, turn(0, 20), 12); bar((x + .06, .455, z), (x + .06, .455, z + .2), .014, c, 8, True); ball((x + .1, .455, z + .18), (.05, .02, .03), c, turn(0, 35), 8)
for x in (-1.21, 1.21):
    bar((x, .56, .8), (x, .56, 1.5), .045, sugar, 12); 
    for q in range(4): ring((x, .56, .9 + q * .16), .043, .018, berry, turn(0, 15), 12)
    dot((x, .56, 1.58), .11, berry if x < 0 else aqua, 16)
sweet_star((0, .54, 1.56), .15, straw, d=.5); save('Xylo')
notes = [berry, apricot, straw, 'A7DE4C', aqua, sky, lav, 'FF8FD0']
for i, c in enumerate(notes):
    L = 1.0 - .045 * i; R = turn(17)
    box((0, 0, 0), (.245, L, .075), c, .035, R)
    for s in (-1, 1): dot(R @ V((0, s * (L * .5 - .13), .04)), (.035, .035, .02), white, 8)
    ball(R @ V((-.05, 0, .037)), (.026, L * .24, .008), white, R, 8); save('Bar%d' % i)

# ================================================================ 小鸭打靶台 2.67 × 1.42 × 1.56
box((0, 0, .09), (2.6, 1.34, .16), dip, .07); box((0, .02, .4), (2.46, 1.2, .56), peach, .11, I, 3)
for i in range(7): box(((i - 3) * .34, -.575, .4), (.17, .06, .5), sugar, .03)
disk((0, -.62, .4), .22, .06, straw, front, .025); sweet_star((0, -.665, .4), .15, berry, d=.35)
box((0, 0, .7), (2.62, 1.36, .09), milk, .04)
box((0, .56, 1.08), (2.5, .13, .78), sky, .06, I, 3)                                                       # 背景板：天空、太阳、云
for i in range(9): a = pi * i / 8; box((.0 + .5 * cos(a), .485, .98 + .5 * sin(a) * .8), (.06, .03, .16), straw, .014, turn(0, 90 - math.degrees(a)))
ball((0, .5, .98), (.34, .06, .3), straw, n=24); face((0, .44, 1.08), .2)
for x, z, s in ((-.88, 1.28, 1), (.9, 1.2, .9), (-.75, .95, .7)):
    for dx, r in ((-.13, .1), (0, .14), (.14, .1)): ball((x + dx * s, .485, z), (r * s, .04, r * s * .8), sugar, n=12)
for x in (-1.25, 1.25):
    bar((x, .56, .7), (x, .56, 1.44), .055, sugar, 12)
    for q in range(5): ring((x, .56, .8 + q * .14), .053, .02, berry, turn(0, 15), 12)
    dot((x, .56, 1.47), .09, straw, 14)
for i in range(11): ball(((i - 5) * .215, .55, 1.475), (.12, .1, .085), berry if i % 2 else sugar, n=12)
save('Duck')
def wave(c, c2, n, name):
    grid = [[V((x, 0, h)) for x in [(-1.2 + 2.4 * j / 48) for j in range(49)]] for h in (0,)]
    top = [.13 + .045 * sin(j / 48 * TAU * n) for j in range(49)]
    for y in (-.03, .03): mesh.surface([[V((-1.2 + 2.4 * j / 48, y, 0)) for j in range(49)], [V((-1.2 + 2.4 * j / 48, y, top[j])) for j in range(49)]], c, False)
    thread([(-1.2 + 2.4 * j / 48, 0, top[j]) for j in range(49)], .032, c2, 8); save(name)
wave(aqua, foam, 7, 'WaveA'); wave(sea, ice, 6, 'WaveB')
ball((0, 0, .15), (.24, .15, .15), straw, n=20); ball((.2, 0, .24), (.1, .07, .07), straw, turn(0, -40), 12)   # 鸭子（侧身，头朝 -X）
ball((-.14, 0, .37), .135, straw, n=18); ball((-.29, 0, .35), (.085, .07, .035), apricot, n=12)
ball((.05, -.14, .16), (.12, .04, .08), 'FFE27A', turn(0, -15), 12); ball((-.17, -.12, .4), (.022, .02, .035), ink, n=8); ball((-.12, -.115, .33), (.03, .02, .02), berry, n=8)
thread([(-.14, 0, .49), (-.12, 0, .55), (-.07, 0, .56)], .02, straw, 8)
disk((.05, -.16, .15), .1, .03, sugar, front); disk((.05, -.175, .15), .07, .03, berry, front); disk((.05, -.19, .15), .035, .03, sugar, front); save('DuckBird')

# ================================================================ 气球（原点在绳结）
def string(): thread([(.03 * sin(t * .7), .02 * sin(t * .5), -t * .075) for t in range(15)], .008, sugar, 5)
def knot(c): ball((0, 0, .01), (.035, .035, .03), c, n=8)
ball((0, 0, .31), (.25, .25, .29), berry, n=24); ball((-.1, -.17, .42), (.045, .03, .07), peach, turn(0, 20), 10); face((0, -.245, .3), .2); knot(berry); string(); save('Balloon0')
sweet_star((0, 0, .31), .32, straw, d=.5); face((0, -.105, .31), .19); knot(straw); string(); save('Balloon1')
for s in (-1, 1): ball((s * .115, 0, .4), (.17, .13, .17), lav, turn(0, -s * 25), 18)
lathe((0, 0, .02), [(0, 0), (.05, .03), (.15, .15), (.235, .28), (.24, .37), (0, .42)], lav, n=24, oval=.55); ball((-.15, -.11, .46), (.04, .02, .05), sugar, n=8); knot(lav); string(); save('Balloon2')
for k in range(6):
    a0 = -90 + 30 * k; lathe((0, 0, .31), [(.25 * cos(deg(a0 + q)), .28 * sin(deg(a0 + q))) for q in (0, 10, 20, 30)], aqua if k % 2 else sugar, n=24)
knot(aqua); string(); save('Balloon3')

# ================================================================ 旧图：汽水桶（射爆）.62 × .95
lathe((0, 0, 0), [(0, .02), (.24, .02), (.27, .06), (.3, .25), (.31, .45), (.3, .65), (.27, .82), (.24, .86), (0, .86)], berry, n=28)
for z in (.1, .3, .62, .8): ring((0, 0, z), .285 if z in (.1, .8) else .305, .022, straw if z in (.1, .8) else sugar, n=28)
for s in (0, 180):
    R = turn(0, 0, s); p = R @ V((0, -.3, .46)); 
    for i in range(10): a = TAU * i / 10; ball(p + R @ V((.12 * cos(a), .0, .12 * sin(a))), (.045, .03, .045), straw, R, 8)
    disk(p, .125, .05, straw, R @ front, .02); 
    lathe(p + R @ V((0, -.035, -.06)), [(0, 0), (.05, .02), (.06, .06), (.03, .13), (0, .17)], syrup, R, 12, .4); lathe(p + R @ V((0, -.05, -.05)), [(0, 0), (.028, .015), (.03, .04), (0, .09)], 'FFF2A8', R, 10, .5)
disk((0, 0, .87), .2, .05, 'C9D3E6', edge=.02); ring((0, 0, .895), .17, .018, white); thread([(0, 0, .87), (.02, 0, .93), (.07, 0, .955), (.11, 0, .94)], .02, coco, 8); dot((.12, 0, .94), .035, apricot); save('Keg')

# ================================================================ 旧图：冰淇淋冰柜 1.3 × .9 × 1.55
feet(.5, .32, .09, sea, .05); box((0, 0, .52), (1.26, .86, .88), aqua, .13, I, 3); box((0, -.42, .5), (.92, .06, .56), sugar, .08); face((0, -.465, .52), .3)
for x in (-1, 1): sweet_star((x * .635, 0, .52), .17, sugar, turn(0, 0, 90))
box((0, 0, .97), (1.32, .92, .1), sugar, .045); drip(1.24, -.45, .96, sugar, 9, .07, 1); box((0, 0, 1.02), (1.1, .7, .05), ice, .02)
for i, (x, y, c) in enumerate([(-.38, -.15, peach), (0, -.18, straw), (.38, -.15, lav), (-.2, .16, foam), (.2, .16, berry)]):
    lathe((x, y, 1.02), [(0, 0), (.12, 0), (.155, .12), (.14, .14), (0, .12)], toast, n=16); ball((x, y, 1.22), .155, c, n=16); ball((x, y, 1.36), (.105, .105, .09), sugar, n=12); dot((x, y, 1.455), .042, berry, 10)
save('Freezer')
rnd = random.Random(44)
for i in range(22):
    a = TAU * i / 22 + rnd.random() * .3; r = rnd.uniform(.25, .72); h = rnd.uniform(.35, 1.05) * (1.25 - r); tilt = V((cos(a) * r * .9, sin(a) * r * .7, 1)).normalized(); R = Z.rotation_difference(tilt).to_matrix()
    lathe((cos(a) * r, sin(a) * r * .7, 0), [(0, -.02), (.09, 0), (.1, h * .55), (0, h)], [ice, 'BDF4FA', sugar][i % 3], R, 6)
save('FreezerIce')

# ---------------------------------------------------------------- 预览
if extra:
    def put(name, x, y, piv=(0, 0, 0), s=(1, 1, 1), rot=(0, 0, 0)):
        o = objs[name].copy(); bpy.context.collection.objects.link(o); o.location = V((x, y, 0)) + V(piv); o.scale = s; o.rotation_euler = [deg(a) for a in rot]
    put('Gacha', 0, 0); put('GachaBalls', 0, 0, (0, 0, 1.36)); put('GachaKnob', 0, 0, (.24, -.63, .52)); put('CapA', -.7, -.8, (0, 0, .2)); put('CapB', -.55, -.8, (0, 0, .35), rot=(0, 40, 0))
    put('Popcorn', 2, 0); put('PopcornHeap', 2, 0, (0, 0, .92)); put('PopcornKettle', 2, 0, (0, 0, 1.48)); put('PopcornRoof', 2, 0, (0, 0, 1.6))
    put('Jack', 4, 0); put('JackLid', 4, 0, (0, .5, .95), rot=(-105, 0, 0)); put('JackSpring', 4, 0, (0, 0, .9), (1, 1, .7)); put('JackHead', 4, 0, (0, 0, 1.6))
    put('Jack', 6, 0); put('JackLid', 6, 0, (0, .5, .95)); put('Fizz', 8, 0); put('FizzJet', 8, 0, (0, 0, 1.1), (1, 1, .9)); put('FizzCap', 8, 0, (0, 0, 2.0), rot=(12, 0, 0))
    put('Xylo', .6, -3.4); 
    for i in range(8): put('Bar%d' % i, .6, -3.4, ((i - 3.5) * .285, -.04, .985))
    put('Duck', 3.8, -3.4); put('WaveB', 3.8, -3.4, (0, .22, .73)); put('WaveA', 3.8, -3.4, (0, -.3, .73))
    for i in range(3): put('DuckBird', 3.8, -3.4, ((i - 1) * .72, -.05, .78))
    for i in range(4): put('Balloon%d' % i, 6 + i * .7, -3.4, (0, 0, 1.1))
    put('Keg', 6.2, -4.4); put('Freezer', 7.6, -4.4); put('FreezerIce', 9.2, -4.4)
    for o in objs.values(): o.location = (0, 0, -500)
    sc = bpy.context.scene
    bpy.ops.mesh.primitive_plane_add(size=60); g = bpy.context.object; gm = bpy.data.materials.new('g'); gm.use_nodes = True; next(n for n in gm.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.45, .3, .6, 1); g.data.materials.append(gm)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.lens = 42; cam.location = (4.3, -15.5, 5.6); cam.rotation_euler = (deg(74), 0, 0)
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 3.4; sun.data.angle = .2; sun.rotation_euler = (deg(42), deg(24), 0); sc.collection.objects.link(sun)
    sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; next(n for n in sc.world.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.55, .45, .65, 1)
    for e in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
        try: sc.render.engine = e; break
        except TypeError: pass
    sc.render.resolution_x, sc.render.resolution_y = 1800, 1000; sc.view_settings.view_transform = 'Standard'
    sc.render.filepath = extra[0]; bpy.ops.render.render(write_still=True)
print('TOYS44_DONE', len(objs), flush=True)
