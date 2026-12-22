using UnityEngine;
using UnityEngine.AI;

namespace NeonSiege
{
    // 全队共享一份计划。守方只接受同队标记/目击，以及已公开的放置事件。
    internal static class TwinOrders
    {
        public static int site, version, relief;
        public static bool changed, transfer;
        // 回援依据队友实际观察，不能直接读取对面选定的分区。
        static readonly float[,] seenUntil=new float[2,5];
        static float combinedUntil,retargetAt,gatherUntil;
        static bool announced;
        static int supportChanges,firstWave,atTask;
        static float firstCall,nextSample;
        internal static int kiosk;
        internal static bool Paired=>relief>=0 && Time.time<combinedUntil;
        internal static int Assist(int slot)
        {
            if(relief<0)return -1;
            if(slot==2)return relief;
            if(!Paired)return -1;
            if(Time.time<gatherUntil && Wing(slot)!=relief)return relief;
            return (relief==0 && slot==3) || (relief==1 && slot==1) ? relief : -1;
        }
        static int mainFirst;
        internal static float outer,inner;
        static readonly float[] atPorch={-1,-1};
        static readonly int[] live={0,0};
        static Vector3 Porch(bool inside) => site==0 ?
            (inside?Position(24,20):Position(13,41)) :
            (inside?Position(30,-19):Position(12,-41));
        internal static bool Rendezvous(bool inside,Vector3 p)
        {
            int group=inside?1:0;
            if(changed || live[1-group]==0 || atPorch[1-group]>=0 || atPorch[group]<0)return false;
            // 只在广场前最后一个路口稍等。另一组全员离场时无需等候。
            float age=TwinSupply.Elapsed-atPorch[group];
            return age<6.0f && (p-Porch(inside)).sqrMagnitude<27f;
        }
        static void ResetPorch(){atPorch[0]=atPorch[1]=-1;outer=inner=-1;}
        public static int StockFor(Fighter f)
        {
            if(f.human || Match.I.BombCarrier==f)return -1;
            if(f.team==Match.I.DefendingTeam)return f.slot==1?0:f.slot==4?1:-1;
            int offset=(f.slot-mainFirst+5)%5;
            if(offset==1 || (offset==2 && (mainFirst+1)%5==0 && Match.I.player && Match.I.player.human))return 0;
            if(offset==3 || (offset==4 && (mainFirst+3)%5==0 && Match.I.player && Match.I.player.human))return 1;
            return -1;
        }
        // 两队各有一名队员可以顺路打包。守方轮换走自己的侧街，不读取对方集合点。
        internal static int BoxPoint(Fighter f)
        {
            if(!f || f.human || f.pocket!=0 || f.hp<Config.MaxHp || TwinSupply.TookSlice(f) ||
                TwinSupply.Elapsed>11.5f || f==Match.I.BombCarrier)return -1;
            if(f.team==Match.I.AttackingTeam)
                return !changed && (f.slot-mainFirst+5)%5==2 ? 2+site : -1;
            return f.slot==(kiosk==0?0:3) && Assist(f.slot)<0 ? 4+kiosk : -1;
        }
        static float reliefUntil;
        static Vector3 Position(float x,float z)=>new Vector3(x,0,z);
        static readonly Vector3[][] plazas={
            new[]{Position(31,38),Position(41,30),Position(39,40),Position(30,30),Position(44,35)},
            new[]{Position(32,-38),Position(40,-28),Position(39,-40),Position(30,-32),Position(44,-36)}
        };
        static readonly Vector3[] guard={
            Position(40,35),Position(30,22),Position(12,0),Position(36,-21),Position(41,-37)
        };
        public static Vector3 Plaza(int index,int slot)=>plazas[index][slot%5];
        public static Vector3 Home(int slot)=>guard[slot];
        public static bool Main(Fighter f)=>((f.slot-mainFirst+5)%5)<3;
        public static int Wing(int slot)=>slot<2?0:slot==2?2:1;
        public static string Name(int index)=>index==0?"A 汽水港":index==1?"B 巧克力工厂":"钟塔中庭";
        public static string Task(Fighter f)
        {
            if(Match.I.Planted)return Name(Match.I.plantedSite);
            if(f.team!=Match.I.AttackingTeam)
            {
                int dest=Assist(f.slot);
                return dest>=0?Name(dest)+" · 接应":Name(Wing(f.slot));
            }
            return Name(site)+(Main(f)?" · 主路":" · 中庭");
        }
        internal static void Begin(Match m)
        {
            version++;
            site=(m.round/2)%2;
            mainFirst=m.BombCarrier.slot;
            changed=transfer=announced=false;relief=-1;ResetPorch();reliefUntil=combinedUntil=retargetAt=gatherUntil=0;
            System.Array.Clear(seenUntil,0,seenUntil.Length);
            supportChanges=firstWave=atTask=0;firstCall=-1;nextSample=8;
            // 中庭接应员按本队轮次轮换甜品亭，和对面选择的目标无关。
            kiosk=(m.round+(m.round-1)/3)%2;
            foreach(var f in m.fighters)f.routeName=Task(f);
        }
        internal static bool CanChoose(Match m)=>!m.Planted && m.BombCarrier && (m.phase==Phase.Prep ||
            (m.phase==Phase.Live && !changed && m.roundClock>38 && TwinSupply.Elapsed<28 && m.BombCarrier.transform.position.x<12));
        internal static bool Choose(Match m,int target)
        {
            if(!TwinWard.Active || target<0 || target>1 || target==site || !CanChoose(m))return false;
            bool enroute=m.phase==Phase.Live;
            if(enroute)
            {
                changed=true;
                var center=m.BombCarrier.transform.position;
                transfer=center.x>=-46 || Mathf.Abs(center.z)>=14;
            }
            site=target;
            version++;
            ResetPorch();
            foreach(var f in m.fighters)if(f.team==m.AttackingTeam)f.routeName=Task(f);
            m.Feed((enroute?"全队转向 ":"本轮集合 ")+Name(site),site==0?Candy.Mint:Candy.Lemon);
            return true;
        }
        internal static void Signal(Vector3 pos,int runner)
        {
            if(Mathf.Abs(pos.z)<16 || pos.x<-6 || runner<0 || runner>=5)return;
            int wing=pos.z>0?0:1;
            float now=Time.time;
            seenUntil[wing,runner]=now+5.5f;
            int count=0;
            for(int i=0;i<5;i++)if(seenUntil[wing,i]>now)count++;
            if(relief!=wing)
            {
                if(relief>=0 && (now<retargetAt || count<2 && now<reliefUntil-4))return;
                relief=wing;retargetAt=now+5;combinedUntil=gatherUntil=0;supportChanges++;
                if(firstCall<0)firstCall=TwinSupply.Elapsed;
            }
            reliefUntil=now+13;
            if(count>=2)
            {
                combinedUntil=now+13;
                firstWave=1;
                if(count>=3)gatherUntil=now+10;
            }
        }
        internal static void Tick(Match m)
        {
            if(Time.time>=reliefUntil)relief=-1;
            if(m.autoplay && TwinSupply.Elapsed>=nextSample && nextSample<=48)
            {
                string a="",b="";
                foreach(var member in m.fighters)
                {
                    var v=member.transform.position;
                    string tag=" "+member.slot+"="+(member.alive?$"{v.x:0},{v.z:0}":"out");
                    if(member.team==m.AttackingTeam)a+=tag;
                    else b+=tag;
                }
                Debug.Log($"NEON_TWIN_STATE r={m.round} t={nextSample} live={relief} pair={Paired} task={m.plantedSite} outbound{a} return{b}");
                nextSample+=4;
            }
            if(m.Planted)
            {
                if(!announced)
                {
                    announced=true;
                    foreach(var f in m.fighters)
                    {
                        f.routeName=Task(f);
                        if(f.alive && f.team==m.DefendingTeam)atTask++;
                    }
                }
                return;
            }
            var leader=m.BombCarrier;
            if(leader && leader.human && !changed && leader.transform.position.x<-34 && Mathf.Abs(leader.transform.position.z)>16)
                Choose(m,leader.transform.position.z>0?0:1);
            live[0]=live[1]=0;
            foreach(var f in m.fighters)
            {
                if(!f.alive || f.team!=m.AttackingTeam)continue;
                Vector3 p=f.transform.position;
                bool inside=!Main(f);
                int wing=inside?1:0;
                live[wing]++;
                if(atPorch[wing]<0 && (p-Porch(inside)).sqrMagnitude<22)atPorch[wing]=TwinSupply.Elapsed;
                // 进入两道独立前厅的截面，按世界坐标统计，独立于寻路进度。
                if(outer<0 && (site==0?p.x>=20 && p.z>=35:p.x>=19 && p.z<=-37.5f))
                    outer=TwinSupply.Elapsed;
                if(inner<0 && (site==0?p.x>=26 && p.x<34.1f && p.z>=22 && p.z<29:p.x>=32.9f && p.z<=-23 && p.z>-28))
                    inner=TwinSupply.Elapsed;
            }
        }
        internal static void End(Match m)
        {
            float delta=outer<0||inner<0?-1:Mathf.Abs(outer-inner);
            Debug.Log($"NEON_TWIN_ROUND r={m.round} site={site} outer={outer:0.00} inner={inner:0.00} diff={delta:0.00} shift={changed} planted={m.plantedSite} main={mainFirst} porch0={atPorch[0]:0.0} porch1={atPorch[1]:0.0} firstCall={firstCall:0.0} pair={firstWave} switches={supportChanges} available={atTask}");
        }
        internal static int PathFor(Fighter f)
        {
            if(f.team!=Match.I.AttackingTeam)return 8+Wing(f.slot);
            if(!transfer || f.transform.position.x<-46 && Mathf.Abs(f.transform.position.z)<14)
                return (Main(f)?0:2)+site;
            var p=f.transform.position;
            if((site==0 && p.z>25) || (site==1 && p.z<-25))return site;
            return (Mathf.Abs(p.z)>17?4:6)+(site==1?0:1);
        }
    }

    public partial class Bot
    {
        int orderVersion;
        bool lockerDone;
        TwinSupply errand;
        float decideAt,arrivedAt;
        int reserveSite;
        internal int twinPath;
        void TwinPlan()
        {
            var m=Match.I;
            orderVersion=TwinOrders.version;
            arrivedAt=-1;
            holdZone=Attacker?TwinOrders.site:TwinOrders.Wing(f.slot);
            holdSpot=Attacker?Vector3.zero:TwinOrders.Home(f.slot);
            reserveSite=-1;
            twinPath=TwinOrders.PathFor(f);
            route=TwinWard.I.routes[twinPath];routeIdx=0;
            if(Attacker && TwinOrders.changed)
            {
                Vector3 p=f.transform.position;
                if(twinPath<4)
                {
                    float best=float.MaxValue;
                    for(int i=0;i<route.Length;i++)
                    {
                        float d=FlatDist(p,route[i]);if(d<best){routeIdx=i;best=d;}
                    }
                }
                // 从旧主路过渡时补上岔口，避免回出生点后重走。
                if(twinPath==4 || twinPath==5)
                {
                    var transfer=new Vector3[route.Length+1];
                    transfer[0]=new Vector3(-24,0,twinPath==4?33:-37);
                    route.CopyTo(transfer,1);route=transfer;
                }
            }
            repathAt=0;carrierBest=999;carrierBestAt=Time.time;carrierDirect=false;
            f.routeName=TwinOrders.Task(f);
        }
        void TwinStart()
        {
            errand=null;lockerDone=false;arrivedAt=-1;decideAt=0;
            TwinPlan();
        }
        bool TwinCollect(TwinSupply s)
        {
            if(!s || !s.Usable(f))return false;
            if(Interactable.Nearest(f)==s)
            {
                f.botMove=Vector3.zero;
                f.botUse=true;
                return true;
            }
            GoFood(s.Stand);
            return true;
        }
        bool TwinLocker()
        {
            if(lockerDone || f.pocket!=0 || Match.I.BombCarrier==f)return false;
            var m=Match.I;
            if(m.phase==Phase.Live && TwinSupply.Elapsed>3.3f){lockerDone=true;return false;}
            if(m.phase==Phase.Prep && m.phaseTimer>4)return false;
            int preferred=TwinOrders.StockFor(f);
            if(preferred<0)return false;
            var s=TwinWard.I.supplies[(Attacker?0:2)+preferred];
            if(m.player && m.player.human && m.player.team==f.team && FlatDist(m.player.transform.position,s.Anchor)<3.2f)
                return false;
            if(TwinCollect(s))return true;
            lockerDone=true;
            return false;
        }

        // 保留原有对局交互。运动目标由本组路线负责，避免队友在中庭脱离队伍。
        void KeepTogether()
        {
            var m=Match.I;
            if(f.bombBusy || f.usingInteract || route==null)return;
            if(!Attacker)
            {
                // 公开任务出现后跟随任务，直到进入目标区域。留出足够距离给其他交互者。
                if(m.Planted)
                {
                    float d=FlatDist(f.transform.position,m.bombPos);
                    if(d<Config.DefuseRange-.2f && (!m.defuser || !m.defuser.alive || m.defuser==f))
                    {
                        f.botMove=Vector3.zero;f.botUse=true;
                    }
                    else if(d>Config.SiteRadius || (!m.defuser && m.bombTimer<Config.DefuseTime+4))
                        MoveAlong(m.bombPos,true);
                }
                else if(TwinOrders.Assist(f.slot)>=0)
                {
                    var goal=TwinMove();
                    if(FlatDist(f.transform.position,goal)>10f)MoveAlong(goal,true);
                }
                return;
            }
            if(m.Planted || m.bomb!=BombState.Carried)return;
            if(TwinSupply.Elapsed>46 || m.roundClock<35 || Arena.SiteAt(f.transform.position)>=0)return;
            bool inside=twinPath>=2 && twinPath<=5;
            if((inside?TwinOrders.inner:TwinOrders.outer)>=0)return;
            if(f.slot==(m.BombCarrier?m.BombCarrier.slot:-1) && carrierDirect)return;
            f.botMove=Vector3.zero;
            var to=TwinMove();
            if(FlatDist(to,f.transform.position)>.6f)MoveAlong(to,true);
        }

        bool WantBox(TwinSupply stand)
        {
            if(TwinOrders.BoxPoint(f)!=stand.point)return false;
            var human=Match.I.player;
            return !human || !human.human || !human.alive || human.team!=f.team ||
                FlatDist(human.transform.position,stand.Stand)>13;
        }
        bool TwinTrip(Vector3 pos)
        {
            var m=Match.I;
            if(m.Planted || m.BombCarrier==f || m.bomb==BombState.Dropped || m.roundClock<28)return false;
            if(!Attacker && TwinOrders.Assist(f.slot)>=0 && (!errand || FlatDist(pos,errand.Stand)>2f))
            {
                errand=null;
                return false;
            }
            if(errand && errand.Cake && f.hp>=Config.MaxHp && !WantBox(errand))errand=null;
            if(!errand && Time.time-heardAt<1.25f)return false;
            if(errand && (Time.time>decideAt+(errand.Cake?8.5f:4.3f) || !errand.Usable(f) && !(errand.Bonus && TwinSupply.Seconds>0)))errand=null;
            if(!errand && Time.time>decideAt)
            {
                decideAt=Time.time+.8f;
                foreach(var s in TwinWard.I.supplies)
                {
                    if(s.Cabinet)continue;
                    bool almost=s.Bonus && f.pocket==0 && !s.empty && TwinSupply.Claim(f.team)==0 && TwinSupply.Seconds<=4;
                    if(!s.Usable(f) && !almost)continue;
                    bool pack=s.Cake && f.hp>=Config.MaxHp;
                    if(s.Cake && (pack ? !WantBox(s) : f.hp>87))continue;
                    if(s.Bonus && (Attacker && (TwinOrders.Main(f) || (s.point==6)!=(TwinOrders.site==0)) || !Attacker && f.slot!=2))continue;
                    float errandLimit=pack?15.75f:s.Cake?(f.hp<=60 && m.roundClock>45?32f:19f):11.5f;
                    if(FlatDist(pos,s.Stand)>errandLimit)continue;
                    // 只看同一房间，隔墙不感知库存。
                    // 用实际绕行路程限制行程。顺路打包比受伤补给的距离限制更紧。
                    if(s.Cake)
                    {
                        if(!NavMesh.SamplePosition(pos,out var from,1,NavMesh.AllAreas) ||
                           !NavMesh.SamplePosition(s.Stand,out var to,1,NavMesh.AllAreas))continue;
                        var trip=new NavMeshPath();
                        if(!NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,trip) ||
                            trip.status!=NavMeshPathStatus.PathComplete)continue;
                        float cost=0;var nodes=trip.corners;
                        for(int j=1;j<nodes.Length;j++)cost+=FlatDist(nodes[j-1],nodes[j]);
                        if(cost>errandLimit)continue;
                    }
                    else if(Physics.Linecast(f.Eye,s.Anchor,~0,QueryTriggerInteraction.Ignore))continue;
                    if(m.player && m.player.human && m.player.team==f.team && FlatDist(m.player.transform.position,s.Anchor)<5f)continue;
                    errand=s;break;
                }
            }
            if(errand && errand.Bonus && TwinSupply.Seconds>0)
            {
                GoFood(errand.Stand);return true;
            }
            return TwinCollect(errand);
        }

        Vector3 TwinMove()
        {
            var p=f.transform.position;var m=Match.I;
            if(!Attacker && reserveSite!=TwinOrders.Assist(f.slot))
            {
                if(reserveSite>=0)routeIdx=route.Length;
                reserveSite=TwinOrders.Assist(f.slot);
                holdSpot=reserveSite<0?TwinOrders.Home(f.slot):TwinOrders.Plaza(reserveSite,f.slot);
                f.routeName=TwinOrders.Task(f);
                repathAt=0;
            }
            if(!Attacker)
            {
                if(reserveSite>=0)return holdSpot;
                if(routeIdx>=route.Length-1)
                {
                    // 内侧岗位在确定需要支援前先经过东廊联络点，不等到任务公布才离开终点。
                    if(f.slot!=2)
                    {
                        int zone=TwinOrders.Wing(f.slot);
                        bool nearSide=f.slot==1 || f.slot==3;
                        if(TwinOrders.relief>=0 && TwinOrders.relief!=zone && (nearSide || TwinOrders.Paired))
                            return new Vector3(50,0,zone==0?9:-9);
                    }
                    if(f.slot==2 && f.pocket==0 && TwinSupply.Claim(f.team)==0 && TwinSupply.Elapsed<29)
                    {
                        var stand=TwinWard.I.supplies[8+TwinOrders.kiosk];
                        if(!stand.empty && TwinSupply.Elapsed>10)
                        {
                            var counter=stand.Stand;
                            if(TwinSupply.Seconds>0)counter.z+=counter.z>0?-3.4f:3.4f;
                            return counter;
                        }
                    }
                    return holdSpot;
                }
            }
            var goal=RouteGoal();
            if(!Attacker)return goal;
            bool interior=twinPath==2||twinPath==3||twinPath==4||twinPath==5;
            if(m.roundClock>36 && m.bomb==BombState.Carried && TwinOrders.Rendezvous(interior,p))
            {
                carrierBestAt=Time.time;
                return p;
            }
            float here=interior?TwinOrders.inner:TwinOrders.outer;
            float other=interior?TwinOrders.outer:TwinOrders.inner;
            if(here>=0 && FlatDist(p,Arena.SiteCenter(TwinOrders.site))<19f && arrivedAt<0)arrivedAt=Time.time;
            if(arrivedAt>=0 && other<0 && Time.time-arrivedAt<2.25f && m.roundClock>35 && m.bomb==BombState.Carried)return p;
            if(interior && routeIdx+1<route.Length && FlatDist(p,goal)<5.8f &&
               (goal-route[routeIdx+1]).sqrMagnitude<306 &&
               NavMesh.SamplePosition(p,out var cur,1.3f,NavMesh.AllAreas) &&
               !NavMesh.Raycast(cur.position,route[routeIdx+1],out _,NavMesh.AllAreas))
            {
                routeIdx++;goal=route[routeIdx];
            }
            return goal;
        }
    }
}
