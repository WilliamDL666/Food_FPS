using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

namespace NeonSiege
{
    // 每局 8 个位置，10 份库存。没有定时补货或随机权重。
    public sealed class TwinSupply : Interactable
    {
        public const float UnlockAt=20;
        public const float SliceHp=25;
        static readonly HashSet<Fighter> served=new HashSet<Fighter>();
        static readonly int[] claimed=new int[2];
        public int point, kind;
        public bool empty;
        readonly bool[] seen=new bool[2];
        public bool Cabinet=>point<2;
        public bool Cake=>point>=2 && point<=5;
        public bool Bonus=>point>=6;
        public int Team => point==0 ? Match.I.AttackingTeam : Match.I.DefendingTeam;
        public string Title=>Cake?"草莓切片":MarketKit.Names[kind];
        public Vector3 Stand=>transform.position+axis;
        public override Vector3 Anchor=>transform.position+Vector3.up*(Cabinet?1.055f:Cake?.94f:1.21f);
        public static int Claim(int team)=>claimed[team];
        public static bool TookSlice(Fighter f)=>served.Contains(f);
        public static float Elapsed=>Match.I.phase==Phase.Live?Mathf.Max(0,Time.time-Match.I.liveStartedAt):0;
        public static int Seconds=>Mathf.CeilToInt(Mathf.Max(0,UnlockAt-Elapsed));
        internal static void ResetStock() { served.Clear();claimed[0]=claimed[1]=0; }
        public bool KnownEmpty(int team)=>empty && ((Cabinet && Team==team) || seen[team]);
        Transform item,boxRoot,hinge,smallSlice;
        float packedAt;
        internal bool Packing=>boxRoot && boxRoot.gameObject.activeSelf;
        Vector3 axis,basePos;
        float nextSight;
        internal static void Build(TwinWard w,List<NavMeshBuildSource> geometry)
        {
            for(int i=0;i<8;i++)
            {
                var p=TwinWard.Point(w.plan.pickup[i]);
                bool cab=i<2;bool food=i>=2&&i<=5;
                var model=w.Model(cab?"Locker":food?"Saucer":i==6?"Tea":"Toast",w.transform,p,cab?90:0);
                var size=cab?new Vector3(2.61f,2.1f,1):food?new Vector3(1.28f,.61f,1.28f):new Vector3(1.53f,1.05f,1.53f);
                var col=model.gameObject.AddComponent<BoxCollider>();
                col.center=Vector3.up*size.y*.5f;col.size=size;
                geometry.Add(new NavMeshBuildSource{
                    shape=NavMeshBuildSourceShape.ModifierBox, area=1, size=new Vector3(size.x,3,size.z),
                    transform=Matrix4x4.TRS(p,model.rotation,Vector3.one)
                });
                // 盘底接触阴影随街区明暗场统一生成。
                for(int j=0;j<(cab?2:1);j++)
                {
                    int k=cab?j+1:food?0:i==6?MarketKit.Tea:MarketKit.Toast;
                    Vector3 off=cab?new Vector3(i==0?.51f:-.51f,0,j==0?.59f:-.59f):Vector3.zero;
                    var g=w.Node("补给 "+i+" · "+(food?"草莓切片":MarketKit.Names[k]),p+off);
                    var s=g.gameObject.AddComponent<TwinSupply>();
                    s.point=i;s.kind=k;s.holdTime=cab?.42f:food?.5f:.8f;s.range=cab?2.3f:food?1.9f:2.15f;
                    s.axis=(cab?(i==0?Vector3.right:Vector3.left):food?(i<4?Vector3.back*(i==2?1:-1):Vector3.left):Vector3.back*(i==6?1:-1))*1.32f;
                    if(cab)
                    {
                        s.item=Crossroads.Prop(k==MarketKit.Cloud?"Vapour":"Signal",g,new Vector3(i==0?.1f:-.1f,1.065f,0),i==0?90:-90,.79f);
                        float face=i==0?1:-1;
                        var tag=w.Model("Board",g,new Vector3(face*.077f,1.745f,0),face*90);
                        tag.localScale=new Vector3(.24f,.246f,.328f);
                        TwinSigns.Caption(g,k==1?"奶雾":"净化",new Vector3(face*.16f,1.753f,0),-face*90,.018f,Candy.Cream);
                    }
                    else
                    {
                        s.item=w.Model(food?"Slice":i==6?"Cup":"Cap",g,Vector3.up*(food?.682f:1.145f));
                    }
                    s.basePos=s.item.localPosition;
                    if(s.Cake)s.MakeBox(w,g);
                    w.supplies.Add(s);
                    if(!cab || j==0)g.gameObject.AddComponent<TwinPin>().Init(s);
                }
            }
        }
        public override void ResetRound()
        {
            base.ResetRound();empty=seen[0]=seen[1]=false;
            nextSight=0;item.gameObject.SetActive(true);item.localPosition=basePos;
            if(Packing)boxRoot.gameObject.SetActive(false);
        }
        public override bool Usable(Fighter f)
        {
            if(empty || !f || !f.alive || !TwinWard.Active || f.bombBusy)return false;
            if(user && user!=f && user.alive && user.usingInteract==this)return false;
            if(Match.I.phase!=Phase.Live && !(Cabinet && Match.I.phase==Phase.Prep))return false;
            if(Cake)return !served.Contains(f) && (f.hp<Config.MaxHp || f.pocket==0);
            if(f.pocket!=0)return false;
            return Cabinet ? f.team==Team : Seconds==0 && claimed[f.team]==0;
        }
        public override string Prompt(Fighter f)
        {
            if(Cake && f.pocket==MarketKit.Slice)return f.hp<Config.MaxHp?"K  吃盒内切片  ·  回复 25":"切片已打包  ·  受伤后按 K";
            if(empty)return "已取走 · 下回合补货";
            if(Cabinet && f.team!=Team)return "对方队柜";
            if(Bonus && claimed[f.team]!=0)return "本队已领取"+MarketKit.Names[claimed[f.team]];
            if(Bonus && Seconds>0)return Title+" · "+Seconds+" 秒后开放";
            if(Cake)
            {
                if(served.Contains(f))return "本回合已领过切片";
                if(f.hp>=Config.MaxHp)return f.pocket==0?"打包草莓切片  ·  占一格口袋":"口袋已满  ·  受伤后可现吃";
                return "吃草莓切片  +"+Mathf.CeilToInt(Mathf.Min(SliceHp,Config.MaxHp-f.hp))+" 生命";
            }
            if(f.pocket!=0)return "口袋已满 · K 使用"+MarketKit.Names[f.pocket];
            return "带走"+Title+" · K 使用";
        }
        internal static void HealSlice(Fighter f,bool packed)
        {
            float prev=f.hp;
            f.hp=Mathf.Min(Config.MaxHp,f.hp+SliceHp);
            int restored=Mathf.CeilToInt(f.hp-prev);
            TeamPower.Pop(f,"+"+restored,Candy.Mint);
            if(packed)
            {
                var at=f.transform.position+Vector3.up*.93f;
                Fx.Burst(at,Vector3.up,Candy.Berry,8,1.3f,.047f,.46f,-.6f);
                Fx.Burst(at,Vector3.up,Candy.Cream,7,1.05f,.037f,.42f,-.55f);
                UltFx.GroundRing(f.transform.position+Vector3.up*.025f,1.12f,Candy.Mint,.48f,.07f);
                Sfx.Play("food_boba",at,.78f,1.19f,1,12);
            }
            if(f.human)
            {
                Match.I.Feed("草莓切片   +"+restored+" 生命 · 本回合已领取",Candy.Mint);
                Match.I.ui.Toast("草莓切片    +"+restored+" 生命");
            }
            if(Match.I.autoplay)
                Debug.Log($"NEON_SLICE_HEAL r={Match.I.round} team={f.team} slot={f.slot} box={(packed?1:0)} hp={f.hp-prev:0.00} time={Elapsed:0.0}");
        }
        protected override void Complete(Fighter f)
        {
            if(!Usable(f))return;
            bool pack=Cake && f.hp>=Config.MaxHp;
            if(Cake)
            {
                if(pack)
                {
                    if(!MarketKit.Give(f,MarketKit.Slice))return;
                    if(f.human)Match.I.ui.Toast("切片已打包  ·  受伤后按 K 吃");
                }
                else HealSlice(f,false);
                served.Add(f);
            }
            else
            {
                if(!MarketKit.Give(f,kind))return;
                if(Bonus)claimed[f.team]=kind;
            }
            seen[f.team]=empty=true;item.gameObject.SetActive(false);
            if(pack)BeginPack(f);
            Sfx.Play(Cake?"food_boba":"food_popcorn",Anchor,.72f,1.22f,1,14);
            Fx.Burst(Anchor,Vector3.up,Cake?Candy.Berry:Candy.Mint,10,1.6f,.051f,.4f,-.5f);
            if(Match.I.autoplay)Debug.Log($"NEON_TWIN_TAKE r={Match.I.round} time={Elapsed:0.0} team={f.team} slot={f.slot} point={point} kind={kind} box={(pack?1:0)}");
        }
        // 在盘子上完成一次合盖。四个盘子复用各自的盒子，不创建碰撞体或额外库存。
        void MakeBox(TwinWard ward,Transform stand)
        {
            boxRoot=new GameObject("草莓外带盒").transform;
            boxRoot.SetParent(stand,false);
            ward.Model("BoxBase",boxRoot,Vector3.zero);
            hinge=new GameObject("后沿折页").transform;
            hinge.SetParent(boxRoot,false);
            hinge.localPosition=new Vector3(0,.49f,.36f);
            ward.Model("BoxLid",hinge,new Vector3(0,0,-.36f));
            smallSlice=ward.Model("Slice",boxRoot,Vector3.zero);
            boxRoot.gameObject.SetActive(false);
        }
        void BeginPack(Fighter f)
        {
            var forward=Vector3.ProjectOnPlane(transform.position-f.transform.position,Vector3.up);
            boxRoot.rotation=Quaternion.LookRotation(forward.sqrMagnitude>.0001f?forward:Vector3.forward);
            packedAt=Time.time;
            boxRoot.gameObject.SetActive(true);
            AnimateBox();
        }
        void AnimateBox()
        {
            float t=Time.time-packedAt;
            if(t>=1.28f){boxRoot.gameObject.SetActive(false);return;}
            bool low=GameSettings.LowMotion;
            float stow=low?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.105f,.30f,t));
            smallSlice.localPosition=Vector3.up*Mathf.Lerp(.267f,.153f,stow);
            smallSlice.localScale=Vector3.one*Mathf.Lerp(.536f,.272f,stow);
            float close=low?1:Mathf.Clamp01((t-.19f)/.33f);
            float degrees=98*(1-close*close);
            if(!low && t>.52f && t<.66f)degrees=3.1f*Mathf.Sin((t-.52f)*Mathf.PI/.14f);
            hinge.localRotation=Quaternion.Euler(degrees,0,0);
            float leave=low?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.95f,1.28f,t));
            float pop=low?1:Mathf.SmoothStep(.31f,1,Mathf.Clamp01(t/.105f));
            float hop=low?0:Mathf.Max(0,t-.52f);
            float bounce=Mathf.Max(0,1.14f*hop-4.905f*hop*hop);
            boxRoot.localPosition=Vector3.up*(.633f+bounce+.23f*leave);
            boxRoot.localScale=Vector3.one*Mathf.Max(.005f,pop*(1-leave));
        }
        void Update()
        {
            if(Packing)AnimateBox();
            var m=Match.I;
            if(empty)
            {
                // 地图只记录本方亲眼确认的空盘，敌方领取不即刻广播。
                if(!m || !m.player || !m.player.alive || Time.time<nextSight)return;
                nextSight=Time.time+.18f;
                var f=m.player;
                if(seen[f.team] || (f.Eye-Anchor).sqrMagnitude>42.25f)return;
                if(Vector3.Dot(f.AimDir,(Anchor-f.Eye).normalized)>.46f &&
                    !Physics.Linecast(f.Eye,Anchor,~0,QueryTriggerInteraction.Ignore))seen[f.team]=true;
                return;
            }
            if(Cabinet)return;
            if(Bonus && Seconds>0)
            {
                item.localPosition=basePos;
                item.localScale=Vector3.one*.57f;
                item.localRotation=Quaternion.Euler(0,18,0);
                return;
            }
            item.localScale=Vector3.one;
            if(GameSettings.LowMotion){item.localPosition=basePos;item.localRotation=Quaternion.Euler(0,18,0);return;}
            item.localPosition=basePos+Vector3.up*(.025f+.045f*Mathf.Sin(Time.time*2.6f+point));
            item.localRotation=Quaternion.Euler(0,Time.time*42+point*57,0);
        }
    }
}
