using UnityEngine;
using UnityEngine.AI;

namespace NeonSiege
{
    // A single consumable carried separately from the recipe ingredients.
    public static class MarketKit
    {
        public const int Cloud=1,Ice=2,Tea=3,Toast=4,Broth=5,Slice=6;
        public static readonly string[] Names={"","奶雾罐","冰汽净化","珍珠接力","脆皮奶盖","热汤分享","切片盒"};
        static readonly string[] Marks={"","Vapour","Signal","Rush","Guard","Aid"};
        static readonly string[] Tips={"","向前铺开白雾","驱散白雾和技能封锁","群体提速、补充技能","附近队友获得护盾","附近队友恢复生命","受伤后吃切片 · 回复 25"};
        public static string Tip(int k)=>TwinWard.Active && k==Tea?"身边队友提速 15% · 3.25 秒":TwinWard.Active && k==Toast?"附近队友 20 护盾 · 5 秒":Tips[k];
        public static int Kind(KitchenStation.Kind k)
        {
            switch(k)
            {
                case KitchenStation.Kind.Freezer:return Ice;
                case KitchenStation.Kind.MilkTea:return Tea;
                case KitchenStation.Kind.Oven:return Toast;
                default:return Broth;
            }
        }
        public static bool Give(Fighter f,int k)
        {
            if(!Crossroads.Five||!f.alive||f.pocket!=0||k<1||k>Slice||(k==Slice&&!TwinWard.Active))return false;
            f.pocket=k;f.pocketAt=Time.time+.25f;
            if(f.human)Match.I.Feed("带走"+Names[k]+" · K "+Tip(k),Candy.Mint);
            if(Match.I.autoplay)Debug.Log("NEON_KIT_GET "+Names[k]);
            return true;
        }
        public static void Mark(Transform t,int k,float y)
        {
            if(k<=0 || k>=Marks.Length)return;
            var sign=Crossroads.Prop(Marks[k],Crossroads.I.transform,t.position+Vector3.up*y,0,.59f);
            var tag=sign.gameObject.AddComponent<KitSign>();tag.offset=y;tag.source=t;
        }
        public static bool Use(Fighter f)
        {
            int k=f.pocket;
            if(!Crossroads.Five||!f.alive||k==0||f.bombBusy||f.usingInteract!=null||Time.time<f.pocketAt||!Match.I.CanAct)return false;
            if(k==Slice)
            {
                if(!TwinWard.Active || f.hp<=0)return false;
                if(f.hp>=Config.MaxHp)
                {
                    if(f.human)Match.I.ui.Toast("生命已满 · 切片留在盒内");
                    return false;
                }
                f.pocket=0;f.pocketAt=Time.time+1;
                TwinSupply.HealSlice(f,true);
                return true;
            }
            Vector3 at=f.transform.position;
            Color tint=TeamPower.Mint;
            if(k==Cloud)
            {
                Vector3 d=f.AimDir;
                float range=Physics.SphereCast(f.Eye,.14f,d,out var h,10f,~0,QueryTriggerInteraction.Ignore)?Mathf.Max(0,h.distance-.3f):10f;
                Vector3 dst=f.Eye+range*d;
                dst.y=Mathf.Min(dst.y,f.Eye.y+.5f);
                at=Skills.GroundAt(dst);
                if(SteamCloud.SuppressedAt(at+Vector3.up*1.8f)||!SteamArea.Spawn(SteamKind.Valve,f,at+Vector3.up*1.8f,4.8f,6.8f,f))
                {
                    if(f.human)Match.I.Feed("这里暂时无法起雾 · 奶雾罐保留",Candy.Lemon);
                    return false;
                }
                tint=new Color(1,.83f,.95f);
            }
            else
            {
                if(k==Ice)
                {
                    SteamCloud.Suppress(at,9,3.5f);tint=Candy.Sky;
                    foreach(var a in SteamArea.Live)if(a&&Links.Flat(a.center,at)<=9)a.End();
                }
                if(k==Toast)tint=TeamPower.Gold;
                foreach(var a in Match.I.fighters)
                {
                    if(!a.alive||a.team!=f.team||(a.transform.position-at).sqrMagnitude>64)continue;
                    if(k==Ice)TeamPower.Clean(a);
                    if(k==Tea)
                    {
                        if(TwinWard.Active)a.teaUntil=Mathf.Max(a.teaUntil,Time.time+3.25f);
                        else TeamPower.Boost(a,3.25f);
                    }
                    if(k==Toast)TeamPower.Guard(a,TwinWard.Active?20:30,5);
                    if(k==Broth)a.hp=Mathf.Min(Config.MaxHp,a.hp+30);
                    TeamPower.Pop(a,Names[k],tint);
                }
            }
            f.pocket=0;f.pocketAt=Time.time+1;
            if(!TwinWard.Active)f.Food.ult=Mathf.Min(1,f.Food.ult+.075f);
            Fx.Shockwave(at,k==Cloud?4.8f:8,tint,.49f);
            UltFx.GroundRing(at,k==Cloud?4.8f:8,tint,.7f,.11f);
            Sfx.Play(k==Tea?"food_boba":"food_popcorn",at,.88f,1.3f,1,24);
            if(f.human)Match.I.Feed(Names[k]+" · "+Tip(k),tint);
            if(Match.I.autoplay)Debug.Log("NEON_KIT_USE "+Names[k]);
            return true;
        }
        public static void Think(Fighter f,bool contact)
        {
            if(f.pocket==0||Time.time<f.pocketAt)return;
            switch(f.pocket)
            {
                case Ice:if(f.Silenced||f.Revealed||SteamArea.NearBlind(f.transform.position,8))Use(f);break;
                case Broth:if(f.hp<=76)Use(f);break;
                case Slice:if(f.hp<=Config.MaxHp-TwinSupply.SliceHp)Use(f);break;
                case Cloud:if(contact&&(f.hp<88||f.slot>=2)||Match.I.Planted&&!contact)Use(f);break;
                default:if(contact||Match.I.Planted)Use(f);break;
            }
        }
        public static string Status(Fighter p)
        {
            string s="";
            void Add(string name,float until)
            {
                if(until<=Time.time)return;
                if(s.Length>0)s+="   ";
                s+=name+" "+Mathf.CeilToInt(until-Time.time)+"s";
            }
            Add("封锁 F/X",p.silenceUntil);
            if(p.Foam>0)Add("护盾 "+Mathf.CeilToInt(p.Foam),p.foamUntil);
            Add("续命",p.pactUntil);Add("提速",Mathf.Max(p.rushUntil,p.teaUntil));
            return s;
        }
    }
    public sealed class KitSign:MonoBehaviour
    {
        public float offset;public Transform source;
        Snack snack;SteamCart cart;KitchenStation station;Renderer[] pieces;
        void Start()
        {
            snack=source.GetComponent<Snack>();cart=source.GetComponent<SteamCart>();
            station=source.GetComponent<KitchenStation>();pieces=GetComponentsInChildren<Renderer>();
        }
        void LateUpdate()
        {
            var m=Match.I;if(!source){Destroy(gameObject);return;}if(!m||!m.player)return;
            var p=m.player;
            bool show=source.gameObject.activeInHierarchy&&Crossroads.Five&&(!snack||!snack.Eaten)&&(!cart||cart.Ready)&&(!station||station.CooldownLeft(p)<=0);
            foreach(var r in pieces)if(r.enabled!=show)r.enabled=show;
            if(!show)return;
            transform.position=source.position+Vector3.up*(offset+.081f*Mathf.Sin(Time.time*3.2f));
            transform.rotation=Quaternion.Euler(0,Time.time*75,0);
        }
    }
    public sealed class SteamCart:Interactable
    {
        float again;Transform lid;
        public bool Ready=>Time.time>=again;
        public static void Build(Transform root,float x,float z,int k)
        {
            var tr=new GameObject("街角补给 · "+MarketKit.Names[k]).transform;
            tr.SetParent(root,false);tr.position=new Vector3(x,.02f,z);
            var c=tr.gameObject.AddComponent<SteamCart>();
            c.kind=k;c.range=2.68f;c.holdTime=.42f;
            c.lid=Crossroads.Prop("Kettle",tr,Vector3.zero,z>0?180:0,.92f);
            MarketKit.Mark(tr,k,1.77f);
        }
        public int kind;
        public override Vector3 Anchor=>transform.position+Vector3.up*.82f;
        public override bool Usable(Fighter f)=>Crossroads.Five&&f.alive&&f.pocket==0&&Ready;
        public override string Prompt(Fighter f)=>"按住 G 带走"+MarketKit.Names[kind]+" · K 使用";
        public override void ResetRound(){base.ResetRound();again=0;}
        protected override void Complete(Fighter f)
        {
            if(!MarketKit.Give(f,kind))return;
            again=Time.time+23;SweetBurst.Pickup(Anchor,Candy.Mint);
        }
        void Update()
        {
            lid.localScale=Vector3.Lerp(lid.localScale,Vector3.one*(Ready?.92f:.52f),Time.deltaTime*8);
        }
    }
}
