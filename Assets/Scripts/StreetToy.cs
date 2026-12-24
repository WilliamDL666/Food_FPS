using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace NeonSiege
{
    // ================================================================ V44：街头互动装置
    //   所有街面陈列都会动：打一枪、拍一下、撞上去、炸到都有反应；其中 36 件换成 6 种能玩的装置（占地和高度与原陈列相同）。
    //   只有外观和声音：不加血、不给东西、不挡视线、不改碰撞和寻路。模型 Tools/blender_toys_v44.py，音效 Tools/synth_toys_v44.py。
    public enum Fun { None, Gacha, Popcorn, Jack, Fizz, Xylo, Duck }

    public sealed class StreetToy : MonoBehaviour
    {
        public static readonly List<StreetToy> All = new List<StreetToy>();
        public static int Reacted, Played;            // 测试 / 遥测读
        public static readonly HashSet<int> Prizes = new HashSet<int>();   // 本次游戏扭到过的玩偶
        static readonly string[] pets = { "SMG7", "AR9", "LMG2", "FS12", "BR5", "DMR3", "P9" };
        static readonly string[] petNames = { "奶茶宝宝", "爆米花宝宝", "寿司宝宝", "饺子宝宝", "冰淇淋宝宝", "糖葫芦宝宝", "番茄宝宝" };
        public static int PrizeKinds => pets.Length;

        // Twin42Plan.stalls 的序号 → 装置。换的都是重复最多的货箱、储罐、柠檬摊、糖果台、可可台
        static readonly Dictionary<int, Fun> swap = Table();
        static Dictionary<int, Fun> Table()
        {
            var d = new Dictionary<int, Fun>();
            void Put(Fun f, params int[] ids) { foreach (int i in ids) d[i] = f; }
            Put(Fun.Gacha, 31, 45, 56, 64, 76, 99, 107); Put(Fun.Popcorn, 39, 70, 73, 81, 104);        // 原 H40Tank
            Put(Fun.Jack, 26, 44, 55, 60, 68, 74, 80, 105);                                            // 原 H40Cargo
            Put(Fun.Fizz, 6, 17, 41, 54, 59, 86, 113);                                                 // 原 Twin42Lemon
            Put(Fun.Xylo, 2, 18, 51, 83, 96); Put(Fun.Duck, 29, 65, 69, 103);                          // 原 Twin42Sweets / Twin42Cocoa
            return d;
        }
        public static Fun At(int stall) => swap.TryGetValue(stall, out var f) ? f : Fun.None;
        public static int Swapped => swap.Count;
        static readonly HashSet<int> tied = new HashSet<int> { 0, 5, 9, 15, 19, 21, 34, 40, 46, 53, 57, 77, 84, 89, 92, 98, 106, 110, 112 };   // 系气球的摊车

        public delegate Transform Maker(string key, Transform parent, Vector3 at);
        public Fun kind; public string id; public Vector3 size;   // size：世界尺寸
        Transform rig; Maker make; float weight = 1;
        // 弹簧：x / z 倾角（度）和压扁量
        float lx, lz, vx, vz, sq, vs; public float Lean => Mathf.Sqrt(lx * lx + lz * lz); public float Squash => Mathf.Abs(sq);
        float bitsAt, softAt, playAt = -99, readyAt; int stage; bool playing, busy; Fighter by; public bool Playing => playing;
        public bool Ready => Time.time >= readyAt; public float Radius { get; private set; }
        Transform a, b, c, d, e; Transform[] row; float[] rowT; int tune, prize = -1; bool[] down; Vector3 petScale;
        public int DucksDown { get { int n = 0; if (down != null) foreach (var x in down) if (x) n++; return n; } }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        // t：带碰撞体的节点（不动）；外观挂在 rig 下面晃
        internal static StreetToy Build(Transform t, string id, Fun kind, Vector3 world, Maker make)
        {
            var s = t.gameObject.AddComponent<StreetToy>(); s.kind = kind; s.id = id; s.size = world; s.make = make;
            s.Radius = Mathf.Sqrt(world.x * world.x + world.z * world.z) * .5f; s.weight = Mathf.Clamp(2.2f / (world.x * world.z * Mathf.Sqrt(world.y)), .42f, 1.1f);
            s.rig = new GameObject("外观").transform; s.rig.SetParent(t, false);
            Transform P(string n, float x = 0, float y = 0, float z = 0) => make("Toy44" + n, s.rig, new Vector3(x, y, z));
            switch (kind)
            {
                case Fun.None: make(id, s.rig, Vector3.zero); break;
                case Fun.Gacha: P("Gacha"); s.a = P("GachaBalls", 0, 1.36f); s.b = P("GachaKnob", -.24f, .52f, .63f); var g = P("GachaGlass", 0, 1.36f); Harbour.Glass(g, new Color(.75f, .95f, 1f, .045f)); break;
                case Fun.Popcorn: P("Popcorn"); s.a = P("PopcornHeap", 0, .92f); s.b = P("PopcornKettle", 0, 1.48f); s.c = P("PopcornRoof", 0, 1.6f); break;
                case Fun.Jack: P("Jack"); s.a = P("JackLid", 0, .95f, -.5f); s.b = P("JackSpring", 0, .9f); s.c = P("JackHead", 0, 1f); break;
                case Fun.Fizz: P("Fizz"); s.a = P("FizzJet", 0, 1.1f); s.b = P("FizzCap", 0, 1.08f); break;
                case Fun.Xylo:
                    P("Xylo"); s.row = new Transform[8]; s.rowT = new float[8];
                    for (int i = 0; i < 8; i++) { s.row[i] = P("Bar" + i, BarX(i), .985f, .04f); s.rowT[i] = 9; }
                    break;
                case Fun.Duck:
                    P("Duck"); s.a = P("WaveB", 0, .73f, -.22f); s.b = P("WaveA", 0, .73f, .3f); s.row = new Transform[3]; s.rowT = new float[3]; s.down = new bool[3];
                    for (int i = 0; i < 3; i++) { s.row[i] = P("DuckBird", DuckX(i), .78f, .05f); s.rowT[i] = 9; }
                    break;
            }
            if (kind != Fun.None) t.gameObject.AddComponent<ToyUse>().toy = s;
            s.Rest(); return s;
        }
        internal static void Dress(Transform t, int index, string id, Vector3 world, Maker make)
        {
            Build(t, id, At(index), world, make);
            if (tied.Contains(index)) StreetBalloons.Tie(t, new Vector3(world.x * .46f, world.y * .93f, world.z * .4f), index, make);
        }
        static float BarX(int i) => -(i - 3.5f) * .285f;
        static float DuckX(int i) => (i - 1) * .72f;

        // ---------------------------------------------------------------- 复位
        void Rest()
        {
            playing = false; stage = 0; lx = lz = vx = vz = sq = vs = 0; playAt = -99; readyAt = 0; tune = 0; by = null;
            if (e) { Destroy(e.gameObject); e = null; } if (d) { Destroy(d.gameObject); d = null; }
            Pose();
            switch (kind)
            {
                case Fun.Gacha: a.localPosition = new Vector3(0, 1.36f, 0); a.localRotation = b.localRotation = Quaternion.identity; break;
                case Fun.Popcorn: a.localScale = Vector3.one; b.localRotation = Quaternion.identity; c.localPosition = new Vector3(0, 1.6f, 0); c.localRotation = Quaternion.identity; break;
                case Fun.Jack: a.localRotation = Quaternion.identity; b.gameObject.SetActive(false); c.gameObject.SetActive(false); break;
                case Fun.Fizz: a.gameObject.SetActive(false); b.localPosition = new Vector3(0, 1.08f, 0); b.localRotation = Quaternion.identity; break;
                case Fun.Xylo: for (int i = 0; i < 8; i++) { rowT[i] = 9; row[i].localPosition = new Vector3(BarX(i), .985f, .04f); } break;
                case Fun.Duck: for (int i = 0; i < 3; i++) { rowT[i] = 9; down[i] = false; row[i].localRotation = Quaternion.identity; } break;
            }
            busy = kind == Fun.Duck;
        }
        public static void ResetAll() { foreach (var t in All.ToArray()) if (t) t.Rest(); StreetBalloons.ResetAll(); }

        // ---------------------------------------------------------------- 晃动
        // dir：受力方向（世界）；power：1 = 一发普通子弹
        public void Nudge(Vector3 dir, float power)
        {
            var l = transform.InverseTransformDirection(dir); l.y = 0; if (l.sqrMagnitude > 1e-4f) l.Normalize();
            float k = power * weight * (CandyFeedback.Calm ? .3f : 1f);
            vx = Mathf.Clamp(vx + l.z * 105f * k, -130, 130); vz = Mathf.Clamp(vz - l.x * 105f * k, -130, 130); vs = Mathf.Clamp(vs + 1.7f * k, -2.6f, 2.6f);
            busy = true;
        }
        void Pose()
        {
            rig.localRotation = Quaternion.Euler(lx, 0, lz); rig.localScale = new Vector3(1 + sq * .5f, 1 - sq, 1 + sq * .5f);
        }
        bool Spring(float dt)
        {
            const float k = 190f, damp = 8.5f;
            vx += (-k * lx - damp * vx) * dt; vz += (-k * lz - damp * vz) * dt; vs += (-k * 1.5f * sq - damp * vs) * dt;
            lx = Mathf.Clamp(lx + vx * dt, -9, 9); lz = Mathf.Clamp(lz + vz * dt, -9, 9); sq = Mathf.Clamp(sq + vs * dt, -.13f, .13f);
            bool live = Mathf.Abs(lx) + Mathf.Abs(lz) > .03f || Mathf.Abs(vx) + Mathf.Abs(vz) > .4f || Mathf.Abs(sq) > .001f || Mathf.Abs(vs) > .01f;
            if (!live) { lx = lz = vx = vz = sq = vs = 0; }
            Pose(); return live;
        }

        // ---------------------------------------------------------------- 入口：子弹 / 近战 / 爆炸 / 撞上 / 按 G
        public static void OnShot(Fighter f, RaycastHit h, Vector3 dir, WeaponSpec w)
        {
            if (!ToonAssets.Available || !h.collider || !h.collider.TryGetComponent<StreetToy>(out var t)) return;
            t.Hit(f, h.point, dir, w != null && w.pellets > 1 ? .4f : w != null && HitFeel.Of(w).heavy ? 1.8f : .8f, h.normal);
        }
        public void Hit(Fighter f, Vector3 point, Vector3 dir, float power, Vector3 normal)
        {
            Nudge(dir, power); Reacted++; Scatter(point, normal, false);
            if (kind == Fun.Xylo) { int i = BarAt(point, dir); if (i >= 0) Ring(i, 1); return; }
            if (kind == Fun.Duck) { int i = DuckAt(point, dir); if (i >= 0) Knock(i, f); return; }
            if (kind != Fun.None && Ready) Play(f);
        }
        public static bool Slap(Fighter f)   // 平底锅拍上去
        {
            StreetToy best = null; float bd = 2.1f; Vector3 at = default;
            foreach (var t in All)
            {
                if (!t || (t.transform.position - f.transform.position).sqrMagnitude > 25) continue;
                if (!t.TryGetComponent<Collider>(out var col)) continue;
                Vector3 p = col.ClosestPoint(f.Eye + f.AimDir * .9f); float k = Vector3.Distance(p, f.Eye);
                if (k < bd && Vector3.Angle(f.AimDir, p - f.Eye) < 42f) { bd = k; best = t; at = p; }
            }
            if (!best) return false;
            Vector3 dir = Vector3.ProjectOnPlane(f.AimDir, Vector3.up).normalized;
            SugarBits.Rays(at, -dir, 8, .45f, .2f, HitFeel.Gold); Sfx.Play("food_hit_pan", at, .7f, 1.1f, f.human ? 0f : 1f, 25f);
            best.Hit(f, at, f.AimDir, 2.2f, -dir);
            if (best.kind == Fun.Xylo) { int i = best.BarAt(at, f.AimDir); if (i >= 0) { if (i > 0) best.Ring(i - 1, .5f); if (i < 7) best.Ring(i + 1, .5f); } }
            if (f.human) { f.punchRoll -= 2f * HitFeel.Power; HitFeel.Stop(HitFeel.Beat.Melee); }
            return true;
        }
        public static void Blast(Vector3 p, float radius)
        {
            foreach (var t in All)
            {
                if (!t) continue; Vector3 v = t.transform.position - p; float r = radius + t.Radius + 1f; if (v.sqrMagnitude > r * r) continue;
                float k = 1 - v.magnitude / r; t.Nudge(v, 1 + 3.5f * k); Reacted++;
                t.Scatter(t.Top, Vector3.up, true);
                if (t.kind == Fun.Duck) for (int i = 0; i < 3; i++) t.Knock(i, null); else if (t.kind == Fun.Xylo) for (int i = 0; i < 8; i++) t.Ring(i, .35f); else if (t.kind != Fun.None && t.Ready) t.Play(null);
            }
            StreetBalloons.Blast(p, radius);
        }
        public void Bump(Fighter f, float speed)
        {
            if (Time.time < softAt) return; softAt = Time.time + .7f;
            Nudge(transform.position - f.transform.position, Mathf.Clamp(speed / 9f, .25f, .8f)); Reacted++;
            Sfx.Play("food_squish", transform.position + Vector3.up * .6f, .22f, 1.35f, 1f, 9f);
        }
        public Vector3 Top => transform.position + Vector3.up * size.y;
        Vector3 World(float x, float y, float z) => rig.TransformPoint(new Vector3(x, y, z));

        // 每种陈列掉自己的碎块。连发时限流
        void Scatter(Vector3 at, Vector3 n, bool big)
        {
            if (Time.time < bitsAt) return; bitsAt = Time.time + .09f;
            int m = big ? 2 : 1; Vector3 up = n + Vector3.up * .8f;
            void F(Bit k, int count, float s, Color t) => SugarBits.Fly(k, at, up, count * m, big ? 5f : 3.4f, s, .7f, t);
            string snd = "food_toy_bounce"; float pitch = 1.25f;
            if (kind == Fun.Gacha) { F(Bit.Star, 2, .1f, HitFeel.Gold); snd = "food_toyding"; pitch = .8f; }
            else if (kind == Fun.Popcorn) { F(Bit.Popcorn, 4, .12f, Color.white); snd = "food_hit_ar9"; }
            else if (kind == Fun.Fizz) { F(Bit.Shard, 2, .1f, new Color(1f, .85f, .2f)); F(Bit.Puff, 2, .1f, new Color(.75f, 1f, .98f)); snd = "food_squish"; }
            else if (kind == Fun.Xylo || kind == Fun.Duck) { F(Bit.Shard, 2, .08f, new Color(1f, .72f, .35f)); snd = "food_step_wood"; }
            else if (id.Contains("Boba") || id.Contains("Tea")) { F(Bit.Boba, 4, .1f, Color.white); F(Bit.Cream, 1, .1f, Color.white); snd = "food_hit_smg7"; }
            else if (id.Contains("Bun")) { F(Bit.Dumpling, 2, .13f, Color.white); SugarBits.Cloud(at, up, 2, .25f, .14f, .4f, Color.white); snd = "food_hit_fs12"; pitch = 1.4f; }
            else if (id.Contains("Berry") || id.Contains("Sweets")) { F(Bit.Haw, 2, .1f, Color.white); F(Bit.Star, 1, .1f, HitFeel.Berry); snd = "food_toy_bounce"; }
            else if (id.Contains("Macaron") || id == "Stack") { F(Bit.Shard, 3, .1f, new Color(1f, .62f, .75f)); F(Bit.Cream, 1, .1f, Color.white); snd = "food_wafer_crunch"; pitch = 1.2f; }
            else if (id.Contains("Cocoa") || id.Contains("Cargo") || id.Contains("Belt")) { F(Bit.Shard, 4, .11f, new Color(.5f, .27f, .2f)); snd = "food_wafer_crunch"; pitch = .9f; }
            else if (id.Contains("Tank")) { F(Bit.Puff, 3, .1f, new Color(.7f, .95f, 1f)); snd = "food_can_open"; pitch = 1.2f; }
            else if (id.Contains("Garden")) { F(Bit.Sprinkle, 4, .1f, new Color(.45f, .85f, .5f)); F(Bit.Star, 1, .1f, HitFeel.Berry); }
            else if (id.Contains("Waffle")) { F(Bit.Shard, 4, .1f, new Color(1f, .75f, .35f)); snd = "food_wafer_crunch"; }
            else if (id.Contains("Lemon")) { F(Bit.Shard, 2, .1f, new Color(1f, .85f, .2f)); F(Bit.Puff, 2, .09f, new Color(1f, .97f, .6f)); snd = "food_squish"; }
            else { F(Bit.Cream, 3, .11f, Color.white); F(Bit.Sprinkle, 2, .09f, FoodFx.Confetti[Random.Range(0, FoodFx.Confetti.Length)]); snd = "food_squish"; }   // 蛋糕、卷、芭菲
            Sfx.Play(snd, at, big ? .6f : .4f, pitch, 1f, 22f);
        }

        // ---------------------------------------------------------------- 玩法
        public void Play(Fighter f)
        {
            if (kind == Fun.None || !Ready) return;
            by = f; playing = true; playAt = Time.time; stage = 0; tune = 0; busy = true; Played++;
            readyAt = Time.time + (kind == Fun.Gacha ? 4.2f : kind == Fun.Popcorn ? 3f : kind == Fun.Jack ? 3f : kind == Fun.Fizz ? 3.4f : kind == Fun.Xylo ? 2.6f : 6.5f);
            switch (kind)
            {
                case Fun.Gacha:
                    if (e) { Destroy(e.gameObject); e = null; } if (d) { Destroy(d.gameObject); d = null; }
                    prize = -1; if (f && f.human && Prizes.Count < pets.Length) { do prize = Random.Range(0, pets.Length); while (Prizes.Contains(prize)); } else prize = Random.Range(0, pets.Length);   // 没集齐前不出重复的
                    Sfx.Play("food_toycrank", World(0, .6f, .6f), .8f, 1f, 1f, 22f); break;
                case Fun.Popcorn: Sfx.Play("food_poprock_loop", World(0, 1.2f, 0), .5f, 1.1f, 1f, 20f); break;
                case Fun.Jack:
                    b.gameObject.SetActive(true); c.gameObject.SetActive(true); Sfx.Play("food_boing", World(0, 1, 0), .8f, 1.15f, 1f, 25f); Sfx.Play("food_confetti", World(0, 1, 0), .6f, 1.1f, 1f, 25f);
                    HitFeel.PartyPop(World(0, 1.1f, 0)); SugarBits.Rays(World(0, 1.3f, .2f), Cam(World(0, 1.3f, 0)), 9, .6f, .22f, HitFeel.Gold); break;
                case Fun.Fizz: a.gameObject.SetActive(true); Sfx.Play("food_can_open", World(0, 1.1f, 0), .8f, 1f, 1f, 25f); Sfx.Play("food_fizz", World(0, 1.1f, 0), .7f, 1.1f, 1f, 25f); break;
                case Fun.Duck: for (int i = 0; i < 3; i++) { if (down[i]) { down[i] = false; rowT[i] = 0; } } Sfx.Play("food_toyquack", World(0, 1, 0), .7f, 1f, 1f, 22f); break;
            }
        }
        static Vector3 Cam(Vector3 at) { var m = Camera.main; return m ? (m.transform.position - at).normalized : Vector3.forward; }
        static readonly int[] song = { 0, 2, 4, 7, 4, 2, 4, -1, 3, 5, 7, 5, 4, 2, 0 };

        // 射线落到琴键 / 鸭子那个平面上的位置
        Vector3 On(Vector3 point, Vector3 dir, float z)
        {
            Vector3 p = transform.InverseTransformPoint(point), v = transform.InverseTransformDirection(dir);
            float t = Mathf.Abs(v.z) > .12f ? Mathf.Clamp((z - p.z) / v.z, 0, 1.6f) : 0; return p + v * t;
        }
        int BarAt(Vector3 point, Vector3 dir) { var p = On(point, dir, .04f); if (p.y < .6f) return -1; int i = Mathf.RoundToInt(3.5f - p.x / .285f); return i >= 0 && i < 8 ? i : -1; }
        int DuckAt(Vector3 point, Vector3 dir)
        {
            var p = On(point, dir, .05f); if (p.y < .7f || p.y > 1.5f) return -1; int best = -1; float bd = .34f;
            for (int i = 0; i < 3; i++) { float k = Mathf.Abs(row[i].localPosition.x - p.x); if (!down[i] && k < bd) { bd = k; best = i; } }
            return best;
        }
        public Vector3 BarPoint(int i) => World(BarX(i), .985f, .04f);
        public Vector3 DuckPoint(int i) => row[i].TransformPoint(new Vector3(0, .22f, 0));
        public float BarDip(int i) => .985f - row[i].localPosition.y;
        static readonly Color[] notes = { new Color(.97f, .3f, .45f), new Color(1f, .6f, .4f), new Color(1f, .81f, .25f), new Color(.65f, .87f, .3f), new Color(.28f, .85f, .75f), new Color(.36f, .66f, .87f), new Color(.71f, .55f, .95f), new Color(1f, .56f, .81f) };
        public void Ring(int i, float loud)
        {
            rowT[i] = 0; busy = true; Vector3 at = BarPoint(i) + Vector3.up * .08f; Sfx.Note("food_toynote" + i, at, .75f * loud, 30f);
            if (loud < .4f) return;
            SugarBits.Fly(Bit.Star, at, Vector3.up, 2, 2.8f, .11f, .7f, notes[i], .4f, 5f); SugarBits.Fly(Bit.Sprinkle, at, Vector3.up, 2, 2.4f, .08f, .6f, notes[i], .6f, 7f);
            V28Fx.RingAt(at, Vector3.up, notes[i], .5f, .32f);
        }
        void Knock(int i, Fighter f)
        {
            if (down[i]) return; down[i] = true; rowT[i] = 0; busy = true; if (f) by = f; Vector3 at = DuckPoint(i);
            Sfx.Play("food_toyding", at, .8f, 1f + i * .06f, 1f, 28f); Sfx.Play("food_toyquack", at, .6f, 1.15f, 1f, 24f);
            SugarBits.Rays(at + transform.forward * .2f, transform.forward, 8, .4f, .2f, HitFeel.Gold); SugarBits.Fly(Bit.Star, at, Vector3.up + transform.forward * .4f, 3, 3.6f, .12f, .7f, HitFeel.Gold);
            if (DucksDown < 3) return;
            playing = false; downAt = Time.time; Vector3 top = World(0, 1.5f, 0);
            HitFeel.PartyPop(top); SugarBits.Crown(top, Vector3.up, .8f, .5f, HitFeel.Gold); Sfx.Play("food_toyfanfare", top, .8f, 1f, 1f, 30f);
            if (by && by.human && Match.I) Match.I.ui.Toast("小鸭全中！");
        }
        float downAt = -9;

        // ---------------------------------------------------------------- 每帧
        void Update()
        {
            if (!busy) return;
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f); if (dt <= 0) return;
            bool live = false; for (float r = dt; r > 0; r -= 1f / 120f) live = Spring(Mathf.Min(r, 1f / 120f));
            float t = Time.time - playAt;
            switch (kind)
            {
                case Fun.Gacha: if (playing) Gacha(t); break;
                case Fun.Popcorn: if (playing) Popcorn(t); break;
                case Fun.Jack: if (playing) Jack(t); break;
                case Fun.Fizz: if (playing) Fizz(t); break;
                case Fun.Xylo: live |= Xylo(t, dt); break;
                case Fun.Duck: live = true; Duck(dt); break;
            }
            if (!live && !playing) busy = false;
        }
        static float Back(float k) { k = Mathf.Clamp01(k) - 1; return 1 + 2.7f * k * k * k + 1.7f * k * k; }   // 过冲缓出

        // 扭：旋钮转两圈 → 球仓翻滚 → 扭蛋滚出来 → 弹开 → 玩偶蹦出来转一圈
        void Gacha(float t)
        {
            float turn = Mathf.Clamp01(t / .5f); b.localRotation = Quaternion.Euler(0, 0, -720f * Mathf.SmoothStep(0, 1, turn));
            float k = Mathf.Clamp01(1 - t / .9f); a.localRotation = Quaternion.Euler(Mathf.Sin(t * 31) * 9 * k, 200f * Mathf.SmoothStep(0, 1, t / .9f), Mathf.Cos(t * 27) * 9 * k); a.localPosition = new Vector3(0, 1.36f + Mathf.Abs(Mathf.Sin(t * 19)) * .035f * k, 0);
            Vector3 from = new Vector3(.23f, .33f, .62f), land = new Vector3(.12f, .16f, 1.12f);
            if (stage == 0 && t > .55f)
            {
                stage = 1; e = new GameObject("扭蛋").transform; e.SetParent(transform, false); var lo = make("Toy44CapA", e, Vector3.zero); var hi = make("Toy44CapB", e, Vector3.zero); lo.name = "下半"; hi.name = "上半";
                Sfx.Play("food_toy_bounce", World(.2f, .3f, .7f), .7f, 1.5f, 1f, 20f); Nudge(-transform.forward, .5f);
            }
            if (stage >= 1 && e)
            {
                float u = Mathf.Clamp01((t - .55f) / .55f), hop = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 1.5f)) * (1 - u) * .34f;
                e.localPosition = Vector3.Lerp(from, land, u) + Vector3.up * hop; e.localScale = Vector3.one * .8f * Mathf.Lerp(.6f, 1, u * 3);
                float shiver = t > 1.1f && t < 1.45f ? Mathf.Sin(t * 60) * 9 : 0; e.localRotation = Quaternion.Euler(360 * u, 0, shiver);
                if (stage == 1 && t > 1.45f)
                {
                    stage = 2; Vector3 at = e.position; HitFeel.PartyPop(at + Vector3.up * .15f); SugarBits.Rays(at + Vector3.up * .2f, Cam(at), 10, .55f, .24f, HitFeel.Gold); V28Fx.RingAt(at - Vector3.up * .1f, Vector3.up, HitFeel.Berry, 1.1f, .4f);
                    Sfx.Play("food_toycapsule", at, .9f, 1f, 1f, 24f); Sfx.Play("food_treat_chime", at, .6f, 1f, 1f, 22f);
                    d = make("Pet_" + pets[prize], transform, land); var bd = new Bounds(d.position, Vector3.zero); foreach (var r in d.GetComponentsInChildren<Renderer>()) bd.Encapsulate(r.bounds);
                    petScale = Vector3.one * (.44f / Mathf.Max(.01f, bd.size.y, bd.size.x, bd.size.z)); d.localScale = Vector3.zero;
                    if (by && by.human) { bool fresh = Prizes.Add(prize); if (Match.I) Match.I.ui.Toast("扭到「" + petNames[prize] + "」  ·  已集 " + Prizes.Count + " / " + pets.Length + (fresh && Prizes.Count == pets.Length ? "  集齐了！" : "")); if (fresh && Prizes.Count == pets.Length) Sfx.Play("food_toyfanfare", at, .9f, 1f, 0f); }
                }
                if (stage >= 2)
                {
                    float o = Mathf.Clamp01((t - 1.45f) / .3f); var hi = e.Find("上半"); if (hi) { hi.localPosition = new Vector3(0, .5f * o - .62f * o * o, -.42f * o); hi.localRotation = Quaternion.Euler(-150 * o, 0, 0); }
                    e.localRotation = Quaternion.identity;
                }
            }
            if (stage >= 2 && d)
            {
                float g = Back((t - 1.45f) / .35f), leave = Mathf.Clamp01((3.9f - t) / .25f); d.localScale = petScale * Mathf.Max(0, g * leave);
                d.localPosition = land + Vector3.up * (.12f + .3f * g + .04f * Mathf.Sin(t * 5)); d.localRotation = Quaternion.Euler(0, (CandyFeedback.Calm ? 0 : 200f) * (t - 1.45f), 0); if (e) e.localScale = Vector3.one * .8f * leave;
            }
            if (t > 3.9f) { if (e) Destroy(e.gameObject); if (d) Destroy(d.gameObject); e = d = null; playing = false; }
        }
        void Popcorn(float t)
        {
            float k = Mathf.Clamp01((2.1f - t) * 3f), j = CandyFeedback.Calm ? .3f : 1f;
            a.localScale = new Vector3(1 + .03f * Mathf.Sin(t * 26) * k, 1 + (.12f * Mathf.Sin(t * 33) + .16f) * k * j, 1 + .03f * Mathf.Cos(t * 23) * k); b.localRotation = Quaternion.Euler(Mathf.Sin(t * 14) * 34 * k * j, 0, 0);
            float hop = Mathf.Abs(Mathf.Sin(t * 13)) * .11f * k * j; c.localPosition = new Vector3(0, 1.6f + hop, 0); c.localRotation = Quaternion.Euler(Mathf.Sin(t * 17) * 4 * k * j, 0, Mathf.Cos(t * 13) * 4 * k * j);
            while (stage < 15 && t > stage * .135f)
            {
                stage++; float g = Random.value * 6.28f; var side = new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g));
                SugarBits.Fly(Bit.Popcorn, World(side.x * .52f, 1.3f, side.z * .52f), transform.TransformDirection(side) * .55f + Vector3.up, 3, 4.2f, .14f, 1.1f, Color.white, .35f, 11f);
                if (stage % 3 == 1) { SugarBits.Cloud(World(0, 1.45f, 0), Vector3.up, 2, .4f, .2f, .5f, new Color(1f, .96f, .85f)); Sfx.Play("food_popcorn", World(0, 1.3f, 0), .4f, Random.Range(1.1f, 1.5f), 1f, 22f); }
            }
            if (t > 2.3f) playing = false;
        }
        void Jack(float t)
        {
            float open = Back(t / .22f) * Mathf.Clamp01((2.75f - t) / .2f); a.localRotation = Quaternion.Euler(-112f * open, 0, 0);
            float up = t < 2.35f ? 1 : Mathf.Clamp01((2.7f - t) / .35f), osc = CandyFeedback.Calm ? 0 : Mathf.Exp(-t * 2.4f) * Mathf.Cos(t * 17f);
            float h = Mathf.Max(.05f, .82f * up * Mathf.Clamp01(t / .09f) * (1 - .42f * osc)), sway = CandyFeedback.Calm ? 0 : Mathf.Sin(t * 5.2f) * 13f * Mathf.Exp(-t * .5f);
            var q = Quaternion.Euler(sway * .4f, 0, sway); b.localScale = new Vector3(1, h, 1); b.localRotation = q; c.localPosition = new Vector3(0, .9f, 0) + q * new Vector3(0, h, 0); c.localRotation = Quaternion.Euler(sway * .5f, Mathf.Sin(t * 3) * 14, sway * 1.4f);
            c.localScale = Vector3.one * Mathf.Clamp(up * t / .08f, .2f, 1f);
            if (stage == 0 && t > .5f) { stage = 1; SugarBits.Fly(Bit.Star, World(0, 2.1f, 0), Vector3.up, 4, 3.2f, .13f, .9f, HitFeel.Berry, .8f, 7f); }
            if (stage == 1 && t > 2.7f) { stage = 2; Sfx.Play("food_rice_thud", World(0, 1, 0), .5f, 1.4f, 1f, 18f); vs += 1.1f; }
            if (t > 2.8f) { a.localRotation = Quaternion.identity; b.gameObject.SetActive(false); c.gameObject.SetActive(false); playing = false; }
        }
        void Fizz(float t)
        {
            float on = Mathf.Clamp01(t / .16f) * Mathf.Clamp01((2.7f - t) / .35f), h = on * (1.05f + (CandyFeedback.Calm ? 0 : .13f * Mathf.Sin(t * 11)));
            float w = 1 + .12f * Mathf.Sin(t * 24); a.localScale = new Vector3(w, Mathf.Max(.02f, h), w); a.localRotation = Quaternion.Euler(0, t * 420, 0);
            b.localPosition = new Vector3(0, 1.08f + h, 0); b.localRotation = Quaternion.Euler(Mathf.Sin(t * 9) * 12 * on, t * 540, Mathf.Cos(t * 8) * 12 * on);
            while (stage < 16 && t > stage * .15f && t < 2.5f)
            {
                stage++; var top = World(0, 1.1f + h, 0); SugarBits.Fly(Bit.Puff, top, Vector3.up * .5f, 4, 3.4f, .11f, .8f, stage % 2 == 0 ? new Color(.62f, .96f, 1f) : Color.white, 1f, 10f);
                if (stage % 4 == 0) { SugarBits.Crown(World(0, .36f, 0), Vector3.up, .62f, .3f, new Color(.72f, .98f, 1f)); SugarBits.Fly(Bit.Shard, top, Vector3.up, 2, 3.5f, .1f, .8f, new Color(1f, .85f, .2f), .9f); }
            }
            if (t > 2.72f) { a.gameObject.SetActive(false); b.localPosition = new Vector3(0, 1.08f, 0); b.localRotation = Quaternion.identity; playing = false; vs += 1.4f; Sfx.Play("food_squish", World(0, 1, 0), .5f, 1.2f, 1f, 18f); }
        }
        bool Xylo(float t, float dt)
        {
            if (playing) { while (tune < song.Length && t > tune * .145f) { int n = song[tune++]; if (n >= 0) Ring(n, .8f); } if (tune >= song.Length) playing = false; }
            bool live = false;
            for (int i = 0; i < 8; i++)
            {
                if (rowT[i] > 1) continue; rowT[i] += dt; live = true; float k = rowT[i] > 1 ? 0 : Mathf.Exp(-rowT[i] * 7) * Mathf.Cos(rowT[i] * 34);
                row[i].localPosition = new Vector3(BarX(i), .985f - .06f * k, .04f); row[i].localRotation = Quaternion.Euler(0, 0, 3.5f * k); row[i].localScale = new Vector3(1 + .07f * Mathf.Abs(k), 1, 1 + .05f * Mathf.Abs(k));
            }
            return live;
        }
        void Duck(float dt)
        {
            var cam = Camera.main; bool all = DucksDown == 3;
            if (cam && (cam.transform.position - transform.position).sqrMagnitude > 45 * 45 && !all) return;
            if (playing && Time.time - playAt > 6f) playing = false;
            float speed = CandyFeedback.Calm ? 0 : playing ? 3.2f : 1.5f; tide += dt * speed;
            a.localPosition = new Vector3(Mathf.Sin(tide * 1.3f) * .05f, .73f + .02f * Mathf.Sin(tide * 2), -.22f); b.localPosition = new Vector3(-Mathf.Sin(tide * 1.3f) * .05f, .73f + .02f * Mathf.Cos(tide * 2), .3f);
            for (int i = 0; i < 3; i++)
            {
                rowT[i] += dt; float k = Mathf.Clamp01(rowT[i] / .28f), lay = down[i] ? Back(k) : 1 - Back(k); if (rowT[i] > 1) lay = down[i] ? 1 : 0;
                row[i].localPosition = new Vector3(DuckX(i) + Mathf.Sin(tide + i * .5f) * .26f, .78f + .035f * Mathf.Sin(tide * 3 + i * 2) * (1 - lay), .05f); row[i].localRotation = Quaternion.Euler(-82f * lay, 0, down[i] ? 0 : Mathf.Sin(tide * 2.2f + i) * 7);
                if (down[i] && !all && rowT[i] > 5f) { down[i] = false; rowT[i] = 0; }   // 5 秒内没打全，自己站起来
            }
            if (all && Time.time - downAt > 1.6f) for (int i = 0; i < 3; i++) { down[i] = false; rowT[i] = 0; }
        }
        float tide;

        // ---------------------------------------------------------------- 旧图：贴墙放几台（带寻路障碍）
        public static int DressOld(Arena arena)
        {
            if (!ToonAssets.Available || !V24.Root) return 0; int n = 0; foreach (var k in arena.barrels) if (k) k.Dress();
            (Fun k, Vector3 near, float r, Vector3 s)[] plan = {
                (Fun.Gacha, new Vector3(-30, 0, 6), 7, new Vector3(1.22f, 1.79f, 1.22f)), (Fun.Fizz, new Vector3(8, 0, 10), 7, new Vector3(1.23f, 1.18f, 1.22f)), (Fun.Jack, new Vector3(-12, 0, -8), 7, new Vector3(1.38f, 1.16f, .99f)),
                (Fun.Gacha, new Vector3(24, 0, 14), 7, new Vector3(1.22f, 1.79f, 1.22f)), (Fun.Jack, new Vector3(-24, 0, 36), 7, new Vector3(1.38f, 1.16f, .99f)), (Fun.Fizz, new Vector3(-26, 0, -36), 7, new Vector3(1.23f, 1.18f, 1.22f)),
                (Fun.Gacha, new Vector3(20, 0, -36), 7, new Vector3(1.22f, 1.79f, 1.22f)), (Fun.Jack, new Vector3(18, 0, 38), 7, new Vector3(1.38f, 1.16f, .99f)) };
            Transform Make(string key, Transform parent, Vector3 at) { var t = ToyStreet.Add(key, parent, at); if (!t) throw new InvalidOperationException("V44 模型缺失 " + key); return t; }
            foreach (var (k, near, r, s) in plan)
            {
                if (!V24.FindWallSpot(near, r, out var p, out var face)) { Debug.LogWarning("NEON_V44 skip " + k + " near " + near); continue; }
                bool crowded = false; foreach (var t in All) if (t && Links.Flat(t.transform.position, p) < 5f) crowded = true; foreach (var j in JumpPad.All) if (j && Links.Flat(j.transform.position, p) < 3f) crowded = true;
                foreach (var g in IngredientSpot.All) if (g && Links.Flat(g.transform.position, p) < 2f) crowded = true;
                if (crowded) { Debug.LogWarning("NEON_V44 crowded " + k + " " + p); continue; }
                var go = new GameObject("街头装置 " + k); go.transform.SetParent(V24.Root.transform, false); go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(face)); float scale = k == Fun.Jack ? .9f : k == Fun.Fizz ? .9f : .9f; go.transform.localScale = Vector3.one * scale;
                var box = go.AddComponent<BoxCollider>(); box.size = s / scale; box.center = Vector3.up * box.size.y * .5f;
                var ob = go.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Box; ob.size = box.size; ob.center = box.center; ob.carving = true;
                ToyStreet.Shadow(p, go.transform.eulerAngles.y, new Vector2(s.x * 1.35f, s.z * 1.35f), V24.Root.transform);
                Build(go.transform, "old", k, s, Make); if (n % 2 == 0) StreetBalloons.Tie(go.transform, new Vector3(s.x * .42f, s.y * .8f, -s.z * .35f), n, Make); n++;
            }
            foreach (var sp in V24.Props) if (sp) StreetBalloons.Tie(sp.transform, new Vector3(.45f, 1.4f, -.3f), n++, Make);
            if (!V24.Root.GetComponent<ToyDirector>()) V24.Root.gameObject.AddComponent<ToyDirector>();
            Debug.Log("NEON_V44 old toys=" + All.Count + " balloons=" + StreetBalloons.Count); return n;
        }
    }

    // 按 G 玩一下。只给玩家用，排在补给、门、食材后面
    public sealed class ToyUse : Interactable
    {
        public StreetToy toy;
        void Awake() { holdTime = .22f; range = 2.5f; }
        public override bool Extra => true;
        public override Vector3 Anchor => transform.position + Vector3.up * .9f;
        public override bool Usable(Fighter f)
        {
            if (!f || !f.alive || !f.human || f.bombBusy || !toy || !toy.Ready) return false;
            Vector3 v = transform.position - f.transform.position; v.y = 0; Vector3 look = f.AimDir; look.y = 0;
            return Vector3.Angle(look, v) < 55f && IngredientPickup.HoldTarget(f) == null;
        }
        public override string Prompt(Fighter f)
        {
            switch (toy.kind)
            {
                case Fun.Gacha: return "扭一颗蛋  ·  玩偶 " + StreetToy.Prizes.Count + " / " + StreetToy.PrizeKinds;
                case Fun.Popcorn: return "爆一锅爆米花";
                case Fun.Jack: return "拆开礼盒";
                case Fun.Fizz: return "拧开柠檬汽水";
                case Fun.Xylo: return "弹一段  ·  也可以用枪敲";
                default: return "开始打靶  ·  打中 3 只小鸭";
            }
        }
        protected override void OnStart(Fighter f) { }
        protected override void Complete(Fighter f) { toy.Nudge(transform.position - f.transform.position, .4f); toy.Play(f); }
    }

    // 有人贴着跑过去就碰一下
    public sealed class ToyDirector : MonoBehaviour
    {
        float next;
        void Update()
        {
            if (Time.time < next || Time.deltaTime <= 0 || !Match.I) return; next = Time.time + .08f;
            foreach (var f in Match.I.fighters)
            {
                if (!f || !f.alive) continue; float v = new Vector2(f.velocity.x, f.velocity.z).magnitude; if (v < 2.5f) continue; Vector3 p = f.transform.position;
                foreach (var t in StreetToy.All)
                {
                    Vector3 o = t.transform.position - p; float r = t.Radius + .6f; if (o.x * o.x + o.z * o.z > r * r || Mathf.Abs(o.y) > 1.2f) continue;
                    var l = Quaternion.Inverse(t.transform.rotation) * -o; float dx = Mathf.Max(0, Mathf.Abs(l.x) - t.size.x * .5f), dz = Mathf.Max(0, Mathf.Abs(l.z) - t.size.z * .5f);
                    if (dx * dx + dz * dz < .5f * .5f) t.Bump(f, v);
                }
            }
        }
    }

    // ================================================================ 气球：没有碰撞体，子弹穿过去、不挡枪也不挡视线。15 秒后重新吹起来
    public sealed class StreetBalloons : MonoBehaviour
    {
        struct One { public Transform t; public float yaw, tilt, seed, popAt, kick; public bool gone; public int look; }
        static readonly List<StreetBalloons> all = new List<StreetBalloons>();
        public static int Popped; public const float Refill = 15f;
        public static int Count { get { int n = 0; foreach (var b in all) n += b.set.Length; return n; } }
        public static int Up { get { int n = 0; foreach (var b in all) foreach (var o in b.set) if (!o.gone) n++; return n; } }
        One[] set = Array.Empty<One>(); Vector3 root;
        static readonly Color[] tint = { new Color(.97f, .3f, .45f), new Color(1f, .81f, .25f), new Color(.71f, .55f, .95f), new Color(.28f, .85f, .75f) };
        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }
        public static void Tie(Transform to, Vector3 local, int seed, StreetToy.Maker make)
        {
            var go = new GameObject("气球串"); go.transform.SetParent(to.parent, false); go.transform.position = to.position + to.rotation * local;
            var b = go.AddComponent<StreetBalloons>(); b.root = go.transform.position; b.set = new One[3];
            for (int i = 0; i < 3; i++)
            {
                int k = (seed + i) % 4; b.set[i] = new One { look = k, yaw = i * 120 + seed * 47, tilt = 17 + i * 3, seed = seed * 1.7f + i * 2.1f, t = make("Toy44Balloon" + k, go.transform, Vector3.zero) };
            }
            b.Move(1);
        }
        void Move(float amp)
        {
            root = transform.position;
            for (int i = 0; i < set.Length; i++)
            {
                ref var o = ref set[i]; if (o.gone && Time.time - o.popAt > Refill) { o.gone = false; o.t.gameObject.SetActive(true); o.popAt = Time.time; Sfx.Play("food_treat_puff", o.t.position, .25f, 1.3f, 1f, 12f); }
                if (o.gone) continue; o.kick *= Mathf.Exp(-2.5f * Time.deltaTime); float w = Time.time * (1.1f + i * .13f) + o.seed;
                var q = Quaternion.Euler(0, o.yaw, 0) * Quaternion.Euler(o.tilt + (3.5f * Mathf.Sin(w) + o.kick * Mathf.Sin(w * 9)) * amp, 0, 3.5f * Mathf.Cos(w * .8f) * amp);
                o.t.position = root + q * new Vector3(0, 1.05f, 0); o.t.rotation = q * Quaternion.Euler(0, -o.yaw + transform.eulerAngles.y, 0);
                float grow = o.popAt > 0 ? Mathf.Clamp01((Time.time - o.popAt) / .5f) : 1; o.t.localScale = Vector3.one * Mathf.Max(.02f, grow + Mathf.Sin(grow * Mathf.PI) * .15f);
            }
        }
        void Update()
        {
            var c = Camera.main; if (c && (c.transform.position - root).sqrMagnitude > 65 * 65) return;
            Move(CandyFeedback.Calm ? 0 : 1);
        }
        static Vector3 Core(in One o) => o.t.position + o.t.up * .31f;
        public Vector3 Point(int i) => Core(set[i]);
        public static StreetBalloons Near(Vector3 p) { StreetBalloons r = null; float d = 1e9f; foreach (var b in all) { float k = (b.root - p).sqrMagnitude; if (k < d) { d = k; r = b; } } return r; }
        void Pop(ref One o, bool loud)
        {
            if (o.gone) return; var at = Core(o); o.gone = true; o.popAt = Time.time; o.t.gameObject.SetActive(false); Popped++; Color c = tint[o.look];
            SugarBits.Rays(at, Camera.main ? Camera.main.transform.position - at : Vector3.up, 8, .42f, .17f, c); SugarBits.Fly(Bit.Shard, at, Vector3.up * .4f, 7, 4f, .1f, .8f, c, 1f, 9f);
            for (int i = 0; i < 3; i++) SugarBits.Fly(Bit.Sprinkle, at, Vector3.up, 2, 3.2f, .09f, 1f, FoodFx.Confetti[(i + o.look) % FoodFx.Confetti.Length], .9f, 7f);
            if (loud) Sfx.Play("food_toyballoon", at, .75f, 1f + .1f * o.look, 1f, 32f);
            for (int i = 0; i < set.Length; i++) set[i].kick = 9;
        }
        // 子弹这一帧走过的线段
        public static void Sweep(Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a; float l2 = Mathf.Max(ab.sqrMagnitude, 1e-5f);
            foreach (var s in all)
            {
                Vector3 mid = s.root + Vector3.up * 1.2f; float t = Mathf.Clamp01(Vector3.Dot(mid - a, ab) / l2); if ((a + ab * t - mid).sqrMagnitude > 1.4f * 1.4f) continue;
                for (int i = 0; i < s.set.Length; i++) { ref var o = ref s.set[i]; if (o.gone) continue; Vector3 p = Core(o); t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2); if ((a + ab * t - p).sqrMagnitude < .3f * .3f) s.Pop(ref o, true); }
            }
        }
        public static void Blast(Vector3 p, float radius)
        {
            foreach (var s in all) { bool first = true; for (int i = 0; i < s.set.Length; i++) { ref var o = ref s.set[i]; if (!o.gone && (Core(o) - p).sqrMagnitude < radius * radius) { s.Pop(ref o, first); first = false; } } }
        }
        public static void ResetAll() { foreach (var s in all) for (int i = 0; i < s.set.Length; i++) { ref var o = ref s.set[i]; o.gone = false; o.popAt = 0; o.kick = 0; o.t.gameObject.SetActive(true); } }
    }
}
