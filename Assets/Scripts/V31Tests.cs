using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NeonSiege
{
    // ================================================================ V31–V34 自动化测试（M142–M145）+ 截图 215–226（-neonShots -neonSceneShots）
    public static class V31Tests
    {
        static void Place(Fighter f, Vector3 p, float yaw)
        {
            f.StopMantle(); f.botMove = Vector3.zero; f.botSprint = false; f.botTrigger = false;
            f.cc.enabled = false; f.transform.position = p; f.cc.enabled = true;
            f.yaw = yaw; f.pitch = 0; f.transform.rotation = Quaternion.Euler(0, yaw, 0); f.velocity = Vector3.zero;
        }
        static bool PathOk(Vector3 a, Vector3 b, out float len)
        {
            len = 0;
            if (!NavMesh.SamplePosition(a, out NavMeshHit ha, 1.5f, NavMesh.AllAreas) || !NavMesh.SamplePosition(b, out NavMeshHit hb, 1.5f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath(); if (!NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            for (int i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return true;
        }

        public static IEnumerator Run(System.Action<string, string, bool, string> Check)
        {
            var m = Match.I; var p = m.player;
            if (!ToonAssets.Available || p == null) { foreach (var id in new[] { "M142", "M143", "M144", "M145" }) Check(id, "V31–V34（需要美食模式）", false, "不是美食模式"); yield break; }
            m.phase = Phase.Live; m.roundClock = Config.RoundTime;

            // ---------------- M142：音乐 / 音效 / 黄昏氛围 / 灯串 / 街具
            {
                int clips = 0; foreach (var k in new[] { "menu", "prep", "calm", "combat", "planted", "win", "lose", "roundstart" }) if (Resources.Load<AudioClip>("Music/v31_" + k) != null) clips++;
                int sfx = 0; foreach (var k in new[] { "cake_plant", "candle_tick", "defuse_blow", "defused", "last_ten", "bridge_break", "debris", "tutorial_ok" }) if (Resources.Load<AudioClip>("Audio/food_" + k + "_000") != null) sfx++;
                var sun = RenderSettings.sun; bool warm = sun != null && sun.color.r > sun.color.b + .3f && sun.transform.eulerAngles.x < 35f;
                bool fogDusk = RenderSettings.fogColor.r > RenderSettings.fogColor.b;
                bool ok = clips == 8 && V31Music.Active && sfx == 8 && warm && fogDusk && V31.Strings >= 15 && V31.Bulbs >= 150 && V31.Lights <= 22 && V31.Stalls >= 4 && V31.Zones >= 20;
                Check("M142", "音乐音效 + 黄昏夜市（V31）：8 段 CC0 音乐全在且分段音乐接管；8 组爆破 / 桥 / 教学音效；黄昏低角度暖色太阳 + 暖色雾；灯串 ≥ 15 串、灯泡 ≥ 150、实时灯 ≤ 22；小吃车 ≥ 4；地面分区 ≥ 20 块",
                    ok, "音乐 " + clips + "/8 接管=" + V31Music.Active + "，音效 " + sfx + "/8，暖阳=" + warm + " 暖雾=" + fogDusk + "，灯串 " + V31.Strings + " 灯泡 " + V31.Bulbs + " 实时灯 " + V31.Lights + "，小吃车 " + V31.Stalls + "，地面 " + V31.Zones);
            }

            // ---------------- M143：室内楼 + 可炸桥
            {
                int rooms2 = 0, reach = 0; var miss = new List<string>();
                Vector3 street = new Vector3(-30, 0, 0);
                foreach (var r in Arena.Rooms)
                {
                    if (r.floor == 1) rooms2++;
                    // 房间里找一个能站的点（中心附近 4 m 内）
                    Vector3 c = new Vector3(r.r.center.x, r.floor == 0 ? 0 : Arena.FloorTop, r.r.center.y); bool got = false;
                    for (int k = 0; k < 9 && !got; k++)
                    {
                        Vector3 q = c + new Vector3((k % 3 - 1) * 3.5f, 0, (k / 3 - 1) * 3.5f);
                        if (NavMesh.SamplePosition(q, out NavMeshHit h, 1.2f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - c.y) < .6f && PathOk(street, h.position, out _)) got = true;
                    }
                    if (got) reach++; else miss.Add(r.name);
                }
                // 威化饼桥：两栋楼二楼之间走桥 vs 炸断后
                foreach (var b in Arena.Bridges) b.ResetRound(); yield return null; yield return null;   // 前面的测试可能在桥下扔过手雷
                BridgeSegment s0 = null; foreach (var b in Arena.Bridges) if (b != null && b.bridgeName == "威化饼桥" && b.index == 1) s0 = b;
                Vector3 a2 = new Vector3(-40, Arena.FloorTop, 14f), b2 = new Vector3(-40, Arena.FloorTop, -14f);
                bool before = PathOk(a2, b2, out float lenBefore);
                bool bullet = false, one = false, two = false, after = false, reset = false; float lenAfter = 0;
                if (s0 != null)
                {
                    for (int i = 0; i < 20; i++) s0.TakeDamage(40, null, false);
                    bullet = !s0.Broken;
                    s0.TakeDamage(Grenade.MaxDamage, null, true); one = !s0.Broken;
                    s0.TakeDamage(Grenade.MaxDamage, null, true); two = s0.Broken;
                    yield return null; yield return null;
                    after = !PathOk(a2, b2, out lenAfter) || lenAfter > lenBefore + 4f;
                    foreach (var b in Arena.Bridges) b.ResetRound(); yield return null;
                    reset = !s0.Broken;
                }
                bool doorsOk = Arena.DoorPoints.Count >= 10;
                bool ok = Arena.InteriorRects.Count == 3 && rooms2 == 3 && reach == Arena.Rooms.Count && Arena.Bridges.Count == 8 && before && bullet && one && two && after && reset && doorsOk;
                Check("M143", "室内 + 可炸桥（V32）：3 栋楼 × 2 层，每层都能从街上走到；8 段桥（3 + 2 + 3）；子弹打不断，1 颗手雷不断、2 颗断；断了电脑改路；回合开始复原",
                    ok, "楼 " + Arena.InteriorRects.Count + "，房间能走到 " + reach + "/" + Arena.Rooms.Count + (miss.Count > 0 ? "（" + string.Join(" ", miss) + "）" : "") + "，桥段 " + Arena.Bridges.Count + "，门 " + Arena.DoorPoints.Count +
                    "，桥上走=" + before + "（" + lenBefore.ToString("0") + " m）子弹不断=" + bullet + " 1 颗不断=" + one + " 2 颗断=" + two + " 断后改路=" + after + "（" + lenAfter.ToString("0") + " m）复原=" + reset);
            }

            yield return BridgeExit(Check);
            // ---------------- M144：楼面装饰
            {
                bool ok = V33.Placed >= 60;
                Check("M144", "楼面装饰（V33）：朝街的楼墙都挂上遮阳棚 / 店招 / 阳台 / 空调 / 灯笼（≥ 60 件，没有碰撞体）", ok, "放了 " + V33.Placed + " 件，跳过 " + V33.Skipped + " 处（墙前有东西）");
            }

        }

        // 来自回归日志的落点。真实碎块会把角色垫高到地面寻路网格上方约 1.2 m。
        public static IEnumerator BridgeExit(System.Action<string,string,bool,string> check)
        {
            var m = Match.I;
            Fighter actor = m.fighters.Find(f => !f.human && f.GetComponent<Bot>() != null);
            if (actor == null || !Arena.I.routes.TryGetValue("饼干桥B", out var route))
            {
                check("M152","断桥碎块上的移动恢复",false,"缺少角色或路线");
                yield break;
            }
            Vector3 start = new Vector3(-33.3f,1.22f,-20.4f);
            int deck = System.Array.FindIndex(route, point => point.y > 3 && Vector3.Distance(point,new Vector3(-34,Arena.FloorTop,-20)) < .4f);
            var mover = actor.GetComponent<Bot>();
            bool wasEnabled = mover.enabled;
            var previousPosition = actor.transform.position;
            float previousYaw = actor.yaw;
            var random = Random.state;
            Random.InitState(35152);
            foreach (var b in Arena.Bridges) if (b.bridgeName == "饼干桥") b.Break(null);
            yield return null; yield return null;
            Physics.SyncTransforms();
            int next = deck < 0 ? -1 : Bot.AfterBridgeFall(route,deck,start);
            int floor = deck < 0 ? -1 : System.Array.FindIndex(route,deck, point => point.y < 1f);
            bool resumed = floor >= 0 && next == floor;
            actor.Respawn(start, 180);
            yield return new WaitForFixedUpdate();
            var landing = actor.transform.position;
            float gap = NavMesh.SamplePosition(landing, out NavMeshHit sample, 2f, NavMesh.AllAreas)
                ? landing.y - sample.position.y : -1f;
            // 独立验证移动层。即使路点选择失败，也要知道能否从碎块上走开。
            mover.forceGoal = floor >= 0 ? route[floor] : start;
            mover.enabled = true;
            float t = Time.time;
            while (Time.time-t < 5 && Vector3.Distance(actor.transform.position, mover.forceGoal.Value) > 2.25f)
                yield return null;
            var end = actor.transform.position;
            bool moved = Vector3.Distance(end,mover.forceGoal.Value) <= 2.25f;
            mover.forceGoal = null; mover.enabled = wasEnabled;
            actor.Respawn(previousPosition,previousYaw);
            foreach (var b in Arena.Bridges) if (b.bridgeName == "饼干桥") b.ResetRound();
            Random.state = random;
            yield return null; yield return null;
            check("M152","断桥落到碎块后跳过悬空路点，5 秒内走到坡下",
                resumed && gap >= 1f && moved && Bot.AfterBridgeFall(route,deck,start) == deck,
                $"落点 {landing:F2}，首点落差 {gap:F2} m，路点 {deck} → {next}（地面 {floor}），抵达 {end:F2}，用时 {Time.time-t:F1} s");
        }

        public static IEnumerator RunTutorial(System.Action<string, string, bool, string> Check)
        {
            var m = Match.I; var p = m.player;
            if (!ToonAssets.Available || p == null) { Check("M145", "新手训练营（需要美食模式）", false, "不是美食模式"); yield break; }
            // ---------------- M145：新手训练营 —— 11 关逐一满足过关条件（脚本模拟输入），能跳过，完成记毕业
            {
                int previous = PlayerPrefs.GetInt("ns_tut_done", -1);
                PlayerPrefs.DeleteKey("ns_tut_done");
                Tutorial.Begin(); var R = Tutorial.Runner; yield return null;
                var passed = new List<int>(); p.scripted = true;
                IEnumerator WaitPass(int st, float secs) { float t0 = Time.time; while (R.stage == st && Time.time - t0 < secs) yield return null; if (R.stage > st) passed.Add(st); }
                // 1 走糖果
                foreach (var d in new[] { new Vector3(-2.5f, 0, -3.5f), new Vector3(.5f, 0, 3.5f), new Vector3(3f, 0, -2f) }) { Place(p, Tutorial.S(0) + d + Vector3.up * .05f, 90); yield return null; yield return null; }
                yield return WaitPass(0, 1f);
                Place(p, Tutorial.S(1) + new Vector3(4.2f, .05f, 0), 90); yield return WaitPass(1, 1f);
                foreach (var t in Object.FindObjectsOfType<TutTarget>()) t.Hit(true); yield return WaitPass(2, 1f);
                foreach (var b in Object.FindObjectsOfType<BridgeSegment>()) if (b.bridgeName == "训练用饼干桥") b.Break(null); yield return WaitPass(3, 1f);
                p.stats.skillUses++; p.Food.ult = 0f; yield return WaitPass(4, 1f);
                p.Food.Pick("Flour"); p.Food.Pick("Egg"); yield return WaitPass(5, 1.5f);
                Place(p, Tutorial.S(6) + new Vector3(3f, 3.05f, 0), 90); yield return WaitPass(6, 1f);
                if(Candy.On && R.stage==7)
                {
                    Role previousRole=p.role;
                    if(previousRole!=Role.Falcon)p.ChangeRole(Role.Falcon);
                    for(float t=0;t<1.5f&&!p.grounded;t+=Time.deltaTime)yield return null;
                    bool began=R.StartBouncePractice();
                    yield return new WaitForSeconds(.24f);
                    bool cast=began&&Skills.Cast(p,Tutorial.S(6));
                    for(float t=0;t<2f&&!R.ColaComplete;t+=Time.deltaTime)yield return null;
                    bool linked=R.ColaComplete&&JumpPad.LastLaunched==p&&JumpPad.LastWasCola;
                    yield return new WaitForSeconds(1.65f);
                    bool returned=R.stage==7&&p.grounded&&V30.Has(p);
                    Check("M165","训练营可选第二块弹床，实跳后继续第八关",began&&cast&&linked&&returned,$"就位 {began}，技能 {cast}，可乐弹射 {linked}，落地并保留道具 {returned}，位置 {p.transform.position}，末次触发 {JumpPad.LastLaunchPos}");
                    if(previousRole!=Role.Falcon)p.ChangeRole(previousRole);
                    Place(p,Tutorial.S(7)+new Vector3(-2f,.05f,0),90);
                    yield return new WaitForSeconds(.15f);
                }
                { SecurityCam cam = V30.Has(p) ? V30.Place(p) : null; Fighter foe = null; foreach (var f in m.fighters) if (f.team != p.team && f.alive && Vector3.Distance(f.transform.position, Tutorial.S(7)) < 12f) foe = f; if (foe != null && cam != null) V25.CamSpotted(foe, cam); yield return WaitPass(7, 1f); }
                // 训练营与正式商店共用购买入口。仅打开面板、未购买时不能过关。
                var offer = p.W == Config.Arsenal[2] ? Config.Arsenal[1] : Config.Arsenal[2];
                int budget = p.credits, price = Config.Price(p.Hero,offer);
                bool locked = !p.Buy(offer);
                m.ui.ForceOverlay("Buy"); yield return null;
                m.ui.ForceOverlay(""); yield return null;
                bool stayed = R.stage == 8 && p.credits == budget;
                m.ui.ForceOverlay("Buy"); yield return null;
                bool purchased = p.Buy(offer) && p.W == offer && p.credits == budget-price;
                yield return null; m.ui.ForceOverlay(""); yield return WaitPass(8, 1f);
                Check("M151","训练营商店按实际价格扣款、装备切换和关卡推进",
                    locked && stayed && purchased && R.stage == 9, $"关闭时锁定={locked}，空看未过关={stayed}，购买={purchased}，余额 {budget} → {p.credits}");
                Place(p, Tutorial.S(9) + Vector3.up * .05f, 90); p.scriptUse = true; yield return new WaitForSeconds(3.4f); yield return new WaitForSeconds(4.4f); p.scriptUse = false; yield return WaitPass(9, 1f);
                int skipped0 = TutorialRunner.Skipped; R.Skip(); yield return null; bool skipOk = R.finished && TutorialRunner.Skipped == skipped0 + 1;
                bool done = Tutorial.Done;
                if (previous >= 0) PlayerPrefs.SetInt("ns_tut_done", previous); else PlayerPrefs.DeleteKey("ns_tut_done");
                PlayerPrefs.Save();
                Check("M149", "训练营主题摊位", BerryMarket.Stages == TutorialRunner.Stages.Length && Resources.Load<GameObject>(BerryMarket.Path + "Biscuit") != null, BerryMarket.Stages + " 关，饼干造型");
                p.scripted = false; R.enabled = false;
                bool ok = passed.Count == 10 && skipOk && done;
                Check("M145", "新手训练营（V34）：11 关（走路 / 跑酷 / 射击爆头 / 手雷炸桥 / 技能大招 / 食材变身 / 弹射板 / 监控 / 买枪 / 放蛋糕拆蛋糕 / 毕业赛）前 10 关按条件过关，最后 1 关用跳过；完成写毕业",
                    ok, "过关 " + passed.Count + "/10（" + string.Join(",", passed.ConvertAll(x => (x + 1).ToString())) + "），跳过=" + skipOk + "，毕业=" + done + "，各关用时 " + string.Join(" ", R.times.ConvertAll(x => x.ToString("0.0"))));
            }
        }

        // ---------------------------------------------------------------- 截图 215–226
        public static IEnumerator Shots(string dir, System.Func<string, IEnumerator> Grab)
        {
            var m = Match.I; var p = m.player; if (p == null) yield break;
            string F(string n) => System.IO.Path.Combine(dir, n + ".png");
            m.phase = Phase.Live; m.roundClock = Config.RoundTime; p.scripted = true;
            foreach (var f in m.fighters) if (!f.human) { var b = f.GetComponent<Bot>(); if (b != null) b.enabled = false; f.botMove = Vector3.zero; f.botTrigger = false; }
            var shotCam = new GameObject("V31 截图相机").AddComponent<Camera>(); shotCam.depth = 100; shotCam.nearClipPlane = .05f; shotCam.enabled = false;
            var off = new List<Camera>();
            IEnumerator Ext(Vector3 pos, Vector3 look, float fv, string name)
            {
                p.SetViewModelVisible(false);
                foreach (var c in Camera.allCameras) if (c != shotCam && c.enabled && c.targetTexture == null) { c.enabled = false; off.Add(c); }
                shotCam.enabled = true; shotCam.transform.position = pos; shotCam.transform.LookAt(look); shotCam.fieldOfView = fv;
                yield return new WaitForSeconds(.4f); yield return Grab(F(name));
            }
            void FP() { shotCam.enabled = false; foreach (var c in off) if (c != null) c.enabled = true; off.Clear(); p.enabled = true; p.AttachCamera(); p.SetViewModelVisible(true); }
            if(System.Environment.CommandLine.Contains("-neonToys"))
            {
                yield return Ext(new Vector3(-53.66f,2.82f,.12f),new Vector3(-39,6.87f,.14f),71,"234_toy_street");
                yield return Ext(new Vector3(-13.6f,2.89f,-3.81f),new Vector3(-11.8f,7.38f,10),68,"239_market_jam");
                yield return Ext(new Vector3(-24.26f,3.26f,5.8f),new Vector3(-21.9f,8.19f,-11f),63,"240_market_tea");
                yield return Ext(new Vector3(-27,2.28f,.55f),new Vector3(-41,7.24f,.05f),73,"235_toy_bakery");
            }
            yield return Ext(new Vector3(-47, 10.8f, -.35f), new Vector3(-24, 2.6f, 1.55f), 65, "215_dusk_mainstreet");
            yield return Ext(new Vector3(-34, 7.8f, -6.5f), new Vector3(-42, 3.5f, 8), 61, "216_wafer_bridge");
            yield return Ext(new Vector3(-30, 1.7f, 20), new Vector3(-50, 1.4f, 20), 72, "217_dessert_1f");
            yield return Ext(new Vector3(-27, Arena.FloorTop + 1.7f, 13), new Vector3(-50, Arena.FloorTop + 1.2f, 26), 72, "218_dessert_2f");
            yield return Ext(new Vector3(-44, 1.7f, -12.5f), new Vector3(-46, 1.4f, -27), 72, "219_hotpot_1f");
            yield return Ext(new Vector3(26, 7, 16), new Vector3(20, 3, 30), 62, "220_milktea_bridge");
            yield return Ext(new Vector3(48, 8.8f, -43), Arena.SiteB + Vector3.up*2.8f, 68, "221_siteB_roof");
            yield return Ext(new Vector3(-21, 6, 46), new Vector3(-10, 4, 30.5f), 62, "222_north_facades");
            yield return Ext(new Vector3(-50.4f, 1.93f, 2.5f), new Vector3(-48, 1.52f, 5.6f), 55, "223_food_cart");
            // 训练营
            Tutorial.Begin(); yield return new WaitForSeconds(.5f);
            yield return Ext(Tutorial.O + new Vector3(.65f, 3.3f, -3.8f), Tutorial.O + new Vector3(7.5f, 1.55f, 1), 75, "224_tutorial_overview");
            FP();
            Place(p, Tutorial.S(2) + new Vector3(-3, .05f, 0), 90); yield return new WaitForSeconds(.6f); yield return Grab(F("225_tutorial_range"));
            Tutorial.Runner.enabled = false;
            m.ui.preview = 1; yield return new WaitForSeconds(.3f); yield return Grab(F("226_menu_tutorial")); m.ui.preview = 0;
            p.scripted = false;
        }
    }
}
