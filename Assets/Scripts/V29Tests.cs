using System.Collections;
using UnityEngine;

namespace NeonSiege
{
    // ================================================================ V29：界面"甜品店招牌"风格 —— 截图 200–211 + 测试 M139
    public static class V29Tests
    {
        public static IEnumerator Shots(string dir, System.Func<string, IEnumerator> Grab)
        {
            var m = Match.I; var p = m.player; var ui = m.ui; if (ui == null) yield break;
            string F(string n) => System.IO.Path.Combine(dir, n + ".png");
            // ---- 菜单类
            ui.preview = 1; for (int i = 0; i < 3; i++) yield return null; yield return Grab(F("200_ui_menu"));
            if (Candy.On && System.Environment.CommandLine.Contains("-neonToys"))
            {
                var street=ui.OpenLane(true);
                if(street)
                {
                    yield return new WaitForSecondsRealtime(.42f);
                    yield return Grab(F("236_street_3d"));
                    street.Frame(new Vector3(-.87f,1.8f,-10.45f),146,2);
                    yield return null;
                    yield return Grab(F("237_street_shop"));
                    street.Frame(new Vector3(1.33f,1.8f,-13.66f),216,3);
                    yield return null;
                    yield return Grab(F("238_street_tea"));
                    street.ResetView();
                    street.clean=false;
                    yield return null;
                    yield return Grab(F("241_street_keys"));
                }
                ui.ExitLane();
                yield return null;
            }
            if (Candy.On) { ui.preview = 4; yield return null; yield return Grab(F("227_ui_modes")); }
            if (Candy.On)
            {
                ui.preview = 1; FoodHud.showCollection = true;
                yield return null; yield return Grab(F("228_ui_collection")); FoodHud.showCollection = false;
            }
            ui.preview = 2; yield return null; yield return Grab(F("201_ui_settings"));
            ui.preview = 3; ui.helpTab = 0; yield return null; yield return Grab(F("202_ui_help"));
            if (ToonAssets.Available) { ui.helpTab = 3; yield return null; yield return Grab(F("203_ui_help_hero")); ui.helpTab = 0; }
            ui.preview = 0; if (p != null) p.SetViewModelVisible(true);
            m.phase = Phase.Live; m.roundClock = Config.RoundTime; ui.ClearBanner();
            ui.PreviewPause(true); yield return null; yield return Grab(F("204_ui_pause")); ui.PreviewPause(false);
            if (p == null) yield break;
            // ---- 战斗 HUD：开局横幅 + 击杀消息 + 提示卡
            p.scripted = true;
            ui.ForceBanner("进攻方", "把点火蛋糕放到 A 或 B 点", new Color(1f, .5f, .2f));
            m.Feed("蓝队 猎隼 用 AR-9 淘汰了 红队 铁幕"); m.Feed("★ 联动！威化坡道", Links.Gold);
            FoodTips.Trigger("enemy_mustard");
            yield return new WaitForSeconds(.8f); yield return Grab(F("205_ui_hud"));
            ui.ClearBanner();
            // ---- 计分板 / 选英雄 / 买枪 / 大地图
            ui.ForceOverlay("Scoreboard"); yield return null; yield return Grab(F("206_ui_scoreboard"));
            m.phase = Phase.Prep; m.phaseTimer = 14;
            ui.ForceOverlay("HeroSelect"); yield return null; yield return Grab(F("207_ui_heroselect"));
            ui.ForceOverlay("Buy"); yield return null; yield return Grab(F("208_ui_buy"));
            m.phase = Phase.Live;
            ui.ForceOverlay("Map"); yield return null; yield return Grab(F("209_ui_map"));
            ui.ForceOverlay("");
            // ---- 回合战报
            {
                int r = m.round;
                V25.Kills.Add(new V25.KillRow { round = r, killer = "猎隼", victim = "铁幕", weapon = "AR-9", part = "胸", dist = 22f, ttk = .52f, killerTeam = m.AttackingTeam, victimTeam = m.DefendingTeam });
                V25.Kills.Add(new V25.KillRow { round = r, killer = "铁幕", victim = "猎隼", weapon = "DMR-3", part = "头", head = true, dist = 41f, ttk = .2f, killerTeam = m.DefendingTeam, victimTeam = m.AttackingTeam });
                m.lastRoundWinner = m.AttackingTeam; m.lastRoundResult = Config.TeamName(m.AttackingTeam) + " 获胜"; m.lastRoundReason = "全歼对手";
                m.phase = Phase.RoundEnd; V25Hud.ForceReport(r, 2f); yield return new WaitForSeconds(.2f);
                yield return Grab(F("210_ui_report"));
                m.phase = Phase.Live; V25Hud.ForceReport(r, 0f);
            }
            // ---- 整局结算
            m.phase = Phase.MatchEnd; yield return null; yield return Grab(F("211_ui_matchend")); m.phase = Phase.Live;
            // ---- V30：监控道具（地上）+ 放下的监控
            if (V30.On)
            {
                V30.ClearCams(); Vector3 at = Skills.GroundAt(p.transform.position + Quaternion.Euler(0, p.yaw, 0) * Vector3.forward * 3.2f + Vector3.up);
                CamPickup.Spawn(at); p.pitch = 14f; yield return new WaitForSeconds(.5f); yield return Grab(F("212_cam_pickup"));
                V30.ClearCams(); V30.Give(p); p.pitch = 0f; yield return new WaitForSeconds(.3f); yield return Grab(F("213_cam_carry"));
                p.yaw += 25f; V30.Place(p, p.yaw); { var back = Quaternion.Euler(0, p.yaw, 0) * Vector3.back * 2.6f; p.cc.enabled = false; p.transform.position += back; p.cc.enabled = true; } p.pitch = -6f; yield return new WaitForSeconds(.6f); yield return Grab(F("214_cam_placed"));
                p.pitch = 0; V30.ClearCams();
            }
            p.scripted = false;
        }

        // M139（V29.2 莓果夜）：浅色字统一成奶油色，深色字提亮，彩色字保留色相并保证够亮，半透明说明字至少 0.78 不透明
        public static void Check(System.Action<string, string, bool, string> check)
        {
            if (!Candy.On) { check("M139", "V29 界面风格（需要美食模式）", false, "不是美食模式"); return; }
            Color w = Candy.Tone(Color.white), cy = Candy.Tone(new Color(.4f, .95f, 1f)), faint = Candy.Tone(new Color(1f, 1f, 1f, .4f)), dark = Candy.Tone(new Color(.3f, .15f, .1f)), grey = Candy.Tone(new Color(.72f, .82f, .9f));
            Color.RGBToHSV(cy, out float hc, out _, out float vc);
            bool ok = w == Candy.Cream && Mathf.Abs(hc - .52f) < .06f && vc >= .9f && faint.a >= .78f && Candy.Lum(dark) > .5f && Candy.Lum(grey) > .6f && Candy.Lum(Candy.Plum) < .2f;
            check("M139", "界面风格（V29.2 莓果夜）：深紫面板上白字 → 奶油色，浅青保留色相且够亮，冷灰蓝说明字 → 暖淡紫，深色字自动提亮，半透明说明字至少 0.78 不透明（样子看截图 200–211）",
                ok, "白 → " + (w == Candy.Cream ? "奶油" : "其他") + "，浅青色相 " + hc.ToString("0.00") + " 亮度 " + vc.ToString("0.00") + "，淡字透明度 " + faint.a.ToString("0.00") + "，深字提亮到 " + Candy.Lum(dark).ToString("0.00") + "，灰蓝字 → " + Candy.Lum(grey).ToString("0.00") + "；本轮画过卡片 " + Candy.Cards + " 次、按钮 " + Candy.Buttons + " 次");
        }
    }
}
