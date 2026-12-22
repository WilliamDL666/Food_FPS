using UnityEngine;

namespace NeonSiege
{
    public partial class GameUI
    {
        // One lobby transition per frame. Do not tear down an IMGUI tree during MouseUp.
        bool lobbyPending;
        GameMode nextMode;
        GameMode? returnMode;
        bool enterTutorial,enterWalk;
        GameMode LobbyMode => lobbyPending ? nextMode : Match.Mode;

        void QueueLobby(GameMode which, bool returning)
        {
            if (lobbyPending || (!returning && which==Match.Mode)) return;
            nextMode=which;
            lobbyPending=true;
        }

        internal void StartNightWalk()
        {
            if (lobbyPending || game.stroll || tour || game.autoplay) return;
            returnMode=Match.Mode;
            enterWalk=true;
            QueueLobby(GameMode.Bomb,true);
        }

        void EnterLobby()
        {
            lobbyPending=false;
            started=pickingMode=openingPick=fullReceipt=false;
            overlay=returnTo=Overlay.Menu;
            FoodHud.showCollection=false;
            TuningPanel.Open=false;
            bannerUntil=toastUntil=0;
            boughtAt=-10; shopNotice="";
            toyPick=-1; DropCounter();
            Time.timeScale=1;
            ShowCursor(true);
            if (!enterTutorial && !enterWalk) returnMode=null;
            game.SwitchSession(nextMode);
            if (enterWalk)
            {
                enterWalk=false;
                if (TwinWard.Active) HarbourWalk.Open(game,false);
                else { returnMode=null; Toast("双环街区资源未加载"); }
            }
            else if (enterTutorial)
            {
                enterTutorial=false;
                BeginTutorial();
            }
        }
    }

    public partial class Match
    {
        // All five modes use the same baked arena. Keep the camera, UI and world,
        // replace only match-owned objects and use the normal first-round setup.
        internal void SwitchSession(GameMode next)
        {
            float began=Time.realtimeSinceStartup;
            phase=Phase.Prep;
            hitstopUntil=0; liveStartedAt=0;
            if (stroll) { stroll.enabled=false; Destroy(stroll); stroll=null; }
            if (Tutorial.Runner) Tutorial.Runner.Leave();
            if (Mode==GameMode.Range) Range.Leave();
            foreach (var pot in CookPot.Pots)
                if (pot) { pot.gameObject.SetActive(false); Destroy(pot.gameObject); }
            CookPot.Clear();
            foreach (var transient in FindObjectsOfType<Grenade>())
            {
                transient.gameObject.SetActive(false);
                Destroy(transient.gameObject);
            }
            if (bombObject) { bombObject.gameObject.SetActive(false); Destroy(bombObject.gameObject); }
            bombObject=null; BombCarrier=planter=defuser=null;
            plantProgress=defuseProgress=bombTimer=0;
            plantedSite=-1; bombPos=Vector3.zero; bomb=BombState.Carried;
            specVel=Vector3.zero; specIndex=0; eliminationCheck=defendersWipedAnnounced=false;
            lastRoundWinner=-1; lastRoundResult=lastRoundReason="";
            feed.Clear();
            stillFrom.Clear(); stillSince.Clear(); stuckFlag.Clear(); rotated.Clear();
            JumpPad.ResetRoster(); HotpotHazard.ResetRoster(); MapUI.ResetRoster();
            NoiseField.ResetRoster(); LinkPlus.LastColaHits.Clear();
            Links.lastBy=null; Links.lastAt=-9;
            V25.ResetSession(); Fx.shake=0;
            FoodTips.ResetSession();
            foreach (var f in fighters) if (f) f.RetireFromMatch();
            fighters.Clear(); player=null;
            Mode=next;
            TwinWard.Select(next);
            CreateTeams();
            StartMatch();
            if(player)player.SetViewModelVisible(false);
            LogSession("lobby", (Time.realtimeSinceStartup-began)*1000);
        }

        internal void LogSession(string action,float ms=0)
        {
            if (!testMode && !autoplay && Arg("-neonModeShots")) StartCoroutine(CaptureTransition(action));
            Debug.Log($"NEON_SESSION {action} mode={Mode} count={fighters.Count} human={(player && player.human)} phase={phase} screen={ui.OverlayName} pots={(CookPot.Pots[0]?1:0)+(CookPot.Pots[1]?1:0)} lanes={Range.Lanes.Count} timeScale={Time.timeScale:0.##} ms={ms:0.0}");
        }

        System.Collections.IEnumerator CaptureTransition(string action)
        {
            var file = $"mode_{Time.frameCount:D6}_{Mode}_{action}.png";
            yield return null; yield return null;
            var dir = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Screenshots");
            System.IO.Directory.CreateDirectory(dir);
            yield return PlaytestRunner.Grab(System.IO.Path.Combine(dir, file));
        }
    }
}
