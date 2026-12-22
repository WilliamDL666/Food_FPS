using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
namespace NeonSiege
{
    // 只保留本回合最近四秒的经过位置。回放不持有被观察者的实时 Transform。
    public sealed class StreetHistory:MonoBehaviour
    {
        internal struct Sample {public Vector3 pos;public float time,yaw;}
        readonly List<Sample> track=new List<Sample>(28);
        float next;
        Fighter f;
        void Awake(){f=GetComponent<Fighter>();}
        internal void Clear(){track.Clear();next=0;}
        void LateUpdate()
        {
            if(!f||!f.alive||!Match.I||Match.I.phase!=Phase.Live){Clear();return;}
            if(Time.time<next)return;
            next=Time.time+.175f;
            if(Time.time<f.hiddenFromScanUntil){track.Clear();return;}
            if(track.Count>0&&(track[track.Count-1].pos-f.transform.position).sqrMagnitude>81)track.Clear();
            if(track.Count>=24)track.RemoveAt(0);
            track.Add(new Sample{time=Time.time,pos=f.transform.position,yaw=f.yaw});
        }
        internal Sample[] Read()
        {
            int end=track.Count-1;
            while(end>=0&&Time.time-track[end].time<.48f)end--;
            if(end<0)return System.Array.Empty<Sample>();
            return track.GetRange(0,end+1).ToArray();
        }
    }

    public sealed class Signature:MonoBehaviour
    {
        public TeamPower tactic;
        public static string[] Names=>Crossroads.Five?TeamPower.Names:ArcadeNames;
        public static string[] Guide=>Crossroads.Five?TeamPower.Guide:ArcadeGuide;
        public static string[] Counter=>Crossroads.Five?TeamPower.Counter:ArcadeCounter;
        static readonly string[] ArcadeNames={"汽水快线","千层折桥","布丁救援车","寿司回放机","三拍生日会","发条替身秀"};
        static readonly string[] ArcadeGuide={
            "沿街铺出汽水滑道，队友可一起滑行",
            "朝高台或对岸展开公共折桥，闪灯后收回",
            "自己驾驶，队友靠近按 K 上下车",
            "回放过去的脚印与身影，显示来路",
            "三格蛋糕随烛光逐拍弹起，错开节拍通过",
            "两只发条替身分头跑动，模仿脚步声"};
        static readonly string[] ArcadeCounter={
            "泡沫指向出口","双方都能上桥","小车进不了窄巷","折返可改变去向","留意发亮的下一格","看背后有没有发条"};
        public static readonly List<Signature> Live=new List<Signature>();
        public static Signature Last(Role role)
        {
            for(int j=Live.Count-1;j>=0;j--)if(Live[j]&&Live[j].role==role)return Live[j];
            return null;
        }
        public static void Clear()
        {
            foreach(var a in Live.ToArray())if(a)a.Retire(false);
            Live.Clear();
            if(Match.I)foreach(var f in Match.I.fighters)if(f&&f.TryGetComponent<StreetHistory>(out var h))h.Clear();
        }
        public Fighter owner,passenger;
        public Role role;
        public int beats,echoes,parts;
        public float life,born;
        public bool Riding=>passenger;
        public Vector3 Heading(int index)=>headings[index];
        public Vector3 target;
        public bool deployed;
        Vector3 start,forward,right;
        bool ended;
        float next;
        static readonly Vector3 up=Vector3.up;
        static bool Valid(Fighter f)=>f&&f.alive&&f.cc&&f.cc.enabled;
        static Vector3 Facing(float yaw)=>Quaternion.Euler(0,yaw,0)*Vector3.forward;
        Transform Model(string id,Vector3 pos,float yaw=0,float scale=1)
        {
            Transform t=Harbour.Model(id,transform,pos,yaw,scale);parts++;return t;
        }
        public static bool Cast(Fighter f,Vector3 ground)=>Launch(f,ground,Crossroads.Five);
        internal static bool ArcadeCast(Fighter f)=>Launch(f,f.transform.position+Facing(f.yaw)*4,false);
        internal static bool Launch(Fighter f,Vector3 ground,bool team)
        {
            var sig=new GameObject(Names[(int)f.role]).AddComponent<Signature>();
            sig.owner=f;sig.role=f.role;sig.start=f.transform.position;
            sig.forward=Facing(f.yaw);sig.right=Vector3.Cross(up,sig.forward);
            sig.target=ground;sig.born=Time.time;
            if(team)sig.tactic=sig.gameObject.AddComponent<TeamPower>();
            if(!(team?sig.tactic.Begin(sig):sig.Create()))
            {
                if(f.human)Match.I.Feed("前面空间不足，换个方向再试 · 能量保留",f.Hero.tint);
                Destroy(sig.gameObject);return false;
            }
            Live.Add(sig);f.Food.ult=0;
            Match.I.Feed((f.human?"你":f.Hero.name)+" 放出「"+Names[(int)f.role]+"」",f.Hero.tint);
            UltWarn.OnUlt(f,sig.target);V24.OnUlt(f,sig.target);
            if(!GameSettings.LowMotion)
            {
                // 远处读图用的短标记，不覆盖街面主体。
                var at=f.role==Role.Ember||f.role==Role.Rivet?sig.target:sig.start;
                UltFx.Beacon(at,f.Hero.tint,new Color(.16f,.06f,.16f),7.3f,.44f,.41f);
            }
            UltFx.LastCast=f.role.ToString();UltFx.LastCastAt=Time.time;UltFx.Casts++;
            f.ViewNudge(.47f,2.5f,.062f);
            if(f.human&&Match.I.ui)Match.I.ui.UltBanner(Names[(int)f.role],Guide[(int)f.role],f.Hero.tint);
            return true;
        }
        bool Create()
        {
            switch(role)
            {
                case Role.Falcon:life=5.8f;return Surf();
                case Role.Rivet:life=12;return Fold();
                case Role.Ironwall:life=8;return Rescue();
                case Role.Raven:life=3.7f;Replay();return true;
                case Role.Ember:life=2.78f;return Party();
                default:life=6;return Parade();
            }
        }
        internal void Retire(bool show)
        {
            if(ended)return;ended=true;
            Live.Remove(this);
            if(show)UltFx.End(owner,role,target);
            gameObject.SetActive(false);Destroy(gameObject);
        }
        void OnDestroy(){Live.Remove(this);if(ribbon)Destroy(ribbon);}
        void Update()
        {
            if(!Match.I||Match.I.phase!=Phase.Live){Retire(false);return;}
            float age=Time.time-born;
            if(age>=life||!owner||!tactic&&role==Role.Ironwall&&!Valid(owner)){Retire(true);return;}
            if(tactic)return;
            switch(role)
            {
                case Role.Falcon:Waves(age);break;
                case Role.Rivet:Unfold(age);break;
                case Role.Ironwall:Ride(age);break;
                case Role.Raven:Rewind(age);break;
                case Role.Ember:Beat(age);break;
                default:Wind(age);break;
            }
        }
        // 以脚下为基准投射到附近地面，不把路径吸到头顶的桥上。
        static bool Floor(Vector3 near,out Vector3 p,float above=.72f,float below=.88f)
        {
            p=near;
            if(!Physics.Raycast(near+up*above,Vector3.down,out RaycastHit h,above+below,~0,QueryTriggerInteraction.Ignore)
                ||h.normal.y<.72f||h.collider.GetComponentInParent<Fighter>())return false;
            p=h.point;return true;
        }
        static bool Free(Vector3 a,Vector3 b,float radius)
        {
            foreach(var h in Physics.SphereCastAll(a,radius,b-a,(b-a).magnitude,~0,QueryTriggerInteraction.Ignore))
                if(!h.collider.GetComponentInParent<Fighter>())return false;
            return true;
        }
        readonly List<Vector3> path=new List<Vector3>();
        Mesh ribbon;Transform wave,board;
        Transform[] drops;
        bool Surf()
        {
            path.Add(start);
            Vector3 prev=start;
            float sign=owner.human&&Input.GetKey(KeyCode.A)?-1:1;
            for(int j=1;j<=26;j++)
            {
                float d=j*.882f;
                Vector3 n=start+forward*d+right*(sign*(1-Mathf.Cos(d*.183f))*.836f);
                n.y=prev.y;
                if(!Free(prev+up,n+up,.41f)||!Floor(n,out var p)||Harbour.Water(p))break;
                path.Add(p);prev=p;
            }
            if(path.Count<4)return false;
            target=prev;
            var v=new List<Vector3>();var tri=new List<int>();
            for(int i=0;i<path.Count;i++)
            {
                Vector3 dir=path[Mathf.Min(path.Count-1,i+1)]-path[Mathf.Max(0,i-1)];
                Vector3 side=Vector3.Cross(up,dir).normalized;
                float w=Mathf.Min(1,Mathf.Min((i+1)*.45f,(path.Count-i)*.46f));
                for(int j=0;j<9;j++)
                {
                    float u=(j-4)*.25f;
                    v.Add(path[i]+side*(u*.975f*w)+up*(.072f+.241f*u*u*u*u*w));
                    if(i==0||j==0)continue;
                    int k=v.Count-1;
                    tri.AddRange(new[]{k-10,k-1,k,k-10,k,k-9});
                }
            }
            wave=new GameObject("沿街糖浆").transform;wave.SetParent(transform);
            ribbon=new Mesh{ name="气泡滑道" };ribbon.SetVertices(v);ribbon.SetTriangles(tri,0);ribbon.RecalculateNormals();
            wave.gameObject.AddComponent<MeshFilter>().sharedMesh=ribbon;
            wave.gameObject.AddComponent<MeshRenderer>();
            Harbour.Glass(wave,new Color(.038f,.944f,.845f,.73f));
            drops=new Transform[GameSettings.LowMotion?5:17];
            for(int i=0;i<drops.Length;i++)
            {
                var t=drops[i]=GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
                t.GetComponent<Collider>().enabled=false;Destroy(t.GetComponent<Collider>());
                t.SetParent(transform);Harbour.Glass(t,new Color(.53f,1,1,.64f));
            }
            parts=path.Count;
            Sfx.Play("harbour_slide",start,1,1,1,36);
            return true;
        }
        void Waves(float t)
        {
            for(int j=0;j<drops.Length;j++)
            {
                float u=Mathf.Repeat(t*.398f+j*.618f,1)*(path.Count-1);int k=(int)u;
                var b=drops[j];
                b.position=Vector3.Lerp(path[k],path[k+1],u-k)+up*(.258f+.134f*Mathf.Sin(4*u))+right*((j%2==1?1:-1)*.913f);
                b.localScale=Vector3.one*(.19f+.111f*Mathf.Sin(3*u));
            }
        }
        public static bool Driving(Fighter f)
        {
            foreach(var a in Live)
                if(a && !a.tactic && a.role==Role.Ironwall && a.owner==f)return true;
            return false;
        }
        public static Vector3 Flow(Fighter f,Vector3 plan,Vector3 wish)
        {
            foreach(var a in Live)
            {
                if(!a||a.tactic||!Pings.SameTeam(a.owner,f))continue;
                if(a.role==Role.Ironwall)
                {
                    if(a.passenger==f)return Vector3.zero;
                    if(a.owner==f)
                    {
                        var wall=f.transform.position+up*.88f;
                        if(plan.sqrMagnitude>.01f&&Physics.SphereCast(wall,.798f,plan.normalized,out var hit,.395f,~0,QueryTriggerInteraction.Ignore)
                            &&!hit.collider.GetComponentInParent<Fighter>())return plan*.27f;
                        return Vector3.ClampMagnitude(plan,9.74f);
                    }
                }
                if(a.role!=Role.Falcon)continue;
                int nearest=-1;float min=1.13f;
                for(int i=0;i<a.path.Count;i++)
                {
                    float d=(a.path[i]-f.transform.position).sqrMagnitude;
                    if(d<min){nearest=i;min=d;}
                }
                if(nearest<0||nearest>=a.path.Count-1)continue;
                var dir=Vector3.ProjectOnPlane(a.path[nearest+1]-a.path[nearest],up).normalized;
                if(Vector3.Dot(wish,dir)<-.34f)return plan;
                return dir*10.82f+Vector3.ProjectOnPlane(wish,dir)*4.26f;
            }
            return plan;
        }

        // 最近可落脚的高台优先。没有高差时，在平地展开微拱段，留出桥面通道。
        Vector3 foot,last;
        Transform[] hinges;
        Vector3[] steps;
        public bool Arched=>steps!=null;
        // 两岸自动吸附。桥底净高覆盖渡船篷顶，坡度保持在控制器 45 度以内。
        bool CanalBridge()
        {
            float side=Mathf.Sign(forward.z);
            float ahead=(Harbour.WaterZ-start.z)*side;
            if(!Harbour.I||Mathf.Abs(forward.z)<.904f||ahead<2.33f||ahead>8.32f||start.y>1.21f)return false;
            float x=start.x+forward.x*1.21f;
            if(x< -22.31f||x>18.1f||Mathf.Abs(x+6)<4.11f)return false;
            var center=new Vector3(x,0,Harbour.WaterZ);
            var dir=Vector3.forward*side;
            if(!Floor(center-dir*6.12f,out var a,1.27f)||!Floor(center+dir*6.12f,out var b,1.27f))return false;
            var top=center+up*3.603f;
            var c=top-dir*1.53f;var d=top+dir*1.53f;
            foreach(float sideOffset in new[]{-.98f,0,.98f})
            {
                var offset=Vector3.right*sideOffset;
                foreach(float h in new[]{.69f,1.55f})
                {
                    var k=offset+up*h;
                    if(!Free(a+k,c+k,.285f)||!Free(c+k,d+k,.285f)||!Free(d+k,b+k,.285f))return false;
                }
            }
            steps=new Vector3[16];
            for(int j=0;j<=6;j++){steps[j]=Vector3.Lerp(a,c,j/6f);steps[9+j]=Vector3.Lerp(d,b,j/6f);}
            for(int j=1;j<3;j++)steps[6+j]=Vector3.Lerp(c,d,j/3f);
            foot=a;last=b;return true;
        }
        bool Fold()
        {
            if(!CanalBridge()&&!StraightBridge())return false;
            target=last;
            int count=Arched?steps.Length-1:Mathf.CeilToInt((last-foot).magnitude/.921f);
            hinges=new Transform[count];
            for(int j=0;j<count;j++)hinges[j]=Model("Fold",foot);
            Sfx.Play("harbour_fold",foot,1,.75f,1,32);
            Unfold(0);return true;
        }
        bool StraightBridge()
        {
            Vector3 origin=start+forward*.84f;
            foot=origin;
            if(Floor(origin,out var ground))foot=ground;
            float best=-1;
            for(float d=12;d>=4;d-=.5f)
            {
                Vector3 b=foot+forward*d;
                if(!Floor(b,out var land,4.42f,3.91f)||Harbour.Water(land))continue;
                if((foot.z-Harbour.WaterZ)*(land.z-Harbour.WaterZ)<0 && Harbour.Water((foot+land)*.5f))continue;
                float h=land.y-foot.y;
                if(Mathf.Abs(h)>d*.563f||Mathf.Abs(h)>4.13f||Mathf.Abs(land.x)>Arena.HalfX-1||Mathf.Abs(land.z)>Arena.HalfZ-1)continue;
                float score=(Mathf.Abs(h)>.91f?22:0)+d;
                if(score<=best)continue;
                if(!Free(foot+up*.84f,land+up*.84f,.372f)||!Free(foot+up*1.58f,land+up*1.58f,.32f))continue;
                bool legal=true;
                foreach(float lateral in new[]{-1f,1f})
                {
                    Vector3 l=right*lateral;
                    if(!Free(foot+l+up*.88f,land+l+up*.88f,.28f)){legal=false;break;}
                }
                if(!legal)continue;
                best=score;last=land;
            }
            if(best<0)
            {
                // 保留能量，玩家可以重新选择落点。
                return false;
            }
            if(Mathf.Abs(last.y-foot.y)<.41f)
            {
                // 保持桥面在汽水波纹上方，接岸处仍低于角色迈步高度。
                foot+=up*.17f;last+=up*.17f;
            }
            return true;
        }
        void Unfold(float age)
        {
            var q=Quaternion.LookRotation(last-foot);
            float step=(last-foot).magnitude/hinges.Length;
            for(int j=0;j<hinges.Length;j++)
            {
                float u=j/(float)hinges.Length;
                float a=Mathf.Clamp01((age-u*.54f)/.216f)*Mathf.Clamp01((life-age)/.25f);
                float blink=age>life-2?.12f*Mathf.Max(0,Mathf.Cos((life-age+u)*10)):0;
                Transform t=hinges[j];t.gameObject.SetActive(a>.016f);
                if(Arched){var d=steps[j+1]-steps[j];q=Quaternion.LookRotation(d);step=d.magnitude;}
                t.localScale=new Vector3(1,1,step*a/.92f);
                t.rotation=q*Quaternion.Euler((j%2==0?1:-1)*64*(1-a),0,0);
                t.position=(Arched?(steps[j]+steps[j+1])*.5f:Vector3.Lerp(foot,last,(j+.5f)/hinges.Length))-up*(.307f-blink);
            }
            if(age>=.76f&&!deployed)
            {
                deployed=true;
                if(Arched)
                {
                    Harbour.Incline(transform,steps[0]+up*.072f,steps[6]+up*.072f,2.707f,"折桥南坡");
                    Harbour.Incline(transform,steps[6]+up*.056f,steps[9]+up*.056f,2.707f,"折桥通行面");
                    Harbour.Incline(transform,steps[9]+up*.072f,steps[15]+up*.072f,2.707f,"折桥北坡");
                }
                else Harbour.Incline(transform,foot+up*.056f,last+up*.056f,2.707f,"折桥通行面");
                Sfx.Play("harbour_fold",last,1,1.27f,1,28);
            }
        }
        // 角色的控制器继续负责碰撞。跟车有遮挡、离队、下车时不直接修改坐标。
        Transform canopy;
        bool Rescue()
        {
            board=Model("Bus",start,owner.yaw);
            canopy=Harbour.Model("Canopy",board,Vector3.zero);
            Harbour.Glass(canopy,new Color(1,.604f,.141f,.149f));
            Sfx.Play("harbour_bell",start,.85f,.794f,1,26);
            return true;
        }
        public static bool Board(Fighter f)
        {
            if(!Valid(f)||f.bombBusy||Driving(f))return false;
            foreach(var s in Live)if(s.passenger==f){s.passenger=null;return true;}
            foreach(var s in Live)
                if(!s.tactic&&s.role==Role.Ironwall&&!s.passenger&&s.owner!=f&&Valid(s.owner)&&Pings.SameTeam(s.owner,f)
                    &&(f.transform.position-s.owner.transform.position).sqrMagnitude<=7.84f&&Free(f.Chest,s.owner.Chest,.214f))
                {
                    s.passenger=f;Sfx.Play("harbour_bell",f.Chest,.75f,1.12f,1,27);return true;
                }
            return false;
        }
        void Ride(float age)
        {
            var yaw=Quaternion.Euler(0,owner.yaw,0);var side=yaw*Vector3.right;
            board.position=owner.transform.position+side*(passenger?.47f:0)+up*(.035f+.026f*Mathf.Sin(17*age));board.rotation=yaw;
            bool riding=owner.human||passenger&&passenger.human;
            canopy.gameObject.SetActive(!riding);
            if(!passenger&&age>.42f)
                foreach(var f in Match.I.fighters)
                {
                    if(f==owner||!Valid(f)||!Pings.SameTeam(f,owner)||f.bombBusy||(owner.transform.position-f.transform.position).sqrMagnitude>7.84f)continue;
                    if(f.human&&Time.time>=next){SkillPop.World(f.Chest+up*.6f,"K 上车 · 再按下车",Color.yellow,board);next=Time.time+1.22f;}
                    if(!f.human&&f.hp<71&&Board(f))break;
                }
            if(!passenger)return;
            if(!Valid(passenger)||passenger.bombBusy||!Pings.SameTeam(passenger,owner)){passenger=null;return;}
            var delta=owner.transform.position+side*.964f-passenger.transform.position;
            if(delta.sqrMagnitude>10.24f||!Free(passenger.Chest,owner.Chest,.19f)){passenger=null;return;}
            passenger.cc.Move(Vector3.ClampMagnitude(delta,Time.deltaTime*14.5f));
        }
        sealed class Track
        {
            public StreetHistory.Sample[] samples;
            public Transform[] ghosts;
            
        }
        readonly List<Track> film=new List<Track>();
        void Replay()
        {
            target=start+forward*1.36f;
            if(!Free(start+up,target+up,.32f))target=start+right*.44f;
            board=Model("Reel",target,owner.yaw);
            Sfx.Play("food_sushi",target,1,.92f,1,38);
            bool local=Match.I.player&&Pings.SameTeam(owner,Match.I.player);
            foreach(var f in Match.I.fighters)
            {
                if(!Valid(f)||Pings.SameTeam(owner,f)||Time.time<f.hiddenFromScanUntil||!f.TryGetComponent<StreetHistory>(out var h))continue;
                var frames=h.Read();if(frames.Length<1)continue;
                var track=new Track{samples=frames,ghosts=new Transform[3]};
                film.Add(track);echoes+=frames.Length;
                var point=frames[frames.Length-1].pos;
                foreach(var mate in Match.I.fighters)
                    if(Valid(mate)&&Pings.SameTeam(owner,mate)&&!mate.human&&mate.TryGetComponent<Bot>(out var bot))bot.Hear(owner,point,.63f);
                if(!local)continue;
                for(int i=0;i<3;i++)
                {
                    var t=track.ghosts[i]=Model("Decoy",frames[0].pos);
                    Harbour.Glass(t,new Color(.084f,.929f,1,.72f-.19f*i));
                }
                for(int j=0;j<frames.Length;j+=2)
                    Model("Print",frames[j].pos+up*.031f,frames[j].yaw);
            }
            if(echoes==0&&owner.human)Match.I.Feed("放映机还没有可用的足迹",Skills.Mustard);
        }
        void Rewind(float age)
        {
            foreach(var filmstrip in film)
            {
                if(!filmstrip.ghosts[0])continue;
                var a=filmstrip.samples;
                for(int j=0;j<3;j++)
                {
                    Transform tr=filmstrip.ghosts[j];float k=(age-j*.308f)/2.9f;
                    tr.gameObject.SetActive(k>=0&&k<=1);
                    k=Mathf.Clamp01(k)*(a.Length-1);
                    int i=(int)k;
                    tr.position=Vector3.Lerp(a[i].pos,a[Mathf.Min(a.Length-1,i+1)].pos,k-i);
                    tr.rotation=Quaternion.Euler(0,a[i].yaw,0);
                }
            }
        }
        readonly Transform[] cake=new Transform[3],flames=new Transform[3];
        public bool Covers(Vector3 p)
        {
            if(tactic)return tactic.Inside(p);
            foreach(var c in cake)if(c&&(c.position-p).sqrMagnitude<4.84f)return true;
            return false;
        }
        bool Party()
        {
            // 先落脚再依次亮灯。角色前方短距离会自动找地，避免把小蛋糕放在头顶。
            if(Vector3.Distance(start,target)>23)target=start+forward*9;
            if(!Floor(target,out var floor,1.08f,3.5f))floor=target;
            target=floor;
            for(int i=0;i<3;i++)
            {
                var p=target+right*((i-1)*2.22f);
                if(Floor(p,out var g,.52f,1.2f))p=g;
                cake[i]=Model("Cake",p,owner.yaw);
                cake[i].localScale=new Vector3(.992f,.18f,.992f);
                flames[i]=Model("Fire",p+up*.294f,0,.01f);
            }
            Sfx.Play("harbour_beat",target,.75f,.67f,1,39);return true;
        }
        void Beat(float age)
        {
            for(int i=0;i<3;i++)
            {
                float t=age-(.61f+i*.79f);
                float jump=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.478f));
                cake[i].localScale=new Vector3(.99f,.167f+jump*.628f,.99f);
                flames[i].position=cake[i].position+up*1.539f*cake[i].localScale.y;
                flames[i].localScale=Vector3.one*(t>=-.533f&&t<.162f?1.58f:.001f);
                if(t<0||beats!=i)continue;
                beats++;
                var at=cake[i].position;
                Sfx.Play("harbour_beat",at,1,1+i*.174f,1,31);
                Fx.Burst(at+up*.189f,up,FoodFx.Confetti[i],GameSettings.LowMotion?7:21,4.4f,.091f,.61f,.64f);
                foreach(var f in Match.I.fighters)
                {
                    if(!Valid(f)||Pings.SameTeam(owner,f)||f.bombBusy)continue;
                    Vector3 p=Quaternion.Inverse(cake[i].rotation)*(f.transform.position-at);
                    if(Mathf.Abs(p.x)<1.195f&&Mathf.Abs(p.z)<1.195f&&Mathf.Abs(p.y)<1.19f)
                        f.Launch(forward*3.95f+up*6.71f);
                }
            }
        }

        readonly Transform[] runners=new Transform[2];
        readonly Vector3[] headings=new Vector3[2];
        readonly float[] stepTime=new float[2];
        bool Parade()
        {
            target=start;
            for(int i=0;i<2;i++)
            {
                float sign=i==0?-1:1;
                headings[i]=Facing(owner.yaw+sign*41);
                runners[i]=Model("Decoy",start,owner.yaw+sign*41);
                stepTime[i]=.123f*i;
            }
            Sfx.Play("harbour_clock",start,.86f,1,1,25);return true;
        }
        void Wind(float age)
        {
            for(int i=0;i<2;i++)
            {
                var t=runners[i];var p=t.position;
                if(NavMesh.SamplePosition(p,out var floor,.95f,-1))p=floor.position;
                else p.y=start.y;
                float sign=i==0?-1:1;
                var step=headings[i]*Time.deltaTime*4.67f;
                if(NavMesh.SamplePosition(p,out var snap,.91f,-1)&&
                    NavMesh.SamplePosition(snap.position+step,out var q,.363f,-1)&&
                    !NavMesh.Raycast(snap.position,q.position,out _, -1)&&
                    Vector3.Dot(q.position-snap.position,headings[i])>step.magnitude*.48f)
                    p=q.position;
                else headings[i]=Quaternion.Euler(0,-sign*59,0)*headings[i];
                t.position=p+up*(.023f+.085f*Mathf.Abs(Mathf.Sin(age*10+i)));
                t.rotation=Quaternion.LookRotation(headings[i])*Quaternion.Euler(8,0,Mathf.Sin(age*13)*6);
                if(age<stepTime[i])continue;
                stepTime[i]=age+.302f;
                Sfx.Play("footstep_concrete",p,.513f,.98f,1,29);
                if(Random.value<.32f)Sfx.Play("harbour_clock",p,.53f,.96f+i*.12f,1,23);
                foreach(var b in Match.I.fighters)
                    if(Valid(b)&&!Pings.SameTeam(owner,b)&&!b.human&&(b.transform.position-p).sqrMagnitude<16*16&&b.TryGetComponent<Bot>(out var bot))
                        bot.Hear(owner,p,.39f);
            }
        }
    }
}
