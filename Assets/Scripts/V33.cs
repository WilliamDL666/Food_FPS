using System.Collections.Generic;
using UnityEngine;

namespace NeonSiege
{
    // ================================================================ V33：楼面装饰 —— 街上不再看到"整面空墙"
    //   每面朝街的楼墙按 3 m 一格排：一楼 遮阳棚 / 招牌，二楼以上 阳台 / 空调外机 / 灯笼，顶上一排霓虹字招牌。
    //   零件来自 Tools/blender_street_kit.py（Toon/FoodScenes/*），全部没有碰撞体（不影响寻路和对枪线），建在 Arena 层级外。
    public static class V33
    {
        public static GameObject Root; public static int Placed, Skipped;
        struct FaceSpec { public float a0, a1, plane, h; public Vector3 normal; public bool alongX; public string street; }
        static readonly string[] ShopNames = { "糖水铺", "烤串", "鸡蛋仔", "奶茶", "麻辣烫", "炸鸡", "甜品屋", "煎饼", "蛋挞", "寿司", "章鱼烧", "冰粉", "肠粉", "汤圆", "豆花" };
        static readonly Color[] SignCols = { new Color(1f, .45f, .62f), new Color(.45f, .85f, 1f), new Color(1f, .8f, .3f), new Color(.5f, .95f, .7f), new Color(.8f, .6f, 1f), new Color(1f, .6f, .4f) };

        public static void Dress(Arena arena)
        {
            if (Root != null) Object.Destroy(Root);
            Placed = Skipped = 0;
            if (arena == null || !ToonAssets.Available) return;
            Root = new GameObject("V33 楼面装饰（不在烘焙匹配范围内）");
            Physics.SyncTransforms();
            var faces = new List<FaceSpec>();
            void F(float a0, float a1, float plane, Vector3 n, float h, string street) { faces.Add(new FaceSpec { a0 = a0, a1 = a1, plane = plane, normal = n, h = h, alongX = Mathf.Abs(n.z) > .5f, street = street }); }
            // 夜市主街两侧
            F(-56, -24, 10, Vector3.back, 14, "主街"); F(-18, Arena.LinkX0, 10, Vector3.back, 16, "主街"); F(Arena.LinkX1, 14, 10, Vector3.back, 16, "主街");
            F(-56, -36, -10, Vector3.forward, 13, "主街"); F(-30, Arena.LinkX0, -10, Vector3.forward, 15, "主街"); F(Arena.LinkX1, 14, -10, Vector3.forward, 15, "主街");
            // 南北长街两侧
            F(-56, -24, 30, Vector3.forward, 14, "北街"); F(-18, Arena.LinkX0, 30, Vector3.forward, 16, "北街"); F(Arena.LinkX1, 14, 30, Vector3.forward, 16, "北街");
            F(-70, 70, Harbour.I?60:50, Vector3.back, 20, "北街");
            F(-56, -36, -30, Vector3.back, 13, "南街"); F(-30, Arena.LinkX0, -30, Vector3.back, 15, "南街"); F(Arena.LinkX1, 14, -30, Vector3.back, 15, "南街");
            F(-70, 70, Harbour.I?-60:-50, Vector3.forward, 20, "南街");
            int seed = 0;
            foreach (var f in faces) Dress(f, ref seed);
            Debug.Log("NEON_V33 placed=" + Placed + " skipped=" + Skipped);
        }

        static void Dress(FaceSpec f, ref int seed)
        {
            var rng = new System.Random(Mathf.RoundToInt(f.plane * 100 + f.a0 * 7));
            float step = 3.2f;
            for (float a = f.a0 + 1.8f; a <= f.a1 - 1.8f; a += step, seed++)
            {
                Vector3 baseP = f.alongX ? new Vector3(a, 0, f.plane) : new Vector3(f.plane, 0, a);
                if (InsideInterior(baseP, f)) { /* V32 室内楼：照样装饰外立面，但避开门窗高度 */ }
                int k = rng.Next(100);
                // 一楼：每两格一个遮阳棚（离地 2.95 m，人从下面走），隔一格一块招牌
                if (seed % 2 == 0) Mount("Awning", baseP + Vector3.up * 2.95f, f.normal, new Vector3(3f, 0, 0), true);
                else Sign(baseP + Vector3.up * 3.3f, f.normal, ShopNames[rng.Next(ShopNames.Length)], SignCols[rng.Next(SignCols.Length)]);
                // 二楼以上：阳台 / 空调 / 灯笼（7 m 以上，避开 V32 二楼窗）
                if (f.h > 11) BerryMarket.UpperWindow(baseP + Vector3.up * (f.h - 2.65f), f.normal);
                if (f.h >= 16 && k > 38) BerryMarket.UpperWindow(baseP + Vector3.up * (f.h - 5.22f), f.normal);
                float y1 = 7.6f + (k % 3) * .4f;
                if (k < 35 && f.h > 10) Mount("Balcony", baseP + Vector3.up * y1, f.normal, new Vector3(2.8f, 0, 0), false);
                else if (k < 70) Mount("ACUnit", baseP + Vector3.up * (y1 + .3f) + Side(f) * (rng.Next(2) == 0 ? -.8f : .8f), f.normal, new Vector3(.9f, 0, 0), false);
                if (k % 4 == 0) Mount("Lantern", baseP + Vector3.up * 4.1f + f.normal * .9f, f.normal, new Vector3(0, .6f, 0), false, hang: true);
                if (k > 85 && f.h > 12 && BerryMarket.Root == null) Mount("ACUnit", baseP + Vector3.up * (f.h - 3.2f), f.normal, new Vector3(.9f, 0, 0), false);
            }
            // 顶上一条霓虹灯带（每面墙一条，发光，不占实时灯）
            float len = f.a1 - f.a0 - 1f; Vector3 c = f.alongX ? new Vector3((f.a0 + f.a1) / 2, f.h - .6f, f.plane) : new Vector3(f.plane, f.h - .6f, (f.a0 + f.a1) / 2);
            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube); strip.name = "楼顶霓虹带"; Object.Destroy(strip.GetComponent<Collider>());
            strip.transform.SetParent(Root.transform, false); strip.transform.position = c + f.normal * .08f;
            strip.transform.rotation = Quaternion.LookRotation(f.normal); strip.transform.localScale = new Vector3(len, .12f, .06f);
            strip.GetComponent<Renderer>().sharedMaterial = V31.Solid(SignCols[Mathf.Abs(Mathf.RoundToInt(f.plane + f.a0)) % SignCols.Length], .5f, 1.6f);
            strip.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        static Vector3 Side(FaceSpec f) { return f.alongX ? Vector3.right : Vector3.forward; }
        static bool InsideInterior(Vector3 p, FaceSpec f) { foreach (var r in Arena.InteriorRects) if (r.Contains(new Vector2(p.x, p.z) - new Vector2(f.normal.x, f.normal.z) * .5f)) return true; return false; }

        // 贴墙放一个零件：背面贴墙，正面朝街（模型正面 = 本地 +Z）
        static void Mount(string model, Vector3 wallPoint, Vector3 normal, Vector3 size, bool lowClear, bool hang = false)
        {
            // 墙前 1.4 m 内有别的东西（招牌 / 窗户雨棚 / 桥）就不放
            Vector3 probe = wallPoint + normal * .7f + Vector3.up * (hang ? -.3f : .3f);
            if (Physics.CheckBox(probe, new Vector3(Mathf.Max(.4f, size.x * .45f), .35f, .45f), Quaternion.LookRotation(normal), ~0, QueryTriggerInteraction.Ignore)) { Skipped++; return; }
            var o = Arena.Model("Toon/FoodScenes/" + model); if (o == null) { Skipped++; return; }
            foreach (var c in o.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            Arena.Fit(o, size);
            var holder = new GameObject(model); holder.transform.SetParent(Root.transform, false);
            o.transform.SetParent(holder.transform, false);
            var rs = o.GetComponentsInChildren<Renderer>(); Bounds b = rs[0].bounds; foreach (var r in rs) { b.Encapsulate(r.bounds); r.shadowCastingMode = lowClear ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; }
            float depth = b.size.z;
            holder.transform.rotation = Quaternion.LookRotation(normal);
            holder.transform.position = hang ? wallPoint + Vector3.down * b.size.y : wallPoint + normal * (depth / 2 + .02f);
            if (hang) holder.AddComponent<Swing>().amp = 4f;
            Placed++;
        }
        static void Sign(Vector3 wallPoint, Vector3 normal, string text, Color c)
        {
            Vector3 probe = wallPoint + normal * .3f;
            if (Physics.CheckBox(probe, new Vector3(1.1f, .35f, .2f), Quaternion.LookRotation(normal), ~0, QueryTriggerInteraction.Ignore)) { Skipped++; return; }
            if (BerryMarket.Marquee(Root.transform, wallPoint + normal * .08f, normal, text, Mathf.Abs(Mathf.RoundToInt(wallPoint.x + wallPoint.z)) % 3))
            { Placed++; return; }
            var holder = new GameObject("店招 · " + text); holder.transform.SetParent(Root.transform, false);
            holder.transform.position = wallPoint + normal * .08f; holder.transform.rotation = Quaternion.LookRotation(normal);
            var bg = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(bg.GetComponent<Collider>()); bg.transform.SetParent(holder.transform, false);
            bg.transform.localScale = new Vector3(2.3f, .62f, .1f); bg.GetComponent<Renderer>().sharedMaterial = V31.Solid(c, .5f, .5f);
            var face = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(face.GetComponent<Collider>()); face.transform.SetParent(holder.transform, false);
            face.transform.localPosition = new Vector3(0, 0, .055f); face.transform.localScale = new Vector3(2.1f, .48f, .02f); face.GetComponent<Renderer>().sharedMaterial = V31.Solid(new Color(1f, .97f, .92f), .4f);
            var t = new GameObject("字").AddComponent<TextMesh>(); t.transform.SetParent(holder.transform, false); t.transform.localPosition = new Vector3(0, 0, .075f);
            t.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var font = Resources.Load<Font>("NotoSansSC"); t.font = font; if (font != null) t.GetComponent<MeshRenderer>().sharedMaterial = Arena.WorldText(font);
            t.text = text; t.anchor = TextAnchor.MiddleCenter; t.fontSize = 64; t.characterSize = .05f; t.color = Color.Lerp(c, Color.black, .45f);
            Placed++;
        }
    }
}
