using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace NeonSiege
{
    internal static class CrossroadsTests
    {
        internal static IEnumerator Run(Action<string,string,bool,string> check,Action<Fighter,Vector3,float> place)
        {
            var m=Match.I;var player=m.player;
            var p=m.fighters.Find(a=>a.team==m.DefendingTeam);
            var mate=m.fighters.Find(a=>a.team==p.team&&a!=p);
            var opp=m.fighters.Find(a=>a.team!=p.team);
            var other=m.fighters.Find(a=>a.team!=p.team&&a!=opp);
            var orig=p.role;var holder=m.BombCarrier;
            m.phase=Phase.Live;m.roundClock=120;
            var c=new Vector3(-47,.07f,3.95f);
            void Prepare(Role r)
            {
                Signature.Clear();UltWarn.Clear();
                p.ChangeRole(r);p.Respawn(c,90);p.Food.ult=1;
                mate.Respawn(c+Vector3.left*2,90);
                opp.Respawn(c+Vector3.right*4,-90);
                other.Respawn(c+Vector3.right*7,-90);
                Physics.SyncTransforms();
            }
            foreach(var a in m.fighters)
            {
                a.enabled=false;
                if(a.TryGetComponent<Bot>(out var b))b.enabled=false;
                a.Respawn(Arena.I.SpawnPoint(a.team==m.AttackingTeam,a.slot),0);a.revived41=false;
            }
            Prepare(Role.Falcon);
            int reachable=0;
            foreach(var it in Interactable.All)if(it is SteamCart k&&NavMesh.SamplePosition(k.transform.position,out var node,1.4f,NavMesh.AllAreas)
                &&Vector3.Distance(k.Anchor,node.position+Vector3.up*.9f)<k.range)reachable++;
            bool team=m.fighters.FindAll(a=>a.team==0).Count==5&&m.fighters.FindAll(a=>a.team==1).Count==5;
            check("M187","双方各五人、四间穿堂、六个可接近的街角补给点",team&&Crossroads.I.passages==4&&reachable==6,
                $"5v5={team}，室内 {Crossroads.I.passages}，补给 {reachable}/6，转角 {Crossroads.I.corners.Count}");
            mate.stamina=1;mate.exhausted=true;mate.skillCharges=0;
            bool rush=p.Food.TryUlt()&&mate.stamina==Tune.StaminaMax&&!mate.exhausted&&mate.rushUntil>Time.time+6&&mate.skillCharges==1&&opp.rushUntil==0;
            check("M188","汽水接力恢复队友体力与技能，只给友方提速",rush,$"体力 {mate.stamina}，技能 {mate.skillCharges}，敌方计时 {opp.rushUntil}");
            Prepare(Role.Ironwall);
            mate.armor=0;
            bool shield=p.Food.TryUlt()&&mate.Foam==55&&opp.Foam==0;
            mate.ReceiveDamage(40,opp,c,false);
            bool intact=mate.hp==Config.MaxHp&&Mathf.Abs(mate.Foam-15)<.1f;
            mate.ReceiveDamage(30,opp,c,false);
            check("M189","布丁奶盖先吸收伤害，溢出量才扣除生命",shield&&intact&&mate.Foam==0&&Mathf.Abs(mate.hp-Config.MaxHp+15)<.1f,
                $"只给友军 {shield}，承伤 40 后盾余 15={intact}，再受 30 后生命 {mate.hp}");
            Prepare(Role.Raven);
            other.crouching=true;
            bool ping=p.Food.TryUlt()&&!opp.Revealed;
            yield return new WaitForSeconds(1.13f);
            bool crouch=opp.Revealed&&!other.Revealed&&!mate.Revealed;
            other.crouching=false;
            yield return new WaitForSeconds(1.71f);
            check("M190","心跳脉冲延迟显形，蹲停可躲过，起身后下一拍重新暴露",ping&&crouch&&other.Revealed,$"延时 {ping}，蹲避 {crouch}，起身 {other.Revealed}");
            Prepare(Role.Phantom);
            bool mute=p.Food.TryUlt();opp.Food.ult=1;
            place(other,c+Vector3.forward*26,-90);
            yield return new WaitForSeconds(1.32f);
            bool stopped=opp.Silenced&&!Skills.CanUse(opp)&&!opp.Food.TryUlt()&&opp.Food.UltReady&&!other.Silenced&&!mate.Silenced;
            opp.pocket=MarketKit.Ice;bool clean=MarketKit.Use(opp)&&!opp.Silenced&&Skills.CanUse(opp);
            check("M191","静音封锁 F 与 X，走出圈躲避，冰汽解除且不损失能量",mute&&stopped&&clean,$"封锁 {stopped}，冰汽 {clean}");
            Prepare(Role.Ember);
            Vector3 site=Arena.SiteCenter(0)+Vector3.up*.05f;
            m.bomb=BombState.Carried;m.BombCarrier=opp;
            place(opp,site,0);opp.grounded=true;opp.armor=0;
            place(mate,site+Vector3.right*2,0);place(p,site+Vector3.left*6,90);
            bool busy=m.BombAction(opp,true,.6f)&&opp.bombBusy;
            bool beat=Signature.Cast(p,site);
            yield return new WaitForSeconds(.79f);
            bool broken=!opp.bombBusy&&!m.BombAction(opp,true,.2f)&&opp.hp<Config.MaxHp&&mate.hp==Config.MaxHp;
            float left=opp.hp;place(opp,site+Vector3.right*8,0);
            yield return new WaitForSeconds(1.71f);
            check("M192","三拍打断实际安放，离圈不再受伤，友军不受影响",busy&&beat&&broken&&opp.hp==left&&Signature.Last(Role.Ember).beats==3,
                $"安放 {busy}，打断 {broken}，移出后 {left} → {opp.hp}");
            m.Cancel(opp);m.BombCarrier=holder;
            Prepare(Role.Rivet);
            mate.hp=5;mate.armor=0;
            bool save=p.Food.TryUlt()&&mate.pactUntil>Time.time&&mate.hp==40;
            mate.ReceiveDamage(130,opp,c,false);bool once=mate.alive&&mate.hp==28&&mate.pactUntil==0;
            mate.ReceiveDamage(160,opp,c,false);
            p.Food.ult=1;bool recast=!mate.alive&&p.Food.TryUlt();
            yield return new WaitForSeconds(1.65f);
            bool back=mate.alive&&mate.revived41&&mate.hp==65&&mate.armor==0&&mate.stats.deaths==1;
            check("M193","糖衣保一次致命伤，返场保留阵亡统计，不补护甲",save&&once&&recast&&back,
                $"糖衣 {save}，单次 {once}，返场 {recast}/{back}，生命 {mate.hp}，阵亡 {mate.stats.deaths}");
            Prepare(Role.Rivet);mate.revived41=false;
            mate.ReceiveDamage(400,opp,c,false);p.Food.TryUlt();p.silenceUntil=Time.time+2;
            yield return new WaitForSeconds(1.6f);
            check("M194","施救期间受到技能封锁会中断返场",!mate.alive&&!Signature.Last(Role.Rivet),$"被救者存活 {mate.alive}，施救状态 {Signature.Last(Role.Rivet)!=null}");
            Prepare(Role.Falcon);
            place(p,new Vector3(-25,.05f,56.4f),90);place(opp,c+Vector3.right*12,0);
            SteamCloud.ClearTimed();
            var snack=Interactable.All.Find(a=>a is Snack) as Snack;
            snack.ResetRound();
            bool pickup=snack.Hold(p,.7f)&&p.pocket==MarketKit.Cloud;
            p.pocketAt=0;
            bool smoke=MarketKit.Use(p)&&p.pocket==0;
            yield return new WaitForSeconds(1.65f);
            var area=SteamArea.NearBlind(p.transform.position,14);
            bool block=area&&area.Radius>4.72f&&SteamArea.BlocksSight(area.center+Vector3.right*7,area.center-Vector3.right*7)
                &&!SteamArea.BlocksSight(area.center,area.center+Vector3.right);
            bool dispel=false;
            if(area)
            {
                place(p,area.center-Vector3.up*1.75f,0);
                p.pocket=MarketKit.Ice;p.pocketAt=0;
                dispel=MarketKit.Use(p)&&area.closeAt>=0;
                yield return new WaitForSeconds(1.95f);
                dispel&=!area||!area.Alive;
            }
            check("M195","满血拿零食，奶雾膨胀、近处可见、遮挡远处，冰汽驱散",pickup&&smoke&&block&&dispel,
                $"取得 {pickup}，消耗 {smoke}，视线 {block}，驱散 {dispel}");
            Prepare(Role.Falcon);mate.hp=40;mate.skillCharges=0;
            bool packs=true;int n=0,drinks=0;
            foreach(var it in Interactable.All)if(it is KitchenStation st)
            {
                p.hp=80;p.armor=0;p.pocket=0;p.Food.crispy=false;st.ResetRound();
                int k=MarketKit.Kind(st.kind);if(k==MarketKit.Tea)drinks++;
                bool got=st.Hold(p,6)&&p.pocket==k;
                p.pocketAt=0;packs&=got&&MarketKit.Use(p);n++;
            }
            check("M196","原有四类厨房设施提供随身道具，队友受益",packs&&n>=4&&mate.hp>40&&mate.Foam==30&&drinks==2&&mate.skillCharges==Mathf.Min(drinks,mate.Hero.skill.maxCharges),
                $"设备 {n}，派发 {packs}，队友生命 {mate.hp}，护盾 {mate.Foam}，技能 {mate.skillCharges}");
            p.ChangeRole(orig);SteamCloud.ClearTimed();Skills.ClearRound();UltWarn.Clear();
            foreach(var a in m.fighters){a.Respawn(Arena.I.SpawnPoint(a.team==m.AttackingTeam,a.slot),0);a.enabled=true;}
        }
        internal static IEnumerator Shots(string dir,Func<string,IEnumerator> grab,Action<Fighter,Vector3,float> place)
        {
            var m=Match.I;var p=m.player;
            foreach(var f in m.fighters)if(f!=p)f.enabled=false;
            p.scripted=true;m.phase=Phase.Live;m.roundClock=120;
            m.ui.ForceOverlay("");m.ui.ClearBanner();m.ui.enabled=false;
            FoodTips.AutoEnabled=false;FoodTips.ResetSession();m.ui.preview=1;
            var link=UnityEngine.Object.FindObjectOfType<LinkHud>();if(link)link.enabled=false;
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
            m.arena.SetSpawnBarriers(false);
            foreach(var f in m.fighters){if(f.TryGetComponent<Bot>(out var b))b.enabled=false;}
            place(p,new Vector3(-50,.08f,.1f),90);
            p.SetViewModelVisible(false);
            Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
            yield return Shot("600_Alley",P(-37.48f,1.92f,42.6f),P(-29,1.5f,40.31f));
            yield return Shot("601_Court",P(-37,1.64f,39.05f),P(-29,1.46f,41.7f));
            yield return Shot("602_Cross",P(-30,1.56f,39),P(-28.5f,1.76f,48.5f));
            yield return Shot("603_A",P(-14.6f,1.64f,4.58f),P(-14,1.65f,16.8f));
            yield return Shot("604_B",P(-25,1.7f,-3.6f),P(-24.7f,1.52f,-13));
            yield return Shot("605_Short",P(-24.5f,1.69f,-15.8f),P(-20.1f,1.64f,-21.9f),70);
            yield return Shot("606_East",P(15.47f,2.28f,-54.86f),P(29.13f,2.15f,-54.12f));
            yield return Shot("607_North",P(-26.47f,2.45f,56.3f),P(-12,2.1f,54.42f));
            yield return Shot("608_South",P(-31,2.55f,-53.6f),P(-9,2,-55.6f));
            yield return Shot("609_Patio",P(-51,5.73f,56.64f),P(-27,.7f,44.14f));
            yield return Shot("610_Corner",P(-29.83f,1.75f,-51.71f),P(-30.7f,1.5f,-40.02f));
            yield return Shot("611_Downtown",P(-38,3.45f,.62f),P(-10,1.52f,1.34f));
            yield return Shot("612_Dock",P(26,2.82f,56.4f),P(5,2,55));
            yield return Shot("613_Front",P(-69,2.72f,28.42f),P(-57,1.91f,41));
            yield return Shot("614_West",P(-21.38f,1.74f,19.63f),P(-10,1.75f,19.68f));
            var ally=m.fighters.Find(a=>a!=p&&a.team==p.team);
            var a2=m.fighters.Find(a=>a.team==p.team&&a!=p&&a!=ally);
            var e=m.fighters.Find(a=>a.team!=p.team);
            void Set(Fighter f,Vector3 pos,float yaw){f.Respawn(pos,yaw);f.enabled=true;f.scripted=true;f.botMove=Vector3.zero;f.botTrigger=false;f.botUse=false;}
            Set(ally,P(-31.3f,.08f,40.36f),260);
            Set(a2,P(-29.1f,.08f,42.2f),272);
            Set(e,P(-28,.07f,41.23f),240);
            yield return Shot("615_Cart",P(-37.62f,1.55f,39.1f),P(-34.53f,1.25f,41.67f),58);
            var area=SteamArea.Spawn(SteamKind.Valve,p,P(-31,1.8f,41.1f),5.15f,12,p);
            yield return new WaitForSeconds(1.83f);
            yield return Shot("616_Milk",P(-37.92f,2.05f,44.09f),P(-33,1.35f,41));
            yield return Shot("617_Cloud",P(-37.84f,1.64f,39.02f),P(-30,1.23f,41.6f));
            yield return Shot("618_Inside",area.center,area.center+Vector3.right);
            SteamCloud.ClearTimed();yield return null;
            SteamArea.Spawn(SteamKind.Valve,p,P(-16,1.81f,55.43f),5.8f,9,p);
            yield return new WaitForSeconds(1.73f);
            yield return Shot("619_Steamer",P(-30,2.31f,56.28f),P(-13,1.79f,55.72f));
            SteamCloud.ClearTimed();yield return null;
            Set(ally,P(-31.83f,.08f,40.21f),250);Set(a2,P(-32.21f,.08f,41.64f),266);
            void Pick(Fighter who,Role r)
            {
                if(who.role==r)return;
                var old=who.role;
                foreach(var a in m.fighters)if(a!=who&&who.team==a.team&&a.role==r)a.ChangeRole(old);
                who.ChangeRole(r);
            }
            Pick(p,Role.Ironwall);Set(p,P(-37.16f,.08f,39.32f),73);p.SetViewModelVisible(false);p.Food.ult=1;p.Food.TryUlt();
            yield return new WaitForSeconds(.78f);
            yield return Shot("620_Guard",P(-35.32f,1.52f,40.02f),P(-31.8f,1.29f,40.89f),58);
            FoodTips.ResetSession();cam.enabled=false;Camera.main.enabled=true;m.ui.preview=0;m.ui.enabled=true;if(link)link.enabled=true;m.ui.ClearBanner();
            p.SetViewModelVisible(true);p.Food.ult=.65f;p.pocket=MarketKit.Cloud;
            yield return new WaitForSeconds(.55f);
            yield return grab(Path.Combine(dir,"621_Hud.png"));
            Signature.Clear();Pick(p,Role.Ember);p.Food.ult=1;p.foamUntil=0;
            Signature.Cast(p,P(-31.32f,.02f,40.8f));m.ui.ClearBanner();
            yield return new WaitForSeconds(.9f);
            yield return grab(Path.Combine(dir,"622_Beat.png"));
            Signature.Clear();m.ui.ClearBanner();p.pocket=MarketKit.Ice;
            SteamArea.Spawn(SteamKind.Valve,p,P(-30.98f,1.8f,41.12f),4.5f,7,p);
            yield return new WaitForSeconds(2.02f);yield return grab(Path.Combine(dir,"623_Haze.png"));
            SteamCloud.ClearTimed();m.ui.ClearBanner();
            Set(p,P(-26.35f,.07f,56.35f),98);p.Food.ult=1;p.pocket=MarketKit.Ice;
            Set(ally,P(-21.6f,.07f,55.54f),100);Set(a2,P(-20.1f,.07f,57.12f),126);
            Set(e,P(-16.65f,.07f,55.91f),270);Pick(e,Role.Phantom);
            e.Food.ult=1;e.Food.TryUlt();yield return new WaitForSeconds(1.67f);
            m.ui.ClearBanner();yield return null;
            yield return grab(Path.Combine(dir,"626_Lock.png"));
            MarketKit.Use(p);yield return new WaitForSeconds(.45f);
            yield return grab(Path.Combine(dir,"627_Clean.png"));
            m.ui.ForceOverlay("Map");yield return new WaitForSecondsRealtime(.6f);
            yield return grab(Path.Combine(dir,"624_Map.png"));
            m.ui.ForceOverlay("Scoreboard");yield return new WaitForSecondsRealtime(.55f);
            yield return grab(Path.Combine(dir,"625_Teams.png"));
        }
    }
}
