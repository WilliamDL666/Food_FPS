using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace NeonSiege
{
    // 主菜单和独立漫游入口共用一套场景。每次只保留当前会话的漫游组件。
    public sealed class HarbourWalk : MonoBehaviour
    {
        Vector3[] Stops={
            new Vector3(-37.16f,.08f,39.32f),new Vector3(-24.75f,.08f,-13.78f),
            new Vector3(-26.32f,.074f,56.42f),new Vector3(-31,.08f,-53.75f),
            new Vector3(-14.16f,.06f,12.65f),new Vector3(-29.7f,.06f,-39.31f)
        };
        float[] Yaw={73,171,98,93,3,181};
        string[] Places={"寿司巷口","草莓穿堂","汽水港","可可工坊","柠檬穿堂","南市后门"};
        Match game;
        Fighter p,friend,guest;
        int stop;
        bool checking,twins;
        internal bool Photo { get; private set; }
        internal int Stop=>stop;
        internal string Place=>Places[stop];
        internal string Ordinal=>(stop+1).ToString("00")+" / "+Stops.Length;
        void TwinStops()
        {
            twins=true;
            Vector3 At(float x,float z)=>new Vector3(x,.08f,z);
            Stops=new[]{
                At(-64.8f,.3f), At(-51,-25), At(-17,-4), At(-10,37), At(29,45),
                At(4,-34), At(35,-40), At(-50,31), At(2,13), At(-65,2)
            };
            Yaw=new float[]{90,95,76,57,22,108,161,0,0,-108};
            Places=new[]{"草莓西站","太妃夹心桥","草莓钟塔","薄荷栈桥","汽水运河",
                         "可可分拣线","巧克力工厂","切片糖果屋","珍珠亭","西站补给柜"};
        }
        void TogglePhoto()
        {
            Photo=!Photo;
            p.SetViewModelVisible(false);
            game.ui.ClearBanner();
        }
        public static void Open(Match m,bool check)
        {
            if(m.stroll||(!Harbour.I&&!TwinWard.Active)||m.autoplay||!m.player||Match.Mode!=GameMode.Bomb)return;
            var walk=m.gameObject.AddComponent<HarbourWalk>();
            m.stroll=walk;
            walk.game=m;walk.checking=check;
            if(TwinWard.Active)walk.TwinStops();
        }
        IEnumerator Start()
        {
            yield return null;
            game.arena.SetSpawnBarriers(false);
            game.phase=Phase.Live;game.liveStartedAt=Time.time;
            game.roundClock=Config.RoundTime;
            game.BombCarrier=null;
            p=game.player;
            foreach(var f in game.fighters)
            {
                if(f==p)continue;
                if(f.TryGetComponent<Bot>(out var bot))bot.enabled=false;
                f.botMove=Vector3.zero;f.botTrigger=f.botUse=false;
                if(twins){f.alive=false;f.gameObject.SetActive(false);continue;}
                if(f.team==p.team&&!friend)friend=f;
                else if(f.team!=p.team&&!guest)guest=f;
            }
            p.LeaveLobbyView();
            game.ui.EnterWalk(checking || game.testMode);
            Visit(0,Role.Falcon);
            if(twins)game.LogSession("stroll");
            if(!checking)yield break;
            gameObject.AddComponent<HudCaptureBegin>();gameObject.AddComponent<HudCaptureEnd>();
            for(int i=0;i<Stops.Length;i++)
            {
                Visit(i,(Role)(i%6));
                yield return new WaitForSeconds(.54f);
                if(twins && Environment.CommandLine.Contains("-neonMeasure"))
                    yield return Measure(i);
                bool standing=p.alive&&Mathf.Abs(p.transform.position.y-Stops[i].y)<.81f&&(p.transform.position-Stops[i]).sqrMagnitude<1.2f;
                Debug.Log($"HARBOUR_WALK {Places[i]} {p.transform.position} {p.role} {standing} {p.Food.UltReady} {game.ui.Started}");
                if(twins || i==0||i==1||i==2)
                {
                    game.ui.ClearBanner();
                    yield return new WaitForSeconds(.19f);
                    string dir=Path.Combine(Application.dataPath,"..","Screenshots");Directory.CreateDirectory(dir);
                    yield return PlaytestRunner.Grab(Path.Combine(dir,((twins?750:530)+i)+"_Walk.png"));
                    if(twins)
                    {
                        TogglePhoto();
                        yield return new WaitForSeconds(.13f);
                        yield return PlaytestRunner.Grab(Path.Combine(dir,(760+i)+"_Photo.png"));
                        TogglePhoto();
                    }
                    yield return new WaitForSeconds(.32f);
                }
                if(twins && i==7 && Environment.CommandLine.Contains("-neonBoxDemo"))
                    yield return BoxDemo();
                if(!twins && i==1)
                {
                    p.Food.TryUlt();yield return new WaitForSeconds(1.75f);
                    Debug.Log("HARBOUR_WALK rescue="+(friend.alive&&friend.revived41&&friend.hp==65));
                }
            }
            if(twins)
            {
                game.SwitchSession(GameMode.Bomb);
                Debug.Log($"TWIN_WALK_EXIT live={TwinWard.Active} roster={game.fighters.Count} restored={!game.stroll && game.fighters.TrueForAll(f=>f.gameObject.activeSelf)}");
                Application.Quit();yield break;
            }
            yield return new WaitForSeconds(.52f);
            Application.Quit();
        }
        void SampleHealth()
        {
            if((stop!=7 && p.pocket!=MarketKit.Slice)||p.usingInteract)return;
            p.hp=p.hp>=Config.MaxHp?65:Config.MaxHp;
            game.ui.Toast(p.hp>=Config.MaxHp?(p.pocket==MarketKit.Slice?"满血时会保留切片":"已满血 · 空口袋可打包"):
                p.pocket==MarketKit.Slice?"已模拟受伤 · 按 K 吃切片":"已模拟受伤 · 受伤时可以现吃");
        }
        // 仅供带 -neonTwinWalk -neonWalkCheck -neonBoxDemo 的录制会话。
        IEnumerator BoxDemo()
        {
            string output=Path.Combine(Application.dataPath,"..","Screenshots","BoxRoll");
            Directory.CreateDirectory(output);
            int old=Time.captureFramerate;
            Time.captureFramerate=30;
            var frame=new WaitForEndOfFrame();
            bool direct=false,packed=false,keep=false,ate=false;
            try
            {
                for(int j=0;j<330;j++)
                {
                    if(j==0 || j==90)
                    {
                        Visit(7,p.role);p.Respawn(new Vector3(-50,.08f,34.26f),0);
                        p.pitch=16;p.hp=65;p.scripted=true;p.SetViewModelVisible(false);
                        game.ui.ClearBanner();
                    }
                    if(j==95 || j==237)SampleHealth();
                    p.scriptUse=(j>=27 && j<47) || (j>=138 && j<159);
                    if(j==54)direct=p.hp==90 && p.pocket==0;
                    if(j==163)packed=p.hp==Config.MaxHp && p.pocket==MarketKit.Slice && TwinWard.I.supplies[4].Packing;
                    if(j==202)keep=!MarketKit.Use(p) && p.pocket==MarketKit.Slice;
                    if(j==271)ate=MarketKit.Use(p) && p.pocket==0 && p.hp==90;
                    yield return frame;
                    var tex=ScreenCapture.CaptureScreenshotAsTexture();
                    if(!tex)throw new InvalidOperationException("外带盒录制帧为空");
                    File.WriteAllBytes(Path.Combine(output,"s"+j.ToString("D4")+".jpg"),tex.EncodeToJPG(96));
                    Destroy(tex);
                }
                Debug.Log($"NEON_BOX_DEMO frames=330 direct={direct} packed={packed} kept={keep} ate={ate}");
            }
            finally
            {
                Time.captureFramerate=old;
                if(p){p.scripted=false;p.scriptUse=false;}
            }
        }
        IEnumerator Measure(int index)
        {
            var cam=Camera.main;
            var visibility=TwinWard.I.visibility;
            visibility.Apply(cam);
            var planes=GeometryUtility.CalculateFrustumPlanes(cam);
            int count=0,tally=0;
            foreach(var item in TwinWard.I.GetComponentsInChildren<MeshRenderer>())
            {
                if(!item.enabled || item.forceRenderingOff || !GeometryUtility.TestPlanesAABB(planes,item.bounds) ||
                   !item.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh)continue;
                count++;
                var mesh=filter.sharedMesh;
                for(int i=0;i<mesh.subMeshCount;i++)tally+=(int)mesh.GetIndexCount(i)/3;
            }
            var wait=new WaitForEndOfFrame();
            const int frames=72;
            var intervals=new float[frames];
            yield return wait;
            var start=Time.realtimeSinceStartupAsDouble;
            double prev=start;
            for(int k=0;k<frames;k++)
            {
                yield return wait;
                double t=Time.realtimeSinceStartupAsDouble;
                intervals[k]=(float)(1000*(t-prev));prev=t;
            }
            Array.Sort(intervals);
            Debug.Log($"TWIN_MEASURE stop={index} size={Screen.width}x{Screen.height} quality={GameSettings.Quality} count={count} tris={tally} hidden={visibility.Hidden}/{visibility.Count} avg={frames/(prev-start):0.0} median_ms={intervals[36]:0.00} p90={intervals[64]:0.00}");
        }
        void Visit(int n,Role role)
        {
            stop=n;Signature.Clear();
            var point=Stops[stop];
            if(p.role!=role)p.ChangeRole(role);
            p.Respawn(point,Yaw[stop]);p.SetViewModelVisible(!Photo);
            p.Food.ult=1;p.pocket=stop%2==0?MarketKit.Cloud:MarketKit.Ice;
            SteamCloud.ClearTimed();
            if(twins)
            {
                game.ui.Toast("");
                TwinWard.I.ResetRound();
                game.liveStartedAt=Time.time-21;
                p.pocket=0;
                p.pitch=new float[]{-6,-2,-9,-5,-3,-4,-6,1,-5,0}[stop];
                p.SetViewModelVisible(false);
                if(stop==7)p.hp=65;
                game.ui.ForceBanner(Places[stop]+"  ·  "+(stop+1)+" / "+Stops.Length,
                    "F5 换地点    F6 换角色    F7 补货重置    F8 拍照",p.Hero.tint);
                return;
            }
            if(stop==0)Harbour.I.ResetTrip();
            var direction=Quaternion.Euler(0,Yaw[stop],0)*Vector3.forward;
            var side=Vector3.Cross(Vector3.up,direction);
            if(friend)
            {
                friend.Respawn(point+direction*2.6f+side*.75f,Yaw[stop]+172);
                friend.revived41=false;friend.hp=47;
                if(role==Role.Rivet)friend.ReceiveDamage(500,null,point,false);
            }
            if(guest)
            {
                guest.botMove=Vector3.zero;
                guest.Respawn(point+direction*5.64f-side*.68f,Yaw[stop]+180);
            }
            game.ui.ForceBanner(Places[stop]+"  ·  "+Signature.Names[(int)role],"F5 换地点    F6 换角色    F7 重置    K 道具    X 大招",p.Hero.tint);
        }
        void Update()
        {
            if(!p||game.ui.Blocking||Time.timeScale<=0||checking)return;
            if(Input.GetKeyDown(KeyCode.F5))Visit((stop+1)%Stops.Length,p.role);
            else if(Input.GetKeyDown(KeyCode.F6))Visit(stop,(Role)(((int)p.role+1)%6));
            else if(Input.GetKeyDown(KeyCode.F7)||!p.alive)Visit(stop,p.role);
            else if(twins&&Input.GetKeyDown(KeyCode.F8))TogglePhoto();
            else if(twins && !Photo && Input.GetKeyDown(KeyCode.F9))SampleHealth();
            if(guest&&guest.alive&&p.role==Role.Raven&&stop==4)
                guest.botMove=Vector3.forward*Mathf.Cos(Time.time*2);
            
        }
    }
    public partial class GameUI
    {
        internal void EnterWalk(bool checking)
        {
            started=true;openingPick=false;overlay=Overlay.None;
            if(!checking)ShowCursor(false);
        }
    }
}
