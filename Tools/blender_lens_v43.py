# V43：每把枪一个立体食物镜框（正交渲染，透明底，中间镂空）→ Assets/Resources/Toon/Playset/Lens_<枪>.png
# blender -b --factory-startup --python-exit-code 1 -P Tools/blender_lens_v43.py
import bpy, math, os, random, sys
from mathutils import Vector
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'Assets/Resources/Toon/Playset')
def lin(h):
    c = [int(h[i:i+2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c] + [1]
mats = {}
def mat(h, rough=.28):
    k = (h, rough)
    if k not in mats:
        m = bpy.data.materials.new(h); m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
        b.inputs['Base Color'].default_value = lin(h); b.inputs['Roughness'].default_value = rough
        if 'Coat Weight' in b.inputs: b.inputs['Coat Weight'].default_value = .45
        mats[k] = m
    return mats[k]
def done(o, h, rough=.28):
    o.data.materials.clear(); o.data.materials.append(mat(h, rough))
    for p in o.data.polygons: p.use_smooth = True
    return o
def ring(R, r, h, z=0, sz=1, rough=.28):
    bpy.ops.mesh.primitive_torus_add(major_segments=160, minor_segments=20, major_radius=R, minor_radius=r, location=(0, 0, z)); o = bpy.context.object; o.scale.z = sz; return done(o, h, rough)
K = 1.6   # 装饰放大倍数
def ball(x, y, z, r, h, s=(1, 1, 1), rot=0, rough=.28):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=18, radius=r * K, location=(x, y, z), rotation=(0, 0, rot)); o = bpy.context.object; o.scale = s; return done(o, h, rough)
def box(x, y, z, s, h, rot=0, bev=.3):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, z), rotation=(0, 0, rot)); o = bpy.context.object; o.scale = s
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    m = o.modifiers.new('b', 'BEVEL'); m.width = min(s) * bev; m.segments = 4; return done(o, h)
def arc(R, r, a0, a1, h, z=0):   # 一段圆弧管子
    cu = bpy.data.curves.new('arc', 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = r; cu.bevel_resolution = 6; cu.use_fill_caps = True
    n = 14; sp = cu.splines.new('POLY'); sp.points.add(n - 1)
    for i in range(n):
        a = a0 + (a1 - a0) * i / (n - 1); sp.points[i].co = (R * math.cos(a), R * math.sin(a), z, 1)
    o = bpy.data.objects.new('arc', cu); bpy.context.collection.objects.link(o); cu.materials.append(mat(h)); return o
def at(deg, R): a = math.radians(deg); return R * math.cos(a), R * math.sin(a), a
def ticks(h, R=.865, r=.013):   # 四个刻度，指向中心
    for d in range(0, 360, 90): x, y, a = at(d, R); box(x, y, .03, (.055, r, r), h, a)
def face(x, y, z, r):   # 小脸
    r *= K
    for s in (-1, 1): ball(x + s * r * .34, y + r * .05, z + r * .84, r * .11 / K, '3A1420'); ball(x + s * r * .56, y - r * .2, z + r * .72, r * .13 / K, 'FF8FA8', (1, .6, .5))
D = (45, 135, 225, 315)
def smg():
    ring(.93, .04, '2FD3C0'); ring(.888, .017, 'FFF3DC', .02)
    for i in range(20): x, y, a = at(i * 18 + 9, .945); ball(x, y, .045, .026, '4A2414', rough=.12)
    for d in (90, 270):
        x, y, a = at(d, .945); ball(x, y, .05, .056, 'FFB3C8'); face(x, y, .05, .056)
def ar():
    for i in range(24): arc(.93, .043, math.radians(i * 15), math.radians(i * 15 + 15), 'E8263C' if i % 2 else 'FFF6E4')
    ring(.885, .013, 'FFC928', .02); random.seed(4)
    for d in D:
        for k in range(9): x, y, a = at(d + random.uniform(-9, 9), .94 + random.uniform(-.018, .022)); ball(x, y, .05 + random.uniform(0, .03), random.uniform(.022, .034), random.choice(['FFF6DC', 'FFE28A', 'FFF0C4']), rough=.5)
def lmg():
    ring(.935, .042, '2B2F7A'); ring(.895, .015, 'FF8A3C', .02); ring(.965, .012, 'FFF3DC', .03)
    for i, d in enumerate(D):
        x, y, a = at(d, .925); box(x, y, .06, (.115, .2, .07), 'FFF8EC', a, .45); box(x, y, .125, (.12, .195, .05), ('FF7B4A', 'FF4F64', 'FFD04A', 'FF7B4A')[i], a, .45); box(x, y, .13, (.128, .04, .07), '1E4A33', a, .2)
def fs():
    ring(.94, .036, 'E3B062', rough=.45); ring(.893, .024, 'F3D08C', .01, rough=.45)
    for i in range(16): x, y, a = at(i * 22.5 + 11.25, .92); box(x, y, .03, (.1, .02, .05), 'A8622C', a)
    for d in (74, 90, 106):
        x, y, a = at(d, .945); ball(x, y, .06, .05, 'FFF6E8', rot=a)
        for k in range(5): q = a - 1.0 + k * .5; ball(x + .056 * math.cos(q), y + .056 * math.sin(q), .1, .014, 'FFE9CC')
    x, y, a = at(90, .945); face(x, y, .066, .05)
def p9():
    ring(.93, .044, 'E3202C', rough=.16); ring(.884, .015, 'FFF3DC', .02)
    for d, l in ((200, .8), (222, 1.1), (244, .7), (298, 1.05), (320, .75), (340, .9)): x, y, a = at(d, .885); ball(x, y - .02 * l, .03, .024 * l, 'E3202C', (1, 1.5, 1), rough=.16)
    for k in range(7): a = math.radians(90 + (k - 3) * 7); x, y = .955 * math.cos(a), .955 * math.sin(a); ball(x, y, .055, .042, '3FAE3C' if k % 2 else '6CCB3E', (1.1, .42, .5), a + (k - 3) * .18)
    ball(0, .965, .07, .018, '2E7D32')
def dmr():
    ring(.945, .036, 'FFC21A'); ring(.905, .022, 'FFF0BE', .012); ring(.875, .008, 'E0344A', .03)
    for d in D:
        for k in (-1, 0, 1): x, y, a = at(d + k * 6.4, .943); ball(x, y, .055, .038 if k == 0 else .032, 'D8122C', rough=.08); ball(x - .019, y + .02, .055 + (.055 if k == 0 else .046), .006, 'FFFFFF')
    for i in range(36):
        if i % 9: x, y, a = at(i * 10, .872); box(x, y, .03, (.022 if i % 3 else .034, .006, .008), 'FFF3DC', a)
def br():
    ring(.935, .036, 'B48CFF'); ring(.893, .016, 'FF6FA6', .015)
    for i in range(24):
        if i % 6 == 3: continue
        x, y, a = at(i * 15, .945); ball(x, y, .035, .032, 'FFF4E6', (1, 1, .7), rough=.5); ball(x, y, .08, .024, 'FFFBF2', (1, 1, .8), rough=.5); ball(x, y, .115, .011, 'FFFFFF', rough=.5)
    for d in D: x, y, a = at(d, .943); ball(x, y, .06, .046, 'E8173C', rough=.1); ball(x - .024, y + .025, .125, .007, 'FFFFFF')
sc = bpy.context.scene
for i in ('CYCLES',):
    sc.render.engine = i
sc.cycles.samples = 40; sc.cycles.use_denoising = True; sc.render.film_transparent = True
sc.render.resolution_x = sc.render.resolution_y = 1024; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'; sc.view_settings.view_transform = 'Standard'
for name, build, tick in (('SMG7', smg, 'FFF3DC'), ('AR9', ar, 'FFF3DC'), ('LMG2', lmg, 'FFF3DC'), ('FS12', fs, 'FFF3DC'), ('P9', p9, 'FFF3DC'), ('DMR3', dmr, 'FFF3DC'), ('BR5', br, 'FFF3DC')):
    if '--' in sys.argv and name not in sys.argv: continue
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete()
    build(); ticks(tick)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2.2; cam.location = (0, 0, 5); sc.camera = cam
    for loc, e, sz in (((-3, 3.5, 4), 230, 2.5), ((3.5, -1.5, 4.5), 70, 4)):
        l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.size = sz; o = bpy.data.objects.new('l', l); o.location = loc; o.rotation_euler = (-Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
    w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    bg = next((n for n in w.node_tree.nodes if n.type == 'BACKGROUND'), None)
    if bg: bg.inputs[0].default_value = (1, .93, .96, 1); bg.inputs[1].default_value = .55
    sc.render.filepath = os.path.join(OUT, 'Lens_' + name + '.png'); bpy.ops.render.render(write_still=True)
print('LENS_DONE')
