using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSiege
{
    // ================================================================ V43：立体打击碎块（Tools/blender_hitbits.py 的 13 个小件）
    //   以前每次命中新建 3–5 个粒子系统（霰弹一枪 30 多个），画出来是平面圆点。
    //   现在一个管理器管全部碎块：固定数组、GPU 实例化、不建 GameObject、不产生垃圾。
    public enum Bit { Boba, Popcorn, Sushi, Haw, Dumpling, Cream, Ketchup, Star, Shard, Puff, Sprinkle, Ray, Crown }

    public sealed class SugarBits : MonoBehaviour
    {
        enum Move : byte { Fly, Puff, Ray, Crown }
        struct Piece { public Bit kind; public Move move; public Vector3 p, v, axis; public Quaternion r; public Color tint; public float spin, size, age, life, grav, floor; }
        public const int Max = 720; const int Kinds = 13, Batch = 256;
        static readonly Piece[] live = new Piece[Max];
        public static int Count { get; private set; }
        public static int Spawned, Bounces, Drawn;   // 测试 / 遥测读
        static SugarBits host; static Mesh[] meshes; static Matrix4x4[] nodes; static Material mat;
        static readonly Matrix4x4[] mats = new Matrix4x4[Batch]; static readonly Vector4[] tints = new Vector4[Batch]; static MaterialPropertyBlock mpb;
        static readonly int TintId = Shader.PropertyToID("_Tint");
        public static bool Ready { get { Ensure(); return meshes != null; } }

        static void Ensure()
        {
            if (host != null) return;
            host = new GameObject("V43 打击碎块").AddComponent<SugarBits>(); Count = 0; mpb = new MaterialPropertyBlock();
            var list = new Mesh[Kinds]; nodes = new Matrix4x4[Kinds];
            for (int i = 0; i < Kinds; i++)
            {
                var pf = Resources.Load<GameObject>(ToyStreet.Path + "Bit_" + (Bit)i); var mf = pf != null ? pf.GetComponentInChildren<MeshFilter>(true) : null;
                if (mf == null) { Debug.LogWarning("NEON_V43 缺少碎块模型 " + (Bit)i); meshes = null; return; }
                list[i] = mf.sharedMesh; nodes[i] = pf.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            }
            mat = Resources.Load<Material>(ToyStreet.Path + "HitBitMat"); meshes = list;
        }
        public static void Clear() { Count = 0; }

        static bool Far(Vector3 at, float limit) { var c = Camera.main; return c != null && (c.transform.position - at).sqrMagnitude > limit * limit; }
        static void Add(in Piece x)
        {
            if (Count >= Max) { live[Random.Range(0, Max)] = x; return; }   // 满了就顶掉一个旧的
            live[Count++] = x; Spawned++;
        }

        // 飞溅：沿 dir 的锥形，受重力，落地弹一下
        public static void Fly(Bit kind, Vector3 at, Vector3 dir, int count, float speed, float size, float life, Color tint, float cone = .7f, float grav = 13f)
        {
            if (!Ready || count <= 0 || Far(at, 70f)) return;
            if (CandyFeedback.Calm) count = (count + 1) / 2;
            float floor = Physics.Raycast(at + Vector3.up * .15f, Vector3.down, out RaycastHit g, 6f, ~0, QueryTriggerInteraction.Ignore) && g.collider.GetComponentInParent<Fighter>() == null ? g.point.y : at.y - 1.4f;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.up;
            for (int i = 0; i < count; i++)
            {
                Vector3 d = (dir + Random.insideUnitSphere * cone).normalized; float s = size * Random.Range(.7f, 1.25f);
                Add(new Piece { kind = kind, move = Move.Fly, p = at + d * size * .5f, v = d * speed * Random.Range(.5f, 1.1f), axis = Random.onUnitSphere, r = Random.rotation, tint = tint, spin = Random.Range(240f, 900f), size = s, life = life * Random.Range(.75f, 1.15f), grav = grav, floor = floor + s * .4f });
            }
        }
        // 云团：往外顶开再缩没
        public static void Cloud(Vector3 at, Vector3 dir, int count, float spread, float size, float life, Color tint)
        {
            if (!Ready || count <= 0 || Far(at, 90f)) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Random.onUnitSphere; if (Vector3.Dot(d, dir) < 0) d = Vector3.Reflect(d, dir.normalized);
                Add(new Piece { kind = Bit.Puff, move = Move.Puff, p = at + d * spread * .18f, v = d * spread * 4.2f, axis = Random.onUnitSphere, r = Random.rotation, tint = tint, spin = Random.Range(-60f, 60f), size = size * Random.Range(.65f, 1.2f), life = life * Random.Range(.8f, 1.15f), grav = -.5f });
            }
        }
        // 漫画尖刺：从中心往外刺一下。facing = 朝镜头的方向，尖刺铺在与它垂直的平面里
        public static void Rays(Vector3 at, Vector3 facing, int count, float length, float life, Color tint)
        {
            if (!Ready || count <= 0 || Far(at, 90f)) return;
            if (CandyFeedback.Calm) count = (count + 1) / 2;
            var q = Quaternion.LookRotation(facing.sqrMagnitude > 1e-4f ? facing : Vector3.up); float off = Random.value * 360f;
            for (int i = 0; i < count; i++)
            {
                float a = (off + 360f * i / count + Random.Range(-7f, 7f)) * Mathf.Deg2Rad; Vector3 d = q * new Vector3(Mathf.Cos(a), Mathf.Sin(a), Random.Range(-.12f, .25f));
                Add(new Piece { kind = Bit.Ray, move = Move.Ray, p = at + d * length * .18f, v = d * length * 1.1f, r = Quaternion.FromToRotation(Vector3.up, d), tint = tint, size = length * (i % 2 == 0 ? 1f : .66f) * Random.Range(.85f, 1.1f), life = life });
            }
        }
        // 水花冠：贴着表面"啪"地张开
        public static void Crown(Vector3 at, Vector3 normal, float size, float life, Color tint)
        {
            if (!Ready || Far(at, 60f)) return;
            Add(new Piece { kind = Bit.Crown, move = Move.Crown, p = at, r = Quaternion.FromToRotation(Vector3.up, normal.sqrMagnitude > 1e-4f ? normal : Vector3.up) * Quaternion.Euler(0, Random.value * 360f, 0), tint = tint, size = size, life = life });
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            for (int i = Count - 1; i >= 0; i--)
            {
                ref var x = ref live[i]; x.age += dt;
                if (x.age >= x.life) { live[i] = live[--Count]; continue; }
                if (x.move == Move.Crown) continue;
                if (x.move == Move.Fly)
                {
                    x.v.y -= x.grav * dt;
                    if (x.p.y + x.v.y * dt < x.floor && x.v.y < 0) { x.p.y = x.floor; x.v = new Vector3(x.v.x * .55f, -x.v.y * .42f, x.v.z * .55f); x.spin *= .5f; if (x.v.y < .7f) { x.v.y = 0; x.grav = 0; x.v *= .3f; } Bounces++; }
                }
                else { x.v *= Mathf.Exp(-(x.move == Move.Puff ? 7f : 11f) * dt); x.v.y -= x.grav * dt; }
                x.p += x.v * dt;
                if (x.spin != 0) x.r = Quaternion.AngleAxis(x.spin * dt, x.axis) * x.r;
            }
            Draw();
        }
        static float Pop(float k) => k >= 1 ? 1 : 1 + Mathf.Sin(k * Mathf.PI) * .28f - (1 - k) * (1 - k);   // 出场过冲
        static Vector3 Scale(in Piece x)
        {
            float k = x.age / x.life;
            switch (x.move)
            {
                case Move.Fly: return Vector3.one * x.size * Pop(x.age / .05f) * Mathf.Clamp01((1 - k) * 4f);
                case Move.Puff: return Vector3.one * x.size * Pop(x.age / .09f) * Mathf.Sqrt(Mathf.Clamp01((1 - k) * 1.35f));
                case Move.Ray: { float o = Mathf.Clamp01(k * 4.5f), c = Mathf.Clamp01((1 - k) * 1.7f); return new Vector3(x.size * c, x.size * o * Mathf.Lerp(.35f, 1, c), x.size * c); }
                default: { float o = Pop(k * 3f), c = Mathf.Clamp01((1 - k) * 2.2f); return new Vector3(x.size * o * (1 + .35f * k), x.size * o * c, x.size * o * (1 + .35f * k)); }
            }
        }
        static void Draw()
        {
            Drawn = 0; if (Count == 0 || meshes == null || mat == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !SystemInfo.supportsInstancing) return;
            var cam = Camera.main; Vector3 eye = cam != null ? cam.transform.position : Vector3.one * 1e6f;
            for (int kind = 0; kind < Kinds; kind++)
            {
                int n = 0;
                for (int i = 0; i < Count; i++)
                {
                    ref var x = ref live[i]; if ((int)x.kind != kind) continue;
                    if (x.move != Move.Ray && x.move != Move.Crown && x.size > .06f && (x.p - eye).sqrMagnitude < x.size * x.size * 36f) continue;   // 贴脸的不画：不挡视线
                    var s = Scale(x); if (s.y <= 1e-4f || s.x <= 1e-4f) continue;
                    mats[n] = Matrix4x4.TRS(x.p, x.r, s) * nodes[kind]; Color c = x.tint.linear; c.a = x.kind == Bit.Ray ? 0f : x.kind == Bit.Star ? .4f : 1f; tints[n] = c; n++;
                    if (n == Batch) { Flush(kind, n); n = 0; }
                }
                if (n > 0) Flush(kind, n);
            }
        }
        static void Flush(int kind, int n)
        {
            mpb.SetVectorArray(TintId, tints);
            Graphics.DrawMeshInstanced(meshes[kind], 0, mat, mats, n, mpb, ShadowCastingMode.Off, false, 0); Drawn += n;
        }
    }
}
