using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NeonSiege
{
    // ================================================================ V30：监控道具 + 道具随机位置（用户拍板：甲 / 甲 / 四类全随机）
    //   ① 监控改成拾取道具：每回合中路随机刷 3 个，双方都能捡（每人最多带 1 个），按 6 放在准星对着的墙上（没墙就立在面前地上）。
    //      放下的监控归放置者的队伍：扫到敌人 → 全队透视 + 小地图红点；自己队能按 5 看画面；敌人一枪打掉；阵亡掉在原地。
    //      原来守方的 3 个固定监控在美食团队模式里撤掉（测试模式保留，老测试 M96 / M115 / M126 等继续验证接管 / 糊监控逻辑）。
    //   ② 四类道具每回合换位置：食材刷新点 / 零食补给、可射爆道具（冰柜 / 爆米花机）、蒸汽阀 / 曼妥思可乐、厨房设施。
    //      每个道具在自己原位附近预先算好一组候选点（能走、不卡墙、不在出生区屏障外、贴墙的东西还是贴墙），每回合随机挑一个，互相保持间距。
    //      地形配套的火锅 / 转盘 / 弹射板 / 卷帘门不动。
    public static class V30
    {
        // ---------------------------------------------------------------- 可调参数
        public static int CamPickups = 3;                 // 每回合刷几个监控道具
        public static float PickRange = 1.4f, PlaceReach = 3.5f, BotCamDetour = 14f;
        public static bool ShuffleOn = true;              // 测试模式下自动关（测试按需手动调 Shuffle）

        public static bool On { get { return ToonAssets.Available && !TwinWard.Active; } }
        public static bool TeamMode { get { return Match.Mode == GameMode.Bomb || Match.Mode == GameMode.Cook; } }
        public static bool CamsOn { get { return On && TeamMode; } }
        static bool Auto { get { return Match.I != null && !Match.I.testMode; } }

        // 遥测 / 测试读
        public static int Shuffles, Picked, Placed, Dropped, Broken, Spawned; public static float LastOwnPlace = -99;
        public static readonly Dictionary<Fighter, float> Carrying = new Dictionary<Fighter, float>();
        public static readonly List<SecurityCam> PlacedCams = new List<SecurityCam>();
        public static readonly List<SecurityCam> Legacy = new List<SecurityCam>();
        static void Log(string s) { if (Match.I != null && Match.I.autoplay) Debug.Log("NEON_V30 r" + Match.I.round + " " + s); }

        // ================================================================ 布置
        public static void Dress(Arena arena)
        {
            Slots.Clear(); CamSpots.Clear(); Carrying.Clear(); PlacedCams.Clear(); Legacy.Clear();
            if (arena == null) return;
            V30Ticker.Ensure();
            if (!On) return;
            Physics.SyncTransforms();
            try { BuildSlots(arena); } catch (System.Exception e) { Debug.LogWarning("NEON_V30 slots failed: " + e); }
            try { BuildCamSpots(); } catch (System.Exception e) { Debug.LogWarning("NEON_V30 camspots failed: " + e); }
            // 原来的固定监控：美食团队模式撤掉（测试模式保留）
            Legacy.AddRange(arena.cams);
            if (CamsOn && Auto) { foreach (var c in Legacy) if (c != null) c.gameObject.SetActive(false); arena.cams.Clear(); }
            int cand = 0; foreach (var s in Slots) cand += s.cand.Count;
            Debug.Log("NEON_V30 slots=" + Slots.Count + " candidates=" + cand + " camSpots=" + CamSpots.Count + " legacyCams=" + Legacy.Count + " camsOn=" + CamsOn);
        }

        // ---------------------------------------------------------------- ② 道具随机位置
        public class Slot
        {
            public Transform t; public string group; public Vector3 home; public Quaternion homeRot;
            public bool wall; public float wallOff, faceOff, gap;   // 贴墙：离墙距离 / 正面相对墙法线的角度
            public readonly List<Vector3> cand = new List<Vector3>(); public readonly List<Quaternion> rot = new List<Quaternion>();
        }
        public static readonly List<Slot> Slots = new List<Slot>();
        static readonly Vector3[] Dirs = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };

        static void BuildSlots(Arena arena)
        {
            var fixedPts = new List<Vector3>();   // 不动的交互物（门 / 电闸 / 终端 …）—— 候选点离它们远一点
            foreach (var it in Interactable.All) if (it != null && !(it is Snack) && it.GetType() != typeof(SteamValve) && !(it is KitchenStation)) fixedPts.Add(it.transform.position);
            foreach (var d in arena.GetComponentsInChildren<JumpPad>()) fixedPts.Add(d.transform.position);

            foreach (var sp in IngredientSpot.All.ToArray()) Add(sp.transform, "食材", 7f, false, 2.5f, fixedPts, .45f);
            foreach (var it in Interactable.All.ToArray())
            {
                if (it is Snack) Add(it.transform, "零食", 6f, false, 3f, fixedPts, .55f);
                else if (it.GetType() == typeof(SteamValve)) Add(it.transform, "蒸汽阀", 5f, false, 4f, fixedPts, .8f);   // 只挪普通蒸汽阀；关口火锅的"开大火"旋钮（子类）跟着锅走
                else if (it.GetType() == typeof(KitchenStation)) Add(it.transform, "厨房", 6f, true, 4f, fixedPts, .7f);
            }
            foreach (var mp in MentosPile.All.ToArray()) Add(mp.transform, "曼妥思", 5f, false, 4f, fixedPts, .6f);
            foreach (var pr in V24.Props.ToArray()) if (pr != null) Add(pr.transform, "可射爆", 6f, true, 3.5f, fixedPts, .7f);
            // 蒸汽阀 / 曼妥思：寻路网格里没烘它们（Arena.BuildNavMesh），这里加动态挖洞
            foreach (var s in Slots)
                if ((s.group == "蒸汽阀" || s.group == "曼妥思") && s.t.GetComponent<NavMeshObstacle>() == null)
                {
                    var ob = s.t.gameObject.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Capsule; ob.radius = s.group == "蒸汽阀" ? .6f : .45f; ob.height = 1.6f; ob.center = new Vector3(0, .8f, 0); ob.carving = true;
                }
        }

        static void Add(Transform t, string group, float r, bool wall, float gap, List<Vector3> fixedPts, float clear)
        {
            if (t == null) return;
            var s = new Slot { t = t, group = group, home = t.position, homeRot = t.rotation, gap = gap };
            var own = t.GetComponentsInChildren<Collider>(); var was = new bool[own.Length];
            for (int i = 0; i < own.Length; i++) { was[i] = own[i].enabled; own[i].enabled = false; }   // 算候选点时别被自己挡住
            Physics.SyncTransforms();
            if (wall && WallAt(t.position, out Vector3 n0, out float d0))
            {
                s.wall = true; s.wallOff = Mathf.Clamp(d0, .4f, 1.2f);
                Vector3 f = t.forward; f.y = 0; s.faceOff = Vector3.SignedAngle(n0, f.normalized, Vector3.up);
            }
            s.cand.Add(t.position); s.rot.Add(t.rotation);
            var rng = new System.Random(t.position.GetHashCode());
            for (float d = 1.5f; d <= r + .01f && s.cand.Count < 9; d += 1.5f)
                for (int k = 0; k < 10 && s.cand.Count < 9; k++)
                {
                    float ang = k * 36f + (float)rng.NextDouble() * 30f;
                    Vector3 p = s.home + Quaternion.Euler(0, ang, 0) * Vector3.forward * d;
                    if (!NavMesh.SamplePosition(p, out NavMeshHit nh, .6f, NavMesh.AllAreas)) continue;
                    Vector3 q = nh.position; if (Mathf.Abs(q.y - s.home.y) > .45f) continue;
                    Quaternion qr = t.rotation;
                    if (s.wall)
                    {
                        if (!WallAt(q, out Vector3 n, out _)) continue;
                        Vector3 back = WallPoint(q, n); q = back + n * s.wallOff; q.y = s.home.y;
                        if (!NavMesh.SamplePosition(q, out NavMeshHit nh2, .7f, NavMesh.AllAreas)) continue;
                        qr = Quaternion.LookRotation(Quaternion.Euler(0, s.faceOff, 0) * n);
                    }
                    else if (group == "曼妥思") qr = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                    if (!Legal(q, s.home, clear)) continue;
                    bool nearFixed = false; foreach (var fp in fixedPts) if (Links.Flat(fp, q) < 2f) nearFixed = true;
                    if (nearFixed) continue;
                    bool dup = false; foreach (var c in s.cand) if (Links.Flat(c, q) < 1.2f) dup = true;
                    if (dup) continue;
                    s.cand.Add(q); s.rot.Add(qr);
                }
            for (int i = 0; i < own.Length; i++) own[i].enabled = was[i];
            Slots.Add(s);
        }
        // 候选点合法：地图里、不在禁建区、不在出生屏障外（出生区里的东西留在出生区里）、站得下
        static bool Legal(Vector3 q, Vector3 home, float clear)
        {
            if (Arena.I != null && !Arena.I.IsBuildLegal(q) && Arena.I.IsBuildLegal(home)) return false;
            bool homeSpawn = Mathf.Abs(home.x) > 55.5f, qSpawn = Mathf.Abs(q.x) > 55.5f;
            if (homeSpawn != qSpawn) return false;
            if (Arena.SiteAt(home) < 0 && Arena.SiteAt(q) >= 0 && clear >= .7f) return false;   // 大件不挪进包点
            foreach (var c in Physics.OverlapCapsule(q + Vector3.up * (clear + .1f), q + Vector3.up * 1.6f, clear, ~0, QueryTriggerInteraction.Ignore))
                if (c.GetComponentInParent<Fighter>() == null) return false;
            return true;
        }
        static bool WallAt(Vector3 p, out Vector3 normal, out float dist)
        {
            normal = Vector3.forward; dist = 99f; bool any = false;
            foreach (var d in Dirs)
                if (Physics.Raycast(p + Vector3.up * 1f, d, out RaycastHit h, 1.6f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.normal.y) < .3f && h.collider.GetComponentInParent<Fighter>() == null && h.distance < dist)
                { dist = h.distance; normal = h.normal; normal.y = 0; normal.Normalize(); any = true; }
            return any;
        }
        static Vector3 WallPoint(Vector3 p, Vector3 n)
        {
            if (Physics.Raycast(p + Vector3.up, -n, out RaycastHit h, 2f, ~0, QueryTriggerInteraction.Ignore)) { var q = h.point; q.y = p.y; return q; }
            return p - n * .8f;
        }

        public static System.Random Rng = new System.Random();
        // 先按原组间距随机放置。为未排到的道具保留原位，空间紧张时选择剩余净空最大的合法候选。
        const float ProtectedGap=.95f;
        public static int Shuffle()
        {
            if (Slots.Count == 0) return 0;
            int moved = 0; var placed = new List<Vector3>();
            var order = new List<Slot>(Slots); for (int i = order.Count - 1; i > 0; i--) { int j = Rng.Next(i + 1); var tmp = order[i]; order[i] = order[j]; order[j] = tmp; }
            for(int slotIndex=0;slotIndex<order.Count;slotIndex++)
            {
                var s=order[slotIndex];
                if (s.t == null) continue;
                var idx = new List<int>(); for (int i = 0; i < s.cand.Count; i++) idx.Add(i);
                for (int i = idx.Count - 1; i > 0; i--) { int j = Rng.Next(i + 1); int tmp = idx[i]; idx[i] = idx[j]; idx[j] = tmp; }
                int pick=0;
                float best=-1;
                foreach(int i in idx)
                {
                    var candidate=s.cand[i];
                    float clearance=float.PositiveInfinity;
                    foreach(var q in placed)clearance=Mathf.Min(clearance,Links.Flat(q,candidate));
                    bool reserved=false;
                    for(int k=slotIndex+1;k<order.Count;k++)
                    {
                        var pending=order[k];
                        if(pending.t && Links.Flat(pending.home,candidate)<ProtectedGap){reserved=true;break;}
                    }
                    if(reserved)continue;
                    if(clearance>=s.gap){pick=i;break;}
                    if(clearance>best){best=clearance;pick=i;}
                }
                if (Links.Flat(s.t.position, s.cand[pick]) > .3f) moved++;
                s.t.SetPositionAndRotation(s.cand[pick], s.rot[pick]); placed.Add(s.cand[pick]);
            }
            Physics.SyncTransforms(); Shuffles++;
            Log("shuffle moved=" + moved + "/" + Slots.Count);
            return moved;
        }
        public static void Restore() { foreach (var s in Slots) if (s.t != null) s.t.SetPositionAndRotation(s.home, s.homeRot); Physics.SyncTransforms(); }

        // ---------------------------------------------------------------- ① 监控道具：刷点
        public static readonly List<Vector3> CamSpots = new List<Vector3>();
        // 中路（离两边出生点差不多远）地面上的空地，分北 / 中 / 南三条带
        static void BuildCamSpots()
        {
            for (float x = -22; x <= 22.01f; x += 4f)
                for (float z = -44; z <= 44.01f; z += 4f)
                {
                    if (!NavMesh.SamplePosition(new Vector3(x, 0, z), out NavMeshHit nh, 1f, NavMesh.AllAreas)) continue;
                    Vector3 q = nh.position; if (q.y > .4f || Arena.SiteAt(q) >= 0) continue;
                    if (!Legal(q, q, .5f)) continue;
                    bool nearInt = false; foreach (var it in Interactable.All) if (it != null && Links.Flat(it.transform.position, q) < 2.5f) nearInt = true;
                    if (!nearInt) CamSpots.Add(q);
                }
        }
        public static List<Vector3> PickCamSpots(int n, System.Random r)
        {
            var res = new List<Vector3>(); if (CamSpots.Count == 0) return res;
            float[][] bands = { new[] { 14f, 99f }, new[] { -14f, 14f }, new[] { -99f, -14f } };
            for (int b = 0; b < bands.Length && res.Count < n; b++)
            {
                var pool = CamSpots.FindAll(q => q.z >= bands[b][0] && q.z < bands[b][1]);
                for (int tries = 0; tries < 20 && pool.Count > 0; tries++)
                {
                    var q = pool[r.Next(pool.Count)]; bool ok = true; foreach (var e in res) if (Links.Flat(e, q) < 14f) ok = false;
                    if (ok) { res.Add(q); break; }
                }
            }
            while (res.Count < n) res.Add(CamSpots[r.Next(CamSpots.Count)]);
            return res;
        }

        // ---------------------------------------------------------------- 回合重置（Arena.ResetRound 末尾调）
        public static void RoundReset()
        {
            ClearCams();
            if (!On || Match.I == null) return;
            if (ShuffleOn && Auto && Match.Mode != GameMode.Range) Shuffle();
            if (CamsOn && Auto) foreach (var q in PickCamSpots(CamPickups, Rng)) CamPickup.Spawn(q);
        }
        public static void ClearCams()
        {
            foreach (var c in PlacedCams) if (c != null) { if (Arena.I != null) Arena.I.cams.Remove(c); Object.Destroy(c.gameObject); }
            PlacedCams.Clear(); Carrying.Clear(); stillSince.Clear();
            foreach (var p in CamPickup.Live.ToArray()) if (p != null) Object.Destroy(p.gameObject);
            CamPickup.Live.Clear();
        }

        public static bool Has(Fighter f) { return f != null && Carrying.ContainsKey(f); }
        public static void Give(Fighter f) { if (f != null && !Has(f)) { Carrying[f] = Time.time; Picked++; } }

        // ---------------------------------------------------------------- 放监控
        // 准星方向 PlaceReach 内碰到墙 → 挂墙上，朝墙外；否则立在面前 1 m 的地上，朝玩家看的方向
        public static bool PlanPlace(Fighter f, float yawOverride, out Vector3 pos, out float yaw, out bool onWall)
        {
            pos = Vector3.zero; yaw = 0; onWall = false;
            if (f == null) return false;
            float useYaw = float.IsNaN(yawOverride) ? f.yaw : yawOverride;
            Vector3 eye = f.Eye; Vector3 dir = float.IsNaN(yawOverride) ? f.AimDir : Quaternion.Euler(0, useYaw, 0) * Vector3.forward;
            foreach (var h in Physics.RaycastAll(eye, dir, PlaceReach, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.GetComponentInParent<Fighter>() != null) continue;
                if (Mathf.Abs(h.normal.y) > .35f) break;
                Vector3 n = h.normal; n.y = 0; n.Normalize();
                pos = h.point + n * .04f; pos.y = Mathf.Clamp(pos.y, Skills.GroundAt(h.point).y + 1.2f, Skills.GroundAt(h.point).y + 2.8f);
                yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg; onWall = true; return true;
            }
            Vector3 fwd = Quaternion.Euler(0, useYaw, 0) * Vector3.forward;
            Vector3 g = Skills.GroundAt(f.transform.position + fwd * 1f + Vector3.up * .5f);
            if (Physics.Linecast(f.Chest, g + Vector3.up * 1f, ~0, QueryTriggerInteraction.Ignore)) g = f.transform.position;
            pos = g + Vector3.up * 1.7f; yaw = useYaw; return true;
        }
        public static SecurityCam Place(Fighter f, float yawOverride = float.NaN)
        {
            if (!Has(f) || Arena.I == null) return null;
            if (!PlanPlace(f, yawOverride, out Vector3 pos, out float yaw, out bool onWall)) return null;
            Carrying.Remove(f);
            var go = new GameObject(Config.TeamName(f.team) + "监控（" + f.Hero.name + " 放）"); go.transform.position = pos;
            var c = go.AddComponent<SecurityCam>(); c.team = f.team; c.placed = true; c.placedBy = f; c.yawCenter = yaw; c.Build();
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (!onWall)
            {
                // 立在地上：糖果棒支架
                var stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder); stick.name = "支架";
                Object.Destroy(stick.GetComponent<Collider>());
                stick.transform.SetParent(go.transform, false); stick.transform.localPosition = new Vector3(0, -.85f, 0); stick.transform.localScale = new Vector3(.08f, .85f, .08f);
                var mat = new Material(Shader.Find("Standard")); mat.color = Config.TeamColor(f.team); stick.GetComponent<Renderer>().sharedMaterial = mat;
                var foot = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.Destroy(foot.GetComponent<Collider>());
                foot.transform.SetParent(go.transform, false); foot.transform.localPosition = new Vector3(0, -1.68f, 0); foot.transform.localScale = new Vector3(.5f, .03f, .5f); foot.GetComponent<Renderer>().sharedMaterial = mat;
            }
            TeamRing(go.transform, f.team);
            go.AddComponent<CamFan>().cam = c;
            Arena.I.cams.Add(c); PlacedCams.Add(c); Placed++;
            Sfx.Play("food_jelly_boing", pos, .8f, 1.3f, 1f, 18f);
            Fx.Burst(pos, Vector3.up, Config.TeamColor(f.team), 14, 2f, .06f, .5f, .2f);
            if (f.human) LastOwnPlace = Time.time;
            if (f.human) Match.I.Feed("监控放好了 · 扫到敌人全队都能看见 · 按 5 看画面", new Color(1f, .6f, .85f));
            Log("place " + f.Hero.name + " team" + f.team + (onWall ? " wall" : " ground") + " at " + pos.ToString("0"));
            return c;
        }
        // 镜头下面一圈队伍色小环：一眼看出是谁家的监控
        static void TeamRing(Transform root, int team)
        {
            var r = new GameObject("队伍色环").AddComponent<LineRenderer>(); r.transform.SetParent(root, false);
            r.useWorldSpace = false; r.loop = true; r.positionCount = 16; r.widthMultiplier = .05f;
            r.material = Fx.Pastel ? Fx.LineMat : Fx.Additive; r.startColor = r.endColor = Config.TeamColor(team);
            for (int i = 0; i < 16; i++) { float a = i / 16f * Mathf.PI * 2; r.SetPosition(i, new Vector3(Mathf.Cos(a) * .28f, -.32f, .5f + Mathf.Sin(a) * .28f)); }
        }
        public static void CamBroken(SecurityCam c, Fighter by) { Broken++; Log("broken team" + c.Team + " by " + (by != null ? by.Hero.name : "?")); }

        // ---------------------------------------------------------------- 每帧：阵亡掉落 / 真人按 6 / 电脑放置
        static readonly Dictionary<Fighter, float> stillSince = new Dictionary<Fighter, float>();
        public static void Tick()
        {
            var m = Match.I; if (m == null || !CamsOn) return;
            foreach (var kv in new List<KeyValuePair<Fighter, float>>(Carrying))
            {
                var f = kv.Key;
                if (f == null) { Carrying.Remove(f); continue; }
                if (!f.alive) { Carrying.Remove(f); CamPickup.Spawn(Skills.GroundAt(f.transform.position + Vector3.up)); Dropped++; Log("drop " + f.Hero.name); continue; }
                if (f.human && (!f.scripted || Tutorial.Active)) continue; // 训练营由玩家完成放置，脚本练习也不代放。
                if (m.phase != Phase.Live) continue;
                // 电脑：停下来架枪 1.5 s 或者带了 15 s 就放；守方朝自己看的方向，攻方（爆破）朝身后看着屁股
                if (f.velocity.magnitude > .6f) stillSince[f] = Time.time;
                float still = stillSince.TryGetValue(f, out float t0) ? Time.time - t0 : 0;
                if (still > 1.5f || Time.time - kv.Value > 15f)
                {
                    bool att = Match.Mode == GameMode.Bomb && f.team == m.AttackingTeam;
                    Place(f, att ? f.yaw + 180f : f.yaw);
                }
            }
            var p = m.player;
            if (p != null && p.alive && Has(p) && !p.scripted && (m.phase == Phase.Live || m.phase == Phase.Prep) && (m.ui == null || !m.ui.Blocking) && !CamView.Active && Input.GetKeyDown(KeyCode.Alpha6))
                Place(p);
        }
        public static bool BotWantsCam(Fighter f, Vector3 pos, out Vector3 at)
        {
            at = Vector3.zero;
            if (!CamsOn || f == null || Has(f) || Match.I == null || Match.I.BombCarrier == f || Match.I.phase != Phase.Live) return false;
            float best = BotCamDetour; bool any = false;
            foreach (var cp in CamPickup.Live) if (cp != null) { float d = Links.Flat(cp.transform.position, pos); if (d < best && Mathf.Abs(cp.transform.position.y - pos.y) < 2f) { best = d; at = cp.transform.position; any = true; } }
            return any;
        }
    }

    // ================================================================ 地上的监控道具（糖果眼睛 + 底座，转圈上下浮）
    public class CamPickup : MonoBehaviour
    {
        public static readonly List<CamPickup> Live = new List<CamPickup>();
        float born;
        public static CamPickup Spawn(Vector3 at)
        {
            var go = new GameObject("监控道具"); go.transform.position = at + Vector3.up * .05f;
            var p = go.AddComponent<CamPickup>(); p.born = Time.time;
            var holder = new GameObject("模型").transform; holder.SetParent(go.transform, false); holder.localPosition = Vector3.up * .55f;
            Material M(Color c) => V31.Solid(c, .75f);
            GameObject Part(PrimitiveType t, Vector3 lp, Vector3 s, Material m) { var o = GameObject.CreatePrimitive(t); Destroy(o.GetComponent<Collider>()); o.transform.SetParent(holder, false); o.transform.localPosition = lp; o.transform.localScale = s; o.GetComponent<Renderer>().sharedMaterial = m; return o; }
            Part(PrimitiveType.Sphere, Vector3.zero, Vector3.one * .42f, M(new Color(1f, .97f, .94f)));                       // 糖球眼
            Part(PrimitiveType.Sphere, new Vector3(0, 0, .17f), new Vector3(.22f, .22f, .1f), M(new Color(1f, .25f, .4f)));   // 虹膜
            Part(PrimitiveType.Sphere, new Vector3(0, 0, .215f), new Vector3(.1f, .1f, .04f), M(new Color(.12f, .05f, .12f))); // 瞳孔
            Part(PrimitiveType.Cylinder, new Vector3(0, -.33f, 0), new Vector3(.32f, .05f, .32f), M(new Color(1f, .55f, .75f))); // 底座
            var sp = holder.gameObject.AddComponent<Spin>(); sp.speed = new Vector3(0, 110, 0); sp.bob = .1f;
            var l = new GameObject("光").AddComponent<Light>(); l.transform.SetParent(go.transform, false); l.transform.localPosition = Vector3.up * 1f; l.color = new Color(1f, .5f, .75f); l.range = 3f; l.intensity = 1.6f;
            Live.Add(p); V30.Spawned++;
            return p;
        }
        void OnDestroy() { Live.Remove(this); }
        void Update()
        {
            var m = Match.I; if (m == null || Time.time - born < .6f) return;
            foreach (var f in m.fighters)
            {
                if (!f.alive || V30.Has(f) || Vector3.Distance(f.transform.position, transform.position) > V30.PickRange) continue;
                V30.Give(f);
                Sfx.Play("food_boing", transform.position, .7f, 1.4f, 1f, 15f);
                if (f.human) Match.I.Feed("捡到监控 · 按 6 放在准星对着的墙上（没墙就立在面前）", new Color(1f, .6f, .85f));
                if (m.autoplay) Debug.Log("NEON_V30 r" + m.round + " pick " + f.Hero.name);
                Destroy(gameObject); return;
            }
        }
    }

    // ================================================================ 每帧驱动 + HUD（带着监控的提示 / 放置预览 / 地上监控道具的字）
    public class V30Ticker : MonoBehaviour
    {
        public static V30Ticker I;
        public static void Ensure() { if (I == null) I = new GameObject("V30 监控道具 / 随机位置").AddComponent<V30Ticker>(); }
        GameObject ghost; GUIStyle st;
        void Update()
        {
            V30.Tick();
            var m = Match.I; var p = m != null ? m.player : null;
            bool show = p != null && p.alive && V30.Has(p) && !p.scripted && (m.phase == Phase.Live || m.phase == Phase.Prep);
            if (show && V30.PlanPlace(p, float.NaN, out Vector3 pos, out _, out _))
            {
                if (ghost == null)
                {
                    ghost = GameObject.CreatePrimitive(PrimitiveType.Sphere); ghost.name = "监控放置预览"; Destroy(ghost.GetComponent<Collider>());
                    ghost.transform.localScale = Vector3.one * .36f;
                    var mat = new Material(Shader.Find("Sprites/Default")); mat.color = new Color(1f, .45f, .75f, .45f); ghost.GetComponent<Renderer>().sharedMaterial = mat;
                }
                ghost.SetActive(true); ghost.transform.position = pos;
            }
            else if (ghost != null) ghost.SetActive(false);
        }
        void OnGUI()
        {
            var m = Match.I; if (m == null || !V30.CamsOn || m.ui == null || m.ui.Blocking) return;
            var cam = Camera.main; var p = m.player; if (cam == null || p == null) return;
            if (st == null) { st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 15, fontStyle = FontStyle.Bold }; var font = Resources.Load<Font>("NotoSansSC"); if (font != null) st.font = font; }
            foreach (var cp in CamPickup.Live)
            {
                if (cp == null) continue; float d = Vector3.Distance(cp.transform.position, p.transform.position); if (d > 30f) continue;
                Vector3 s = cam.WorldToScreenPoint(cp.transform.position + Vector3.up * 1.1f); if (s.z < 0) continue;
                var r = new Rect(s.x - 80, Screen.height - s.y - 14, 160, 28);
                if (Candy.On) Candy.Outline(r, "监控道具", st, new Color(1f, .7f, .88f), 1.3f); else GUI.Label(r, "监控道具", st);
            }
            if (!Candy.On && p.alive && V30.Has(p))
            {
                var r = new Rect(Screen.width / 2f - 150, Screen.height - 150, 300, 34);
                GUI.Label(r, "监控 ×1 · 按 6 放置", st);
            }
        }
    }
}
