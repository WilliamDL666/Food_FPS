using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSiege
{
    public partial class GameUI
    {
        // Exercise the lobby path in one process. Starting a new player per mode
        // misses both loss of the runtime bootstrap and stale state on return.
        internal IEnumerator VerifyModeSwitches(System.Action<string, string, bool, string> Check)
        {
            var world = game.arena;
            var camera = Camera.main;
            bool InLobby() => game == Match.I && game.ui == this && game.arena == world && world &&
                camera && Camera.main == camera && game.player && game.player.cam == camera &&
                !started && !lobbyPending && !pickingMode && overlay == Overlay.Menu && !Tutorial.Active &&
                Mathf.Approximately(Time.timeScale, 1f) && game.round == 1;

            BackToMenu(); yield return null; yield return null;
            bool returned = InLobby();
            var original = game.player;
            OpenModes(); PickMode(0);
            yield return null; yield return null;
            Check("M197", "训练营返回大厅，再次选择当前模式", returned && InLobby() && original && game.player == original,
                $"返回 {returned}，保持角色 {game.player == original}，大厅 {InLobby()}");

            int CountClonedOutfits()
            {
                int clones = 0;
                foreach (var mat in Resources.FindObjectsOfTypeAll<Material>())
                    if (mat.name.EndsWith(" (Instance)") &&
                       (mat.name.StartsWith("Character_Main") || mat.name.StartsWith("FPArm_"))) clones++;
                return clones;
            }
            int before = CountClonedOutfits();
            var order = new[] {GameMode.FFA, GameMode.Cook, GameMode.Grow, GameMode.Range, GameMode.Bomb};
            for (int i = 0; i < order.Length; i++)
            {
                var expected = order[i];
                var previous = game.player;
                OpenModes(); PickMode((i+1)%Modes.Length);
                yield return null; yield return null;

                int total = expected == GameMode.Bomb ? 10 : 6;
                int pots = (CookPot.Pots[0] ? 1 : 0) + (CookPot.Pots[1] ? 1 : 0);
                int lanes = Range.Lanes.Count, humans = 0, blue = 0;
                var teams = new HashSet<int>();
                foreach (var f in game.fighters)
                {
                    if (f.human) humans++;
                    if (f.team == 0) blue++;
                    teams.Add(f.team);
                }
                bool solo = expected == GameMode.FFA || expected == GameMode.Grow;
                bool range = expected == GameMode.Range;
                bool retained = InLobby() && Match.Mode == expected && !previous;
                bool roster = humans == 1 && game.player.human && game.fighters.Count == total &&
                    Object.FindObjectsOfType<Fighter>().Length == total && teams.Count == (solo ? 6 : 2) &&
                    blue == (range || solo ? 1 : total/2) && lanes == (range ? 5 : 0) &&
                    pots == (expected == GameMode.Cook ? 2 : 0);

                BeginPlay();
                bool ready = started && overlay == (range ? Overlay.None : Overlay.HeroSelect);
                if (!range) { ConfirmHero(); ready &= overlay == Overlay.Buy; game.phaseTimer = 0f; }
                yield return null; yield return null;
                bool live = game.phase == Phase.Live && overlay == Overlay.None && game.player &&
                    game.player.alive && game.player.gameObject.activeInHierarchy && camera == Camera.main;
                if (expected == GameMode.Cook)
                {
                    game.CookScore(0, Match.CookTarget, "结算页测试");
                    live &= game.phase == Phase.MatchEnd;
                }
                else Pause();
                BackToMenu(); yield return null; yield return null;
                Check("M" + (198 + i), Match.ModeName(expected) + " · 大厅选模式、开局、返回",
                    retained && roster && ready && live && InLobby() && Match.Mode == expected,
                    $"大厅 {retained}，分组 {roster}，真人 {humans}，蓝方 {blue}，锅 {pots}，靶位 {lanes}，准备 {ready}，开局 {live}，返回 {InLobby()}");
                if (!range) continue;

                // The range moves all fighters off the market, so only world geometry can block a spot.
                Physics.SyncTransforms();
                int clear = 0;
                foreach (var at in Match.FFASpawns) if (Match.SoloSpawnClear(at)) clear++;
                bool rejectsIsland = !Match.SoloSpawnClear(new Vector3(-20, .05f, 4.5f));
                Check("M203", "大乱斗与变大 · 避开主街蛋糕摊位和实心障碍", rejectsIsland && clear == Match.FFASpawns.Length,
                    $"候选点可站立 {clear}/{Match.FFASpawns.Length}，旧摊位被排除 {rejectsIsland}");

                StartTutorial(); yield return null; yield return null;
                bool clean = started && Tutorial.Active && Match.Mode == GameMode.Bomb &&
                    Range.Lanes.Count == 0 && camera == Camera.main;
                Pause(); BackToMenu(); yield return null; yield return null;
                bool restored = InLobby() && Match.Mode == GameMode.Range && Range.Lanes.Count == 5;
                Check("M204", "从靶场进入训练营，退出后保留靶场选项", clean && restored, $"独立训练 {clean}，恢复原模式 {restored}");
            }

            bool tracked = JumpPad.All.Count > 0;
            foreach (var pad in JumpPad.All) if (pad && pad.TrackedCount != game.fighters.Count) tracked=false;
            int pans = 0, views = 0;
            foreach (Transform t in camera.transform)
            {
                if (t.name == "平底锅") pans++;
                if (t.name == "第一人称武器") views++;
            }
            int after = CountClonedOutfits();
            Check("M205", "换局后弹床只记录当前角色，镜头挂件和服装材质不累积",
                tracked && views == 1 && pans <= 1 && after <= before,
                $"弹床 {JumpPad.All.Count} 个，记录正确 {tracked}，视角模型 {views}，锅 {pans}，服装副本 {before} → {after}");
        }
    }
}
