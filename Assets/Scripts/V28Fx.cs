using System.Collections.Generic;
using UnityEngine;

namespace NeonSiege
{
    // ================================================================ V28 第二轮：特效（用户："特效做好一些"）
    //   枪口：卡通星形火光（正面星 + 两条沿枪管的火舌 + 亮芯，0.065 s 弹开），颜色 = 这把枪的食物色，大小按枪
    //   弹道：食物子弹拖一条渐细的酱汁尾巴 + 发光细芯
    //   命中墙面：酱汁贴花（原有）+ 冲击圈 + 软食物碎块 + 细小飞溅
    //   命中人：大溅射 + 星形闪；打在护甲上蓝色碎光；爆头金色大星 + 圈
    public static class V28Fx
    {
        public static int Flashes, Rings, Trails, Pops;
        static Material starMat, ringMat, softMat;

        static Texture2D Make(string name, System.Func<float, float, float> alpha, System.Func<float, float, float> shading)
        {
            const int N = 128; var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + .5f) / N * 2 - 1, v = (y + .5f) / N * 2 - 1;
                    float r = Mathf.Sqrt(u * u + v * v), a = alpha(r, Mathf.Atan2(v, u));
                    float shade = shading != null ? shading(r, Mathf.Atan2(v, u)) : 1f;
                    px[y * N + x] = new Color(shade, shade, shade, Mathf.Clamp01(a));
                }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px); t.Apply(); return t;
        }
        // 画面是亮粉彩色，加色混合（Additive）叠上去只会发白看不见 → 用正常透明混合 + 饱和的食物色 + 深色描边
        static Material Mat(ref Material m, string name, System.Func<float, float, float> alpha, System.Func<float, float, float> shading = null)
        {
            if (m != null) return m;
            m = new Material(Shader.Find("Sprites/Default")) { name = "V28_" + name, mainTexture = Make(name, alpha, shading), renderQueue = 3100 };
            return m;
        }
        // 6 角卡通星（尖角 + 亮芯）
        static float Spikes(float a) => .46f + .5f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 3f)), 4f);
        public static Material Star => Mat(ref starMat, "星形火光", (r, a) => Mathf.Clamp01((Spikes(a) - r) * 14f),
            (r, a) => { float edge = Spikes(a) - r; return edge < .06f ? .45f : Mathf.Lerp(1f, .92f, r); });   // 外圈一道深色描边，中间亮
        public static Material Ring => Mat(ref ringMat, "冲击圈", (r, a) => Mathf.Clamp01(1f - Mathf.Abs(r - .8f) * 7f), (r, a) => r > .86f || r < .74f ? .55f : 1f);
        public static Material Soft => Mat(ref softMat, "柔光", (r, a) => Mathf.Pow(Mathf.Clamp01(1f - r), 2f));
        // V28 第三轮：卡通圆点（实心 + 深色描边），美食模式下 Fx.Burst / Sparks 的默认粒子
        static Material dotMat;
        public static Material Dot => Mat(ref dotMat, "卡通圆点", (r, a) => Mathf.Clamp01((.92f - r) * 10f), (r, a) => r > .8f ? .72f : 1f);   // 描边浅一点、细一点：小粒子上太深会像脏点

        public static Color FoodColor(WeaponSpec w) { var c = FoodFx.For(w).splat; Color.RGBToHSV(c, out float h, out float sa, out float v); return Color.HSVToRGB(h, Mathf.Clamp01(sa * 1.25f + .15f), Mathf.Min(1f, v)); }   // 比酱汁色更饱和，亮背景上才看得清
        public static float FlashSize(WeaponSpec w)
        {
            switch (w != null ? w.id : "")
            {
                case "FS-12": return .22f; case "DMR-3": return .19f; case "LMG-2": return .16f; case "AR-9": return .15f;   // × 1.3；离镜头 ~0.5 m，再大会挡准星
                case "BR-5": return .13f; case "SMG-7": return .12f; default: return .13f;
            }
        }

        public static Transform QuadPublic(Material m, Color c, float size, int layer) { return Quad(m, c, size, layer); }
        static Transform Quad(Material m, Color c, float size, int layer)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(q.GetComponent<Collider>()); q.layer = layer;
            var r = q.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var pb = new MaterialPropertyBlock(); pb.SetColor("_TintColor", c); pb.SetColor("_Color", c); r.SetPropertyBlock(pb);
            q.transform.localScale = Vector3.one * size; return q.transform;
        }

        // 枪口火光：parent 不为空就跟着枪口走（第一人称），否则留在世界里（第三人称 / 电脑）
        public static void Flash(WeaponSpec w, Vector3 pos, Vector3 fwd, Transform parent, float mul = 1f)
        {
            if (w != null && w.muzzleDevice == "suppressor") mul *= .45f;
            Color c = FoodColor(w); float s = FlashSize(w) * mul * 1.3f; int layer = parent != null ? parent.gameObject.layer : 0;
            var root = new GameObject("V28 枪口火光").transform;
            root.position = pos; root.rotation = Quaternion.LookRotation(fwd.sqrMagnitude > 1e-4f ? fwd : Vector3.forward);
            if (parent != null) root.SetParent(parent, true);
            bool solid = SugarBits.Ready;   // V43：火舌换成立体尖刺；模型缺失时退回原来的星形片
            bool hidden = parent != null && Match.I != null && Match.I.player != null && Match.I.player.FoodAim;
            if (solid && !hidden) { Vector3 fw = root.forward; SugarBits.Rays(pos + fw * s * .15f, -fw, w != null && HitFeel.Of(w).heavy ? 9 : 6, s * 1.25f, .1f, Color.Lerp(c, new Color(1f, .86f, .3f), .45f)); SugarBits.Rays(pos + fw * s * .2f, -fw, 5, s * .7f, .085f, new Color(1f, .97f, .82f)); }
            else if (!solid) { var front = Quad(Star, c, s, layer); front.SetParent(root, false); front.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360)); }   // 正面看：星
            var core = Quad(Soft, new Color(1f, 1f, .92f, .9f), s * .45f, layer); core.SetParent(root, false); core.localPosition = Vector3.back * .002f;   // 白色亮芯
            for (int i = 0; !solid && i < 2; i++)   // 侧面看：两条十字交叉的火舌（沿枪管往前喷）
            {
                var side = Quad(Star, c, 1f, layer); side.SetParent(root, false);
                side.localRotation = Quaternion.AngleAxis(90 * i + Random.Range(-10, 10), Vector3.forward) * Quaternion.Euler(0, 90, 0); side.localPosition = Vector3.forward * s * .55f;   // 长边沿枪管，两片绕枪管交叉
                side.localScale = new Vector3(s * 1.9f, s * .8f, 1);
            }
            root.gameObject.AddComponent<V28Pop>().life = .09f;
            Flashes++;
        }

        // 子弹拖尾：挂在飞行中的食物模型上
        public static void Trail(GameObject food, WeaponSpec w)
        {
            if (food == null) return;
            bool pellet = w != null && w.pellets > 1; Color c = FoodFx.For(w).splat;
            var t = food.AddComponent<TrailRenderer>();
            t.time = pellet ? .07f : .13f; t.minVertexDistance = .05f; t.material = FoodFx.TrailMaterial; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0)); t.widthMultiplier = pellet ? .035f : .07f;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.Lerp(c, Color.white, .3f), 0), new GradientColorKey(c, 1) }, new[] { new GradientAlphaKey(.85f, 0), new GradientAlphaKey(0, 1) });
            t.colorGradient = g;
            var glow = new GameObject("发光芯"); glow.transform.SetParent(food.transform, false);
            var t2 = glow.AddComponent<TrailRenderer>(); t2.time = pellet ? .04f : .08f; t2.material = FoodFx.TrailMaterial; t2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t2.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0)); t2.widthMultiplier = pellet ? .012f : .022f;
            var g2 = new Gradient();
            g2.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(c, 1) }, new[] { new GradientAlphaKey(.9f, 0), new GradientAlphaKey(0, 1) });
            t2.colorGradient = g2;
            Trails++;
        }

        // 冲击圈：贴着表面扩开
        public static void RingAt(Vector3 pos, Vector3 normal, Color c, float size, float life = .4f)
        {
            var q = Quad(Ring, c, size * .25f, 0); q.name = "V28 冲击圈";
            q.position = pos + normal * .02f; q.rotation = Quaternion.LookRotation(-normal);
            var p = q.gameObject.AddComponent<V28Pop>(); p.life = life; p.grow = 3f;
            Rings++;
        }

        public static void Impact(Vector3 point, Vector3 normal, WeaponSpec w)
        {
            var th = FoodFx.For(w); bool pellet = w != null && w.pellets > 1; float k = pellet ? .6f : 1f;
            RingAt(point, normal, th.splat, th.splatSize * 1.8f * k);
            HitFeel.Surface(point, normal, w);   // V43：水花冠 + 立体食物碎块
        }

        public static void BodyHit(Vector3 point, Vector3 normal, WeaponSpec w, bool head, bool armor, bool killed)
        {
            var th = FoodFx.For(w); bool pellet = w != null && w.pellets > 1;
            var pop = new GameObject("V28 命中闪").transform; pop.position = point + normal * .05f;
            var cam = Camera.main; if (cam != null) pop.rotation = Quaternion.LookRotation(pop.position - cam.transform.position);
            Color c = head ? new Color(1f, .78f, .1f) : Color.Lerp(th.splat, Color.white, .15f);
            if (!SugarBits.Ready) { var q = Quad(Star, c, head ? .55f : pellet ? .18f : .3f, 0); q.SetParent(pop, false); q.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360)); }   // V43：平面星片换成立体碎块（HitFeel.Body）
            pop.gameObject.AddComponent<V28Pop>().life = head ? .16f : .09f;
            if (head || killed) RingAt(point, cam != null ? (cam.transform.position - point).normalized : normal, head ? new Color(1f, .78f, .1f) : th.splat, head ? .9f : .7f, .3f);
            Pops++;
        }
    }

    // ================================================================ V28 第三轮：技能特效（用户："技能特效也可以做的更好一些吗"）
    //   每个技能在"生效那一下"加一个签名闪：面向镜头的卡通星 + 贴地 / 贴墙冲击圈 + 一把卡通圆点。只加表现，规则、时长、音效都不变
    public static class SkillFx2
    {
        public static int Pops; public static string Last = ""; public static readonly HashSet<string> Tags = new HashSet<string>();   // 测试读
        public static void Pop(string tag, Vector3 at, Vector3 normal, Color c, float size, bool ring = true, int dots = 14)
        {
            if (!Fx.Pastel) return;   // 霓虹模式原来的 Additive 特效在暗场景里本来就看得清，不动
            c = Fx.Pop(c); if (normal.sqrMagnitude < 1e-4f) normal = Vector3.up; normal.Normalize();
            var pop = new GameObject("V28 技能闪 " + tag).transform; pop.position = at + normal * .06f;
            var cam = Camera.main; pop.rotation = cam != null ? Quaternion.LookRotation(pop.position - cam.transform.position) : Quaternion.LookRotation(-normal);
            if (SugarBits.Ready) SkillSugar.Pop(tag, at, normal, c, size);   // V43：平面星换成这个技能自己的立体碎块
            else { var star = V28Fx.QuadPublic(V28Fx.Star, c, size, 0); star.SetParent(pop, false); star.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360)); }
            var core = V28Fx.QuadPublic(V28Fx.Soft, new Color(1f, 1f, .94f, .85f), size * .4f, 0); core.SetParent(pop, false); core.localPosition = Vector3.back * .003f;
            pop.gameObject.AddComponent<V28Pop>().life = .16f;
            if (ring) V28Fx.RingAt(at, normal, c, size * 2.4f, .5f);
            if (dots > 0) Fx.Burst(at + normal * .1f, normal, c, dots, 3.6f, .11f, .55f, .9f);
            ParadeBurst.PopAt(tag,at);
            Pops++; Tags.Add(tag); Last = tag;
        }
    }

    // 弹开 → 淡出（火光 / 命中星 / 冲击圈共用）
    public class V28Pop : MonoBehaviour
    {
        public float life = .06f, grow = .6f; float t; Vector3 s0; Renderer[] rs; MaterialPropertyBlock pb; Color[] c0;
        void Start()
        {
            s0 = transform.localScale; rs = GetComponentsInChildren<Renderer>(); pb = new MaterialPropertyBlock(); c0 = new Color[rs.Length];
            for (int i = 0; i < rs.Length; i++) { rs[i].GetPropertyBlock(pb); c0[i] = pb.GetVector("_Color"); }
        }
        void LateUpdate()
        {
            t += Mathf.Min(Time.deltaTime, 1f / 45f); float k = t / life;   // 卡顿时按帧走，保证至少能看到 3–4 帧
            if (k >= 1f) { Destroy(gameObject); return; }
            float sc = k < .25f ? Mathf.Lerp(.55f, 1f + grow * .25f, k / .25f) : 1f + grow * k;
            transform.localScale = s0 * sc;
            float a = k < .5f ? 1f : 1f - (k - .5f) / .5f;   // 前一半实心，后一半淡出
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] == null) continue;
                var c = c0[i]; c.a *= a; pb.SetColor("_TintColor", c); pb.SetColor("_Color", c); rs[i].SetPropertyBlock(pb);
            }
        }
    }
}
