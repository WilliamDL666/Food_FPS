using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NeonSiege
{
    // 全部新增模型在烘焙层级之外。先设置静态碰撞，再让 Arena 烘寻路，最后装入运动件。
    public sealed class Harbour : MonoBehaviour
    {
        public static Harbour I;
        public const float WaterZ=52.25f;
        public static bool On => ToonAssets.Available && Application.isPlaying;
        public static float RideX(float t)
        {
            // 两端各停靠 2.5 秒，收尾渐停。
            float k=Mathf.Repeat(t,15f),u=Mathf.Clamp01((k-2.5f)/5);
            if(k>=7.5f)u=1-Mathf.Clamp01((k-10)/5);
            return Mathf.Lerp(-25,21,Mathf.SmoothStep(0,1,u));
        }
        public static Transform Model(string key,Transform host,Vector3 pos,float yaw=0,float scale=1)
        {
            Transform t=ToyStreet.Add("H40"+key,host,pos,yaw);
            if(t)t.localScale=Vector3.one*scale;
            else Debug.LogError("Missing V40 toy "+key);
            return t;
        }
        static readonly Dictionary<Color,Material> clear=new Dictionary<Color,Material>();
        public static void Glass(Transform t,Color c)
        {
            if(!clear.TryGetValue(c,out Material m)||!m)
            {
                m=new Material(Resources.Load<Shader>(ToyStreet.Path+"SugarGlass"));
                m.SetColor("_Tint",c);clear[c]=m;
            }
            foreach(var r in t.GetComponentsInChildren<MeshRenderer>())r.sharedMaterial=m;
        }
        public static BoxCollider Solid(Transform tr,string name,Vector3 p,Vector3 size,float roll=0)
        {
            var box=new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(tr,false);box.transform.localPosition=p;box.size=size;
            if(roll!=0)box.transform.localRotation=Quaternion.Euler(0,0,roll);
            return box;
        }
        public static void Incline(Transform parent,Vector3 from,Vector3 to,float width,string name)
        {
            var diff=to-from;
            var c=Solid(parent,name,(to+from)*.5f-Vector3.up*.109f,new Vector3(width,.194f,diff.magnitude+.035f));
            c.transform.localRotation=Quaternion.LookRotation(diff,Vector3.up);
        }
        Transform Place(string key,float x,float z,float y=0,float yaw=0,float scale=1)
        {
            return Model(key,transform,new Vector3(x,y,z),yaw,scale);
        }
        BoxCollider Block(string key,float x,float z,float w,float h,float d,float y=0)
        {
            return Solid(transform,key,new Vector3(x,y+h*.5f,z),new Vector3(w,h,d));
        }
        readonly List<Material> surfaces=new List<Material>();
        void Surface(string key,float x,float z,float w,float d,float y,string a,string b,bool water=false)
        {
            var tile=GameObject.CreatePrimitive(PrimitiveType.Quad);
            tile.name=key;
            tile.transform.SetParent(transform,false);
            tile.transform.position=new Vector3(x,y,z);
            tile.transform.localRotation=Quaternion.Euler(90,0,0);
            tile.transform.localScale=new Vector3(w,d,1);
            tile.GetComponent<Collider>().enabled=false;
            Destroy(tile.GetComponent<Collider>());
            var mat=new Material(Resources.Load<Shader>(ToyStreet.Path+"SugarSurface"));
            ColorUtility.TryParseHtmlString("#"+a,out Color col);mat.SetColor("_Hue",col);
            ColorUtility.TryParseHtmlString("#"+b,out col);mat.SetColor("_Other",col);
            mat.SetFloat("_Mode",water?1:0);
            tile.GetComponent<MeshRenderer>().sharedMaterial=mat;
            surfaces.Add(mat);
        }
        void OnDestroy(){foreach(var s in surfaces)if(s)Destroy(s);if(I==this)I=null;}
        public static void Build(Arena a)
        {
            if(!On)return;
            if(I){I.gameObject.SetActive(false);Destroy(I.gameObject);}
            I=new GameObject("V40 · 北岸与巧克力工坊").AddComponent<Harbour>();
            I.Expand(a);Physics.SyncTransforms();
        }
        void Expand(Arena a)
        {
            foreach(Transform t in a.transform)
            {
                var n=t.name;
                bool ns=n.StartsWith("北侧街区")||n.StartsWith("南侧街区");
                bool ew=n.StartsWith("西侧街区")||n.StartsWith("东侧街区");
                if(ns||ew)
                {
                    Vector3 p=t.position,sc=t.localScale;
                    if(ns){p.z=Mathf.Sign(p.z)*65;sc.x=188;}
                    else {p.x=Mathf.Sign(p.x)*89;sc.z=120;}
                    t.position=p;t.localScale=sc;
                    if(t.TryGetComponent<MeshRenderer>(out var shell))shell.enabled=false;
                }
                // 旧外墙后退后，保留烘焙序号，移除悬空的装饰。
                else if((Mathf.Abs(t.position.z)>=48.8f||Mathf.Abs(t.position.x)>=71.2f)&&
                    ((n.Contains("美食地标")&&t.position.y>15)||n.Contains("奶油滴边")||n.Contains("窗")||n.Contains("涂鸦")||n.Contains("霓虹招牌")||n.Contains("墙渍")||n=="糖果树"))
                    foreach(var r in t.GetComponentsInChildren<Renderer>())r.enabled=false;
            }
            foreach(int s in new[]{-1,1})
            {
                for(int j=0;j<21;j++)
                {
                    float x=-80+8*j;
                    if(s<0 && Mathf.Abs(x)<26)continue;
                    if(s>0 && x==8)continue;
                    Place("House"+((j+(s>0?1:2))%4),x,60.04f*s,0,s>0?180:0);
                }
                for(int j=0;j<15;j++)
                    Place("House"+((j+1)%4),84.03f*s,-56+8*j,0,-90*s);
                // 侧巷保持进出集结区的旧门洞，后街设交错店亭与庭院。
                Surface("夹心饼干后巷",78*s,0,12,120,.011f,"FFAE9F","FFD2AC");
                foreach(int z in new[]{-45,-25,0,25,45})
                {
                    bool near=Mathf.Abs(z)==25;float x=near?78.4f:73.6f;
                    Place("House"+((z+46)%4),x*s,z,0,(near?90:-90)*s,.94f);
                    Block("侧街糖果铺",(x+(near?-1:1)*1.85f)*s,z,3.72f,7.5f,7.52f);
                }
                for(int j=0;j<11;j++)Place("Lights",-67+13.2f*j,46*s,7.94f+.3f*Mathf.Sin(j));
                for(int j=0;j<7;j++)Place("Lights",77*s,-40+13.2f*j,7.11f,90);
                // 地标占用原外墙外的新增空间，店门朝向包点。
                Place(s>0?"Burger":"Flan",37,s*55.36f,0,s>0?180:0);
                var tower=new GameObject(s>0?"芝麻汉堡屋":"樱桃布丁屋").AddComponent<CapsuleCollider>();
                tower.transform.SetParent(transform,false);tower.transform.localPosition=new Vector3(37,5.7f,s*55.36f);
                tower.height=11.6f;tower.radius=4.23f;
                for(int j=0;j<7;j++)
                {
                    float x=new[]{-71,-56,-40,46,57,66,78}[j];
                    float z=(j%2==0?54.8f:51.69f)*s;
                    var kiosk=ToyStreet.Add(j%2==0?"TeaWagon":"CloudMacaron",transform,new Vector3(x,.04f,z),s>0?180:0);
                    if(kiosk)
                    {
                        kiosk.localScale=Vector3.one*.79f;
                        Block("街角小摊",x,z,2.25f,1.6f,1.54f);
                    }
                }
            }
            foreach(int sign in new[]{-1,1})
            {
                // 东西两条侧街用圆糖花坛分段，主通行带留空。
                foreach(float z in new[]{-51,-34,-14,12,33,50})
                {
                    float x=sign*81.96f;
                    Place("Garden",x,z,.025f,-90*sign);
                    Block("糖果花坛",x,z,1.32f,.915f,3.02f);
                }
                foreach(float x in new[]{-65,-51,-38,31,51,62,73})
                {
                    float z=sign*58.07f;
                    Place("Garden",x,z,.032f,sign>0?180:0,.897f);
                    Block("街角花坛",x,z,2.62f,.844f,1.18f);
                }

            }
            North();South();
        }
        public static bool Water(Vector3 p)=>p.x>-29&&p.x<25&&Mathf.Abs(p.z-WaterZ)<2.45f&&p.y<1.4f;
        public static void Nav(List<NavMeshBuildSource> list)
        {
            if(!I)return;
            list.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.ModifierBox,
                area=1,size=new Vector3(54,1.9f,4.9f),transform=Matrix4x4.Translate(new Vector3(-2,.12f,WaterZ))});
        }
        void Crossing(int kind,float x,float z,float length)
        {
            Place("Span"+kind,x,z,3.90f,90);
            Block("夹心桥面",x,z,3.6f,.53f,length,3.37f);
            float offset=length*.5f-1.59f;
            foreach(int s in new[]{1,-1})
            {
                float sz=z+offset*s;
                float edge=x-s*1.8f,end=x-s*9.8f;
                Incline(transform,new Vector3(end,0,sz),new Vector3(edge,3.9f,sz),2.62f,"奶油梯");
                Place("Stairs",x-5.8f*s,sz,0,s>0?0:180);
                // 桥头留出与楼梯重合的 2.8 米开口。
                Block("护栏",x-1.69f*s,z-s*1.55f,.14f,.89f,length-3.10f,3.9f);
                foreach(int j in new[]{1,-1})
                    Block("曲奇桥腿",x-j*1.39f,sz,.51f,3.52f,.51f);
            }
        }
        void North()
        {
            Surface("薄荷岸",-2,54.84f,164,10.32f,.019f,"76D7C0","9AE5CA");
            Surface("汽水河",-2,WaterZ,54,4.9f,.064f,"1FB9C8","46EBEF",true);
            Crossing(0,-6,53.3f,13.4f);
            Place("Bottle",8.0f,62.43f,0,180);
            Place("Bottle",-34,57,0,128,.89f);
            Block("气泡小屋",-34,57,5.2f,8,5.25f);
            foreach(int s in new[]{1,-1})
            {
                float z=WaterZ+s*2.54f;
                foreach(float x in new[]{-19.9f,-14.9f,-9.9f,-2.1f,2.9f,7.9f,12.9f,17.1f})
                {
                    if(x>16)continue;
                    Place("Quay",x,z,0,s>0?180:0);
                    Block("河堤",x,z,4.93f,.79f,.145f);
                }
            }
            for(int i=0;i<4;i++)Place("Lights",-22+13.2f*i,58.33f,7.23f);
            for(int j=0;j<2;j++)
            {
                float x=j==0?-25:21;
                foreach(int s in new[]{-1,1})
                {
                    Block("柠檬栈台",x,WaterZ+2.33f*s,4.7f,.24f,1.69f);
                    Surface("柠檬栈台",x,WaterZ+2.33f*s,4.7f,1.69f,.248f,"FFCE81","FFE6AE");
                }
            }
        }
        void South()
        {
            Surface("可可工坊砖",0,-54.89f,168,10.25f,.023f,"ED8A72","FFDFB1");
            // 同宽拱顶和透明采光面，北墙两处薄荷门留空。
            for(int j=0;j<=10;j++)
            {
                float x=-25.85f+5.17f*j;
                Place("Arch",x,-54.8f,0,90);
                Block("工坊立柱",x,-49.859f,.599f,6.42f,.502f);
                if(j==10)break;
                x+=2.585f;
                var roof=Place("Roof",x,-54.8f,0,90);
                Glass(roof,new Color(1,.617f,.648f,.395f));
                Place("Wall",x,-60);
                if(j==0||j==3||j==7||j==9)
                {
                    var frame=ToyStreet.Add("Arch",transform,new Vector3(x,0,-49.79f));
                    if(frame)frame.localScale=new Vector3(.9f,1.08f,1);
                    continue;
                }
                Place("Wall",x,-49.68f,0,180);
                Block("车间隔墙",x,-49.57f,5.168f,6.66f,.47f);
            }
            Crossing(1,6,-54.8f,10.4f);
            foreach(float x in new[]{-13.11f,19.13f})
            {
                Place("Vat",x,-58.22f);
                Block("可可搅拌缸",x,-58.22f,3.13f,3.5f,3.16f);
            }
            foreach(float z in new[]{-55.82f,-52.20f})
            {
                Place("Belt",-12.12f,z,0,z<-54?180:0);
                Block("巧克力传送带",-12.12f,z,11.68f,.658f,1.37f);
            }
        }
        public void Finish(Arena a)
        {
            foreach(CloudDrift c in FindObjectsOfType<CloudDrift>())
                if(c.transform.position.y>29)foreach(var r in c.GetComponentsInChildren<Renderer>())r.enabled=false;
            foreach(var r in a.GetComponentsInChildren<Renderer>())
            {
                var c=r.bounds.center;float ax=Mathf.Abs(c.x),az=Mathf.Abs(c.z);
                var name=r.name;
                bool oldDetail=name.Contains("招牌")||name.Contains("窗条")||name.Contains("霓虹")||name.Contains("奶油滴边")||name=="电线";
                if((az>=48.2f||ax>=71.2f)&&(oldDetail||c.y>=5.7f&&(r.bounds.size.y<3.3f||c.y>14)))
                {
                    r.enabled=false;
                    if(oldDetail)r.forceRenderingOff=true; // 旧街电闸仍会切换灯箱的 enabled。
                }
            }
            if(V33.Root)foreach(var r in V33.Root.GetComponentsInChildren<Renderer>())
                if(Mathf.Abs(r.bounds.center.z)>47.22f||Mathf.Abs(r.bounds.center.x)>70)r.enabled=false;
            foreach(var root in new[]{V31.Root})
                if(root)foreach(var r in root.GetComponentsInChildren<Renderer>())
                    if(Mathf.Abs(r.bounds.center.z)>48.5f&&r.bounds.center.y>6)r.enabled=false;
            foreach(var s in new[]{-1,1})
            {
                for(int i=0;i<13;i++)
                {
                    float x=-72+12*i;
                    var t=ToyStreet.Add(i%3==1?"Puff":"Bonbon"+(i%3),transform,new Vector3(x,i%3==1?20:-2.7f,83*s));
                    if(t)t.localScale=Vector3.one*(i%3==1?3.2f:1.09f);
                }
                // 手工补足新物体与地面的软接触阴影。
                ToyStreet.Shadow(new Vector3(37,.05f,55.36f*s),0,new Vector2(13,13),transform);
            }
            foreach(var x in new[]{-13.11f,19.13f})ToyStreet.Shadow(new Vector3(x,.04f,-58.22f),0,new Vector2(5.3f,4.9f),transform);
            foreach(var z in new[]{-55.82f,-52.2f})ToyStreet.Shadow(new Vector3(-12.12f,.036f,z),0,new Vector2(16,2.9f),transform);
        }
        public Transform boat;
        readonly Transform[] wheels=new Transform[2];
        readonly Transform[] beacons=new Transform[8];
        readonly Transform[] boxes=new Transform[10];
        readonly Transform[] bubbles=new Transform[34];
        
        float epoch,prevX,leaveAt=-5;
        bool wasAboard;
        int previousDock;
        public void Moving()
        {
            boat=Place("Ferry",-25,WaterZ,.034f);
            Solid(boat,"渡船踏板",new Vector3(0,.413f,0),new Vector3(4.16f,.422f,2.34f));
            for(int i=0;i<2;i++)wheels[i]=Model("Wheel",boat,new Vector3(0,.566f,i==0?-1.21f:1.21f),180*(1-i));
            for(int j=0;j<boxes.Length;j++)
            {
                bool tall=j%5==2;
                var t=boxes[j]=Place(tall?"Cargo":"Bar",-12.12f,j<5?-52.2f:-55.82f,.665f);
                if(tall)Solid(t,"流动巧克力箱",new Vector3(0,.647f,0),new Vector3(1.56f,1.31f,1.104f));
            }
            for(int j=0;j<bubbles.Length;j++)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.GetComponent<Collider>().enabled=false;Destroy(go.GetComponent<Collider>());
                bubbles[j]=go.transform;go.name="汽水泡";go.transform.SetParent(transform,false);
                Glass(go.transform,new Color(.6f,1,1,.16f));
            }
            for(int j=0;j<8;j++)
                beacons[j]=Place("Beacon",(j<4?-25:21)+(j%2==0?2.07f:-2.07f),WaterZ+(j%4>=2?1.87f:-1.87f),.228f);
            ResetTrip();
        }
        public void ResetTrip()
        {
            if(!boat)return;
            epoch=Time.time;wasAboard=false;leaveAt=-5;prevX=-25;previousDock=-1;
            boat.position=new Vector3(-25,.034f,WaterZ);
        }
        void Update()
        {
            if(!boat||!Match.I||Time.deltaTime<=0)return;
            float t=Time.time-epoch,x=RideX(t);
            float dx=x-prevX;
            float k=Mathf.Repeat(t,15f);
            int dock=k<2.5f?-1:k>=7.5f&&k<10?1:0;
            if(dock!=0&&previousDock!=dock)
                Sfx.Play("harbour_bell",boat.position,.83f,1,1,31);
            previousDock=dock;
            for(int i=0;i<beacons.Length;i++)
            {
                float pulse=Mathf.Clamp01(1-Mathf.Abs(x-(i<4?-25:21))*.147f);
                beacons[i].localScale=new Vector3(1,.682f+pulse*(.44f+.103f*Mathf.Cos(5*t+i)),1);
            }
            boat.position=new Vector3(x,.034f,WaterZ);
            for(int j=0;j<2;j++)wheels[j].Rotate(0,0,dx*(j==0?-86:86));
            foreach(var f in Match.I.fighters)
            {
                if(!f||!f.alive||!f.cc||!f.cc.enabled)continue;
                var p=f.transform.position;
                bool deck=Mathf.Abs(p.x-prevX)<2.09f&&Mathf.Abs(p.z-WaterZ)<1.12f&&p.y>.44f&&p.y<1.09f;
                if(f.human)
                {
                    if(wasAboard&&!deck)leaveAt=Time.time;
                    wasAboard=deck;
                }
                if(deck&&dx!=0)f.cc.Move(Vector3.right*dx);
                else if(dock!=0&&Time.time-leaveAt>.63f&&Mathf.Abs(p.x-x)<2.22f&&Mathf.Abs(p.z-WaterZ)<1.75f&&p.y<.48f&&f.human)
                {
                    // 从任一侧的栈台踏上甲板，跳离或走下即可脱离。
                    f.cc.Move(Vector3.up*.68f);
                    f.cc.Move(Vector3.forward*(WaterZ-p.z)*.62f);
                }
                else if(Water(p)&&!deck&&p.y<.19f)
                    f.cc.Move(Vector3.forward*(p.z>WaterZ?1:-1)*Time.deltaTime*2.2f);
            }
            prevX=x;
            for(int j=0;j<boxes.Length;j++)
            {
                Transform tr=boxes[j];
                float u=Mathf.Repeat(j%5*.2f+t*.114f,1);
                int dir=j<5?1:-1;
                Vector3 p=tr.position;
                p.x=-12.12f+dir*10.05f*(u-.5f);
                float s=Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(u,1-u)*13));
                tr.localScale=Vector3.one*Mathf.Max(.001f,s);
                if(j%5==2)
                {
                    // 箱子抵达末端缩回带下，无瞬移推动。
                    foreach(var f in Match.I.fighters)
                        if(f&&f.alive&&f.cc.enabled&&Mathf.Abs(f.transform.position.x-tr.position.x)<.85f&&
                            Mathf.Abs(f.transform.position.z-p.z)<.58f&&f.transform.position.y>1.86f&&f.transform.position.y<2.26f&&s>.95f)
                            f.cc.Move(Vector3.right*(dir*1.146f*Time.deltaTime));
                }
                tr.position=p;
            }
            for(int j=0;j<bubbles.Length;j++)
            {
                float u=Mathf.Repeat(t*.69f+j*.237f,1);
                var b=bubbles[j];
                b.localPosition=new Vector3(-28+Mathf.Repeat(j*7.248f,52)+u*.22f,.085f+u*u*.65f,WaterZ+Mathf.Sin(j*2.53f)*1.819f);
                b.localScale=Vector3.one*((.099f+.089f*Mathf.Cos(j))*Mathf.Sin(u*Mathf.PI));
            }
        }
    }
}
