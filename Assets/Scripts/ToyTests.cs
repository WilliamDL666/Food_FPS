using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSiege
{
    // ================================================================ V44 街头互动装置测试（M242–M250）。单跑：-neonTests -neonToysOnly；截图：-neonShots -neonToyShots（850–879）
    public static class ToyTests
    {
        static StreetToy Find(Fun k) { foreach (var t in StreetToy.All) if (t.kind == k) return t; return null; }
        static void Hush(Match m) { foreach (var f in m.fighters) { if (f.TryGetComponent<Bot>(out var b)) b.enabled = false; f.botMove = Vector3.zero; f.botUse = f.botTrigger = f.botSprint = false; f.scripted = true; } Physics.SyncTransforms(); }
        static Vector3 Front(StreetToy t, float gap) { var p = t.transform.position + t.transform.forward * (t.size.z * .5f + gap); p.y = .08f; return p; }
        static void Face(Fighter p, Action<Fighter, Vector3, float> place, StreetToy t, float gap, Vector3 look)
        {
            var at = Front(t, gap); place(p, at, t.transform.eulerAngles.y + 180); Vector3 v = look - p.Eye; p.pitch = -Mathf.Atan2(v.y, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg; Physics.SyncTransforms();
        }
        static bool Shoot(Fighter p, Vector3 at, WeaponSpec w)
        {
            Vector3 d = (at - p.Eye).normalized; var hits = Physics.RaycastAll(p.Eye, d, 30, ~0, QueryTriggerInteraction.Ignore); Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits) { if (h.collider.transform.IsChildOf(p.transform)) continue; p.Resolve(h, d, h.distance, w); return h.collider.TryGetComponent<StreetToy>(out _); }
            return false;
        }
        static IEnumerator Until(Func<bool> ok, float limit) { float t = Time.time; while (!ok() && Time.time - t < limit) yield return null; }

        public static IEnumerator Run(Action<string, string, bool, string> check, Action<Fighter, Vector3, float> place)
        {
            var m = Match.I; if (!ToonAssets.Available) { check("M242", "V44 街头装置（需要美食模式）", false, "条件不足"); yield break; }
            bool legacy = TwinWard.LegacyFixture, calm = GameSettings.LowMotion; TwinWard.LegacyFixture = false; GameSettings.LowMotion = false;
            m.SwitchSession(GameMode.Bomb); yield return null; yield return null; m.phase = Phase.Live; m.liveStartedAt = Time.time; m.roundClock = Config.RoundTime; m.arena.SetSpawnBarriers(false); Hush(m);
            var p = m.player; var ward = TwinWard.I; StreetToy.ResetAll(); yield return null;

            // M242 数量、占地不变
            {
                var n = new int[7]; int same = 0, idx = 0; foreach (var t in StreetToy.All) n[(int)t.kind]++;
                foreach (var box in ward.GetComponentInChildren<TwinStreet>().GetComponentsInChildren<BoxCollider>())
                {
                    if (!box.name.StartsWith("陈列 ")) continue; var s = ward.plan.stalls[idx++]; var w = Vector3.Scale(box.size, box.transform.lossyScale);
                    if ((w - s.Size).magnitude < .01f && (box.transform.position - s.Position).magnitude < .01f && box.GetComponent<StreetToy>()) same++;
                }
                int uses = 0; foreach (var i in Interactable.All) if (i is ToyUse) uses++; bool each = true; for (int i = 1; i < 7; i++) each &= n[i] >= 4;
                check("M242", "街头装置（V44）：114 件陈列都有反应，其中 36 件是 6 种能玩的装置；碰撞尺寸和位置与原布局一致", StreetToy.All.Count == 114 && same == 114 && uses == 36 && StreetToy.Swapped == 36 && each, $"陈列 {StreetToy.All.Count}，尺寸一致 {same}/114，可玩 {uses}（扭蛋 {n[1]} 爆米花 {n[2]} 礼盒 {n[3]} 汽水 {n[4]} 木琴 {n[5]} 打靶 {n[6]}）");
            }
            // M243 外观不超出碰撞盒太多（看得见的地方打得到）
            {
                int fit = 0, n = 0; float worst = 0; string who = "";
                foreach (var t in StreetToy.All)
                {
                    if (t.kind == Fun.None) continue; n++; var inv = Quaternion.Inverse(t.transform.rotation); float over = 0;
                    foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
                    {
                        var b = mf.sharedMesh.bounds; for (int c = 0; c < 8; c++) { Vector3 q = mf.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((c & 1) * 2 - 1, (c & 2) - 1, (c & 4) / 2 - 1))) - t.transform.position; q = inv * q; over = Mathf.Max(over, Mathf.Abs(q.x) - t.size.x * .5f, Mathf.Abs(q.z) - t.size.z * .5f, q.y - t.size.y); }
                    }
                    if (over < .13f) fit++; if (over > worst) { worst = over; who = t.kind.ToString(); }
                }
                check("M243", "装置外观与碰撞盒吻合（V44）：静止时超出不到 13 cm", fit == n && n == 36, $"吻合 {fit}/{n}，最大超出 {worst * 100:0} cm（{who}）");
            }
            // M244 中弹晃动，碰撞体不动，会停
            {
                var t = StreetToy.All.Find(x => x.kind == Fun.None && x.id == "BobaTrolley"); Face(p, place, t, 3, t.transform.position + Vector3.up * 1.2f); yield return null;
                Vector3 pos = t.transform.position; var rot = t.transform.rotation; SugarBits.Clear(); bool hit = Shoot(p, t.transform.position + Vector3.up * 1.2f, Config.Pistol); int bits = SugarBits.Count; float lean = 0;
                for (float k = 0; k < .4f; k += Time.deltaTime) { yield return null; lean = Mathf.Max(lean, t.Lean); }
                yield return new WaitForSeconds(1.6f); float rest = t.Lean; bool still = t.transform.position == pos && t.transform.rotation == rot;
                GameSettings.LowMotion = true; t.Hit(p, t.transform.position + Vector3.up, p.AimDir, .8f, Vector3.back); float quiet = 0; for (float k = 0; k < .4f; k += Time.deltaTime) { yield return null; quiet = Mathf.Max(quiet, t.Lean); }
                GameSettings.LowMotion = false; check("M244", "陈列中弹（V44）：晃一下并掉碎块，2 s 内停住；碰撞体不动；低动态晃得更少", hit && bits > 0 && lean > .6f && lean < 10 && rest < .05f && still && quiet < lean * .5f, $"命中={hit}，碎块 {bits}，倾角 {lean:0.0}°（低动态 {quiet:0.0}°），停下后 {rest:0.00}°，碰撞体不动={still}");
            }
            // M245 按 G 能玩；补给优先；电脑不用
            {
                int ok = 0; string bad = ""; StreetToy.ResetAll();
                foreach (Fun k in new[] { Fun.Gacha, Fun.Popcorn, Fun.Jack, Fun.Fizz, Fun.Xylo, Fun.Duck })
                {
                    var t = Find(k); Face(p, place, t, .75f, t.transform.position + Vector3.up); yield return null; var near = Interactable.Nearest(p) as ToyUse; int before = StreetToy.Played; float s = Time.time;
                    p.scriptUse = true; while (StreetToy.Played == before && Time.time - s < 1.5f) yield return null; p.scriptUse = false; yield return null;
                    if (near && near.toy == t && t.Playing && !near.Usable(p) && near.Prompt(p).Length > 3) ok++; else bad += k + "(near=" + (near ? near.toy.kind.ToString() : "无") + " playing=" + t.Playing + ") ";
                }
                Fighter bot = null; foreach (var f in m.fighters) if (!f.human) { bot = f; break; } var g = Find(Fun.Gacha); StreetToy.ResetAll(); Face(bot, place, g, .75f, g.transform.position); bool none = !(Interactable.Nearest(bot) is ToyUse);
                var extra = g.GetComponent<ToyUse>(); bool order = extra.Extra && !ward.supplies[0].Extra; bot.Respawn(m.arena.SpawnPoint(bot.team == m.AttackingTeam, bot.slot), 0); Hush(m);
                check("M245", "六种装置按 G 能玩（V44），冷却中不提示；电脑不会去按；与补给重叠时补给优先", ok == 6 && none && order, $"可玩 {ok}/6 {bad}，电脑不用={none}，补给优先={order}");
            }
            // M246 扭蛋：7 次集齐、收尾干净
            {
                StreetToy.ResetAll(); yield return null; yield return null; StreetToy.Prizes.Clear(); var t = Find(Fun.Gacha); int kids = t.transform.childCount; Time.timeScale = 4; bool shown = false;
                for (int i = 0; i < StreetToy.PrizeKinds; i++) { yield return Until(() => t.Ready, 8); t.Play(p); yield return new WaitForSeconds(2.4f); shown |= t.transform.childCount == kids + 2; }
                yield return Until(() => !t.Playing, 6); yield return null; Time.timeScale = 1; check("M246", "扭蛋机（V44）：没集齐前不出重复，7 次集齐 7 个玩偶；演完不留东西", StreetToy.Prizes.Count == 7 && shown && t.transform.childCount == kids, $"玩偶 {StreetToy.Prizes.Count}/7，出现={shown}，剩余子物体 {t.transform.childCount - kids}");
            }
            // M247 木琴：打哪根响哪根
            {
                StreetToy.ResetAll(); var t = Find(Fun.Xylo); int ok = 0; string bad = "";
                for (int i = 0; i < 8; i++) { Face(p, place, t, 2.2f, t.BarPoint(i)); yield return null; float s = Time.time; Shoot(p, t.BarPoint(i), Config.Pistol); float deep = 0; for (float k = 0; k < .15f; k += Time.deltaTime) { yield return null; deep = Mathf.Max(deep, Mathf.Abs(t.BarDip(i))); } bool dip = deep > .01f; if (Sfx.PlayedSince("food_toynote" + i, s) && dip) ok++; else bad += i + " "; yield return new WaitForSeconds(.1f); }
                check("M247", "饼干木琴（V44）：打中哪根琴键就响哪个音，琴键下沉", ok == 8, $"正确 {ok}/8 {bad}");
            }
            // M248 打靶：三只全倒再站起来
            {
                StreetToy.ResetAll(); var t = Find(Fun.Duck); var a = new List<int>();
                for (int i = 0; i < 3; i++) { Face(p, place, t, 2.4f, t.DuckPoint(i)); yield return null; Shoot(p, t.DuckPoint(i), Config.Pistol); a.Add(t.DucksDown); yield return new WaitForSeconds(.12f); }
                yield return new WaitForSeconds(2.2f); check("M248", "小鸭打靶（V44）：打哪只倒哪只，三只全倒后 2 s 内重新站起", a[0] == 1 && a[1] == 2 && a[2] == 3 && t.DucksDown == 0, $"倒下 {a[0]} → {a[1]} → {a[2]}，复位后 {t.DucksDown}");
            }
            // M249 气球：不挡子弹、能打爆、回合复位
            {
                StreetToy.ResetAll(); int all = StreetBalloons.Count, cols = 0; var b = StreetBalloons.Near(Find(Fun.None).transform.position); foreach (var x in UnityEngine.Object.FindObjectsOfType<StreetBalloons>()) cols += x.GetComponentsInChildren<Collider>().Length;
                Vector3 q = b.Point(1); int up = StreetBalloons.Up; StreetBalloons.Sweep(q + Vector3.back * 3, q + Vector3.forward * 3); int popped = up - StreetBalloons.Up; StreetBalloons.Blast(q, 4); int left = StreetBalloons.Up; StreetToy.ResetAll(); yield return null;
                check("M249", "气球（V44）：19 串 57 个，没有碰撞体；子弹和爆炸能打爆，新回合重新吹起", all == 57 && cols == 0 && up == 57 && popped >= 1 && left < up - popped + 1 && StreetBalloons.Up == 57, $"气球 {all}，碰撞体 {cols}，一枪爆 {popped}，爆炸后剩 {left}，复位 {StreetBalloons.Up}");
            }
            // M250 爆炸波及 + 平底锅 + 不伤人不给东西
            {
                StreetToy.ResetAll(); var t = Find(Fun.Jack); Face(p, place, t, .7f, t.transform.position + Vector3.up * .8f); yield return null; float hp = p.hp; int pocket = p.pocket, before = StreetToy.Played;
                yield return new WaitForSeconds(.8f); bool someone = p.Melee(); bool slap = StreetToy.Played == before + 1; yield return new WaitForSeconds(3.2f); int r = StreetToy.Reacted; HitFeel.Blast(t.transform.position + Vector3.up * .5f, 4f); int near = StreetToy.Reacted - r; yield return null;
                check("M250", "平底锅拍、爆炸波及都有反应（V44）；装置不加血、不给道具", slap && !someone && near >= 1 && t.Playing && p.hp == hp && p.pocket == pocket, $"拍响={slap}，爆炸波及 {near} 件，生命 {hp:0}→{p.hp:0}，口袋 {pocket}→{p.pocket}");
            }
            // M251 旧图：装置、汽水桶、冰柜、爆米花机
            {
                StreetToy.ResetAll(); m.SwitchSession(GameMode.FFA); yield return null; yield return null; int toys = StreetToy.All.Count, kegs = 0, props = 0, free = 0, legacyLook = 0;
                foreach (var t in StreetToy.All) { bool clear = true; foreach (var c in Physics.OverlapBox(t.transform.position + Vector3.up * (t.size.y * .5f + .1f), new Vector3(t.size.x * .42f, t.size.y * .4f, t.size.z * .42f), t.transform.rotation, ~0, QueryTriggerInteraction.Ignore)) if (c.transform != t.transform && !c.GetComponentInParent<Fighter>()) clear = false; if (clear) free++; }
                foreach (var b in m.arena.barrels) if (b.Dressed) { kegs++; foreach (var r in b.GetComponentsInChildren<MeshRenderer>()) if (r.enabled) legacyLook++; }
                foreach (var s in V24.Props) if (s.GetComponentsInChildren<Transform>(true).Length > 2 && (s.transform.Find("外观/Toy44Freezer") || s.transform.Find("外观/Toy44Popcorn"))) props++;
                check("M251", "旧图（V44）：装置贴墙放且不与别的物件重叠；爆炸桶、冰柜、爆米花机全部换新外观", toys >= 5 && free == toys && kegs == m.arena.barrels.Count && legacyLook == 0 && props == V24.Props.Count && props > 0, $"装置 {toys}（无重叠 {free}），汽水桶 {kegs}/{m.arena.barrels.Count}，冰柜/爆米花机 {props}/{V24.Props.Count}，气球 {StreetBalloons.Count}");
            }
            GameSettings.LowMotion = calm; m.SwitchSession(GameMode.Bomb); yield return null; yield return null; TwinWard.LegacyFixture = legacy; if (legacy) { TwinWard.Select(GameMode.Bomb); yield return null; }
            p = m.player; if (p) p.scripted = false;
        }

        public static IEnumerator Shots(string dir, Func<string, IEnumerator> grab, Action<Fighter, Vector3, float> place)
        {
            var m = Match.I; TwinWard.LegacyFixture = false; m.SwitchSession(GameMode.FFA); yield return null; m.SwitchSession(GameMode.Bomb); yield return null; yield return null; m.phase = Phase.Live; m.liveStartedAt = Time.time; m.roundClock = Config.RoundTime; m.arena.SetSpawnBarriers(false); Hush(m); var p = m.player; FoodTips.AutoEnabled = false;
            string F(string n) => System.IO.Path.Combine(dir, n + ".png"); int id = 850;
            foreach (var (k, wait) in new[] { (Fun.Gacha, 2.3f), (Fun.Popcorn, .9f), (Fun.Jack, .75f), (Fun.Fizz, 1.1f), (Fun.Xylo, .8f), (Fun.Duck, .5f) })
            {
                var t = Find(k); Face(p, place, t, 2.3f, t.transform.position + Vector3.up * (k == Fun.Jack || k == Fun.Fizz ? 1.3f : .95f)); m.ui.ClearBanner(); yield return new WaitForSeconds(.5f); yield return grab(F(id++ + "_" + k + "_Idle"));
                t.Nudge(p.AimDir, 1); t.Play(p); if (k == Fun.Duck) { yield return new WaitForSeconds(.3f); for (int i = 0; i < 2; i++) Shoot(p, t.DuckPoint(i), Config.Pistol); yield return new WaitForSeconds(.12f); } else yield return new WaitForSeconds(wait); yield return grab(F(id++ + "_" + k + "_Play"));
            }
            foreach (var (n, back) in new[] { (0, 5f), (46, 6f), (84, 5f) })
            {
                var t = StreetToy.All.Find(x => x.name.StartsWith("陈列 " + n + " ")); Face(p, place, t, back, t.transform.position + Vector3.up * 2f); yield return new WaitForSeconds(.4f); yield return grab(F(id++ + "_Balloon"));
                if (n == 0) { var b = StreetBalloons.Near(t.transform.position); Vector3 q = b.Point(0); StreetBalloons.Sweep(q - p.AimDir * .5f, q + p.AimDir * .5f); yield return new WaitForSeconds(.07f); yield return grab(F(id++ + "_BalloonPop")); }
            }
            m.SwitchSession(GameMode.FFA); yield return null; yield return null; m.phase = Phase.Live; Hush(m); p = m.player; FoodTips.AutoEnabled = false; id = 870;
            foreach (var t in StreetToy.All.ToArray()) { if (id > 873) break; Face(p, place, t, 3f, t.transform.position + Vector3.up); yield return new WaitForSeconds(.4f); yield return grab(F(id++ + "_Old_" + t.kind)); }
            id = 874; var seen = new HashSet<ShootProp.Kind>();
            foreach (var s in V24.Props)
            {
                if (!seen.Add(s.kind)) continue; place(p, s.transform.position + s.transform.forward * 3.2f + Vector3.up * .1f, s.transform.eulerAngles.y + 180); p.pitch = 8; yield return new WaitForSeconds(.4f); yield return grab(F(id++ + "_" + s.kind)); s.TakeDamage(999, p, false); yield return new WaitForSeconds(.3f); yield return grab(F(id++ + "_" + s.kind + "_Break"));
            }
            var keg = m.arena.barrels[0]; Vector3 kp = keg.transform.position; for (int i = 0; i < 12; i++) { Vector3 d = Quaternion.Euler(0, i * 30, 0) * Vector3.forward; if (!Physics.Raycast(kp + Vector3.up * .8f + d * .5f, d, 3.4f, ~0, QueryTriggerInteraction.Ignore)) { place(p, kp + d * 3 + Vector3.up * .1f, i * 30 + 180); break; } }
            p.pitch = 14; yield return new WaitForSeconds(.4f); yield return grab(F(id++ + "_Keg")); keg.TakeDamage(99, p, false); yield return new WaitForSeconds(.35f); yield return grab(F(id++ + "_KegFuse"));
        }
    }
}
