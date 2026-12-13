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

            // ---------------- M144：楼面装饰
            {
                bool ok = V33.Placed >= 60;
                Check("M144", "楼面装饰（V33）：朝街的楼墙都挂上遮阳棚 / 店招 / 阳台 / 空调 / 灯笼（≥ 60 件，没有碰撞体）", ok, "放了 " + V33.Placed + " 件，跳过 " + V33.Skipped + " 处（墙前有东西）");
            }

        }

        public static IEnumerator RunTutorial(System.Action<string, string, bool, string> Check)
        {
            var m = Match.I; var p = m.player;
            if (!ToonAssets.Available || p == null) { Check("M145", "新手训练营（需要美食模式）", false, "不是美食模式"); yield break; }
            // ---------------- M145：新手训练营 —— 11 关逐一满足过关条件（脚本模拟输入），能跳过，完成记毕业
            {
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
                { SecurityCam cam = V30.Has(p) ? V30.Place(p) : null; Fighter foe = null; foreach (var f in m.fighters) if (f.team != p.team && f.alive && Vector3.Distance(f.transform.position, Tutorial.S(7)) < 12f) foe = f; if (foe != null && cam != null) V25.CamSpotted(foe, cam); yield return WaitPass(7, 1f); }
                m.ui.ForceOverlay("Buy"); yield return null; p.Equip(Config.Arsenal[2]); yield return null; m.ui.ForceOverlay(""); yield return WaitPass(8, 1f);
                Place(p, Tutorial.S(9) + Vector3.up * .05f, 90); p.scriptUse = true; yield return new WaitForSeconds(3.4f); yield return new WaitForSeconds(4.4f); p.scriptUse = false; yield return WaitPass(9, 1f);
                int skipped0 = TutorialRunner.Skipped; R.Skip(); yield return null; bool skipOk = R.finished && TutorialRunner.Skipped == skipped0 + 1;
                bool done = Tutorial.Done;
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
            yield return Ext(new Vector3(-62, 9, 0), new Vector3(-20, 3, 0), 62, "215_dusk_mainstreet");
            yield return Ext(new Vector3(-40, 7.5f, -16), new Vector3(-40, 4, 8), 60, "216_wafer_bridge");
            yield return Ext(new Vector3(-30, 1.7f, 20), new Vector3(-50, 1.4f, 20), 72, "217_dessert_1f");
            yield return Ext(new Vector3(-27, Arena.FloorTop + 1.7f, 13), new Vector3(-50, Arena.FloorTop + 1.2f, 26), 72, "218_dessert_2f");
            yield return Ext(new Vector3(-44, 1.7f, -12.5f), new Vector3(-46, 1.4f, -27), 72, "219_hotpot_1f");
            yield return Ext(new Vector3(26, 7, 16), new Vector3(20, 3, 30), 62, "220_milktea_bridge");
            yield return Ext(new Vector3(37, 7, -20), Arena.SiteB + Vector3.up, 62, "221_siteB_roof");
            yield return Ext(new Vector3(-21, 6, 46), new Vector3(-10, 4, 30.5f), 62, "222_north_facades");
            yield return Ext(new Vector3(-50, 2, 3), new Vector3(-48, 1, 6), 55, "223_food_cart");
            // 训练营
            Tutorial.Begin(); yield return new WaitForSeconds(.5f);
            yield return Ext(Tutorial.O + new Vector3(-1, 4.5f, -4), Tutorial.O + new Vector3(30, 0, 0), 70, "224_tutorial_overview");
            FP();
            Place(p, Tutorial.S(2) + new Vector3(-3, .05f, 0), 90); yield return new WaitForSeconds(.6f); yield return Grab(F("225_tutorial_range"));
            Tutorial.Runner.enabled = false;
            m.ui.ForceOverlay("Menu"); yield return new WaitForSeconds(.3f); yield return Grab(F("226_menu_tutorial")); m.ui.ForceOverlay("");
            p.scripted = false;
        }
    }
}
