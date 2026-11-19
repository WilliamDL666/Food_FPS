using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace NeonSiege
{
    // ================================================================ V27 自动化测试（M129 起）：平衡 —— FS-12 / 电脑躲炸弹 / 玩家炸弹警告
    public static class V27Tests
    {
        static System.Action<string, string, bool, string> Check;
        static void Place(Fighter f, Vector3 p, float yaw)
        {
            f.StopMantle(); f.botMove = Vector3.zero; f.botSprint = false; f.botTrigger = false;
            f.cc.enabled = false; f.transform.position = p; f.cc.enabled = true;
            f.yaw = yaw; f.pitch = 0; f.transform.rotation = Quaternion.Euler(0, yaw, 0); f.velocity = Vector3.zero;
        }
        static void Hush(Fighter f) { var b = f.GetComponent<Bot>(); if (b != null) b.enabled = false; f.botMove = Vector3.zero; f.botSprint = f.botCrouch = f.botAim = f.botTrigger = false; f.botUse = false; }
        static Fighter Npc(int team, int index) { int i = 0; foreach (var f in Match.I.fighters) if (f.team == team && !f.human && i++ == index) return f; return null; }
        static void Park(Fighter f) { var m = Match.I; f.Respawn(m.arena.SpawnPoint(f.team == m.AttackingTeam, f.slot), 0); Hush(f); }
        static WeaponSpec Gun(string id) { foreach (var w in Config.Arsenal) if (w.id == id) return w; return null; }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }

        public static IEnumerator Run(System.Action<string, string, bool, string> check)
        {
            Check = check;
            var m = Match.I; var p = m.player;
            m.phase = Phase.Live; m.roundClock = Config.RoundTime;
            FoodTips.AutoEnabled = false; Skills.ClearRound();
            foreach (var f in m.fighters) { Hush(f); Park(f); }
            if (p != null) p.scripted = true;
            yield return null;

            // ---------------- M129：FS-12 近身两枪
            {
                var w = Gun("FS-12"); string s = "没找到 FS-12"; bool ok = false;
                if (w != null)
                {
                    float t4 = Ballistics.Ttk(w, 3, 2, 4f, HitPart.Chest, out int n4), t8 = Ballistics.Ttk(w, 3, 2, 8f, HitPart.Chest, out int n8);
                    Ballistics.Ttk(w, 3, 2, 18f, HitPart.Chest, out int n18);
                    var ar = Gun("AR-9"); float tar = ar != null ? Ballistics.Ttk(ar, 3, 2, 8f, HitPart.Chest, out _) : 0;
                    ok = n4 <= 2 && n8 <= 2 && t8 <= .8f && n18 >= 4 && w.fullRange <= 10f;
                    s = "3 级甲打胸：4 m " + n4 + " 发 / " + t4.ToString("0.00") + " s，8 m " + n8 + " 发 / " + t8.ToString("0.00") + " s，18 m " + n18 + " 发（AR-9 8 m " + tar.ToString("0.00") + " s）；伤害 " + w.bodyDamage + "×" + w.pellets + " 射速 " + w.rpm + " 穿透 " + w.pen + " 满伤 " + w.fullRange + " m";
                }
                Check("M129", "FS-12 平衡（V27）：9 m 内两枪击杀（≤ 0.8 s），18 m 外 ≥ 4 枪（保持近身定位）", ok, s);
            }

            // ---------------- M130：电脑躲炸弹
            {
                var A = Npc(m.AttackingTeam, 0); var D = Npc(m.DefendingTeam, 0);
                bool attFlee = false, attStay = false, defStay = false, defFlee = false; string s = "";
                var oldBomb = m.bomb; var oldPos = m.bombPos; int oldSite = m.plantedSite; float oldT = m.bombTimer;
                if (A != null && D != null)
                {
                    Vector3 bp = Arena.SiteA; if (NavMesh.SamplePosition(bp, out NavMeshHit bh, 3f, NavMesh.AllAreas)) bp = bh.position;
                    m.bombPos = bp; m.plantedSite = 0; m.bomb = BombState.Planted; m.defuser = null;
                    // 攻方：剩 4.5 s → 往外跑
                    Place(A, bp + Vector3.right * 4f, 0); A.GetComponent<Bot>().enabled = true;
                    m.bombTimer = 4.5f; float d0 = Flat(A.transform.position, bp);
                    yield return new WaitForSeconds(1f);
                    float d1 = Flat(A.transform.position, bp); attFlee = d1 > d0 + 2f; s += "攻方 " + d0.ToString("0") + " → " + d1.ToString("0") + " m；";
                    Hush(A);
                    // 攻方：剩 4.5 s，但守方正在拆、还差 2 s 就拆完 → 不撤
                    Place(A, bp + Vector3.right * 4f, 0); m.defuser = D; D.bombBusy = true; m.defuseProgress = Config.DefuseTime - 2f; m.bombTimer = 4.5f;
                    Place(D, bp + Vector3.left * 1f, 0); D.botUse = true; A.GetComponent<Bot>().enabled = true; d0 = Flat(A.transform.position, bp);
                    yield return new WaitForSeconds(.6f);
                    d1 = Flat(A.transform.position, bp); attStay = d1 < d0 + 1.5f; s += "有人在拆 " + d0.ToString("0") + " → " + d1.ToString("0") + " m；";
                    Hush(A); Park(A); m.defuser = null; m.defuseProgress = 0; D.bombBusy = false;
                    // 守方：剩 20 s，离 3 m → 去拆（不跑）
                    Place(D, bp + Vector3.left * 3f, 0); D.GetComponent<Bot>().enabled = true;
                    m.bombTimer = 20f; d0 = Flat(D.transform.position, bp);
                    yield return new WaitForSeconds(.8f);
                    d1 = Flat(D.transform.position, bp); defStay = d1 <= d0 + .3f; s += "守方剩 20 s " + d0.ToString("0.0") + " → " + d1.ToString("0.0") + " m；";
                    Hush(D); m.defuser = null; m.defuseProgress = 0; D.bombBusy = false;
                    // 守方：剩 4.5 s（拆要 6 s）→ 跑
                    Place(D, bp + Vector3.left * 3f, 0); D.GetComponent<Bot>().enabled = true;
                    m.bombTimer = 4.5f; d0 = Flat(D.transform.position, bp);
                    yield return new WaitForSeconds(1f);
                    d1 = Flat(D.transform.position, bp); defFlee = d1 > d0 + 2f; s += "守方剩 4.5 s " + d0.ToString("0") + " → " + d1.ToString("0") + " m";
                    Hush(D); m.defuser = null; m.defuseProgress = 0; D.bombBusy = false; Park(D);
                }
                m.bomb = oldBomb; m.bombPos = oldPos; m.plantedSite = oldSite; m.bombTimer = oldT > 0 ? oldT : Config.BombTimer;
                Check("M130", "电脑躲炸弹（V27）：攻方剩 ≤ " + Bot.FleeAttackerAt + " s 撤出 " + Config.BombBlastRadius + " m（对面正在拆且拆得完就留下打断）；守方赶不上拆（拆 " + Config.DefuseTime + " s）就撤，赶得上就去拆", attFlee && attStay && defStay && defFlee, s);
            }

            // ---------------- M131：玩家炸弹警告
            {
                bool on = false, offFar = false, offEarly = false; string s = "";
                var oldBomb = m.bomb; var oldPos = m.bombPos; float oldT = m.bombTimer;
                if (p != null)
                {
                    Vector3 bp = Arena.SiteB; m.bombPos = bp; m.bomb = BombState.Planted;
                    Place(p, bp + Vector3.right * 6f, 0); m.bombTimer = 8f; yield return null;
                    on = V27Hud.Warn(p, out float l1, out float t1); s += "6 m / 8 s：" + on + "（还差 " + t1.ToString("0") + " m）；";
                    Place(p, bp + Vector3.right * (Config.BombBlastRadius + 3f), 0); yield return null;
                    offFar = !V27Hud.Warn(p, out _, out _); s += "范围外不警告=" + offFar + "；";
                    Place(p, bp + Vector3.right * 6f, 0); m.bombTimer = 25f; yield return null;
                    offEarly = !V27Hud.Warn(p, out _, out _); s += "剩 25 s 不警告=" + offEarly;
                    Park(p);
                }
                m.bomb = oldBomb; m.bombPos = oldPos; m.bombTimer = oldT > 0 ? oldT : Config.BombTimer;
                Check("M131", "炸弹警告（V27）：炸弹剩 ≤ " + V27Hud.WarnAt + " s 且人在 " + Config.BombBlastRadius + " m 内 → 屏幕中上方\"快跑！\"+ 倒计时 + 还差几米，四边红色脉冲", on && offFar && offEarly, s);
            }

            // ---------------- 收尾
            Skills.ClearRound(); FoodTips.AutoEnabled = true;
            if (p != null) { p.scripted = false; Hush(p); }
            foreach (var f in m.fighters) Park(f);
            m.roundClock = Config.RoundTime; m.phase = Phase.Live;
            yield return null;
        }
    
        // ================================================================ V27 截图 145：炸弹警告
        public static IEnumerator Shots(string dir, System.Func<string, IEnumerator> Grab)
        {
            var m = Match.I; var p = m.player; if (p == null || p.cam == null) yield break;
            HudCaptureBegin.Allow = true; m.phase = Phase.Live; m.roundClock = Config.RoundTime; m.ui.ClearBanner();
            var oldBomb = m.bomb; var oldPos = m.bombPos; float oldT = m.bombTimer; int oldSite = m.plantedSite;
            Vector3 bp = Arena.SiteB; if (NavMesh.SamplePosition(bp, out NavMeshHit bh, 3f, NavMesh.AllAreas)) bp = bh.position;
            m.bombPos = bp; m.plantedSite = 1; m.bomb = BombState.Planted; m.bombTimer = 6.5f;
            p.scripted = true; Place(p, bp + new Vector3(-7f, .05f, 0), 90); p.enabled = true; p.AttachCamera();
            yield return new WaitForSeconds(.4f);
            yield return Grab(System.IO.Path.Combine(dir, "145_bomb_warning.png"));
            m.bomb = oldBomb; m.bombPos = oldPos; m.plantedSite = oldSite; m.bombTimer = oldT > 0 ? oldT : Config.BombTimer;
            p.scripted = false; Park(p); yield return null;
        }
    }
}
