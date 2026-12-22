using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System;
using System.IO;
namespace NeonSiege
{
    internal static class HarbourTests
    {
        public static bool PathOK(Vector3 a,Vector3 b)
        {
            if(!NavMesh.SamplePosition(a,out var start,1.54f,-1)||!NavMesh.SamplePosition(b,out var end,1.54f,-1))return false;
            var path=new NavMeshPath();
            return NavMesh.CalculatePath(start.position,end.position,-1,path)&&path.status==NavMeshPathStatus.PathComplete;
        }
        internal static IEnumerator Run(Action<string,string,bool,string> check,Action<Fighter,Vector3,float> place)
        {
            if(!Harbour.I)yield break;
            var h=Harbour.I;var m=Match.I;var p=m.player;var old=p.role;
            var f=m.fighters.Find(q=>q!=p&&q.team==p.team);
            var other=m.fighters.Find(q=>q.team!=p.team);
            Skills.ClearRound();SteamCloud.ClearTimed();
            m.phase=Phase.Live;m.roundClock=120;
            foreach(var fighter in m.fighters)
            {
                if(fighter.TryGetComponent<Bot>(out var bot))bot.enabled=false;
                fighter.botMove=Vector3.zero;fighter.botTrigger=fighter.botUse=false;
            }
            var a=new Vector3(-21,0,56);
            var b=new Vector3(-20,0,-54);
            bool quay=PathOK(a,new Vector3(-6,3.9f,53))&&PathOK(new Vector3(1,0,48),new Vector3(-6,3.9f,53));
            bool works=PathOK(b,new Vector3(6,3.9f,-55))&&PathOK(b,new Vector3(-8,0,-46));
            bool form=Arena.HalfX==84&&Arena.HalfZ==60&&Arena.ZoneAt(a)>=0&&Arena.ZoneAt(b)>=0;
            check("M178","地图尺寸、双岸桥面、巧克力工坊二层与侧门寻路",quay&&works&&form,$"168 × 120 = {form}，威化桥 {quay}，车间 {works}");
            p.scripted=true;
            p.Respawn(new Vector3(-25,.679f,Harbour.WaterZ),90);
            f.Respawn(new Vector3(-22,.05f,56),90);
            other.Respawn(new Vector3(24,.05f,57),90);
            h.ResetTrip();
            yield return new WaitForSeconds(4.25f);
            bool riding=Mathf.Abs(p.transform.position.x-h.boat.position.x)<1.53f;
            bool stops=Harbour.RideX(0)==-25&&Harbour.RideX(8)==21&&Harbour.RideX(15)==-25;
            check("M179","柠檬渡船停靠与实际搭乘",stops&&riding&&h.boat.position.x>-19,$"两端停靠 {stops}，船 {h.boat.position}，乘客 {p.transform.position}");
            Signature.Clear();
            var pos=new Vector3(-23,.038f,56.5f);
            p.ChangeRole(Role.Falcon);p.Respawn(pos,90);
            place(f,pos+Vector3.right*1.7f,90);
            yield return null;
            p.Food.ult=1;bool opened=Signature.ArcadeCast(p);
            float boost=Signature.Flow(f,Vector3.zero,Vector3.right).magnitude;
            place(other,pos+Vector3.right*2.46f,90);
            float rival=Signature.Flow(other,Vector3.zero,Vector3.right).magnitude;
            check("M180","汽水快线给队友提速，旁人不被强制牵引",opened&&boost>9&&rival<.01f,$"创建 {opened}，同行 {boost:F1}，其他 {rival:F1}");
            Signature.Clear();yield return null;
            p.ChangeRole(Role.Rivet);p.Respawn(new Vector3(11.09f,.06f,45.15f),0);
            yield return null;
            p.Food.ult=1;bool folded=Signature.ArcadeCast(p);var bridge=Signature.Last(Role.Rivet);
            bool pending=bridge&&!bridge.deployed;
            yield return new WaitForSeconds(.9f);
            bool walk=bridge&&bridge.deployed&&bridge.Arched&&bridge.GetComponentsInChildren<BoxCollider>().Length==3;
            if(walk)walk=Physics.Raycast(new Vector3(11.09f,5.35f,Harbour.WaterZ),Vector3.down,out var top,2.46f)&&top.collider.transform.IsChildOf(bridge.transform)&&top.point.y>3.53f;
            check("M181","折桥逐节展开，完成后开放通行面",folded&&pending&&walk,$"展开前 {pending}，碰撞生效 {walk}");
            Signature.Clear();yield return null;
            p.ChangeRole(Role.Ironwall);p.Respawn(pos,90);f.Respawn(pos+Vector3.back,90);other.Respawn(pos+Vector3.left,90);
            yield return null;
            p.Food.ult=1;bool car=Signature.ArcadeCast(p);
            bool refuse=!Signature.Board(other);bool seat=Signature.Board(f)&&Signature.Last(Role.Ironwall).passenger==f;
            bool leave=Signature.Board(f)&&!Signature.Last(Role.Ironwall).passenger;
            check("M182","双座小车只容许队友上车和中途下车",car&&seat&&leave&&refuse,$"载客 {seat}，离车 {leave}，限制 {refuse}");
            Signature.Clear();
            other.hiddenFromScanUntil=other.revealedUntil=0;
            yield return new WaitForSeconds(1.29f);
            p.ChangeRole(Role.Raven);p.Food.ult=1;
            bool reel=Signature.ArcadeCast(p);var film=Signature.Last(Role.Raven);
            check("M183","寿司回放机使用历史帧，不暴露新位置",reel&&film&&film.echoes>0&&!other.Revealed,$"帧数 {film?.echoes}，实时标记 {other.Revealed}");
            Signature.Clear();
            p.ChangeRole(Role.Ember);p.Food.ult=1;
            bool party=Signature.Launch(p,new Vector3(-19,0,56.42f),false);var cake=Signature.Last(Role.Ember);
            yield return new WaitForSeconds(.93f);
            bool first=cake&&cake.beats==1;
            yield return new WaitForSeconds(1.51f);
            check("M184","蛋糕三拍错时弹起",party&&first&&cake&&cake.beats==3,$"首拍 {first}，总拍数 {cake?.beats}");
            Signature.Clear();
            p.ChangeRole(Role.Phantom);p.Food.ult=1;
            bool toys=Signature.ArcadeCast(p);var act=Signature.Last(Role.Phantom);
            bool diverge=act&&act.parts==2&&Vector3.Angle(act.Heading(0),act.Heading(1))>75;
            Skills.ClearRound();yield return null;
            check("M185","发条替身分头出发，回合清理后无残留",toys&&diverge&&Signature.Live.Count==0&&!act,$"分路 {diverge}，存留 {Signature.Live.Count}");
            var pad=Confection.All.Find(c=>c.pad);var pot=Confection.All.Find(c=>c.pot);var tank=Confection.All.Find(c=>c.valve);
            pad.Bounce(Vector3.up);tank.valve.ResetRound();tank.valve.Fire(p);
            yield return null;yield return null;
            bool active=pad.state==Confection.Mode.Active&&tank.state==Confection.Mode.Active;
            tank.valve.Close(p);
            yield return new WaitForSeconds(.44f);
            bool cool=pad.state==Confection.Mode.Cooling&&tank.state==Confection.Mode.Cooling;
            yield return new WaitForSeconds(.72f);tank.valve.ResetRound();tank.ResetToy();
            check("M186","机关触发、冷却和回充，辣锅有独立控制器",active&&cool&&pot&&pad.state==Confection.Mode.Ready&&tank.state==Confection.Mode.Ready,$"机关 {Confection.All.Count}，触发 {active}，冷却 {cool}，弹床 {pad.state}");
            p.ChangeRole(old);Skills.ClearRound();SteamCloud.ClearTimed();
        }
        internal static IEnumerator Shots(string dir,Func<string,IEnumerator> grab,Action<Fighter,Vector3,float> place)
        {
            var m=Match.I;var p=m.player;
            foreach(var f in m.fighters)if(f!=p)f.enabled=false;
            p.scripted=true;m.phase=Phase.Live;m.roundClock=120;
            m.ui.ForceOverlay("");m.ui.ClearBanner();m.ui.enabled=false;
            p.SetViewModelVisible(false);
            var cam=new GameObject("实机巡游").AddComponent<Camera>();
            cam.CopyFrom(Camera.main);cam.enabled=true;cam.clearFlags=CameraClearFlags.Skybox;
            cam.depth=301;cam.nearClipPlane=.05f;cam.farClipPlane=320;cam.cullingMask=~0;
            cam.allowHDR=true;cam.fieldOfView=62;
            var orig=Camera.main.GetComponent<UnityEngine.Rendering.PostProcessing.PostProcessLayer>();
            var res=Resources.FindObjectsOfTypeAll<UnityEngine.Rendering.PostProcessing.PostProcessResources>();
            if(orig&&res.Length>0)
            {
                cam.gameObject.SetActive(false);
                var layer=cam.gameObject.AddComponent<UnityEngine.Rendering.PostProcessing.PostProcessLayer>();
                layer.Init(res[0]);layer.volumeLayer=orig.volumeLayer;layer.volumeTrigger=cam.transform;
                layer.antialiasingMode=UnityEngine.Rendering.PostProcessing.PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
                cam.gameObject.SetActive(true);
            }
            IEnumerator Shot(string id,Vector3 eye,Vector3 at,float fov=62)
            {
                cam.transform.position=eye;cam.transform.LookAt(at);cam.fieldOfView=fov;
                yield return null;yield return null;
                yield return grab(Path.Combine(dir,id+".png"));
            }
            bool film=Environment.CommandLine.Contains("-neonHarbourFilm");
            int frame=0;
            string roll=Path.Combine(dir,"HarbourRoll");
            if(film){Time.captureFramerate=24; Directory.CreateDirectory(roll);}
            IEnumerator Sequence(int length,Vector3 eye,Vector3 focus,float fov,Vector3 drift,Transform follow=null)
            {
                var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.DefaultHDR);
                var final=RenderTexture.GetTemporary(1280,720,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
                var origin=follow?follow.position:Vector3.zero;
                for(int i=0;i<length;i++)
                {
                    float u=i/(float)(length-1);
                    yield return new WaitForEndOfFrame();
                    var delta=follow?Vector3.ProjectOnPlane(follow.position-origin,Vector3.up):Vector3.zero;
                    cam.transform.position=eye+delta+drift*u;
                    cam.transform.LookAt(focus+delta+drift*(u*.4f));cam.fieldOfView=fov;
                    var prev=RenderTexture.active;
                    cam.targetTexture=rt;cam.Render();cam.targetTexture=null;
                    Graphics.Blit(rt,final);RenderTexture.active=final;
                    pixels.ReadPixels(new Rect(0,0,1280,720),0,0,false);pixels.Apply(false);
                    RenderTexture.active=prev;
                    File.WriteAllBytes(Path.Combine(roll,"s"+(frame++).ToString("D4")+".jpg"),pixels.EncodeToJPG(95));
                }
                UnityEngine.Object.Destroy(pixels);RenderTexture.ReleaseTemporary(rt);RenderTexture.ReleaseTemporary(final);
                Debug.Log("HARBOUR_FRAMES "+frame);
            }
            var h=Harbour.I;
            Debug.Log("HARBOUR_NAV "+PathOK(new Vector3(-22,0,56),new Vector3(-6,3.9f,53))+" "+PathOK(new Vector3(-20,0,-54),new Vector3(6,3.9f,-55)));
            h.ResetTrip();
            if(film)
            {
                yield return Sequence(96,new Vector3(-30.27f,1.88f,56.73f),new Vector3(-22.09f,1.95f,52.23f),66,new Vector3(3.24f,.61f,.45f),h.boat);
                yield return Sequence(72,new Vector3(-22.3f,1.79f,-54.21f),new Vector3(1,3.36f,-54.7f),68,new Vector3(7.9f,.34f,.12f));
                yield return Sequence(72,new Vector3(-20.9f,2.55f,55.46f),new Vector3(-4,3.25f,52.51f),61,new Vector3(3.92f,1.09f,-.4f));
            }
            else
            {
            yield return Shot("500_Quay",new Vector3(-30.38f,1.77f,56.94f),new Vector3(-10,3.62f,48.93f),66);
            yield return Shot("501_Canal",new Vector3(-21,2.55f,55.46f),new Vector3(-4,3.25f,52.51f));
            yield return Shot("502_Cocoa",new Vector3(-22.3f,1.82f,-54.29f),new Vector3(1,3.36f,-54.7f),68);
            yield return Shot("503_Bridge",new Vector3(-5.55f,5.95f,54.14f),new Vector3(10,5.1f,54));
            yield return Shot("504_Room",new Vector3(1.39f,2.1f,-54.14f),new Vector3(18,2.78f,-54.83f),68);
            yield return Shot("505_Bun",new Vector3(22,1.68f,55.8f),new Vector3(37,4.55f,55));
            yield return Shot("506_Flan",new Vector3(18,1.65f,-54.7f),new Vector3(37,5.4f,-55));
            yield return Shot("507_Market",new Vector3(-55,2.1f,2.1f),new Vector3(-36,3.21f,0));
            float fog=RenderSettings.fogDensity;RenderSettings.fogDensity=.002f;
            yield return Shot("508_Town",new Vector3(0,120,-64),new Vector3(0,0,-8),55);
            RenderSettings.fogDensity=fog;
            }
            if(Environment.CommandLine.Contains("-harbourOnly"))yield break;
            var spot=new Vector3(47.59f,.026f,54.25f);
            var member=m.fighters.Find(q=>q!=p&&q.team==p.team);
            var guest=m.fighters.Find(q=>q.team!=p.team);
            var rider=m.fighters.Find(q=>q!=p&&q!=member&&q.team==p.team);
            if(rider.TryGetComponent<Bot>(out var taxi))taxi.enabled=false;
            var old=member.role;
            member.enabled=true;guest.enabled=true;
            if(member.TryGetComponent<Bot>(out var driver))driver.enabled=false;
            if(guest.TryGetComponent<Bot>(out var runner))runner.enabled=false;
            p.Respawn(new Vector3(-43,.03f,5),0);p.SetViewModelVisible(false);
            foreach(Role role in new[]{Role.Falcon,Role.Rivet,Role.Ironwall,Role.Raven,Role.Ember,Role.Phantom})
            {
                Signature.Clear();
                if(role==Role.Falcon||role==Role.Raven||role==Role.Phantom)spot=new Vector3(-23.06f,.05f,56.6f);
                else spot=new Vector3(48.37f,.025f,54.27f);
                member.ChangeRole(role);var st=role==Role.Rivet?new Vector3(11.09f,.06f,45.15f):spot;
                member.Respawn(st,role==Role.Rivet?0:90);
                guest.Respawn(spot+Vector3.right*12,90);
                member.botMove=guest.botMove=Vector3.zero;
                member.botTrigger=guest.botTrigger=false;
                yield return new WaitForSeconds(.25f);
                if(role==Role.Raven)
                {
                    for(float timer=0;timer<2.97f;timer+=Time.deltaTime)
                    {
                        guest.cc.Move(Vector3.left*Time.deltaTime*3.5f);
                        yield return null;
                    }
                    place(guest,new Vector3(-35,0,43),90);
                }
                member.Food.ult=1;
                bool worked=Signature.Launch(member,spot+Vector3.right*4.18f,false);
                if(role==Role.Ironwall)
                {
                    rider.enabled=true;rider.Respawn(spot+Vector3.back*1.1f,90);
                    rider.botMove=Vector3.zero;rider.botTrigger=false;
                    Signature.Board(rider);
                }
                Debug.Log("HARBOUR_PHOTO "+role+" "+worked);
                if(!film)yield return new WaitForSeconds(role==Role.Ember?.802f:role==Role.Rivet?1.23f:role==Role.Raven?2.61f:.421f);
                Vector3 eye=spot+new Vector3(5.75f,2.02f,-4.25f);
                Vector3 focus=spot+new Vector3(1.62f,.973f,0);
                switch(role){
                    case Role.Falcon:eye=spot+new Vector3(7.9f,2.57f,-3.42f);focus=spot+new Vector3(4.45f,.77f,.25f);break;
                    case Role.Rivet:eye=new Vector3(20.54f,3.68f,55.96f);focus=new Vector3(11.08f,2.02f,52.1f);break;
                    case Role.Ironwall:eye=spot+new Vector3(4.93f,1.63f,-2.25f);focus=spot+new Vector3(0,1,-.61f);break;
                    case Role.Ember:eye=spot+new Vector3(7.9f,3.83f,-5.4f);focus=spot+new Vector3(3.91f,.71f,.03f);break;
                    case Role.Phantom:eye=spot+new Vector3(6.56f,1.91f,-1.93f);focus=spot+new Vector3(1,.935f,-.1f);break;
                }
                if(film)
                {
                    if(role==Role.Falcon)
                    {
                        Time.timeScale=.38f;
                        yield return Sequence(48,spot+new Vector3(4.92f,2.17f,-3.15f),spot+new Vector3(.8f,.86f,0),52,new Vector3(-.52f,.61f,-.28f),member.transform);
                    }
                    else if(role==Role.Rivet)yield return Sequence(60,eye,focus,61,new Vector3(-1.22f,.53f,.63f));
                    else if(role==Role.Ironwall)
                    {
                        member.botMove=Vector3.right;Time.timeScale=.44f;
                        yield return Sequence(48,eye,focus,48,new Vector3(.23f,.83f,-.64f),member.transform);
                        member.botMove=Vector3.zero;
                    }
                    else if(role==Role.Raven)
                        yield return Sequence(72,eye+new Vector3(2.8f,.6f,-.6f),focus+Vector3.right*2.34f,61,Vector3.left*2.45f);
                    else if(role==Role.Ember)yield return Sequence(60,eye,focus,47,new Vector3(-1.22f,.55f,.34f));
                    else
                    {
                        Time.timeScale=.41f;
                        yield return Sequence(48,eye,focus,51,new Vector3(2.09f,.78f,-.68f));
                    }
                    Time.timeScale=1;
                }
                else yield return Shot((510+(int)role)+"_"+role,eye,focus,role==Role.Rivet?61:role==Role.Raven?56:role==Role.Falcon?52:42);
                if(role==Role.Ironwall)place(rider,new Vector3(-49,.03f,6),90);
            }
            Signature.Clear();member.ChangeRole(old);
            var pad=Confection.All.Find(o=>o.pad&&o.transform.name=="弹射板 北街")??Confection.All.Find(o=>o.pad);var pot=Confection.All.Find(o=>o.pot);var steam=Confection.All.Find(o=>o.valve);
            foreach(var item in new[]{pad,pot,steam})
            {
                var at=item.transform.position;
                Vector3 offset=item==pad?new Vector3(1.3f,1.84f,-3.2f):item==steam?new Vector3(2,1.43f,-3.4f):new Vector3(-1.19f,1.95f,2.65f);
                for(int j=0;j<12;j++)
                {
                    if(!Physics.Linecast(at+Vector3.up,at+offset,~0,QueryTriggerInteraction.Ignore))break;
                    offset=Quaternion.Euler(0,30,0)*offset;
                }
                Vector3 focus=at+Vector3.up*(item==pad?.516f:.896f);
                if(film)yield return Sequence(12,at+offset,focus,46,Vector3.zero);
                else yield return Shot(item==pad?"520_Pad":item==pot?"521_Pot":"522_Valve",at+offset,focus,44);
                Drone source=null;
                if(item==pad)pad.Bounce(Vector3.up);
                else if(item==steam){steam.valve.Fire(member);steam.valve.area.SetCandy(member,Time.time+3);}
                else
                {
                    source=new GameObject("巡游信标").AddComponent<Drone>();
                    source.InitPot(member,at+Vector3.up,Vector3.up,pot.pot);
                }
                if(film)
                {
                    if(item==pad)
                    {
                        Time.timeScale=.53f;
                        yield return Sequence(36,at+offset,focus,46,new Vector3(.24f,.16f,.15f));
                        Time.timeScale=1;
                    }
                    else
                    {
                        var v=item==steam?new Vector3(.22f,7.46f,-1.21f):offset;
                        yield return Sequence(28,at+v,focus,item==steam?64:48,Vector3.up*.68f);
                        if(source)UnityEngine.Object.Destroy(source.gameObject);
                        if(item==steam)steam.valve.Close(member);
                        yield return Sequence(20,at+v+Vector3.up*.68f,focus,item==steam?64:48,Vector3.up*.163f);
                    }
                }
                else
                {
                yield return new WaitForSeconds(item==pad?.055f:.242f);
                var activeEye=item==pad?at+offset:item==steam?at+new Vector3(.18f,7.9f,-.75f):at+new Vector3(-2.26f,1.7f,2.7f);
                yield return Shot(item==pad?"523_Pad":item==pot?"524_Pot":"525_Valve",activeEye,focus,item==pad?44:61);
                if(source)UnityEngine.Object.Destroy(source.gameObject);
                if(item==steam)steam.valve.Close(member);
                yield return new WaitForSeconds(item==pad?.241f:item==pot?.766f:.23f);
                yield return Shot(item==pad?"526_Pad":item==pot?"527_Pot":"528_Valve",at+offset,focus,44);
                }
                if(item==steam)steam.valve.ResetRound();
                item.ResetToy();
            }
            if(film)
            {
                yield return Sequence(72,new Vector3(-55,2.1f,2.1f),new Vector3(-36,3.21f,0),62,new Vector3(4.21f,.91f,.22f));
                Debug.Log("HARBOUR_FILM frames="+frame);
                Time.captureFramerate=0;yield break;
            }
            Debug.Log("HARBOUR_TEST_BEGIN");
            yield return Run((id,label,ok,message)=>Debug.Log($"HARBOUR_TEST {id} {ok} {message}"),place);
        }
    }
}
