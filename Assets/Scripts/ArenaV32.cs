using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NeonSiege
{
    // ================================================================ V32：室内战斗 + 二楼可炸桥（用户拍板：都按推荐 —— B 点半室内、2 颗手雷炸断一段）
    //   三栋原来实心的楼改成能进去的两层楼：
    //     甜品工坊（北街区公寓 x -56..-24, z 10..30）· 火锅楼（南街区工厂 x -56..-36, z -30..-10）· 奶茶店（北连廊商铺 x 14..26, z 24..34）
    //   一楼 0–3.2 m，二楼地板 3.5 m，二楼天花 7 m；7 m 以上保留原来的实心楼体（街上看轮廓不变）。
    //   三座二楼桥（每段单独有血量，子弹打不断，2 颗汽水手雷 / 1 次蛋糕爆破炸断一段）：
    //     威化饼桥：甜品工坊 ↔ 火锅楼，跨夜市主街（x = -40，20 m，3 段）
    //     巧克力棒桥：奶茶店 ↔ A 点西侧观景台（z = 29，4 m，2 段）
    //     饼干桥：火锅楼 ↔ 南工厂西墙阳台，跨南小巷（z = -20，6 m，3 段）
    //   B 点半室内：布丁工坊加屋顶 + 两面蛋糕墙（能炸）。
    //   和 V26 走廊一样：新建的东西挪到 Arena 层级外（"V32 室内"），光照贴图按渲染器顺序匹配不受影响；寻路网格在这之后才烘。
    public partial class Arena
    {
        public static Transform V32Root;
        public const float FloorTop = 3.5f, Ceil1 = 3.2f, Ceil2 = 7f, WallT = .4f;
        public struct Room { public string name; public Rect r; public int floor; }
        public static readonly List<Room> Rooms = new List<Room>();             // 测试 / 遥测读：击杀位置分区
        public static readonly List<Rect> InteriorRects = new List<Rect>();     // 三栋楼的占地
        public static readonly List<BridgeSegment> Bridges = new List<BridgeSegment>();
        public static readonly List<Vector3> DoorPoints = new List<Vector3>();  // 每个门洞外侧 1 m（测试：能走到）

        Material wallIn, floorWood, floorTile, trim, rail;

        void V32Interiors()
        {
            Rooms.Clear(); InteriorRects.Clear(); Bridges.Clear(); DoorPoints.Clear();
            int before = transform.childCount;
            wallIn = Candy("v32WallIn", new Color(1f, .93f, .88f), .25f);
            floorWood = Pattern("v32Wood", new Color(.92f, .72f, .52f), new Color(.85f, .64f, .45f), false);
            floorTile = Pattern("v32Tile", new Color(1f, .86f, .9f), new Color(.95f, .97f, 1f), true);
            trim = Candy("v32Trim", new Color(1f, .55f, .7f), .45f);
            rail = Candy("v32Rail", new Color(.98f, .96f, .92f), .5f);

            // ---------------- 甜品工坊
            Interior("甜品工坊", -56, -24, 10, 30, 14, floorWood,
                doors: new[] { D('S', -52), D('S', -40.5f), D('N', -38), D('E', 12.8f) },
                windows1: new[] { W('S', -44, 4f, .9f, 2.2f), W('S', -28, 4f, .9f, 2.2f), W('N', -34, 3f), W('N', -52, 2.4f) },
                windows2: new[] { W('S', -52, 2.4f), W('S', -30, 3f), W('N', -48, 2.4f), W('N', -30, 2.4f), W('E', 14, 2f), W('E', 26, 2f) },
                bridgeDoors: new[] { D('S', -40) },
                stair: new StairSpec { top = new Vector3(-25.3f, 0, 22.6f), dirDown = Vector3.back, width = 1.6f },
                partitions: new[] { P('X', -40, 10, 30, new[] { 15.5f, 26f }, soft: 21f) },
                partitions2: new[] { P('X', -36, 10, 30, new[] { 20f }, low: true) });
            Box("甜品工坊 货架墙", new Vector3(-49f, 1.05f, 20f), new Vector3(8f, 2.1f, .8f), Candy("v32Shelf", new Color(1f, .78f, .82f), .4f));   // 挡住穿过南北窗户的斜向长视线
            for (int i = 0; i < 4; i++) Food(new[] { "CakeSlice", "Macarons", "Donut", "MilkTea" }[i], new Vector3(-52f + i * 2f, 2.12f, 20f), i * 40, .5f);
            // ---------------- 火锅楼
            Interior("火锅楼", -56, -36, -30, -10, 13, floorTile,
                doors: new[] { D('N', -52), D('N', -46), D('S', -40), D('E', -27.5f) },
                windows1: new[] { W('N', -42, 4f, .9f, 2.2f), W('S', -40, 2.4f), W('E', -14, 2f) },
                windows2: new[] { W('N', -52, 2.4f), W('N', -45, 2.4f), W('S', -50, 2.4f), W('S', -41, 2.4f), W('E', -14, 2f) },
                bridgeDoors: new[] { D('N', -40), D('E', -20) },
                stair: new StairSpec { top = new Vector3(-54.9f, 0, -21.6f), dirDown = Vector3.back, width = 1.6f },
                partitions: new[] { P('Z', -20, -56, -36, new[] { -52.5f, -45.5f }, soft: -49f) },   // 门错开南门（x = -40）和北窗，挡住南长街 → 主街的穿楼直线
                partitions2: new[] { P('Z', -18, -56, -36, new[] { -46f }, low: true) });
            // ---------------- 奶茶店（小，两层）
            Interior("奶茶店", 14, 26, 24, 34, 9, floorTile,
                doors: new[] { D('S', 20), D('N', 18.5f), D('E', 26.5f) },
                windows1: new[] { W('S', 16.5f, 2f), W('E', 29f, 2f) },
                windows2: new[] { W('S', 17, 2f), W('S', 23, 2f), W('N', 22, 2.4f) },
                bridgeDoors: new[] { D('E', 31.5f) },
                stair: new StairSpec { top = new Vector3(15.2f, 0, 31f), dirDown = Vector3.back, width = 1.5f },
                partitions: new PSpec[0], partitions2: new PSpec[0]);

            // ---------------- 桥
            Bridge("威化饼桥", new Vector3(-40, FloorTop, 10), new Vector3(-40, FloorTop, -10), 3, new Color(.95f, .78f, .5f), new Color(1f, .95f, .88f));
            // 巧克力棒桥 → A 点西侧观景台（实心 3.5 m 台子 + 往南的坡道）
            Box("A 点观景台", new Vector3(30.5f, FloorTop / 2, 31.5f), new Vector3(3f, FloorTop, 4f), Candy("v32Choco", new Color(.55f, .33f, .22f), .45f));   // 汉堡平台（33, 26.5）北边，不压它
            Box("观景台栏杆", new Vector3(30.5f, FloorTop + .5f, 33.45f), new Vector3(3f, 1f, .12f), rail, false);
            Box("观景台栏杆", new Vector3(30.5f, FloorTop + .5f, 29.55f), new Vector3(3f, 1f, .12f), rail, false);
            Ramp("观景台坡道", new Vector3(32f, FloorTop, 31.5f), Vector3.right, FloorTop, 6f, 1.6f, Candy("v32Choco", new Color(.55f, .33f, .22f), .45f), trim);   // 往东直接下到 A 点
            Bridge("巧克力棒桥", new Vector3(26, FloorTop, 31.5f), new Vector3(29f, FloorTop, 31.5f), 2, new Color(.45f, .27f, .18f), new Color(1f, .8f, .55f));
            // 饼干桥 → 南工厂西墙阳台（1.6 m 宽）+ 坡道下到南长街
            Box("工厂阳台", new Vector3(-30.8f, FloorTop / 2, -20f), new Vector3(1.6f, FloorTop, 8f), Candy("v32Biscuit", new Color(.93f, .75f, .45f), .35f));   // 南工厂西墙（x = -30）外面，小巷里
            Box("阳台栏杆", new Vector3(-30.8f, FloorTop + .5f, -15.95f), new Vector3(1.6f, 1f, .12f), rail, false);
            Ramp("阳台坡道", new Vector3(-30.8f, FloorTop, -24f), Vector3.back, FloorTop, 5.8f, 1.5f, Candy("v32Biscuit", new Color(.93f, .75f, .45f), .35f), trim);
            Bridge("饼干桥", new Vector3(-36, FloorTop, -20), new Vector3(-31.6f, FloorTop, -20), 3, new Color(.98f, .82f, .5f), new Color(.6f, .38f, .25f));

            // ---------------- B 点半室内（布丁工坊）：屋顶 + 西 / 北两面蛋糕墙
            {
                var c = SiteB; float R = 7.5f;
                var roofM = Pattern("v32PuddingRoof", new Color(1f, .85f, .45f), new Color(1f, .93f, .7f), false);
                foreach (var (dx, dz) in new[] { (-R, -R), (R, -R), (-R, R), (R, R) }) Box("布丁工坊柱", c + new Vector3(dx, 2.6f, dz), new Vector3(.5f, 5.2f, .5f), trim);
                var roof = Box("布丁工坊屋顶", c + new Vector3(0, 5.35f, 0), new Vector3(R * 2 + 1f, .3f, R * 2 + 1f), roofM, false); Tile(roof, 4, 4);
                Box("布丁工坊焦糖檐", c + new Vector3(0, 5.6f, 0), new Vector3(R * 2 + 1.6f, .2f, R * 2 + 1.6f), Candy("v32Caramel", new Color(.75f, .42f, .18f), .6f), false, 0, false);
                Lamp(c + new Vector3(0, 4.6f, 0), new Color(1f, .85f, .6f), 2.2f, 14f);
                V32SoftWall("布丁工坊西墙", c + new Vector3(-R, 0, 1.5f), 90, 6f, 3f);
                V32SoftWall("布丁工坊北墙", c + new Vector3(-1.5f, 0, R), 0, 6f, 3f);
            }

            if (V32Root == null) V32Root = new GameObject("V32 室内").transform;
            var moved = new List<Transform>(); for (int i = before; i < transform.childCount; i++) moved.Add(transform.GetChild(i));
            foreach (var t in moved) t.SetParent(V32Root, true);
            Debug.Log("NEON_V32 interiors=" + InteriorRects.Count + " rooms=" + Rooms.Count + " bridges=" + Bridges.Count + " doors=" + DoorPoints.Count);
        }

        // 建完整张图之后（烘寻路之前）：原来实心楼体里面 / 贴着的东西（橱窗内光等）关掉；记录挡门 / 挡桥的东西
        void V32PostBuild()
        {
            if (InteriorRects.Count == 0) return;
            foreach (var a in softWalls) afterNav.Add(a); softWalls.Clear();   // 排在原有蛋糕墙后面（breakWalls[0] 还是原来那面，老测试 M10 用）
            int hidden = 0;
            for (int i = 0; i < transform.childCount; i++)
            {
                var t = transform.GetChild(i);
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled) continue; var c = r.bounds.center;
                    foreach (var ir in InteriorRects)
                        if (c.x > ir.xMin + .15f && c.x < ir.xMax - .15f && c.z > ir.yMin + .15f && c.z < ir.yMax - .15f && c.y < Ceil2 && r.bounds.size.y < 6f)
                        { r.enabled = false; foreach (var col in r.GetComponents<Collider>()) col.enabled = false; hidden++; break; }
                }
            }
            Physics.SyncTransforms();
            int blocked = 0;
            foreach (var d in DoorPoints)
                foreach (var h in Physics.OverlapBox(d + Vector3.up * 1.1f, new Vector3(.6f, .9f, .6f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                { blocked++; Debug.Log("NEON_V32 door blocked at " + d.ToString("0.0") + " by " + h.name); }
            foreach (var bs in Bridges)
                foreach (var h in Physics.OverlapBox(bs.transform.position + Vector3.down * .9f, new Vector3(1.1f, .5f, .5f), bs.transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                    if (!h.transform.IsChildOf(bs.transform)) Debug.Log("NEON_V32 under bridge " + bs.name + ": " + h.name + " @" + h.bounds.center.ToString("0.0") + " top " + h.bounds.max.y.ToString("0.0"));
            Debug.Log("NEON_V32 post hidden=" + hidden + " blockedDoors=" + blocked);
        }

        // ---------------------------------------------------------------- 规格
        public struct Opening { public char side; public float at, w, sill, h; }
        static Opening D(char side, float at, float w = 1.6f) { return new Opening { side = side, at = at, w = w, sill = 0, h = 2.6f }; }
        static Opening W(char side, float at, float w, float sill = 1f, float h = 1.2f) { return new Opening { side = side, at = at, w = w, sill = sill, h = h }; }
        public struct StairSpec { public Vector3 top; public Vector3 dirDown; public float width; }
        public struct PSpec { public char axis; public float at, from, to; public float[] doors; public float soft; public bool low; }
        static PSpec P(char axis, float at, float from, float to, float[] doors, float soft = float.NaN, bool low = false) { return new PSpec { axis = axis, at = at, from = from, to = to, doors = doors, soft = soft, low = low }; }

        // ---------------------------------------------------------------- 一栋楼
        void Interior(string name, float x0, float x1, float z0, float z1, float h, Material floor,
            Opening[] doors, Opening[] windows1, Opening[] windows2, Opening[] bridgeDoors, StairSpec stair, PSpec[] partitions, PSpec[] partitions2)
        {
            var rect = Rect.MinMaxRect(x0, z0, x1, z1); InteriorRects.Add(rect);
            // 1) 关掉原来的实心楼体（保留渲染器数量 → 光照贴图顺序不变），拿它的材质当外墙
            Material skin = brick;
            for (int i = 0; i < transform.childCount; i++)
            {
                var t = transform.GetChild(i); var r = t.GetComponent<Renderer>(); if (r == null) continue;
                var b = r.bounds; if (Mathf.Abs(b.center.x - rect.center.x) < .5f && Mathf.Abs(b.center.z - rect.center.y) < .5f && Mathf.Abs(b.size.x - rect.width) < .6f && Mathf.Abs(b.size.z - rect.height) < .6f && b.size.y > 6f)
                { skin = r.sharedMaterial; r.enabled = false; var c = t.GetComponent<Collider>(); if (c != null) c.enabled = false; }
            }
            minimapBlocks.RemoveAll(m => Mathf.Abs(m.center.x - rect.center.x) < .5f && Mathf.Abs(m.center.y - rect.center.y) < .5f && Mathf.Abs(m.width - rect.width) < .6f);
            float cx = rect.center.x, cz = rect.center.y;
            // 2) 7 m 以上的实心楼体 + 两层地板
            Box(name + " 上层楼体", new Vector3(cx, (Ceil2 + h) / 2, cz), new Vector3(x1 - x0, h - Ceil2, z1 - z0), skin, false);
            var f1 = Box(name + " 一楼地板", new Vector3(cx, .015f, cz), new Vector3(x1 - x0 - .2f, .03f, z1 - z0 - .2f), floor, false, 0, false); Tile(f1, (x1 - x0) / 2f, (z1 - z0) / 2f);
            // 二楼楼板：留出楼梯洞
            Vector3 sdir = stair.dirDown.normalized; float run = 6f;
            Vector3 sTop = new Vector3(stair.top.x, FloorTop, stair.top.z), sBot = sTop + sdir * run;
            Rect hole = Rect.MinMaxRect(Mathf.Min(sTop.x, sBot.x) - stair.width / 2 - .05f, Mathf.Min(sTop.z, sBot.z) - stair.width / 2 - .05f, Mathf.Max(sTop.x, sBot.x) + stair.width / 2 + .05f, Mathf.Max(sTop.z, sBot.z) + stair.width / 2 + .05f);
            if (Mathf.Abs(sdir.x) > .5f) hole = Rect.MinMaxRect(Mathf.Min(sTop.x, sBot.x) - .05f, sTop.z - stair.width / 2 - .05f, Mathf.Max(sTop.x, sBot.x) + .05f, sTop.z + stair.width / 2 + .05f);
            else hole = Rect.MinMaxRect(sTop.x - stair.width / 2 - .05f, Mathf.Min(sTop.z, sBot.z) - .05f, sTop.x + stair.width / 2 + .05f, Mathf.Max(sTop.z, sBot.z) + .05f);
            Slab(name + " 二楼楼板", Rect.MinMaxRect(x0 + WallT, z0 + WallT, x1 - WallT, z1 - WallT), hole, floor);
            bool sx = Mathf.Abs(sdir.x) > .5f;   // 栏杆放在洞远离外墙的那一边
            float railX = hole.center.x < cx ? hole.xMax + .06f : hole.xMin - .06f, railZ = hole.center.y < cz ? hole.yMax + .06f : hole.yMin - .06f;
            Box(name + " 楼梯洞栏杆", new Vector3(sx ? hole.center.x : railX, FloorTop + .5f, sx ? railZ : hole.center.y), sx ? new Vector3(hole.width, 1f, .12f) : new Vector3(.12f, 1f, hole.height), rail, false);
            Ramp(name + " 楼梯", sTop, sdir, FloorTop, run, stair.width, trim, rail);
            // 3) 外墙（一楼 0–3.5 有门窗，二楼 3.5–7 有窗 + 桥门）
            Face(name, 'S', x0, x1, z0, z1, skin, doors, windows1, windows2, bridgeDoors);
            Face(name, 'N', x0, x1, z0, z1, skin, doors, windows1, windows2, bridgeDoors);
            Face(name, 'E', x0, x1, z0, z1, skin, doors, windows1, windows2, bridgeDoors);
            Face(name, 'W', x0, x1, z0, z1, skin, doors, windows1, windows2, bridgeDoors);
            // 4) 隔墙
            foreach (var p in partitions) Partition(name, p, 0, Ceil1);
            foreach (var p in partitions2) Partition(name, p, FloorTop, p.low ? FloorTop + 1.2f : Ceil2);
            // 5) 灯 + 道具 + 房间登记
            for (int fl = 0; fl < 2; fl++)
            {
                float y = fl == 0 ? Ceil1 - .25f : Ceil2 - .3f;
                for (float lx = x0 + 6; lx < x1 - 2; lx += 10)
                {
                    Lamp(new Vector3(lx, y, cz), new Color(1f, .85f, .65f), 1.8f, 11f);
                    Glowbox(name + " 吊灯", new Vector3(lx, y + .15f, cz), new Vector3(1.6f, .06f, .4f), Glow(new Color(1f, .9f, .75f), 1.3f));
                }
                Rooms.Add(new Room { name = name + (fl == 0 ? " 一楼" : " 二楼"), r = rect, floor = fl });
            }
            Box(name + " 招牌", new Vector3(cx, Ceil2 + .9f, z0 - .25f), new Vector3(Mathf.Min(10, x1 - x0 - 2), 1.3f, .2f), trim, false, 0, false);
            Sign(name, new Vector3(cx, Ceil2 + .9f, z0 - .37f), 180, new Color(1f, .95f, .85f), 1.1f);
            Sign(name, new Vector3(cx, Ceil2 + .9f, z1 + .3f), 0, new Color(1f, .95f, .85f), 1.1f);
            Furnish(name, rect);
        }

        // 带洞的楼板：四块拼
        void Slab(string name, Rect r, Rect hole, Material m)
        {
            const float th = FloorTop - Ceil1;
            void Piece(float ax, float az, float bx, float bz) { if (bx - ax < .05f || bz - az < .05f) return; var o = Box(name, new Vector3((ax + bx) / 2, Ceil1 + th / 2, (az + bz) / 2), new Vector3(bx - ax, th, bz - az), m, false); Tile(o, (bx - ax) / 2f, (bz - az) / 2f); }
            Piece(r.xMin, r.yMin, r.xMax, hole.yMin);
            Piece(r.xMin, hole.yMax, r.xMax, r.yMax);
            Piece(r.xMin, hole.yMin, hole.xMin, hole.yMax);
            Piece(hole.xMax, hole.yMin, r.xMax, hole.yMax);
        }

        // 一面外墙：按开口切成竖条 + 横条
        void Face(string name, char side, float x0, float x1, float z0, float z1, Material skin, Opening[] doors, Opening[] w1, Opening[] w2, Opening[] bdoors)
        {
            bool alongX = side == 'S' || side == 'N';
            float a0 = alongX ? x0 : z0, a1 = alongX ? x1 : z1;
            float fixedC = side == 'S' ? z0 + WallT / 2 : side == 'N' ? z1 - WallT / 2 : side == 'W' ? x0 + WallT / 2 : x1 - WallT / 2;
            var ops = new List<Opening>();
            foreach (var o in doors) if (o.side == side) { ops.Add(o); Vector3 outP = alongX ? new Vector3(o.at, 0, side == 'S' ? z0 - 1f : z1 + 1f) : new Vector3(side == 'W' ? x0 - 1f : x1 + 1f, 0, o.at); DoorPoints.Add(outP); }
            foreach (var o in w1) if (o.side == side) ops.Add(o);
            foreach (var o in w2) if (o.side == side) { var q = o; q.sill += FloorTop; ops.Add(q); }
            foreach (var o in bdoors) if (o.side == side) { var q = o; q.sill = FloorTop; q.h = 2.6f; ops.Add(q); }
            void Seg(float s0, float s1, float y0, float y1, Material m)
            {
                if (s1 - s0 < .02f || y1 - y0 < .02f) return;
                float mid = (s0 + s1) / 2, ym = (y0 + y1) / 2;
                Vector3 c = alongX ? new Vector3(mid, ym, fixedC) : new Vector3(fixedC, ym, mid);
                Vector3 sz = alongX ? new Vector3(s1 - s0, y1 - y0, WallT) : new Vector3(WallT, y1 - y0, s1 - s0);
                Box(name + " 外墙", c, sz, m, y1 - y0 > 1.1f && y0 < .1f);
            }
            // 竖向切分点
            var cuts = new List<float> { a0, a1 };
            foreach (var o in ops) { cuts.Add(Mathf.Clamp(o.at - o.w / 2, a0, a1)); cuts.Add(Mathf.Clamp(o.at + o.w / 2, a0, a1)); }
            cuts.Sort();
            for (int i = 0; i < cuts.Count - 1; i++)
            {
                float s0 = cuts[i], s1 = cuts[i + 1]; if (s1 - s0 < .02f) continue; float mid = (s0 + s1) / 2;
                // 这一条竖带里有哪些开口（按高度从下到上）
                var here = ops.FindAll(o => mid > o.at - o.w / 2 && mid < o.at + o.w / 2); here.Sort((p, q) => p.sill.CompareTo(q.sill));
                float y = 0;
                foreach (var o in here) { Seg(s0, s1, y, o.sill, skin); y = o.sill + o.h; if (o.sill > .01f) Box(name + " 窗台", alongX ? new Vector3(mid, o.sill - .03f, fixedC) : new Vector3(fixedC, o.sill - .03f, mid), alongX ? new Vector3(s1 - s0, .06f, WallT + .16f) : new Vector3(WallT + .16f, .06f, s1 - s0), trim, false, 0, false); }
                Seg(s0, s1, y, Ceil2, skin);
            }
            // 门框装饰
            foreach (var o in ops) if (o.sill < .01f || Mathf.Abs(o.sill - FloorTop) < .01f && o.h > 2f)
                {
                    float top = o.sill + o.h;
                    Box(name + " 门楣", alongX ? new Vector3(o.at, top + .08f, fixedC) : new Vector3(fixedC, top + .08f, o.at), alongX ? new Vector3(o.w + .3f, .16f, WallT + .12f) : new Vector3(WallT + .12f, .16f, o.w + .3f), trim, false, 0, false);
                }
        }

        void Partition(string name, PSpec p, float y0, float y1)
        {
            bool alongZ = p.axis == 'X';   // 'X' = 在 x = at 处、沿 z 方向的墙
            var cuts = new List<(float, float)>(); float s = p.from + WallT;
            var gaps = new List<(float, float)>();
            foreach (var d in p.doors) gaps.Add((d - .8f, d + .8f));
            if (!float.IsNaN(p.soft)) gaps.Add((p.soft - 1.5f, p.soft + 1.5f));
            gaps.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            foreach (var g in gaps) { cuts.Add((s, g.Item1)); s = g.Item2; }
            cuts.Add((s, p.to - WallT));
            foreach (var (a, b) in cuts)
            {
                if (b - a < .05f) continue; float m = (a + b) / 2;
                Vector3 c = alongZ ? new Vector3(p.at, (y0 + y1) / 2, m) : new Vector3(m, (y0 + y1) / 2, p.at);
                Vector3 sz = alongZ ? new Vector3(.25f, y1 - y0, b - a) : new Vector3(b - a, y1 - y0, .25f);
                Box(name + " 隔墙", c, sz, p.low ? trim : wallIn, y0 < .1f);
            }
            // 门洞上方的过梁
            if (!p.low) foreach (var d in p.doors) { Vector3 c = alongZ ? new Vector3(p.at, (2.6f + y1) / 2 + (y0 > 0 ? y0 : 0) * 0, d) : new Vector3(d, (2.6f + y1) / 2, p.at); if (y0 < .1f) Box(name + " 过梁", c, alongZ ? new Vector3(.25f, y1 - 2.6f, 1.6f) : new Vector3(1.6f, y1 - 2.6f, .25f), wallIn, false); else Box(name + " 过梁", alongZ ? new Vector3(p.at, (y0 + 2.6f + y1) / 2, d) : new Vector3(d, (y0 + 2.6f + y1) / 2, p.at), alongZ ? new Vector3(.25f, y1 - y0 - 2.6f, 1.6f) : new Vector3(1.6f, y1 - y0 - 2.6f, .25f), wallIn, false); }
            if (!float.IsNaN(p.soft) && y0 < .1f)
            {
                Vector3 bp = alongZ ? new Vector3(p.at, 0, p.soft) : new Vector3(p.soft, 0, p.at);
                V32SoftWall(name + " 蛋糕隔墙", bp, alongZ ? 90 : 0, 3f, Ceil1);
            }
        }

        // 能打穿 / 炸开的蛋糕墙（寻路网格烘完后再建，和原来的 BreakableWall 一样）
        readonly List<System.Action> softWalls = new List<System.Action>();
        void V32SoftWall(string label, Vector3 basePos, float rotY, float width, float height)
        {
            softWalls.Add(() =>
            {
                var go = new GameObject(label); go.transform.position = basePos; go.transform.rotation = Quaternion.Euler(0, rotY, 0);
                var w = go.AddComponent<BreakWall>(); w.layers = CakeLayers(); w.Build(width, height, .3f, plaster);
                if (V32Root == null) V32Root = new GameObject("V32 室内").transform;
                go.transform.SetParent(V32Root, true); breakWalls.Add(w);
            });
        }

        // 室内道具：柜台 / 桌子 / 箱子当掩体（实心，和街上的掩体同一套高度：1.1 m 半身、2.1 m 全身）
        void Furnish(string name, Rect r)
        {
            var rng = new System.Random(name.GetHashCode());
            var counter = Candy("v32Counter", new Color(1f, .78f, .82f), .4f); var top = Candy("v32CounterTop", new Color(.98f, .96f, .92f), .6f);
            string[] foods = { "CakeSlice", "Donut", "MilkTea", "Burger", "Macarons", "Ramen", "Dumpling" };
            for (int fl = 0; fl < 2; fl++)
            {
                float y = fl == 0 ? 0 : FloorTop;
                int n = Mathf.Clamp(Mathf.RoundToInt(r.width * r.height / 90f), 2, 6);
                for (int i = 0; i < n; i++)
                {
                    float px = Mathf.Lerp(r.xMin + 3f, r.xMax - 3f, (i + .5f) / n), pz = r.center.y + ((i % 2 == 0) ? -1 : 1) * r.height * .22f;
                    bool tall = (i + fl) % 3 == 0; float hh = tall ? 2.1f : 1.1f;
                    Vector3 p = new Vector3(px, y, pz);
                    if (Physics.CheckBox(p + Vector3.up * (hh / 2 + .05f), new Vector3(1.3f, hh / 2, .7f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                    Box(name + (tall ? " 货架" : " 柜台"), p + Vector3.up * hh / 2, new Vector3(2.4f, hh, 1.1f), counter, tall);
                    Box(name + " 台面", p + Vector3.up * (hh + .03f), new Vector3(2.5f, .06f, 1.2f), top, false, 0, false);
                    Food(foods[rng.Next(foods.Length)], p + Vector3.up * (hh + .06f), rng.Next(360), .5f);
                }
            }
        }

        // ---------------------------------------------------------------- 二楼桥：from → to 的直线，分 n 段
        void Bridge(string name, Vector3 from, Vector3 to, int n, Color deck, Color railC)
        {
            var deckM = Pattern("v32Deck" + name, deck, Color.Lerp(deck, Color.white, .25f), false);
            var railM = Candy("v32Rail" + name, railC, .45f);
            Vector3 d = to - from; float len = d.magnitude; Vector3 dir = d / len; float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = from + dir * (len * i / n), b = from + dir * (len * (i + 1) / n), c = (a + b) / 2;
                var go = new GameObject(name + " 第" + (i + 1) + "段"); go.transform.position = c; go.transform.rotation = Quaternion.Euler(0, yaw, 0);
                go.transform.SetParent(transform, true);
                var seg = go.AddComponent<BridgeSegment>(); seg.Build(len / n, 2.4f, deckM, railM); seg.bridgeName = name; seg.index = i;
                Bridges.Add(seg);
            }
            Glowbox(name + " 灯条", from + Vector3.down * .32f + dir * len / 2, new Vector3(.05f, .05f, len), Glow(new Color(1f, .8f, .55f), 1.6f), yaw);
            Sign(name + " · 可以炸断", from + dir * (len / 2) + Vector3.down * .9f + Quaternion.Euler(0, yaw + 90, 0) * Vector3.forward * 1.25f, yaw + 90, new Color(1f, .85f, .6f), .45f);
        }
    }

    // ================================================================ 桥的一段：子弹打不断，爆炸伤害累计 ≥ Hp 就断；每回合复原
    public class BridgeSegment : MonoBehaviour, IDamageable
    {
        public const float Hp = 150f, FallDamage = 20f;   // 汽水手雷 95 → 2 颗；蛋糕爆破直接断
        public float hp = Hp; public string bridgeName; public int index;
        public bool Broken { get { return hp <= 0; } }
        public static int Breaks;
        GameObject visual; BoxCollider deckCol; readonly List<Collider> cols = new List<Collider>(); NavMeshObstacle hole; float len, width;
        readonly List<GameObject> debris = new List<GameObject>();

        public void Build(float length, float w, Material deckM, Material railM)
        {
            len = length; width = w;
            visual = new GameObject("外观"); visual.transform.SetParent(transform, false);
            GameObject Part(Vector3 lp, Vector3 s, Material m, bool col)
            {
                var o = GameObject.CreatePrimitive(PrimitiveType.Cube); o.transform.SetParent(visual.transform, false); o.transform.localPosition = lp; o.transform.localScale = s;
                o.GetComponent<Renderer>().sharedMaterial = m; var c = o.GetComponent<Collider>(); if (!col) Object.Destroy(c); else cols.Add(c); return o;
            }
            var deck = Part(new Vector3(0, -.15f, 0), new Vector3(w, .3f, length + .02f), deckM, true); deckCol = deck.GetComponent<BoxCollider>();
            for (int k = 0; k < Mathf.Max(2, Mathf.RoundToInt(length / .6f)); k++) Part(new Vector3(0, .005f, -length / 2 + .3f + k * .6f), new Vector3(w * .92f, .02f, .08f), railM, false);   // 威化纹
            for (int s = -1; s <= 1; s += 2)
            {
                Part(new Vector3(s * (w / 2 - .06f), .5f, 0), new Vector3(.12f, 1f, length), railM, true);            // 栏杆（站着能往下打，蹲下全挡）
                Part(new Vector3(s * (w / 2 - .06f), 1.03f, 0), new Vector3(.2f, .06f, length + .02f), deckM, false);
            }
            hole = gameObject.AddComponent<NavMeshObstacle>(); hole.shape = NavMeshObstacleShape.Box; hole.size = new Vector3(w, .8f, length); hole.center = new Vector3(0, .1f, 0); hole.carving = true; hole.enabled = false;
        }
        public void ResetRound()
        {
            hp = Hp; visual.SetActive(true); foreach (var c in cols) c.enabled = true; hole.enabled = false;
            foreach (var d in debris) if (d != null) Destroy(d); debris.Clear();
        }
        public bool TakeDamage(float amount, Fighter source, bool explosive)
        {
            if (Broken) return false;
            if (!explosive) { if (Random.value < .2f) Fx.Burst(transform.position, Vector3.up, new Color(1f, .85f, .55f), 3, 1.5f, .05f, .3f, 1); return true; }   // 子弹：掉点渣，不掉血
            hp -= amount;
            Fx.Burst(transform.position, Vector3.up, new Color(1f, .82f, .5f), 10, 3f, .08f, .5f, 1);
            if (hp <= 0) Break(source);
            return true;
        }
        public void Break(Fighter by)
        {
            hp = 0; Breaks++;
            // 站在这段上的人：一起掉下去（-20）
            if (Match.I != null)
                foreach (var f in Match.I.fighters)
                {
                    if (!f.alive) continue; Vector3 lp = transform.InverseTransformPoint(f.transform.position);
                    if (Mathf.Abs(lp.x) < width / 2 + .2f && Mathf.Abs(lp.z) < len / 2 + .2f && lp.y > -.4f && lp.y < 1.5f) f.ReceiveDamage(FallDamage, by, f.Chest, false, false);
                }
            visual.SetActive(false); foreach (var c in cols) c.enabled = false; hole.enabled = true;
            Sfx.Play("food_bridge_break", transform.position, 1f, Random.Range(.92f, 1.06f), 1f, 90f);
            Fx.Debris(transform.position, new Color(.95f, .78f, .5f), 40);
            Fx.Shake(transform.position, .4f, 20f);
            // 掉到街上的碎块：两块饼干掩体（1.1 m，实心）
            Vector3 g = Skills.GroundAt(transform.position + Vector3.down * .5f);
            for (int k = 0; k < 2; k++)
            {
                var o = GameObject.CreatePrimitive(PrimitiveType.Cube); o.name = "断桥碎块（掩体）";
                o.transform.position = g + transform.rotation * new Vector3((k == 0 ? -.6f : .7f), .55f, (k == 0 ? -len * .2f : len * .22f));
                o.transform.rotation = transform.rotation * Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(-25f, 25f), Random.Range(-10f, 10f));
                o.transform.localScale = new Vector3(width * .7f, 1.1f, Mathf.Min(1.6f, len * .35f));
                o.GetComponent<Renderer>().sharedMaterial = visual.GetComponentInChildren<Renderer>(true).sharedMaterial;
                debris.Add(o);
                Sfx.Play("food_debris", o.transform.position, .8f, 1f, 1f, 40f);
            }
            if (Match.I != null) Match.I.Feed(bridgeName + " 第 " + (index + 1) + " 段被炸断了！", new Color(1f, .75f, .4f));
            if (Match.I != null && Match.I.autoplay) Debug.Log("NEON_V32 r" + Match.I.round + " bridge " + bridgeName + "#" + index + " by " + (by != null ? by.Hero.name : "?"));
        }
    }
}
