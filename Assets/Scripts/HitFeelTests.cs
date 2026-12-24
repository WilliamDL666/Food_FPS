using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSiege
{
    // ================================================================ V43 打击感自动化测试（M233–M239）。单跑：-neonTests -neonFeelOnly；截图：-neonShots -neonFeelShots
    public static class HitFeelTests
    {
        static void Hush(Fighter f) { var b = f.GetComponent<Bot>(); if (b != null) b.enabled = false; f.botMove = Vector3.zero; f.botSprint = f.botCrouch = f.botAim = f.botTrigger = f.botUse = false; }
        static Fighter Foe(Fighter p) { foreach (var f in Match.I.fighters) if (f.team != p.team && !f.human) return f; return null; }
        static WeaponSpec Gun(string id) { foreach (var w in Config.Arsenal) if (w.id == id) return w; return Config.Pistol; }
        static void Log(Fighter victim, Fighter by, WeaponSpec w, float dist) { victim.damageLog.Add(new HitRecord { attacker = by.Hero.name, weapon = w.id, kind = DamageKind.Gun, gun = w, source = by, part = HitPart.Chest, hasPart = true, distance = dist, time = Time.time }); }
        // 四周 5 m 都空的一块地
        static Vector3 Open(Vector3 near)
        {
            for (float r = 0; r < 40; r += 2) for (int a = 0; a < 12; a++)
            {
                Vector3 q = near + Quaternion.Euler(0, a * 30, 0) * Vector3.forward * r;
                if (!UnityEngine.AI.NavMesh.SamplePosition(q, out var h, 1f, UnityEngine.AI.NavMesh.AllAreas) || h.position.y > .5f) continue;
                bool ok = true; for (int k = 0; k < 8 && ok; k++) if (Physics.SphereCast(h.position + Vector3.up, .4f, Quaternion.Euler(0, k * 45, 0) * Vector3.forward, out _, 5.2f, ~0, QueryTriggerInteraction.Ignore)) ok = false;
                if (ok) return h.position + Vector3.up * .05f;
            }
            return near;
        }

        public static IEnumerator Run(Action<string, string, bool, string> check, Action<Fighter, Vector3, float> place)
        {
            var m = Match.I; var p = m.player; var foe = p != null ? Foe(p) : null;
            if (!HitFeel.On || foe == null) { check("M233", "V43 打击感（需要美食模式）", false, "条件不足"); yield break; }
            m.phase = Phase.Live; m.roundClock = Config.RoundTime; bool scripted = p.scripted, calm = GameSettings.LowMotion; int power = GameSettings.HitPower;
            p.scripted = true; GameSettings.LowMotion = false; GameSettings.HitPower = 1; foreach (var f in m.fighters) if (!f.human) Hush(f);
            foreach (var f in m.fighters) if (f != p && f != foe) f.Respawn(m.arena.SpawnPoint(f.team == m.AttackingTeam, f.slot), 0);
            Vector3 spot = Open(new Vector3(-30, 0, 0));

            // M233 资源
            {
                var mat = Resources.Load<Material>(ToyStreet.Path + "HitBitMat"); var groups = new HashSet<string>(); int snd = 0;
                foreach (var w in Config.Arsenal) groups.Add(HitFeel.Of(w).hit);
                foreach (var g in groups) if (Sfx.Has(g)) snd++;
                bool extra = Sfx.Has("food_hit_crit") && Sfx.Has("food_hit_kill") && Sfx.Has("food_hit_pan") && Sfx.Has("food_fire_low") && Sfx.Has("food_fire_heavy") && Sfx.Has("food_toy_bounce");
                check("M233", "打击资源（V43）：13 个立体碎块、实例化材质、每把枪独立命中声", SugarBits.Ready && mat != null && mat.enableInstancing && snd == groups.Count && groups.Count >= 7 && extra, "模型=" + SugarBits.Ready + " 实例化=" + (mat != null && mat.enableInstancing) + " 命中声 " + snd + "/" + groups.Count + " 其余=" + extra);
            }
            // M234 顿帧分档
            {
                var smg = Gun("SMG-7"); var dmr = Gun("DMR-3");
                bool none = HitFeel.StopFor(HitFeel.Judge(smg, false, false, false)) == 0 && HitFeel.StopFor(HitFeel.Judge(smg, true, false, false)) == 0;
                float hv = HitFeel.StopFor(HitFeel.Judge(dmr, false, false, false)), hd = HitFeel.StopFor(HitFeel.Judge(dmr, true, false, false)), k = HitFeel.StopFor(HitFeel.Judge(dmr, false, false, true)), hk = HitFeel.StopFor(HitFeel.Judge(dmr, true, false, true));
                GameSettings.HitPower = 0; float light = HitFeel.StopFor(HitFeel.Beat.Kill); GameSettings.HitPower = 2; float strong = HitFeel.StopFor(HitFeel.Beat.Kill), top = HitFeel.StopFor(HitFeel.Beat.MeleeKill); GameSettings.HitPower = 1;
                GameSettings.LowMotion = true; float quiet = HitFeel.StopFor(HitFeel.Beat.Kill); GameSettings.LowMotion = false;
                check("M234", "顿帧分档（V43）：连发普通命中不顿；重枪命中 < 爆头 < 击杀 < 爆头击杀；三档力度递增、上限 0.13 s；低动态更短", none && hv > 0 && hv < hd && hd < k && k < hk && light < k && k < strong && top <= .131f && quiet < light,
                    $"重枪 {hv * 1000:0} / 爆头 {hd * 1000:0} / 击杀 {k * 1000:0} / 爆头击杀 {hk * 1000:0} ms；轻 {light * 1000:0} 重 {strong * 1000:0} 低动态 {quiet * 1000:0} ms");
            }
            // M235 方向受击
            {
                foe.Respawn(spot, 0); Hush(foe); place(p, spot + Vector3.back * 6f, 0); yield return new WaitForSeconds(.3f);
                float a1 = 0, a2 = 0, slide = 0; Vector3 pos = foe.transform.position; bool right = false, left = false;
                foe.ReceiveDamage(12, p, spot + Vector3.left * 6f, false); for (float t = 0; t < .16f; t += Time.deltaTime) { yield return null; if (foe.avatar.KnockAngle > a1) { a1 = foe.avatar.KnockAngle; right = foe.avatar.KnockDir.x > 0; } slide = Mathf.Max(slide, Vector3.Distance(foe.avatar.Body.position, foe.transform.position)); }
                yield return new WaitForSeconds(.9f); float rest = foe.avatar.KnockAngle;
                foe.ReceiveDamage(12, p, spot + Vector3.right * 6f, true); for (float t = 0; t < .16f; t += Time.deltaTime) { yield return null; if (foe.avatar.KnockAngle > a2) { a2 = foe.avatar.KnockAngle; left = foe.avatar.KnockDir.x < 0; } }
                bool still = Links.Flat(pos, foe.transform.position) < .02f;
                check("M235", "方向受击（V43）：左边挨打往右仰、右边挨打往左仰，爆头仰得更多，0.9 s 内站直；碰撞体不动", right && left && a1 > 5f && a1 < 24f && a2 > a1 && rest < 1f && slide < .4f && still, $"仰角 {a1:0.0}° / 爆头 {a2:0.0}°，回正后 {rest:0.0}°，外观偏移 {slide:0.00} m，碰撞体不动={still}");
                yield return new WaitForSeconds(.5f);
            }
            // M236 打飞
            {
                float far = 0, near = 0; int hop = 0; bool gone = false, reset = false;
                foreach (var id in new[] { "SMG-7", "DMR-3" })
                {
                    foe.Respawn(spot, 0); Hush(foe); yield return null; foe.hp = 1; foe.armor = 0; Log(foe, p, Gun(id), 6);
                    foe.ReceiveDamage(50, p, p.transform.position, false, false, 0); Vector3 off = Vector3.zero;
                    for (float t = 0; t < 1.3f; t += Time.deltaTime) { yield return null; off = foe.avatar.FlyOffset; hop = Mathf.Max(hop, foe.avatar.Hops); }
                    if (id == "SMG-7") near = off.z; else far = off.z;
                }
                gone = true; foreach (var r in foe.avatar.Body.GetComponentsInChildren<Renderer>()) if (r.enabled) gone = false;
                foe.Respawn(spot, 0); Hush(foe); yield return null; reset = !foe.avatar.Launched && Vector3.Distance(foe.avatar.Body.position, foe.transform.position) < .1f;
                check("M236", "打飞（V43）：往远离射手的方向飞，糖葫芦比奶茶远；落地弹一下后消失；复活复位", near > .5f && far > near * 1.35f && far < 7f && hop >= 1 && gone && reset, $"奶茶 {near:0.0} m，糖葫芦 {far:0.0} m，落地 {hop} 次，消失={gone}，复位={reset}");
            }
            // M237 侧滚不影响弹道
            {
                p.Equip(Gun("FS-12")); yield return new WaitForSeconds(p.W.drawTime + .2f); Fx.shake = 0; yield return new WaitForSeconds(.4f);
                Vector3 a = p.cam.transform.forward, u = p.cam.transform.up; p.punchRoll = 6f; yield return null; float aim = Vector3.Angle(a, p.cam.transform.forward), roll = Vector3.Angle(u, p.cam.transform.up);
                yield return new WaitForSeconds(.6f); float back = Vector3.Angle(u, p.cam.transform.up);
                check("M237", "打击镜头不影响准度（V43）：侧滚时镜头正前方不变，0.6 s 内回正", aim < .06f && roll > 2f && back < .4f, $"正前方偏移 {aim:0.000}°，侧滚 {roll:0.0}°，回正后 {back:0.00}°");
            }
            // M238 数量与回收
            {
                SugarBits.Clear(); foe.Respawn(spot, 0); Hush(foe); yield return null; int o0 = UnityEngine.Object.FindObjectsOfType<ParticleSystem>().Length;
                for (int i = 0; i < 8; i++) HitFeel.Body(foe.Chest, Vector3.back, Gun("FS-12"), false, true, false, foe);
                int one = SugarBits.Count, o1 = UnityEngine.Object.FindObjectsOfType<ParticleSystem>().Length;
                for (int i = 0; i < 60; i++) HitFeel.Blast(foe.Chest, 4f); int full = SugarBits.Count; float t0 = Time.time; int fr0 = Time.frameCount; while (SugarBits.Count > 0 && (Time.frameCount - fr0 < 120 || Time.time - t0 < 2.5f) && Time.time - t0 < 12f) yield return null;   // 碎块每帧最多走 1/30 s，按帧数算
                check("M238", "碎块预算（V43）：一发霰弹命中不新建粒子系统；压满也不超过上限；2.5 s（且至少 120 帧）内全部回收", one > 8 && one < 40 && o1 == o0 && full <= SugarBits.Max && SugarBits.Count == 0, $"一发霰弹 {one} 块，新增粒子系统 {o1 - o0}，压测 {full}/{SugarBits.Max}，剩余 {SugarBits.Count}");
            }
            // M239 撞墙不穿
            {
                bool found = false; float gap = 0; Vector3 st = spot;
                for (int k = 0; k < 24 && !found; k++)
                {
                    Vector3 d = Quaternion.Euler(0, k * 15, 0) * Vector3.forward;
                    if (!Physics.Raycast(spot + Vector3.up, d, out RaycastHit h, 30f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.normal.y) > .1f || Vector3.Angle(-h.normal, d) > 35f || h.collider.bounds.size.y < 2.4f) continue;
                    st = h.point + h.normal * 1.5f; st.y = spot.y; if (Physics.CheckCapsule(st + Vector3.up * .5f, st + Vector3.up * 1.5f, .4f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    found = true; foe.Respawn(st, 0); Hush(foe); yield return null; foe.avatar.Die(-h.normal); foe.avatar.Launch(-h.normal, 9f, 3f); float mx = 0;
                    for (float t = 0; t < 1.2f; t += Time.deltaTime) { yield return null; mx = Mathf.Max(mx, Vector3.Dot(foe.avatar.FlyOffset, -h.normal)); }
                    gap = 1.5f - mx; foe.Respawn(spot, 0); Hush(foe);
                }
                check("M239", "打飞撞墙会弹回，不穿墙（V43）", found && gap > -.05f, "离墙最近 " + gap.ToString("0.00") + " m，找到墙=" + found);
            }
            // M240 瞄准镜
            {
                int frames = 0, marks = 0; var seen = new HashSet<string>(); bool mid = true;
                foreach (var w in new List<WeaponSpec>(Config.Arsenal) { Config.Pistol })
                {
                    if (!seen.Add(w.id)) continue; if (ToyLens.Frame(w.id) != null) frames++;
                    var t = FoodHud.Reticle(w.id); if (t != null) { marks++; mid &= t.GetPixel(t.width / 2, t.height / 2).a > .9f; }
                }
                p.Equip(Gun("DMR-3")); p.lastShotAt = Time.time; float heavy = ToyLens.Kick(p); p.Equip(Gun("SMG-7")); p.lastShotAt = Time.time; float light = ToyLens.Kick(p); GameSettings.LowMotion = true; float quiet = ToyLens.Kick(p); GameSettings.LowMotion = false;
                check("M240", "瞄准镜（V43）：每把枪都有自己的食物镜框和准星，准星中心点 = 屏幕中心；重枪镜框弹得更多，低动态不弹", frames == seen.Count && marks == seen.Count && seen.Count >= 7 && mid && heavy > light && light > 0 && quiet == 0, $"镜框 {frames}/{seen.Count}，准星 {marks}，中心点={mid}，弹动 重 {heavy:0.000} / 轻 {light:0.000} / 低动态 {quiet:0.000}");
            }
            // M241 技能 / 大招立体碎块
            {
                int okTags = 0, okUlts = 0, min = 999; string bad = "";
                foreach (var tag in new[] { "汽水冲刺", "冲刺落地", "威化墙", "布丁盾", "芥末签", "啊嚏", "蛋糕爆破", "棉花糖迷雾" }) { SugarBits.Clear(); SkillFx2.Pop(tag, spot + Vector3.up * .1f, Vector3.up, Color.white, .6f, false, 0); if (SugarBits.Count >= 8) okTags++; else bad += tag + " "; min = Mathf.Min(min, SugarBits.Count); }
                foreach (Role r in new[] { Role.Falcon, Role.Rivet, Role.Ironwall, Role.Raven, Role.Ember, Role.Phantom }) { SugarBits.Clear(); SkillSugar.Ult(r, foe, spot, spot); bool one = SugarBits.Count >= 12; SugarBits.Clear(); SkillSugar.Team(r, spot, 8, Color.white, 0, true); if (one && SugarBits.Count >= 20) okUlts++; else bad += r + " "; }
                check("M241", "技能特效（V43）：8 个技能时刻、6 个大招、6 个团队大招都有自己的立体碎块", okTags == 8 && okUlts == 6, $"技能 {okTags}/8（最少 {min} 块），大招 {okUlts}/6 {bad}");
            }
            SugarBits.Clear(); GameSettings.LowMotion = calm; GameSettings.HitPower = power; p.scripted = scripted; p.Equip(p.Hero.weapon);
        }

        // 瞄准镜 820–829、技能 830–841、大招 842–847
        public static IEnumerator SkillShots(string dir, Func<string, IEnumerator> grab, Action<Fighter, Vector3, float> place)
        {
            var m = Match.I; var p = m.player; var foe = Foe(p); Fighter mate = null; foreach (var f in m.fighters) if (f.team == p.team && !f.human) { mate = f; break; }
            string F(string n) => System.IO.Path.Combine(dir, n + ".png"); bool lens = System.Environment.CommandLine.Contains("-neonLensShots");
            m.phase = Phase.Live; m.roundClock = Config.RoundTime; p.scripted = true; FoodTips.AutoEnabled = false; foreach (var f in m.fighters) if (!f.human) { Hush(f); f.Respawn(m.arena.SpawnPoint(f.team == m.AttackingTeam, f.slot), 0); Hush(f); }
            Vector3 spot = Open(new Vector3(-30, 0, 0)); place(p, spot + Vector3.back, 0); int id = 820;
            if (lens)
            {
                foe.Respawn(spot + Vector3.forward * 3.6f, 180); Hush(foe);
                foreach (var g in new[] { "P-9", "SMG-7", "AR-9", "LMG-2", "FS-12", "BR-5", "DMR-3" })
                {
                    p.Equip(g == "P-9" ? Config.Pistol : Gun(g)); yield return new WaitForSeconds(p.W.drawTime + .2f);
                    Vector3 to = foe.Chest - p.cam.transform.position; p.pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg; p.yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + 14f;
                    p.botAim = true; yield return new WaitForSeconds(1f); yield return grab(F(id++ + "_lens_" + g.Replace("-", "")));
                    if (g == "DMR-3") { p.botTrigger = true; int s0 = p.stats.shots; for (int i = 0; i < 40 && p.stats.shots == s0; i++) yield return null; p.botTrigger = false; yield return null; yield return grab(F(id++ + "_lens_kick")); yield return new WaitForSeconds(1f); p.StepLens(1); yield return new WaitForSeconds(.06f); yield return grab(F(id++ + "_lens_zoom")); }
                    p.botAim = false; yield return new WaitForSeconds(.3f);
                }
                yield break;
            }
            Time.captureDeltaTime = 1f / 60f; id = 830; var roles = new[] { Role.Falcon, Role.Rivet, Role.Ironwall, Role.Raven, Role.Ember, Role.Phantom }; var tags = new[] { "汽水冲刺", "威化墙", "布丁盾", "芥末签", "蛋糕爆破", "棉花糖迷雾" };
            for (int i = 0; i < 6; i++)
            {
                p.ChangeRole(roles[i]); yield return null; place(p, spot + (i == 0 ? Vector3.back * 4f : Vector3.back * 3f), 0); p.pitch = i == 3 || i == 4 ? 14f : 6f; p.skillCharges = 2; yield return new WaitForSeconds(.4f);
                Vector3 tgt = Skills.GroundAt(p.transform.position + p.AimDir * 6f); if (roles[i] == Role.Rivet) Skills.CoverPlacementAt(p, Skills.CoverDesired(p), out tgt, out _);
                SugarBits.Clear(); SkillFx2.Last = ""; Skills.Cast(p, tgt); for (float t = 0; t < 5f && SkillFx2.Last != tags[i]; t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(.05f); yield return grab(F(id++ + "_skill_" + roles[i] + "_a")); yield return new WaitForSeconds(.25f); yield return grab(F(id++ + "_skill_" + roles[i] + "_b"));
                yield return new WaitForSeconds(.5f); Skills.ClearRound(); foreach (var dc in UnityEngine.Object.FindObjectsOfType<DeployedCover>()) UnityEngine.Object.Destroy(dc.gameObject);
            }
            p.ChangeRole(Role.Falcon); yield return null; place(p, spot + new Vector3(0, 0, -5f), 0); p.enabled = false; p.SetViewModelVisible(false); var cam = p.cam; cam.transform.SetParent(null); cam.fieldOfView = 68;
            for (int i = 0; i < 6; i++)
            {
                mate.ChangeRole(roles[i]); mate.Respawn(spot, 30); Hush(mate); yield return new WaitForSeconds(.4f); mate.yaw = 30; mate.pitch = 16f; SugarBits.Clear();
                cam.transform.position = spot + new Vector3(-2.5f, 3.4f, -6.2f); cam.transform.LookAt(spot + new Vector3(1.4f, .8f, 2f));
                mate.Food.ult = 1f; mate.Food.TryUlt(); yield return new WaitForSeconds(.12f); yield return grab(F(id + "_ult_" + roles[i] + "_a")); yield return new WaitForSeconds(i >= 3 ? 1f : .25f); yield return grab(F(id++ + "_ult_" + roles[i] + "_b")); yield return new WaitForSeconds(1.2f); m.ui.ClearBanner(); Skills.ClearRound();
            }
            Time.captureDeltaTime = 0;
        }

        public static IEnumerator Shots(string dir, Func<string, IEnumerator> grab, Action<Fighter, Vector3, float> place)
        {
            var m = Match.I; var p = m.player; var foe = Foe(p); string F(string n) => System.IO.Path.Combine(dir, n + ".png");
            m.phase = Phase.Live; m.roundClock = Config.RoundTime; p.scripted = true; FoodTips.AutoEnabled = false; foreach (var f in m.fighters) if (!f.human) Hush(f);
            Vector3 spot = Open(new Vector3(-30, 0, 0)); place(p, spot + Vector3.back * 1f, 0); Vector3 at = spot + Vector3.forward * 2.8f;
            IEnumerator Reset(string gun) { SugarBits.Clear(); foe.Respawn(at, 180); Hush(foe); if (p.W.id != gun) p.Equip(gun == "P-9" ? Config.Pistol : Gun(gun)); p.sugar.Clear(); Fx.numbers.Clear(); p.killBannerUntil = 0; yield return new WaitForSeconds(p.W.drawTime + .35f); }
            IEnumerator Hit(string gun, bool head, float hp, float armor, string name, params float[] times)
            {
                yield return Reset(gun); foe.hp = hp; foe.armor = armor; Vector3 aim = head ? foe.Head : foe.Chest; Vector3 to = aim - p.cam.transform.position; p.pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg; p.yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; yield return new WaitForSeconds(.15f);
                p.botAim = false; p.botTrigger = true; int s0 = p.stats.shots; for (int i = 0; i < 40 && p.stats.shots == s0; i++) yield return null; p.botTrigger = false; int c0 = p.stats.hits;
                for (int i = 0; i < 30 && p.stats.hits == c0 && SugarBits.Count < 6; i++) yield return null;
                float t0 = Time.time; int n = 0; foreach (var t in times) { while (Time.time - t0 < t) yield return null; yield return grab(F(name + (times.Length > 1 ? "_" + (char)('a' + n++) : ""))); }
            }
            Time.captureDeltaTime = 1f / 60f;   // 固定步长，截图时刻可复现
            yield return Hit("AR-9", false, 100, 0, "800_hit_ar9", .05f); yield return Hit("SMG-7", false, 100, 0, "801_hit_smg7", .05f); yield return Hit("LMG-2", false, 100, 0, "802_hit_lmg2", .05f);
            yield return Hit("BR-5", false, 100, 0, "803_hit_br5", .05f); yield return Hit("FS-12", false, 100, 50, "804_hit_fs12", .05f); yield return Hit("DMR-3", true, 200, 0, "805_head_dmr3", .05f, .16f);
            yield return Hit("P-9", false, 100, 5, "806_break_p9", .06f); yield return Hit("DMR-3", true, 1, 0, "807_kill_dmr3", .03f, .12f, .28f, .5f, .72f); yield return Hit("FS-12", false, 1, 0, "808_kill_fs12", .05f, .2f, .42f);
            yield return Reset("AR-9"); p.pitch = 4; foe.Respawn(at + Vector3.right * 20, 180); Hush(foe); yield return new WaitForSeconds(.2f); Fx.Explosion(spot + Vector3.forward * 6f, 3.9f); yield return new WaitForSeconds(.07f); yield return grab(F("809_blast_a")); yield return new WaitForSeconds(.2f); yield return grab(F("809_blast_b"));
            yield return Reset("AR-9"); place(foe, p.transform.position + p.transform.forward * 1.5f, 180); yield return new WaitForSeconds(.2f); p.Melee(); yield return new WaitForSeconds(.05f); yield return grab(F("810_melee"));
            foreach (var id in new[] { "AR-9", "FS-12", "DMR-3" })   // 开火当帧的枪口
            {
                yield return Reset(id); foe.Respawn(at + Vector3.right * 20, 180); Hush(foe); p.pitch = 0; int s0 = p.stats.shots; p.botTrigger = true;
                for (int i = 0; i < 40 && p.stats.shots == s0; i++) yield return null; p.botTrigger = false; yield return null; yield return grab(F("811_muzzle_" + id));
            }
            Time.captureDeltaTime = 0; p.scripted = false;
        }
    }
}
