using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NeonSiege
{
    // ================================================================ V30 自动化测试：M140 监控道具、M141 道具随机位置
    public static class V30Tests
    {
        static void Place(Fighter f, Vector3 p, float yaw)
        {
            f.StopMantle(); f.botMove = Vector3.zero; f.botSprint = false; f.botTrigger = false;
            f.cc.enabled = false; f.transform.position = p; f.cc.enabled = true;
            f.yaw = yaw; f.pitch = 0; f.transform.rotation = Quaternion.Euler(0, yaw, 0); f.velocity = Vector3.zero;
        }
        static void Hush(Fighter f) { var b = f.GetComponent<Bot>(); if (b != null) b.enabled = false; f.botMove = Vector3.zero; f.botSprint = f.botCrouch = f.botAim = f.botTrigger = false; f.botUse = false; }
        static Fighter Npc(int team, int index) { int i = 0; foreach (var f in Match.I.fighters) if (f.team == team && !f.human && i++ == index) return f; return null; }

        public static IEnumerator Run(System.Action<string, string, bool, string> Check)
        {
            var m = Match.I; var p = m.player; var ar = m.arena;
            if (!V30.On || p == null) { Check("M140", "监控道具（需要美食模式）", false, "不是美食模式"); Check("M141", "道具随机位置（需要美食模式）", false, "不是美食模式"); yield break; }
            m.phase = Phase.Live; m.roundClock = Config.RoundTime;

            // ---------------- M140：监控道具 —— 捡 → 放 → 归自己队 → 扫到敌人给自己队透视 → 队友打不坏 / 敌人一枪打掉 → 阵亡掉落
            {
                V30.ClearCams();
                Vector3 at = new Vector3(16, .05f, -6); if (NavMesh.SamplePosition(at, out NavMeshHit nh, 2f, NavMesh.AllAreas)) at = nh.position + Vector3.up * .05f;
                var foe = Npc(1 - p.team, 0); var mate = Npc(p.team, 0);
                if (foe != null) Hush(foe); if (mate != null) Hush(mate);
                p.scripted = true;
                Place(p, at + new Vector3(0, 0, -4f), 0); yield return null;
                var pk = CamPickup.Spawn(at); yield return new WaitForSeconds(.7f);
                Place(p, at, 0); yield return new WaitForSeconds(.3f);
                bool picked = V30.Has(p) && pk == null;
                // 朝东北空地放（地上支架）
                var cam = V30.Place(p, 90f); yield return null;
                bool placed = cam != null && ar.cams.Contains(cam) && cam.Team == p.team && cam.placed && cam.Working && !V30.Has(p);
                bool spotted = false, ownOnly = false;
                if (cam != null && foe != null)
                {
                    Vector3 fw = Quaternion.Euler(0, cam.yawCenter, 0) * Vector3.forward;
                    Place(foe, Skills.GroundAt(cam.transform.position + fw * 7f + Vector3.up), cam.yawCenter + 180f);
                    for (float t = 0; t < 4f && !spotted; t += .1f) { yield return new WaitForSeconds(.1f); spotted = Time.time < foe.revealedUntil && V25.SpottedFor(foe, p.team, 1f); }
                    ownOnly = !V25.SpottedFor(foe, foe.team, 1f);
                }
                bool mateSafe = false, foeBreaks = false;
                if (cam != null)
                {
                    if (mate != null) { cam.TakeDamage(999, mate, false); mateSafe = cam.Working; }
                    if (foe != null) { cam.TakeDamage(999, foe, false); foeBreaks = !cam.Working; }
                }
                bool drop = false;
                if (foe != null)
                {
                    int live0 = CamPickup.Live.Count; V30.Give(foe); foe.alive = false; yield return null; yield return null;
                    drop = !V30.Has(foe) && CamPickup.Live.Count == live0 + 1;
                    foe.Respawn(m.arena.SpawnPoint(foe.team == m.AttackingTeam, foe.slot), 0); Hush(foe);
                }
                p.scripted = false;
                var spots = V30.PickCamSpots(3, new System.Random(7)); bool fair = spots.Count == 3;
                foreach (var q in spots) if (Mathf.Abs(q.x) > 22.5f) fair = false;
                V30.ClearCams();
                bool ok = picked && placed && spotted && ownOnly && mateSafe && foeBreaks && drop && fair;
                Check("M140", "监控道具（V30）：走过去自动捡（每人 1 个）→ 按 6 放下，归放置者的队伍 → 扫到敌人只给自己队透视 + 红点 → 队友打不坏、敌人一枪打掉 → 带着阵亡掉在原地；每回合 3 个刷在中路（|x| ≤ 22）",
                    ok, "捡=" + picked + " 放下归己方=" + placed + " 扫到给己方=" + spotted + " 不给对面=" + ownOnly + " 队友打不坏=" + mateSafe + " 敌人打掉=" + foeBreaks + " 阵亡掉落=" + drop + " 刷点在中路=" + fair + "（候选刷点 " + V30.CamSpots.Count + " 个）");
            }

            // ---------------- M141：道具随机位置 —— 四类道具都有候选点；换位后能走、不重叠、两次结果不一样；能还原
            {
                var groups = new Dictionary<string, int>(); int multi = 0;
                foreach (var s in V30.Slots) { groups[s.group] = (groups.TryGetValue(s.group, out int g) ? g : 0) + 1; if (s.cand.Count >= 3) multi++; }
                var first = new List<Vector3>();
                int moved = V30.Shuffle(); foreach (var s in V30.Slots) first.Add(s.t.position);
                bool onNav = true; int tooClose = 0; var off = new List<string>();
                for (int i = 0; i < V30.Slots.Count; i++)
                {
                    var a = V30.Slots[i]; if (Links.Flat(a.t.position, a.home) > .3f && !NavMesh.SamplePosition(a.t.position, out NavMeshHit h, 1.2f, NavMesh.AllAreas)) { onNav = false; off.Add(a.group + a.t.position.ToString("0")); }   // 原位本来就不在网格上的（比如贴墙的大件）不算
                    for (int j = i + 1; j < V30.Slots.Count; j++) if (Links.Flat(a.t.position, V30.Slots[j].t.position) < .9f) tooClose++;
                }
                V30.Shuffle(); int diff = 0; for (int i = 0; i < V30.Slots.Count; i++) if (Links.Flat(first[i], V30.Slots[i].t.position) > .3f) diff++;
                V30.Restore(); bool restored = true; foreach (var s in V30.Slots) if (Links.Flat(s.t.position, s.home) > .05f) restored = false;
                int n = V30.Slots.Count;
                bool allGroups = groups.ContainsKey("食材") && groups.ContainsKey("零食") && groups.ContainsKey("可射爆") && groups.ContainsKey("蒸汽阀") && groups.ContainsKey("曼妥思") && groups.ContainsKey("厨房");
                bool ok = allGroups && n > 0 && multi >= n * .8f && moved >= n * .5f && diff >= n * .4f && onNav && tooClose == 0 && restored;
                var sb = new System.Text.StringBuilder(); foreach (var kv in groups) sb.Append(kv.Key).Append(kv.Value).Append(' ');
                Check("M141", "道具随机位置（V30）：食材 / 零食 / 可射爆 / 蒸汽阀 / 曼妥思 / 厨房都有候选点（≥ 80% 的道具有 3 个以上）；每回合换位 ≥ 50%，换完都在寻路网格上、互不重叠，两次结果不一样；能还原",
                    ok, sb.ToString().Trim() + " · 共 " + n + " 个，3+ 候选 " + multi + "，换位 " + moved + "，两次不同 " + diff + "，在网格上=" + onNav + (off.Count > 0 ? "（" + string.Join(" ", off) + "）" : "") + "，重叠 " + tooClose + "，还原=" + restored);
            }
            // 针对候选点耗尽、直接回退到已占原位的情况，测试后归还随机序列与回合计数。
            var prevRng=V30.Rng;int priorShuffles=V30.Shuffles;
            float closest=float.MaxValue;int overlaps=0;
            try
            {
                V30.Rng=new System.Random(3926);
                for(int trial=0;trial<50;trial++)
                {
                    V30.Shuffle();
                    for(int i=0;i<V30.Slots.Count;i++)
                    for(int j=i+1;j<V30.Slots.Count;j++)
                    {
                        float d=Links.Flat(V30.Slots[i].t.position,V30.Slots[j].t.position);
                        closest=Mathf.Min(closest,d);
                        if(d<.9f)overlaps++;
                    }
                }
            }
            finally{V30.Restore();V30.Rng=prevRng;V30.Shuffles=priorShuffles;}
            Check("M177","连续 50 次道具换位不重叠",V30.Slots.Count>1 && overlaps==0,$"道具 {V30.Slots.Count}，最小间距 {closest:F3}，重叠 {overlaps}");
        }
    }
}
