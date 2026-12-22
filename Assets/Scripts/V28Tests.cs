using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSiege
{
    // ================================================================ V28 自动化测试（M132 起）：枪械表现 + 建模
    public static class V28Tests
    {
        static System.Action<string, string, bool, string> Check;
        static readonly string[] Ids = { "P-9", "SMG-7", "AR-9", "LMG-2", "DMR-3", "FS-12", "BR-5" };
        static WeaponSpec Gun(string id) { if (id == Config.Pistol.id) return Config.Pistol; foreach (var w in Config.Arsenal) if (w.id == id) return w; return null; }
        static void Place(Fighter f, Vector3 p, float yaw)
        {
            f.StopMantle(); f.botMove = Vector3.zero; f.botSprint = false; f.botTrigger = false;
            f.cc.enabled = false; f.transform.position = p; f.cc.enabled = true;
            f.yaw = yaw; f.pitch = 0; f.transform.rotation = Quaternion.Euler(0, yaw, 0); f.velocity = Vector3.zero;
        }
        static V28Gun G(Fighter p) { var t = p.ViewGun; return t != null ? t.GetComponent<V28Gun>() : null; }
        static readonly Vector3 Spot = new Vector3(-44, .05f, 3.5f);

        static bool IsArm(Transform t) { for (; t != null; t = t.parent) if (t.name == "第一人称手臂" || t.name == "卡通手套") return true; return false; }
        // 枪模在屏幕上的包围框（只算可见的枪身渲染器，不算手臂）
        public static Rect ScreenRect(Fighter p)
        {
            var cam = p.cam; float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
            foreach (var r in p.ViewGun.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || IsArm(r.transform)) continue;
                var b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var s = cam.WorldToScreenPoint(c); if (s.z <= .01f) continue;
                    x0 = Mathf.Min(x0, s.x); y0 = Mathf.Min(y0, s.y); x1 = Mathf.Max(x1, s.x); y1 = Mathf.Max(y1, s.y);
                }
            }
            x0 = Mathf.Max(0, x0); y0 = Mathf.Max(0, y0); x1 = Mathf.Min(Screen.width, x1); y1 = Mathf.Min(Screen.height, y1);
            return Rect.MinMaxRect(x0, y0, Mathf.Max(x0, x1), Mathf.Max(y0, y1));
        }
        // 屏幕中心那条射线会不会打到枪模（挡准星）：沿准星往前采 8 个点，看是否落在枪模某个渲染器的包围盒里
        static bool BlocksCrosshair(Fighter p)
        {
            var ray = p.cam.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            foreach (var r in p.ViewGun.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                if (IsArm(r.transform)) continue;
                if (r.bounds.IntersectRay(ray, out float d) && d < 1.2f)
                {
                    // 包围盒很保守：再用网格顶点投影确认（中心 ±10 px 内有顶点才算挡住）
                    var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                    var vs = mf.sharedMesh.vertices; int step = Mathf.Max(1, vs.Length / 4000);
                    Vector2 c = new Vector2(Screen.width / 2f, Screen.height / 2f);
                    for (int i = 0; i < vs.Length; i += step)
                    {
                        var s = p.cam.WorldToScreenPoint(r.transform.TransformPoint(vs[i]));
                        if (s.z > .01f && Vector2.Distance(new Vector2(s.x, s.y), c) < 10f) return true;
                    }
                }
            }
            return false;
        }

        public static IEnumerator Run(System.Action<string, string, bool, string> check)
        {
            Check = check;
            var m = Match.I; var p = m.player;
            if (p == null || !ToonAssets.Available) { Check("M132", "V28 第一人称表现（需要玩家 + 美食枪）", false, "没有玩家或美食枪资源"); yield break; }
            m.phase = Phase.Live; m.roundClock = Config.RoundTime;
            p.scripted = true; p.enabled = true; p.AttachCamera(); p.SetViewModelVisible(true);
            Place(p, Spot, 92);
            var w0 = p.weapon;

            // ---------------- M132：构图 —— 每把枪在屏幕上够大、在右下、不挡准星；开镜时侧转归零
            {
                bool ok = true; var sb = new System.Text.StringBuilder();
                foreach (var id in Ids)
                {
                    var w = Gun(id); if (w == null) { ok = false; sb.Append(id + " 没找到；"); continue; }
                    p.Equip(w); yield return new WaitForSeconds(w.drawTime + .25f);
                    var g = G(p); if (g == null) { ok = false; sb.Append(id + " 没挂 V28Gun；"); continue; }
                    var r = ScreenRect(p); float area = r.width * r.height / (Screen.width * (float)Screen.height);
                    bool block = BlocksCrosshair(p);
                    bool right = r.center.x > Screen.width * .55f, low = r.center.y < Screen.height * .4f;
                    bool good = area >= .07f && area <= .35f && right && low && !block;
                    ok &= good;
                    sb.Append(id + " 占屏 " + (area * 100).ToString("0") + "% 中心(" + (r.center.x / Screen.width).ToString("0.00") + "," + (r.center.y / Screen.height).ToString("0.00") + ")" + (block ? " 挡准星" : "") + (good ? "" : " ✗") + "；");
                }
                // 开镜：侧转归零（准星对齐用的是不转的枪）
                var ar = Gun("AR-9"); p.Equip(ar); yield return new WaitForSeconds(ar.drawTime + .2f);
                p.botAim = true; for (float t = 0; t < 2.5f && p.adsK < .999f; t += Time.deltaTime) yield return null;   // 开镜时间受负重影响，等到完全开镜
                yield return null;
                var ga = G(p); float adsDev = ga != null ? ga.PoseAngleAt(p.adsK) : 99f; float hipDev = ga != null ? ga.PoseAngleAt(0) : 0;
                p.botAim = false; yield return new WaitForSeconds(.4f);
                ok &= adsDev < 1f && hipDev > 10f; sb.Append("AR-9 腰射侧转 " + hipDev.ToString("0") + "° → 开镜后剩 " + adsDev.ToString("0.0") + "°");
                Check("M132", "第一人称构图（V28）：7 把枪的枪身占屏 7–35%、在右下、不挡准星；开镜时 3/4 侧转归零（< 1°）", ok, sb.ToString());
            }

            // ---------------- M133：可动件 —— 7 把枪都有可动件
            {
                var need = new Dictionary<string, string[]> {
                    { "P-9", new[] { "Slide", "Mag" } }, { "SMG-7", new[] { "TeaLevel" } }, { "AR-9", new[] { "Mag", "Hop" } }, { "LMG-2", new[] { "Spin" } },
                    { "DMR-3", new[] { "Haw0" } }, { "FS-12", new[] { "Lid", "Mag" } }, { "BR-5", new[] { "Mag", "Nozzle" } } };
                bool ok = true; var sb = new System.Text.StringBuilder();
                foreach (var kv in need)
                {
                    var t = GunModel.Create(Gun(kv.Key), out _, Color.white, false);
                    var names = new HashSet<string>(); foreach (var c in t.GetComponentsInChildren<Transform>(true)) names.Add(c.name);
                    var miss = new List<string>(); foreach (var n in kv.Value) if (!names.Contains(n)) miss.Add(n);
                    ok &= miss.Count == 0; sb.Append(kv.Key + (miss.Count == 0 ? " ✓ " : " 缺 " + string.Join("/", miss) + " "));
                    Object.Destroy(t.gameObject);
                }
                Check("M133", "可动件（V28）：P9 套筒+弹匣、AR9 弹匣+顶棚、FS12 蒸笼盖+抽屉、BR5 裱花袋+裱花嘴（另 3 把 V21 已有）", ok, sb.ToString());
            }

            // ---------------- M134：换弹动作 —— AR-9 弹匣退出 → 掉落 → 插回；P-9 打空挂机 → 换完复位
            {
                var ar = Gun("AR-9"); p.Equip(ar); yield return new WaitForSeconds(ar.drawTime + .2f);
                int drops0 = V28.Drops; float outMax = 0; bool hidden = false;
                p.ammo = 3; p.Reload();
                for (float t = 0; t < 5f && p.IsReloading; t += Time.deltaTime)
                {
                    var g = G(p); if (g != null) { if (p.ReloadProgress < .3f) outMax = Mathf.Max(outMax, g.MagOffset); hidden |= g.MagHidden; }
                    yield return null;
                }
                yield return null;
                var ga = G(p); float rest = ga != null && ga.mag != null ? ga.MagOffset : 99f; bool shown = ga != null && ga.mag != null && ga.mag.gameObject.activeSelf;
                bool arOk = outMax > .05f && hidden && V28.Drops > drops0 && rest < .001f && shown;
                string s = "AR-9 弹匣最远退出 " + (outMax * 100).ToString("0.0") + " cm、中途隐藏=" + hidden + "、掉落拷贝 " + (V28.Drops - drops0) + "、换完复位 " + (rest * 1000).ToString("0.0") + " mm；";
                // P-9：打最后一发 → 套筒挂机
                var p9 = Gun("P-9"); p.Equip(p9); yield return new WaitForSeconds(p9.drawTime + .2f);
                p.ammo = 1; p.botTrigger = true; yield return null; yield return null; p.botTrigger = false;
                yield return new WaitForSeconds(.3f);
                var gp = G(p); bool locked = gp != null && gp.SlideLocked && gp.SlideBack > .015f;
                p.Reload(); for (float t = 0; t < 4f && p.IsReloading; t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(.15f);
                gp = G(p); bool released = gp != null && !gp.SlideLocked && gp.SlideBack < .003f;
                s += "P-9 打空挂机=" + locked + "、换完复位=" + released;
                Check("M134", "换弹动作（V28）：AR-9 弹匣退出 ≥ 5 cm → 隐藏并掉落拷贝 → 插回原位；P-9 打空套筒挂机，换完复位", arOk && locked && released, s);
            }

            // ---------------- M135：后坐弹簧 —— FS-12 一枪上跳明显、0.7 s 内回正；SMG 小、回得快
            {
                var res = new Dictionary<string, (float peak, float after)>();
                foreach (var id in new[] { "FS-12", "SMG-7" })
                {
                    var w = Gun(id); p.Equip(w); yield return new WaitForSeconds(w.drawTime + .3f);
                    p.ammo = w.magazine; p.botTrigger = true; yield return null; p.botTrigger = false;
                    float peak = 0, t0 = Time.time;
                    while (Time.time - t0 < .7f) { var g = G(p); if (g != null) peak = Mathf.Max(peak, g.SpringAngle); yield return null; }
                    var g2 = G(p); res[id] = (peak, g2 != null ? g2.SpringAngle : 99f);
                }
                bool ok = res["FS-12"].peak >= 4f && res["FS-12"].after < .8f && res["SMG-7"].peak < res["FS-12"].peak * .5f && res["SMG-7"].after < .3f;
                Check("M135", "后坐弹簧（V28）：FS-12 单发枪模上跳 ≥ 4°、0.7 s 内回到 < 0.8°；SMG-7 不到 FS-12 一半、回得更快", ok,
                    "FS-12 峰值 " + res["FS-12"].peak.ToString("0.0") + "° → 0.7 s 后 " + res["FS-12"].after.ToString("0.00") + "°；SMG-7 峰值 " + res["SMG-7"].peak.ToString("0.0") + "° → " + res["SMG-7"].after.ToString("0.00") + "°");
            }

            // ---------------- M136：拔枪动作 —— 刚换枪时枪口朝下，drawTime 后到位
            {
                var w = Gun("DMR-3"); p.Equip(w); yield return null; yield return null;
                var g = G(p); float a0 = g != null ? g.DrawAngle : 0;
                yield return new WaitForSeconds(w.drawTime + .1f);
                g = G(p); float a1 = g != null ? g.DrawAngle : 99;
                Check("M136", "拔枪动作（V28）：换枪瞬间枪口下压 ≥ 30°，拔枪时间（" + w.drawTime.ToString("0.00") + " s）后回到 < 1°", a0 >= 30f && Mathf.Abs(a1) < 1f,
                    "开始 " + a0.ToString("0") + "°，" + (w.drawTime + .1f).ToString("0.00") + " s 后 " + a1.ToString("0.0") + "°");
            }

            // ---------------- M137：特效 —— 开枪有星形火光 + 子弹拖尾，打到墙有冲击圈，打到人有命中闪
            {
                int f0 = V28Fx.Flashes, t0 = V28Fx.Trails, r0 = V28Fx.Rings, h0 = V28Fx.Pops;
                var w = Gun("AR-9"); p.Equip(w); yield return new WaitForSeconds(w.drawTime + .2f);
                Place(p, Spot, 92); p.ammo = w.magazine; p.pitch = 20f;   // 朝地面打
                p.botTrigger = true; yield return new WaitForSeconds(.3f); p.botTrigger = false; yield return new WaitForSeconds(.4f);
                p.pitch = 0;
                Fighter foe = null; foreach (var f in m.fighters) if (f.team != p.team && f.alive) { foe = f; break; }
                if (foe != null)
                {
                    var bot = foe.GetComponent<Bot>(); if (bot != null) bot.enabled = false;
                    Place(foe, p.transform.position + p.transform.forward * 6f, p.yaw + 180); foe.hp = 999;
                    yield return new WaitForSeconds(.1f);
                    Vector3 aim = foe.Chest - p.cam.transform.position; p.pitch = -Mathf.Asin(aim.normalized.y) * Mathf.Rad2Deg;
                    p.botTrigger = true; yield return new WaitForSeconds(.25f); p.botTrigger = false; yield return new WaitForSeconds(.3f);
                    foe.Respawn(m.arena.SpawnPoint(foe.team == m.AttackingTeam, foe.slot), 0); foe.botTrigger = false; foe.botMove = Vector3.zero; p.pitch = 0;   // 和 V27 收尾一样：送回出生点、AI 保持关闭（后面的测试自己会开）
                }
                int df = V28Fx.Flashes - f0, dt = V28Fx.Trails - t0, dr = V28Fx.Rings - r0, dh = V28Fx.Pops - h0;
                Check("M137", "特效（V28 第二轮）：开枪有星形火光 + 子弹拖尾，打墙 / 地面有冲击圈，打中人有命中闪", df > 0 && dt > 0 && dr > 0 && dh > 0,
                    "火光 " + df + "、拖尾 " + dt + "、冲击圈 " + dr + "、命中闪 " + dh);
            }

            // ---------------- M138：技能特效 —— 美食模式默认粒子 / 线条不再用 Additive；6 个技能生效那一下有签名闪
            {
                int l0 = Fx.PastelLines;
                var ps = Fx.Burst(p.transform.position + Vector3.up, Vector3.up, Color.red, 4, 1f, .1f, .3f);
                bool matOk = ps != null && ps.GetComponent<ParticleSystemRenderer>().sharedMaterial == V28Fx.Dot;
                Fx.Shockwave(p.transform.position, 2f, Color.red); Fx.Tracer(p.Eye, p.Eye + Vector3.forward * 3f, Color.red);
                bool lineOk = Fx.PastelLines >= l0 + 2;
                var tags = new List<string>(SkillFx2.Tags);
                Check("M138", "技能特效（V28 第三轮）：美食模式下默认粒子是卡通圆点（不是 Additive）、冲击波 / 拖线是实色 + 描边；本轮测试里施放过的技能至少 5 种出了签名闪", matOk && lineOk && tags.Count >= 5,
                    "粒子材质=" + (ps != null ? ps.GetComponent<ParticleSystemRenderer>().sharedMaterial.name : "无") + "，实色线 +" + (Fx.PastelLines - l0) + "，签名闪 " + SkillFx2.Pops + " 次 / " + tags.Count + " 种：" + string.Join("、", tags.ToArray()));
            }

            Place(p, Spot, 92); p.Equip(w0); yield return new WaitForSeconds(.4f);   // w0 可能是 null（= 用英雄默认枪），原样恢复
            p.scripted = false;
        }

        // ================================================================ 截图 150–163
        public static IEnumerator Shots(string dir, System.Func<string, IEnumerator> Grab)
        {
            var m = Match.I; var p = m.player; if (p == null || !ToonAssets.Available) yield break;
            m.phase = Phase.Live; m.roundClock = Config.RoundTime; if (m.ui != null) m.ui.ClearBanner();
            p.scripted = true; p.enabled = true; p.AttachCamera(); p.SetViewModelVisible(true);
            Place(p, Spot, 92); p.pitch = 1;
            var w0 = p.weapon; int n = 150;
            foreach (var id in Ids)
            {
                var w = Gun(id); p.Equip(w); yield return new WaitForSeconds(w.drawTime + .35f);
                yield return Grab(System.IO.Path.Combine(dir, n++ + "_fp_" + id.Replace("-", "") + ".png"));
            }
            // 动作瞬间
            if(System.Environment.CommandLine.Contains("-neonToys"))
            {
                Place(p,new Vector3(-52.9f,.05f,3.72f),94);
                p.pitch=-1.1f;
                p.Equip(Gun("DMR-3"));
                yield return new WaitForSeconds(1.15f);
                yield return Grab(System.IO.Path.Combine(dir,"231_toy_view.png"));
                p.botAim=true;
                yield return new WaitForSeconds(.68f);
                yield return Grab(System.IO.Path.Combine(dir,"232_toy_zoom.png"));
                p.botAim=false;
                yield return new WaitForSeconds(.28f);
                Place(p,new Vector3(-38f,.05f,3.65f),96);
                p.pitch=2f;
                var stage=new Vector3(-31.8f,.05f,4.55f);
                for(int j=-1;j<=1;j++)RiceWall.Spawn(stage+Vector3.forward*2.5f*j,90,p);
                var clouds=new GameObject("糖云取景");
                clouds.transform.position=new Vector3(-32,.1f,-.26f);
                ToyPop.Cloud(clouds.transform);
                yield return new WaitForSeconds(.46f);
                yield return Grab(System.IO.Path.Combine(dir,"233_toy_effect.png"));
                yield break;
            }
            IEnumerator ReloadAt(string id, float at, string name)
            {
                var w = Gun(id); p.Equip(w); yield return new WaitForSeconds(w.drawTime + .25f);
                p.ammo = Mathf.Max(0, w.magazine / 3); p.Reload();
                for (float t = 0; t < 5f && p.IsReloading && p.ReloadProgress < at; t += Time.deltaTime) yield return null;
                yield return Grab(System.IO.Path.Combine(dir, name));
                for (float t = 0; t < 6f && p.IsReloading; t += Time.deltaTime) yield return null;
            }
            yield return ReloadAt("AR-9", .22f, "157_reload_ar9_magout.png");
            yield return ReloadAt("FS-12", .42f, "158_reload_fs12_steamer.png");
            yield return ReloadAt("SMG-7", .6f, "159_reload_smg7_refill.png");
            yield return ReloadAt("BR-5", .65f, "160_reload_br5_bagin.png");
            {   // P-9 打空挂机
                var w = Gun("P-9"); p.Equip(w); yield return new WaitForSeconds(w.drawTime + .25f);
                p.ammo = 1; p.botTrigger = true; yield return null; yield return null; p.botTrigger = false; yield return new WaitForSeconds(.35f);
                yield return Grab(System.IO.Path.Combine(dir, "161_p9_slide_lock.png"));
                p.Reload(); for (float t = 0; t < 4f && p.IsReloading; t += Time.deltaTime) yield return null;
            }
            {   // FS-12 开火后坐峰值
                var w = Gun("FS-12"); p.Equip(w); yield return new WaitForSeconds(w.drawTime + .3f);
                p.ammo = w.magazine; p.botTrigger = true; yield return null; p.botTrigger = false;
                yield return new WaitForSeconds(.06f);
                yield return Grab(System.IO.Path.Combine(dir, "162_fs12_kick.png"));
                yield return new WaitForSeconds(.8f);
            }
            {   // V28 第二轮：开火特效瞬间（火光 + 拖尾），AR-9 和 FS-12
                foreach (var id in new[] { "AR-9", "FS-12" })
                {
                    var w = Gun(id); p.Equip(w); yield return new WaitForSeconds(w.drawTime + .3f);
                    p.ammo = w.magazine; p.pitch = 4f; p.botTrigger = true; yield return null; p.botTrigger = false;
                    yield return new WaitForSeconds(.02f);
                    yield return Grab(System.IO.Path.Combine(dir, (id == "AR-9" ? "164" : "165") + "_fx_muzzle_" + id.Replace("-", "") + ".png"));
                    yield return new WaitForSeconds(.6f);
                }
                var ar = Gun("AR-9"); p.Equip(ar); yield return new WaitForSeconds(ar.drawTime + .3f);
                p.ammo = ar.magazine; p.yaw = 92 - 38; p.pitch = 4f; p.botTrigger = true; yield return new WaitForSeconds(.35f); p.botTrigger = false;   // 打左边的蓝色摊位墙
                yield return new WaitForSeconds(.05f);
                yield return Grab(System.IO.Path.Combine(dir, "166_fx_impact.png"));
                p.yaw = 92; p.pitch = 1; yield return new WaitForSeconds(.5f);
            }
            {   // V28 第三轮：6 个技能生效瞬间（167–172）
                var r0 = p.role; int k = 167;
                var plan = new[] { (Role.Falcon, "冲刺落地", 1f), (Role.Rivet, "威化墙", 1f), (Role.Ironwall, "布丁盾", 1f), (Role.Raven, "芥末签", 14f), (Role.Ember, "蛋糕爆破", 12f), (Role.Phantom, "棉花糖迷雾", 1f) };
                foreach (var (r, tag, pitch) in plan)
                {
                    p.ChangeRole(r); yield return null; Place(p, Spot, 92); p.pitch = pitch; p.skillCharges = 2; p.skillRechargeAt = 0; yield return new WaitForSeconds(.35f);
                    Vector3 tgt = Skills.GroundAt(p.transform.position + p.AimDir * 6f); if (r == Role.Rivet) Skills.CoverPlacementAt(p, Skills.CoverDesired(p), out tgt, out _);
                    SkillFx2.Last = ""; Skills.Cast(p, tgt);
                    for (float t = 0; t < 6f && SkillFx2.Last != tag; t += Time.deltaTime) yield return null;
                    yield return new WaitForSeconds(.05f);
                    yield return Grab(System.IO.Path.Combine(dir, k++ + "_skill_" + r + ".png"));
                    yield return new WaitForSeconds(.6f);
                    Skills.ClearRound(); foreach (var dc in Object.FindObjectsOfType<DeployedCover>()) Object.Destroy(dc.gameObject);
                }
                p.ChangeRole(r0); yield return null; Place(p, Spot, 92); p.pitch = 1;
            }
            {   // 拔枪中途
                var w = Gun("LMG-2"); p.Equip(w); yield return new WaitForSeconds(w.drawTime * .35f);
                yield return Grab(System.IO.Path.Combine(dir, "163_draw_lmg2.png"));
                yield return new WaitForSeconds(w.drawTime);
            }
            p.Equip(w0); yield return new WaitForSeconds(.4f);
            p.scripted = false;
        }
    }
}
