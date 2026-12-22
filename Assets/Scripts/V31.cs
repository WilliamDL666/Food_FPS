using System.Collections.Generic;
using UnityEngine;

namespace NeonSiege
{
    // ================================================================ V31：音乐音效 + 黄昏夜市氛围 + 地面分区 + 夜市街具
    //   拍板（都按推荐）：氛围 = 黄昏夜市；音乐 = 轻电子 + 芯片乐（OpenGameArt / Kenney 的 CC0 曲子，来源见 Assets/Resources/Music/CREDITS.md）
    public static class V31
    {
        public static GameObject Root;
        public static int Strings, Bulbs, Lights, Stalls, Zones;
        public static void Dress(Arena arena)
        {
            if (Root != null) Object.Destroy(Root);
            Strings = Bulbs = Lights = Stalls = Zones = 0;
            if (arena == null || !ToonAssets.Available) return;
            Root = new GameObject("V31 夜市氛围（不在烘焙匹配范围内）");
            try { Ground(); } catch (System.Exception e) { Debug.LogWarning("NEON_V31 ground failed: " + e); }
            try { LanternStrings(); } catch (System.Exception e) { Debug.LogWarning("NEON_V31 lanterns failed: " + e); }
            try { StreetKit(); } catch (System.Exception e) { Debug.LogWarning("NEON_V31 kit failed: " + e); }
            Debug.Log("NEON_V31 strings=" + Strings + " bulbs=" + Bulbs + " lights=" + Lights + " stalls=" + Stalls + " zones=" + Zones);
        }

        // ---------------------------------------------------------------- 黄昏光照（Arena.Lighting 里调；烘焙也走这里，烘出来的反弹光和实时一致）
        public static void DuskLighting(Light sun)
        {
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.93f, .66f, .7f); RenderSettings.fogDensity = .0042f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.78f, .72f, 1.1f);
            RenderSettings.ambientEquatorColor = new Color(1.05f, .78f, .72f);
            RenderSettings.ambientGroundColor = new Color(.5f, .4f, .52f);
            RenderSettings.reflectionIntensity = .35f;
            var sh = Shader.Find("Skybox/Procedural");
            if (sh != null)
            {
                var sky = new Material(sh) { name = "黄昏天空" };
                sky.SetColor("_SkyTint", new Color(.95f, .5f, .62f)); sky.SetColor("_GroundColor", new Color(.42f, .3f, .45f));
                sky.SetFloat("_AtmosphereThickness", 1.75f); sky.SetFloat("_Exposure", 1.15f); sky.SetFloat("_SunSize", .07f);
                RenderSettings.skybox = sky;
            }
            if (sun != null)
            {
                sun.color = new Color(1f, .7f, .48f); sun.intensity = 1.2f; sun.shadowStrength = .62f;
                sun.transform.rotation = Quaternion.Euler(24, -118, 0);   // 西边低太阳，长影子；街道是东西向 → 主街被斜照，两边楼影交错
            }
            DynamicGI.UpdateEnvironment();
        }

        // ---------------------------------------------------------------- 材质 / 贴图（程序生成）
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Material Tex(string key, int w, int h, System.Func<int, int, Color> f, float gloss = .3f)
        {
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
            var px = new Color[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
            t.SetPixels(px); t.Apply(true);
            m = new Material(Shader.Find("Standard")) { mainTexture = t, name = key }; m.SetFloat("_Glossiness", gloss); mats[key] = m; return m;
        }
        public static Material Solid(Color c, float gloss = .35f, float emit = 0)
        {
            string key = "c" + c + gloss + emit; if (mats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader.Find("Standard")) { color = c }; m.SetFloat("_Glossiness", gloss); m.enableInstancing = true;
            if (emit > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emit); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            mats[key] = m; return m;
        }
        static GameObject Quad(string name, Vector3 c, Vector2 size, Material m, Vector2 tile, float rotY = 0)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Quad); o.name = name; Object.Destroy(o.GetComponent<Collider>());
            o.transform.SetParent(Root.transform, false); o.transform.position = c; o.transform.rotation = Quaternion.Euler(90, rotY, 0); o.transform.localScale = new Vector3(size.x, size.y, 1);
            var r = o.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mpb = new MaterialPropertyBlock(); mpb.SetVector("_MainTex_ST", new Vector4(tile.x, tile.y, 0, 0)); r.SetPropertyBlock(mpb);
            Zones++; return o;
        }
        static GameObject Prim(PrimitiveType t, string name, Vector3 p, Vector3 s, Material m, Transform parent = null, bool col = false, Quaternion? rot = null)
        {
            var o = GameObject.CreatePrimitive(t); o.name = name; if (!col) Object.Destroy(o.GetComponent<Collider>());
            o.transform.SetParent(parent != null ? parent : Root.transform, false); o.transform.position = p; o.transform.rotation = rot ?? Quaternion.identity; o.transform.localScale = s;
            o.GetComponent<Renderer>().sharedMaterial = m; return o;
        }

        // ---------------------------------------------------------------- 地面分区：车道（沥青 + 虚线 + 斑马线）/ 广场大砖 / 包点地砖
        static void Ground()
        {
            var road = Tex("v31Road", 128, 128, (x, y) => { float n = Mathf.PerlinNoise(x * .21f, y * .21f) * .06f; return new Color(.42f + n, .36f + n, .5f + n); }, .25f);
            var dash = Solid(new Color(1f, .93f, .75f), .4f);
            var zebra = Tex("v31Zebra", 64, 64, (x, y) => (x / 8) % 2 == 0 ? new Color(1f, .96f, .9f) : new Color(.42f, .36f, .5f), .3f);
            var plaza = Tex("v31Plaza", 128, 128, (x, y) => { bool g = x % 64 < 2 || y % 64 < 2; bool alt = ((x / 64) + (y / 64)) % 2 == 0; return g ? new Color(.86f, .74f, .8f) : alt ? new Color(1f, .9f, .86f) : new Color(.98f, .84f, .88f); }, .35f);
            var siteTile = Tex("v31Site", 128, 128, (x, y) => { float d = Mathf.Abs(x - 64) + Mathf.Abs(y - 64); bool ring = ((int)d / 10) % 2 == 0; return ring ? new Color(1f, .82f, .62f) : new Color(1f, .9f, .78f); }, .4f);
            // 夜市主街车道（人行道之间）
            Quad("主街车道", new Vector3(-21, .013f, 0), new Vector2(66, 14.4f), road, new Vector2(16, 3.5f));
            for (float x = -52; x <= 10; x += 5f) Quad("主街虚线", new Vector3(x, .016f, 0), new Vector2(2.4f, .18f), dash, Vector2.one);
            foreach (float x in new[] { -27.5f, 8.5f }) Quad("斑马线", new Vector3(x, .016f, 0), new Vector2(3f, 14f), zebra, new Vector2(1, 7f), 0);
            // 南北长街车道
            foreach (float z in new[] { 40f, -40f })
            {
                Quad("长街车道", new Vector3(-21, .013f, z), new Vector2(66, 9f), road, new Vector2(16, 2.2f));
                for (float x = -52; x <= 10; x += 5f) Quad("长街虚线", new Vector3(x, .016f, z), new Vector2(2.4f, .16f), dash, Vector2.one);
            }
            // 中庭广场大砖 + 包点地砖
            Quad("中庭广场砖", new Vector3(21, .012f, 0), new Vector2(16, 18), plaza, new Vector2(4, 4.5f));
            Quad("A 点地砖", Arena.SiteA + Vector3.up * .014f, new Vector2(15, 15), siteTile, Vector2.one * 2);
            Quad("B 点地砖", Arena.SiteB + Vector3.up * .014f, new Vector2(15, 15), siteTile, Vector2.one * 2);
        }

        // ---------------------------------------------------------------- 灯串：主街 / 南北长街之字形挂在两边楼上，灯泡发光（不占实时灯），每隔几串一盏暖色点光
        static readonly Color[] BulbCols = { new Color(1f, .78f, .42f), new Color(1f, .5f, .62f), new Color(1f, .92f, .6f), new Color(.6f, .9f, 1f) };
        static void LanternStrings()
        {
            var wire = Solid(new Color(.18f, .12f, .2f), .2f);
            var bulbM = new Material[BulbCols.Length]; for (int i = 0; i < BulbCols.Length; i++) bulbM[i] = Solid(BulbCols[i], .6f, 2.2f);
            var lanternM = Solid(new Color(.95f, .22f, .25f), .5f, .9f); var capM = Solid(new Color(1f, .78f, .3f), .6f, .5f);
            void Str(Vector3 a, Vector3 b, float sag, bool light)
            {
                Strings++;
                var lr = new GameObject("灯串电线").AddComponent<LineRenderer>(); lr.transform.SetParent(Root.transform, false);
                const int N = 16; lr.positionCount = N + 1; lr.widthMultiplier = .025f; lr.material = wire; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                for (int i = 0; i <= N; i++) { float k = i / (float)N; lr.SetPosition(i, Vector3.Lerp(a, b, k) + Vector3.down * sag * 4f * k * (1 - k)); }
                float len = Vector3.Distance(a, b); int nb = Mathf.Max(4, Mathf.RoundToInt(len / .9f));
                for (int i = 1; i < nb; i++)
                {
                    float k = i / (float)nb; Vector3 p = Vector3.Lerp(a, b, k) + Vector3.down * (sag * 4f * k * (1 - k) + .12f);
                    Prim(PrimitiveType.Sphere, "灯泡", p, Vector3.one * .16f, bulbM[(i + Strings) % bulbM.Length]); Bulbs++;
                }
                Vector3 mid = (a + b) / 2 + Vector3.down * (sag + .6f);
                if (Strings % 3 == 0)
                {
                    var l = Prim(PrimitiveType.Sphere, "红灯笼", mid, new Vector3(.55f, .65f, .55f), lanternM);
                    Prim(PrimitiveType.Cylinder, "灯笼盖", mid + Vector3.up * .36f, new Vector3(.36f, .04f, .36f), capM);
                    Prim(PrimitiveType.Cylinder, "灯笼底", mid + Vector3.down * .36f, new Vector3(.32f, .04f, .32f), capM);
                    l.AddComponent<Swing>();
                }
                if (light && Lights < 22)
                {
                    var lt = new GameObject("灯串暖光").AddComponent<Light>(); lt.transform.SetParent(Root.transform, false); lt.transform.position = mid + Vector3.down * .3f;
                    lt.type = LightType.Point; lt.color = new Color(1f, .72f, .5f); lt.intensity = 1.5f; lt.range = 10f; lt.shadows = LightShadows.None; Lights++;
                }
            }
            // 主街：z = ±9.7 两边楼面之间，x 每 6 m 一串，之字形
            int k2 = 0;
            for (float x = -54; x <= 10; x += 6f, k2++) { if (x > -42f && x < -38f) continue; Str(new Vector3(x, 6.2f, 9.7f), new Vector3(x + 3f, 6.4f, -9.7f), .7f, k2 % 2 == 0); }
            // 南北长街：z = 30.3 ↔ 49.7（北），-30.3 ↔ -49.7（南）
            int k3 = 0;
            foreach (float s in new[] { 1f, -1f })
                for (float x = -52; x <= 8; x += 7f, k3++) Str(new Vector3(x, 6.6f, s * 30.3f), new Vector3(x + 3.5f, 6.8f, s * 49.7f), .8f, k3 % 2 == 0);
            // 中庭：牌楼 → 市场大楼
            for (int i = 0; i < 3; i++) Str(new Vector3(13f, 7f, -6 + i * 6), new Vector3(29.6f, 6.6f, -7 + i * 7), .9f, i == 1);
        }

        // ---------------------------------------------------------------- 夜市街具：小吃车 / 折叠桌凳 / 菜单立牌 / 气球（Blender 模型优先，没有就用基本体拼）
        static void StreetKit()
        {
            // 小吃车：主街两侧人行道外沿，避开现有摊位 / 门口 / 斑马线；每辆 2.2 × 1.2 × 1.1 m 半身掩体
            var spots = new List<(Vector3, float, string, Color)>
            {
                (new Vector3(-48f, 0, 5.6f), 180, "糖葫芦", new Color(1f, .35f, .4f)), (new Vector3(-2f, 0, -5.8f), 0, "棉花糖", new Color(1f, .6f, .85f)),
                (new Vector3(-3.5f, 0, 5.6f), 180, "章鱼烧", new Color(1f, .7f, .35f)), (new Vector3(4f, 0, 33.6f), 0, "烤红薯", new Color(1f, .62f, .3f)),
                (new Vector3(-20f, 0, 46.6f), 180, "冰淇淋", new Color(.55f, .85f, 1f)), (new Vector3(4f, 0, -33.6f), 0, "煎饼", new Color(1f, .82f, .4f)),
                (new Vector3(-18f, 0, -35.5f), 0, "关东煮", new Color(1f, .55f, .45f)),
            };
            foreach (var (p, yaw, label, c) in spots) FoodCart(p, yaw, label, c);
            // 折叠桌凳：主街西段、北长街
            foreach (var p in new[] { new Vector3(-44f, 0, -4.2f), new Vector3(-34.5f, 0, 3.6f), new Vector3(-40f, 0, 42f), new Vector3(-8f, 0, -42f) }) TableSet(p);
            // 气球束（只是外观，挂在高处）
            foreach (var p in new[] { new Vector3(-24f, 6.5f, 9.4f), new Vector3(10f, 6.8f, -9.4f), new Vector3(-56f, 7f, 30.5f), new Vector3(12.5f, 8f, 0f) }) Balloons(p);
        }
        static bool Free(Vector3 p, Vector3 half) { return !Physics.CheckBox(p + Vector3.up * (half.y + .05f), half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore); }
        static void FoodCart(Vector3 p, float yaw, string label, Color c)
        {
            if (!Free(p, new Vector3(1.2f, .6f, .7f))) { Debug.Log("NEON_V31 cart skip " + label); return; }
            var root = new GameObject("小吃车 · " + label); root.transform.SetParent(Root.transform, false); root.transform.position = p; root.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (BerryMarket.Cart(root.transform, label))
            {
                AddCartCover(root);
                Stalls++;
                return;
            }
            var m = Arena.Model("Toon/FoodScenes/FoodCart");
            var body = Solid(Color.Lerp(c, Color.white, .45f), .45f); var trimM = Solid(c, .5f); var wheel = Solid(new Color(.25f, .18f, .22f), .3f);
            if (m != null) { foreach (var col in m.GetComponentsInChildren<Collider>()) Object.Destroy(col); Arena.Fit(m, new Vector3(2.2f, 0, 0)); m.transform.SetParent(root.transform, false); }
            else
            {
                Transform T = root.transform; Quaternion R = root.transform.rotation;
                Prim(PrimitiveType.Cube, "车身", T.TransformPoint(0, .65f, 0), new Vector3(2.2f, .9f, 1.1f), body, T, false, R);
                Prim(PrimitiveType.Cube, "车身条", T.TransformPoint(0, .7f, .56f), new Vector3(2.22f, .14f, .02f), trimM, T, false, R);
                Prim(PrimitiveType.Cube, "台面", T.TransformPoint(0, 1.13f, 0), new Vector3(2.3f, .06f, 1.2f), Solid(new Color(.98f, .96f, .92f), .6f), T, false, R);
                foreach (float sx in new[] { -1f, 1f }) Prim(PrimitiveType.Cylinder, "车轮", T.TransformPoint(sx * .75f, .22f, .58f), new Vector3(.42f, .05f, .42f), wheel, T, false, R * Quaternion.Euler(90, 0, 0));
                foreach (float sx in new[] { -1f, 1f }) Prim(PrimitiveType.Cylinder, "棚杆", T.TransformPoint(sx * 1.05f, 1.75f, -.5f), new Vector3(.05f, .62f, .05f), trimM, T, false, R);
                var awn = Prim(PrimitiveType.Cube, "遮阳棚", T.TransformPoint(0, 2.42f, -.1f), new Vector3(2.5f, .08f, 1.5f), Tex("v31Awn" + label, 64, 8, (x, y) => (x / 8) % 2 == 0 ? c : Color.white, .3f), T, false, R * Quaternion.Euler(-8, 0, 0));
                var mpb = new MaterialPropertyBlock(); mpb.SetVector("_MainTex_ST", new Vector4(1, 1, 0, 0)); awn.GetComponent<Renderer>().SetPropertyBlock(mpb);
                Prim(PrimitiveType.Cube, "招牌", T.TransformPoint(0, 2.75f, -.8f), new Vector3(1.6f, .42f, .06f), trimM, T, false, R);
            }
            AddCartCover(root);
            SignText(label, root.transform.TransformPoint(0, 2.75f, -.84f), yaw + 180, c);
            Stalls++;
        }
        static void AddCartCover(GameObject root)
        {
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, .58f, 0); bc.size = new Vector3(2.2f, 1.16f, 1.1f);
            var ob = root.AddComponent<UnityEngine.AI.NavMeshObstacle>(); ob.shape = UnityEngine.AI.NavMeshObstacleShape.Box; ob.size = bc.size; ob.center = bc.center; ob.carving = true;
        }
        static void TableSet(Vector3 p)
        {
            if (!Free(p, new Vector3(1.3f, .4f, 1.3f))) return;
            var root = new GameObject("折叠桌凳"); root.transform.SetParent(Root.transform, false); root.transform.position = p;
            var top = Solid(new Color(1f, .45f, .5f), .5f); var leg = Solid(new Color(.95f, .95f, .97f), .6f); var stool = Solid(new Color(1f, .82f, .3f), .45f);
            Prim(PrimitiveType.Cylinder, "桌面", p + Vector3.up * .75f, new Vector3(1.1f, .03f, 1.1f), top, root.transform);
            Prim(PrimitiveType.Cylinder, "桌腿", p + Vector3.up * .37f, new Vector3(.08f, .37f, .08f), leg, root.transform);
            for (int i = 0; i < 4; i++) { var d = Quaternion.Euler(0, i * 90 + 45, 0) * Vector3.forward * .9f; Prim(PrimitiveType.Cylinder, "塑料凳", p + d + Vector3.up * .22f, new Vector3(.38f, .22f, .38f), stool, root.transform); }
            var foods = new[] { "Ramen", "Skewers", "Dumpling", "MilkTea" }; var f = Arena.Model("Toon/Kitchen/" + foods[Random.Range(0, foods.Length)]);
            if (f != null) { foreach (var c in f.GetComponentsInChildren<Collider>()) Object.Destroy(c); Arena.Fit(f, new Vector3(0, .3f, 0)); f.transform.SetParent(root.transform, false); f.transform.position = p + Vector3.up * .78f; }
            var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, .4f, 0); bc.size = new Vector3(1.1f, .8f, 1.1f);
        }
        static void Balloons(Vector3 p)
        {
            var root = new GameObject("气球束"); root.transform.SetParent(Root.transform, false); root.transform.position = p;
            for (int i = 0; i < 5; i++)
            {
                var c = BulbCols[i % BulbCols.Length]; var d = new Vector3(Mathf.Cos(i * 1.3f) * .35f, .5f + i * .12f, Mathf.Sin(i * 1.3f) * .35f);
                var b = Prim(PrimitiveType.Sphere, "气球", p + d, new Vector3(.5f, .6f, .5f), Solid(Color.Lerp(c, Color.white, .1f), .8f), root.transform); b.AddComponent<Swing>().amp = 5f;
            }
        }
        static void SignText(string text, Vector3 p, float yaw, Color c)
        {
            var t = new GameObject("招牌字").AddComponent<TextMesh>(); t.transform.SetParent(Root.transform, false); t.transform.position = p; t.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var font = Resources.Load<Font>("NotoSansSC"); t.font = font; if (font != null) t.GetComponent<MeshRenderer>().sharedMaterial = Arena.WorldText(font);
            t.text = text; t.anchor = TextAnchor.MiddleCenter; t.fontSize = 64; t.characterSize = .045f; t.color = Color.white;
        }
    }

    // 灯笼 / 气球轻轻摆
    public class Swing : MonoBehaviour
    {
        public float amp = 7f; float seed; Quaternion r0;
        void Start() { seed = Random.value * 10f; r0 = transform.localRotation; }
        void Update() { transform.localRotation = r0 * Quaternion.Euler(Mathf.Sin(Time.time * 1.1f + seed) * amp, 0, Mathf.Cos(Time.time * .8f + seed) * amp * .6f); }
    }

    // ================================================================ 分段音乐：主菜单 / 准备 / 交战（平静 ↔ 激烈两首淡入淡出）/ 下包后 / 胜负收尾
    public class V31Music : MonoBehaviour
    {
        public static V31Music I; public static bool Active { get { return I != null && I.ok; } }
        public static string State = "", Playing = "";   // 测试读
        public static int Switches, Stingers;
        AudioSource a, b, sting; bool useA = true, ok; readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        float combatK, lastRoundEnd = -1; int lastRound = -1; Phase lastPhase = Phase.MatchEnd;
        public static void Ensure(GameObject host) { if (I == null && host != null) I = host.AddComponent<V31Music>(); }
        void Awake()
        {
            foreach (var k in new[] { "menu", "prep", "calm", "combat", "planted", "win", "lose", "roundstart" }) { var c = Resources.Load<AudioClip>("Music/v31_" + k); if (c != null) clips[k] = c; }
            ok = clips.ContainsKey("calm") && clips.ContainsKey("combat") && clips.ContainsKey("planted");
            AudioSource S() { var s = gameObject.AddComponent<AudioSource>(); s.loop = true; s.spatialBlend = 0; s.volume = 0; s.playOnAwake = false; return s; }
            a = S(); b = S(); sting = gameObject.AddComponent<AudioSource>(); sting.spatialBlend = 0; sting.playOnAwake = false;
            Debug.Log("NEON_V31 music clips=" + clips.Count + " active=" + ok);
        }
        float Base { get { return .42f * GameSettings.MusicVolume; } }
        string Want()
        {
            var m = Match.I; if (m == null) return "menu";
            if (m.ui != null && m.ui.InMainMenu) return "menu";
            if (Tutorial.Active) return "prep";
            switch (m.phase)
            {
                case Phase.Prep: return "prep";
                case Phase.Live:
                    if (Match.Mode == GameMode.Bomb && m.Planted) return "planted";
                    return combatK > .5f ? "combat" : "calm";
                case Phase.RoundEnd: return Playing;
                default: return "menu";
            }
        }
        void Update()
        {
            if (!ok) return;
            var m = Match.I; var p = m != null ? m.player : null;
            // 交战强度：最近 6 秒挨过打 / 开过枪，或者 20 m 内有活着的敌人 → 激烈
            bool hot = false;
            if (p != null && p.alive && m.phase == Phase.Live)
            {
                if (Time.time - p.lastDamageAt < 6f) hot = true;
                foreach (var f in m.fighters) if (f.alive && f.team != p.team && Vector3.Distance(f.transform.position, p.transform.position) < 20f) { hot = true; break; }
            }
            combatK = Mathf.MoveTowards(combatK, hot ? 1f : 0f, Time.deltaTime / (hot ? .8f : 5f));   // 进激烈快，回平静慢
            State = Want();
            if (State != Playing && clips.TryGetValue(State, out var clip)) { Play(clip); Playing = State; }
            var cur = useA ? a : b; var old = useA ? b : a;
            float target = Base * (State == "menu" ? .9f : State == "prep" ? .7f : 1f) * (m != null && m.phase == Phase.RoundEnd ? .35f : 1f);
            cur.volume = Mathf.MoveTowards(cur.volume, target, Time.deltaTime / 1.2f * Mathf.Max(Base, .01f));
            old.volume = Mathf.MoveTowards(old.volume, 0, Time.deltaTime / 1.2f * Mathf.Max(Base, .01f));
            if (old.volume <= 0 && old.isPlaying) old.Stop();
            cur.pitch = m != null && m.Planted && m.bombTimer < 10f ? 1.06f : 1f;
            // 回合结束收尾音 / 开局提示音
            if (m != null)
            {
                if (m.phase == Phase.RoundEnd && lastPhase != Phase.RoundEnd && p != null && m.lastRoundWinner >= 0)
                { var s = m.lastRoundWinner == p.team ? "win" : "lose"; if (clips.TryGetValue(s, out var sc)) { sting.PlayOneShot(sc, .8f * GameSettings.MusicVolume + .1f); Stingers++; } }
                if (m.phase == Phase.Live && lastPhase == Phase.Prep && clips.TryGetValue("roundstart", out var rs)) sting.PlayOneShot(rs, .6f * GameSettings.MusicVolume + .1f);
                lastPhase = m.phase;
            }
        }
        void Play(AudioClip c)
        {
            useA = !useA; var s = useA ? a : b; s.clip = c; s.volume = 0; s.time = 0; s.Play(); Switches++;
        }
    }
}
