using UnityEngine;
using UnityEngine.AI;
using System;
using System.Collections;
using System.Collections.Generic;

namespace NeonSiege
{
    internal static partial class TwinTests
    {
        static int Stocks() { int n=0; foreach(var i in Interactable.All)if(i is TwinSupply)n++; return n; }   // V44：街头装置不算库存
        static bool At(Vector3 p, out Vector3 hit,float max=.54f)
        {
            bool ok=NavMesh.SamplePosition(p,out var h,max,NavMesh.AllAreas);hit=h.position;
            return ok && Mathf.Abs(hit.y)<.45f;
        }
        static bool Connect(Vector3 a,Vector3 b,out float metres)
        {
            metres=0;
            if(!At(a,out var start,.92f) || !At(b,out var end,.92f))return false;
            var path=new NavMeshPath();
            if(!NavMesh.CalculatePath(start,end,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)return false;
            var pts=path.corners;
            for(int i=1;i<pts.Length;i++)metres+=Vector3.Distance(pts[i-1],pts[i]);
            return true;
        }
        internal static IEnumerator CheckWard(Action<string,string,bool,string> check,Action<Fighter,Vector3,float> place)
        {
            var m=Match.I;
            TwinWard.LegacyFixture=false;
            m.SwitchSession(GameMode.Bomb);
            yield return null;yield return null;
            var ward=TwinWard.I;
            bool active=TwinWard.Active && !m.arena.OldNav && ward.NewNav && m.arena.navReady;
            check("M206","双环街区独占新图导航与碰撞",active && !m.arena.gameObject.activeInHierarchy && m.fighters.Count==10,
                $"场地 {active}，人数 {m.fighters.Count}，旧街区组 {ward.legacy.Count}");
            if(!active)yield break;
            void PauseRoster()
            {
                m.ui.ForceOverlay("");m.phase=Phase.Prep;m.phaseTimer=15;
                foreach(var f in m.fighters)
                {
                    if(f.TryGetComponent<Bot>(out var b))b.enabled=false;
                    f.botMove=Vector3.zero;f.botUse=f.botTrigger=false;f.scripted=true;
                }
                Physics.SyncTransforms();
            }
            PauseRoster();
            int sp=0;
            foreach(var f in m.fighters)
                if(At(f.transform.position,out _) && Physics.Raycast(f.transform.position+Vector3.up*.16f,
                    Vector3.down,out var h,.48f,~0,QueryTriggerInteraction.Ignore) && h.collider.transform.IsChildOf(ward.transform))sp++;
            var separate=IngredientSpot.All.Count==0&&IngredientPickup.Live.Count==0&&DeliveryCrate.Live.Count==0&&
                Stocks()==10&&Interactable.All.TrueForAll(s=>s is TwinSupply || s is ToyUse)&&
                CamPickup.Live.Count==0 && V24.Wind.sqrMagnitude==0 && Links.Breaches().Count==0 && Links.Frames().Count==0;
            check("M207","出生位置与旧图道具隔离",sp==10&&separate,
                $"出生 {sp}/10，交互 {Interactable.All.Count}，食材点 {IngredientSpot.All.Count}，掉落 {IngredientPickup.Live.Count}，隔离 {separate}");
            int good=0,n=0;string wrong="";
            foreach(var path in ward.routes)
            {
                for(int i=0;i<path.Length;i++)
                {
                    n++;
                    if(At(path[i],out _) && (i==0 || Connect(path[i-1],path[i],out _)))good++;
                    else wrong+=path[i].ToString("F1")+" ";
                }
            }
            check("M208","11 条路径逐点连通，含两向转点",ward.routes.Length==11&&good==n,$"{good}/{n} {wrong}");
            int circle=0;
            for(int index=0;index<2;index++)
            {
                for(int i=0;i<48;i++)
                {
                    Vector3 spot=Arena.SiteCenter(index)+Quaternion.Euler(0,i*7.5f,0)*Vector3.forward*6.98f;
                    if(At(spot,out _)&&Arena.SiteAt(spot)==index&&
                        Physics.Raycast(spot+Vector3.up*.38f,Vector3.down,.48f,~0,QueryTriggerInteraction.Ignore))circle++;
                }
            }
            check("M209","两处任务圈边缘可达",circle==96,$"半径 {Config.SiteRadius}，落地 {circle}/96");
            int dual=0;
            string samples="";
            var wes=new Vector3(-64,0,0);var east=new Vector3(64,0,0);
            foreach(var s in ward.supplies)
            {
                bool one=Connect(wes,s.Stand,out float a),two=Connect(east,s.Stand,out float b);
                if(one && two)dual++;
                if(s.Bonus)samples+=$"{s.Title} 西 {a:0.00} / 东 {b:0.00} 米 ";
            }
            check("M210","8 点 10 份补给两端均能到达",dual==10 && ward.plan.pickup.Length==8,
                $"两端 {dual}/10，{samples}");
            var pos=Arena.SiteA;
            var uv=MapUI.TwinUV(pos);
            var testView=new MapView{pxPerM=9,center=new Vector2(772,512),rotDeg=73,worldCenter=east};
            int marks=0;
            foreach(var s in ward.plan.pickup)
            {
                var p3=TwinWard.Point(s);var v=MapUI.TwinUV(p3);
                if(v.x>0&&v.x<1&&v.y>0&&v.y<1&&(testView.Unmap(testView.Map(p3))-p3).sqrMagnitude<.00001f)marks++;
            }
            bool visuals=MapUI.TwinBase&&MapUI.TwinBase.width>1000&&MapUI.Badge("cake")&&MapUI.Badge("tea")&&MapUI.Badge("locker");
            check("M211","街区底图、方向和补给图标配准",visuals && marks==8&&uv.x>.5f&&uv.y>.5f,$"资源 {visuals}，配准 {marks}/8，北港 UV {uv:F3}");
            Fighter p=m.player;
            int main=0,mid=0,aCount=0,bCount=0,cCount=0;
            foreach(var f in m.fighters)
            {
                var id=TwinOrders.PathFor(f);
                if(id==0)main++;else if(id==2)mid++;else if(id==8)aCount++;else if(id==9)bCount++;else if(id==10)cCount++;
            }
            bool prepPlan=TwinOrders.Choose(m,1)&&TwinOrders.Choose(m,0);
            check("M212","进攻共用目标、分组与防守分区",prepPlan&&main==3&&mid==2&&aCount==2&&cCount==1&&bCount==2&&TwinOrders.Main(m.BombCarrier),
                $"主/中 {main}/{mid}，东 {aCount}/{cCount}/{bCount}，准备期改目标 {prepPlan}");
            var fog=ward.supplies[0];var ice=ward.supplies[1];var other=ward.supplies[2];
            bool ready=fog.Usable(p)&&ice.Usable(p)&&!other.Usable(p);
            place(p,fog.Stand,-90);
            p.scriptUse=true;yield return new WaitForSeconds(.69f);p.scriptUse=false;yield return null;
            bool got=ready&&p.pocket==MarketKit.Cloud&&fog.empty&&!ice.Usable(p)&&!other.empty;
            check("M213","准备期 G 可取本队一份，敌柜与第二格不可取",got,$"口袋 {p.pocket}，起始 {ready}，库存 {fog.empty}/{ice.empty}/{other.empty}");
            m.arena.SetSpawnBarriers(false);
            m.phase=Phase.Live;m.liveStartedAt=Time.time;m.roundClock=Config.RoundTime;
            place(p,new Vector3(-12,.08f,9),90);p.pocketAt=0;Physics.SyncTransforms();
            float startUlt=p.Food.ult;
            bool fogOK=MarketKit.Use(p) && p.pocket==0 && Mathf.Abs(p.Food.ult-startUlt)<.0001f;
            yield return new WaitForSeconds(.82f);
            fogOK&=SteamArea.Live.Count>=1;
            var s0=ward.supplies[4];var s1=ward.supplies[5];
            bool healOK=s0.Usable(p) && !s0.empty && s0.Prompt(p).Contains("打包");
            p.hp=57;place(p,s0.Stand,0);p.scriptUse=true;
            yield return new WaitForSeconds(.72f);p.scriptUse=false;yield return null;
            healOK&=s0.empty && Mathf.Abs(p.hp-82)<.01f && p.pocket==0 && !s1.Usable(p) &&
                s0.KnownEmpty(p.team) && !s0.KnownEmpty(1-p.team);
            check("M214","切片限次、满血打包提示和空盘信息",healOK,$"生命 {p.hp}，已吃 {TwinSupply.TookSlice(p)}，库存 {s0.empty}/{s1.empty}");
            place(p,ice.Stand,-90);
            p.scriptUse=true;yield return new WaitForSeconds(.66f);p.scriptUse=false;yield return null;
            bool iceOK=p.pocket==MarketKit.Ice;
            place(p,new Vector3(-6,.08f,9),90);p.pocketAt=0;
            iceOK&=MarketKit.Use(p)&&SteamCloud.SuppressedAt(p.transform.position);
            var cloud=SteamArea.Live.Find(a=>a && a.Alive && a.by==p && a.kind==SteamKind.Valve);
            float previous=cloud?cloud.Radius:0;
            yield return new WaitForSeconds(Config.SteamCloseFade*.45f);
            bool shrinking=cloud && cloud.Radius>0 && cloud.Radius<previous && cloud.closeAt>=0;
            yield return new WaitForSeconds(Config.SteamCloseFade*.55f+.18f);
            bool faded=!cloud || !cloud.Alive;
            bool quiet=SteamCloud.SuppressedAt(p.transform.position);
            check("M215","奶雾和净化 G/K 实际交互流程",fogOK&&iceOK&&shrinking&&faded&&quiet,
                $"奶雾 {fogOK}，净化 {iceOK}，收缩 {shrinking}，消退 {faded}，抑制 {quiet}");
            var pearl=ward.supplies[8];var guard=ward.supplies[9];
            bool locked=!pearl.Usable(p)&&!guard.Usable(p);
            m.liveStartedAt=Time.time-20.1f;
            place(p,pearl.Stand,0);p.scriptUse=true;
            yield return new WaitForSeconds(1.04f);p.scriptUse=false;yield return null;
            Fighter mate=m.fighters.Find(f=>f!=p&&f.team==p.team);
            Fighter rival=m.fighters.Find(f=>f.team!=p.team);
            place(mate,pearl.Stand+Vector3.right*2,0);
            place(rival,pearl.Stand+Vector3.left*2,0);
            p.pocketAt=0;
            bool drink=p.pocket==MarketKit.Tea&&MarketKit.Use(p)&&p.teaUntil>Time.time&&mate.teaUntil>Time.time&&rival.teaUntil<Time.time;
            bool exclusive=!guard.Usable(p)&&!guard.Usable(mate)&&guard.Usable(rival);
            check("M216","中庭 20 秒开放，同队二选一，接力只影响附近队友",locked&&exclusive&&drink,$"锁 {locked}，同队限额 {exclusive}，接力 {drink}");
            place(rival,guard.Stand,180);rival.scriptUse=true;
            yield return new WaitForSeconds(1.01f);rival.scriptUse=false;yield return null;
            rival.pocketAt=0;
            bool cap=rival.pocket==MarketKit.Toast && MarketKit.Use(rival) && Mathf.Abs(rival.Foam-20)<.01f && rival.foamUntil-Time.time<=5.01f;
            check("M217","另一队可领另一个中庭点",cap&&guard.empty&&pearl.empty,$"对方护盾 {rival.Foam}，奶盖 {guard.empty}，珍珠 {pearl.empty}");
            place(m.BombCarrier,new Vector3(-24,.08f,33),90);
            bool transfer=TwinOrders.Choose(m,1) && TwinOrders.PathFor(m.BombCarrier)==4 && !TwinOrders.Choose(m,0);
            check("M218","改道一次，主组走北弯进入钟塔",transfer,$"目标 {TwinOrders.site}，转点 {TwinOrders.changed}，路径 {TwinOrders.PathFor(m.BombCarrier)}");
            m.StartMatch();PauseRoster();
            bool reset=ward.supplies.TrueForAll(a=>!a.empty)&&!TwinSupply.TookSlice(p)&&TwinSupply.Claim(0)==0&&TwinSupply.Claim(1)==0&&!TwinOrders.changed&&
                !SteamCloud.Suppressed && ward.supplies.Count==10 && Stocks()==10;
            check("M219","重新开局恢复库存与计时",reset,$"刷新 {reset}，交互 {Interactable.All.Count}");
            int modes=0;
            foreach(var mode in new[]{GameMode.FFA,GameMode.Cook,GameMode.Grow,GameMode.Range})
            {
                m.SwitchSession(mode);yield return null;yield return null;
                bool old=!TwinWard.Active && !ward.NewNav && m.arena.OldNav&&m.arena.gameObject.activeSelf&&
                    Interactable.All.TrueForAll(i=>!(i is TwinSupply)) && IngredientSpot.All.Count>0;
                m.SwitchSession(GameMode.Bomb);yield return null;yield return null;
                PauseRoster();
                bool back=ward.NewNav && !m.arena.OldNav && TwinWard.Active && Stocks()==10&&
                    IngredientSpot.All.Count==0&&IngredientPickup.Live.Count==0&&m.fighters.Count==10&&m.player && m.player.human&&
                    Connect(wes,Arena.SiteB,out _);
                if(old&&back)modes++;
                else Debug.Log($"NEON_TWIN_SWITCH {mode} old={old} back={back} interact={Interactable.All.Count}");
            }
            check("M220","双环街区与四种旧图模式往返",modes==4,$"旧图/新图导航、补给、玩家恢复 {modes}/4");
            m.arena.SetSpawnBarriers(false);
            Physics.SyncTransforms();
            var market=ward.GetComponentInChildren<TwinStreet>();
            int fixtures=0,excluded=0;
            foreach(var box in market.GetComponentsInChildren<BoxCollider>())
            {
                if(!box.name.StartsWith("陈列 "))continue;
                if(box.enabled && !box.isTrigger && box.bounds.min.y<.1f && box.bounds.max.y>.2f)fixtures++;
                var pt=box.transform.position;
                if(!At(pt,out _,.075f))excluded++;
                else Debug.Log("NEON_STALL_NAV "+box.name);
            }
            int columns=0;
            foreach(var pole in ward.GetComponentsInChildren<CapsuleCollider>())
                if(pole.name=="糖棒桥柱" && pole.enabled && !pole.isTrigger)columns++;
            check("M221","摊位碰撞与导航孔洞同步，桥脚实体化",
                fixtures==ward.plan.stalls.Length && excluded==fixtures && fixtures==114 && columns==6,
                $"碰撞 {fixtures}/114，导航孔洞 {excluded}，桥脚 {columns}/6");
            int segments=0,clear=0;
            foreach(var path in ward.routes)
                for(int i=1;i<path.Length;i++)
                {
                    var dir=path[i]-path[i-1];
                    segments++;
                    bool blocked=false;
                    foreach(var hit in Physics.CapsuleCastAll(path[i-1]+Vector3.up*.48f,path[i-1]+Vector3.up*1.44f,.36f,
                        dir.normalized,dir.magnitude,~0,QueryTriggerInteraction.Ignore))
                        if(hit.transform.IsChildOf(market.transform) || hit.collider.name=="糖棒桥柱")
                        {
                            blocked=true;
                            Debug.Log($"NEON_TWIN_BLOCKED {hit.collider.name} segment={path[i-1]} to {path[i]}");
                        }
                    if(!blocked)clear++;
                }
            check("M222","主线与转点线按玩家体积检查摊位和桥柱",clear==segments && segments>90,$"直连段净空 {clear}/{segments}");
            var frontage=new Vector3(17,0,35);
            TwinOrders.Signal(new Vector3(1,0,0),1);
            bool noReport=TwinOrders.relief<0;
            TwinOrders.Signal(frontage,1);
            TwinOrders.Signal(frontage,1);
            bool singleReport=TwinOrders.Assist(2)==0 && TwinOrders.Assist(3)==-1;
            TwinOrders.Signal(frontage,4);
            bool pair=TwinOrders.Assist(2)==0 && TwinOrders.Assist(3)==0 && TwinOrders.Assist(4)==-1;
            m.StartMatch();PauseRoster();
            check("M223","相同队员重复报告不重算，两人确认才增加接应",
                noReport && singleReport && pair && TwinOrders.relief==-1 && !TwinOrders.Paired,
                $"无报告 {noReport}，单次 {singleReport}，双人 {pair}，重开 {TwinOrders.relief}");
            m.phase=Phase.Live;m.liveStartedAt=Time.time;m.roundClock=Config.RoundTime;
            bool direct=TwinOrders.Choose(m,1) && !TwinOrders.transfer && TwinOrders.PathFor(m.BombCarrier)==1;
            var pins=ward.GetComponentsInChildren<TwinPin>();
            bool art=true;
            foreach(var key in new[]{"tea","shield","cake","box","locker","lock"})
                art&=Resources.Load<Texture2D>(ToyStreet.Path+"Twin42Pin_"+key)!=null;
            check("M224","出生区改道沿直达线，补给点与场景徽章一一对应",
                direct && pins.Length==8 && art,$"直达 {direct}，标记 {pins.Length}/8，图标 {art}");
            var lens=new GameObject("仅验证视点").AddComponent<Camera>();
            lens.enabled=false;
            lens.transform.position=new Vector3(-64.8f,1.74f,.3f);
            ward.visibility.Apply(lens);
            int hidden=ward.visibility.Hidden;
            lens.orthographic=true;
            ward.visibility.Apply(lens);
            check("M225","街段独立，俯视时恢复完整场地",hidden>0 && ward.visibility.Hidden==0 &&
                ward.visibility.Count>=200,$"分段 {ward.visibility.Count}，站台遮挡 {hidden}，俯视遮挡 {ward.visibility.Hidden}");
            UnityEngine.Object.Destroy(lens.gameObject);
            bool guide=FoodTips.Body("steam_area").Contains("队柜") && !FoodTips.Body("steam_inside").Contains("阀门");
            check("M226","奶雾提示匹配当前地图",guide,$"队柜规则 {guide}");
            var runner=m.fighters.Find(f=>!f.human);
            runner.botCrouch=runner.botSprint=runner.botJump=runner.botUse=true;
            runner.botMove=Vector3.back;
            runner.Respawn(runner.transform.position,runner.yaw);
            bool clearMovement=!runner.botCrouch && !runner.botJump && !runner.botSprint && !runner.botUse &&
                runner.botMove==Vector3.zero && !runner.crouching;
            check("M227","复活不会带入上轮的下蹲和移动指令",clearMovement,$"清除移动 {clearMovement}");

            // 两次从非爆破大厅进新地图，包含连点和完整回退，防止只支持第一次进入。
            m.SwitchSession(GameMode.Cook);
            yield return null;yield return null;
            int visits=0,home=0;
            for(int i=0;i<2;i++)
            {
                m.ui.StartNightWalk();m.ui.StartNightWalk();
                for(int k=0;k<5;k++)yield return null;
                if(TwinWard.Active && m.stroll && m.stroll.Stop==0 && m.stroll.Place=="草莓西站" &&
                    m.GetComponents<HarbourWalk>().Length==1 && m.phase==Phase.Live && m.ui.Started &&
                    m.player.alive && m.fighters.FindAll(f=>f.gameObject.activeSelf).Count==1 &&
                    TwinSupply.Seconds==0 && Stocks()==10)visits++;
                m.ui.BackToMenu();
                for(int k=0;k<3;k++)yield return null;
                if(!m.stroll && Match.Mode==GameMode.Cook && !TwinWard.Active && m.ui.InMainMenu &&
                    !m.ui.Started && m.fighters.Count==6 && m.fighters.TrueForAll(f=>f.gameObject.activeSelf) &&
                    CookPot.Pots[0] && CookPot.Pots[1])home++;
            }
            m.SwitchSession(GameMode.Bomb);yield return null;yield return null;PauseRoster();
            check("M228","双环夜市可多次从抢食大厅进入并返回原模式",
                visits==2 && home==2 && TwinWard.Active && m.fighters.Count==10 && !m.stroll,
                $"进入 {visits}/2，回原模式 {home}/2，恢复人数 {m.fighters.Count}");

            p=m.player;m.arena.SetSpawnBarriers(false);
            m.phase=Phase.Live;m.liveStartedAt=Time.time;m.roundClock=Config.RoundTime;
            var pack=ward.supplies[4];var second=ward.supplies[5];
            place(p,pack.Stand,0);p.hp=Config.MaxHp;p.pocket=0;
            p.scriptUse=true;yield return new WaitForSeconds(.72f);p.scriptUse=false;yield return null;
            p.pocketAt=0;
            bool playing=pack.Packing;
            bool boxed=p.pocket==MarketKit.Slice && pack.empty && !second.Usable(p) && !ward.supplies[0].Usable(p) &&
                TwinSupply.TookSlice(p) && MapUI.Badge("box") && !MarketKit.Use(p) && p.pocket==MarketKit.Slice;
            var neighbour=m.fighters.Find(f=>f!=p&&f.team==p.team);
            place(neighbour,pack.Stand+Vector3.right*1.8f,0);
            neighbour.hp=62;
            p.hp=65;
            bool ate=MarketKit.Use(p) && p.pocket==0 && p.hp==90 && !MarketKit.Use(p) && !second.Usable(p) &&
                neighbour.hp==62;
            check("M229","打包占一格，满血不消耗，受伤后 K 只回复本人一次",
                boxed&&ate,$"外带 {boxed}，生命 {p.hp}，格子 {p.pocket}");
            m.StartMatch();PauseRoster();p=m.player;
            m.arena.SetSpawnBarriers(false);m.phase=Phase.Live;m.liveStartedAt=Time.time;m.roundClock=Config.RoundTime;
            check("M232","外带盒在领取时合盖，重新开局不残留动画",
                playing && !pack.Packing && !pack.empty && !second.Packing,$"合盖 {playing}，复位 {!pack.Packing}");
            bool fresh=pack.Usable(p) && !pack.empty && !TwinSupply.TookSlice(p) && p.pocket==0;
            p.pocket=MarketKit.Ice;
            bool full=!pack.Usable(p);
            p.hp=96;place(p,pack.Stand,0);p.scriptUse=true;
            yield return new WaitForSeconds(.73f);p.scriptUse=false;yield return null;
            check("M230","口袋已满不能打包，受伤仍可现吃且保留原物品",
                fresh && full && p.hp==Config.MaxHp && p.pocket==MarketKit.Ice && pack.empty && !second.Usable(p),
                $"补货 {fresh}，空位保护 {full}，生命 {p.hp}，保留 {p.pocket}");
            m.StartMatch();PauseRoster();m.phase=Phase.Live;m.liveStartedAt=Time.time;
            int boxesA=0,boxesD=0;
            foreach(var person in m.fighters)
            {
                int id=TwinOrders.BoxPoint(person);
                if(person.team==m.AttackingTeam && id>=2 && id<=3)boxesA++;
                if(person.team==m.DefendingTeam && id>=4 && id<=5)boxesD++;
            }
            m.liveStartedAt=Time.time-12;
            bool endWindow=m.fighters.TrueForAll(player=>TwinOrders.BoxPoint(player)<0);
            check("M231","每队最多一名电脑离队打包，开局后及时结束",
                boxesA==1 && boxesD==1 && endWindow,$"西 {boxesA}，东 {boxesD}，窗口结束 {endWindow}");
            m.StartMatch();PauseRoster();
        }
    }
}
