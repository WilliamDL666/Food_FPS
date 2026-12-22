using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NeonSiege
{
    // 新几何位于独立层级，先建碰撞再收集寻路网格。
    public sealed class Crossroads:MonoBehaviour
    {
        public static Crossroads I;
        public readonly List<Vector3> corners=new List<Vector3>();
        public int passages;
        readonly Dictionary<string,Material> palette=new Dictionary<string,Material>();
        public static bool Five=>Match.Mode==GameMode.Bomb&&Harbour.I;
        public static Transform Prop(string id,Transform parent,Vector3 p,float yaw=0,float scale=1)
        {
            var t=ToyStreet.Add("Cross41"+id,parent,p,yaw);
            if(!t){Debug.LogError("Missing Cross41"+id);return null;}
            t.localScale=Vector3.one*scale;return t;
        }
        public static void Build(Arena arena)
        {
            if(!Harbour.I)return;
            var g=new GameObject("曲巷夜市 · V41");
            g.transform.SetParent(Harbour.I.transform,false);
            I=g.AddComponent<Crossroads>();
            I.Open(arena);I.Dress();I.Rooms();
            foreach(var it in Interactable.All)
            {
                if(it is Snack)MarketKit.Mark(it.transform,MarketKit.Cloud,1.35f);
                if(it is KitchenStation st)MarketKit.Mark(it.transform,MarketKit.Kind(st.kind),2.08f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                SteamCart.Build(g.transform,-35.44f,42.13f*s,MarketKit.Cloud);
                SteamCart.Build(g.transform,16.74f,55.1f*s,MarketKit.Ice);
            }
            SteamCart.Build(g.transform,-15.77f,20.61f,MarketKit.Tea);
            SteamCart.Build(g.transform,-25.92f,-22.86f,MarketKit.Toast);
            Physics.SyncTransforms();
        }
        readonly HashSet<int> wings=new HashSet<int>();
        int tracked=-1;float probe;
        void Update()
        {
            var m=Match.I;
            if(!m||!m.autoplay||!Five||m.phase!=Phase.Live||Time.time<probe)return;
            if(tracked!=m.round){tracked=m.round;wings.Clear();}
            probe=Time.time+.42f;
            foreach(var f in m.fighters)if(f.alive)
            {
                Vector3 p=f.transform.position;
                if(Mathf.Abs(p.z)<49.7f||p.x< -41||p.x>32)continue;
                int side=p.z>0?1:2;
                if(wings.Add(f.GetInstanceID()*4+side))
                    Debug.Log($"NEON_WING round={tracked} team={f.team} side={side} t={Time.time-m.liveStartedAt:0.0} pos={p} route={f.routeName}");
            }
        }
        void OnDestroy(){if(I==this)I=null;foreach(var v in palette.Values)if(v)Destroy(v);}
        Material Paint(string hex)
        {
            if(!palette.TryGetValue(hex,out var mat))
            {
                ColorUtility.TryParseHtmlString("#"+hex,out var c);
                mat=new Material(Shader.Find("Standard"));mat.color=c;
                mat.SetFloat("_Glossiness",.295f);
                mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",c*.339f);
                palette.Add(hex,mat);
            }
            return mat;
        }
        Transform Panel(Vector3 center,Vector3 size,string color,bool solid=false)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.transform.SetParent(transform,false);o.name=solid?"糖霜隔墙":"饼干夹心";
            o.transform.position=center;o.transform.localScale=size;
            if(!solid){o.GetComponent<Collider>().enabled=false;Destroy(o.GetComponent<Collider>());}
            o.GetComponent<Renderer>().sharedMaterial=Paint(color);
            return o.transform;
        }
        void Wall(float x0,float x1,float z0,float z1,int k)
        {
            var c=new Vector3(.5f*(x0+x1),2.219f,.5f*(z0+z1));
            float dx=Mathf.Abs(x1-x0),dz=Mathf.Abs(z1-z0);
            Panel(c,new Vector3(dx,4.45f,dz),k==0?"3CC9B7":k==1?"E96F94":"B56542",true);
            foreach(var y in new[]{.22f,1.126f,3.56f,4.196f})
                Panel(new Vector3(c.x,y,c.z),new Vector3(dx+.043f,y==1.126f?.104f:.29f,dz+.043f),y==3.56f?"FFBE4F":"FFEAD5");
        }
        void Door(float x,float z,float yaw,int k)=>Prop("Gate"+k,transform,new Vector3(x,.012f,z),yaw,.91f);
        void Body(string id,float x,float z,float yaw,float size,float w,float h,float d)
        {
            Vector3 at=new Vector3(x,.008f,z);
            var v=Prop(id,transform,at,yaw,size);if(!v)return;
            var box=v.gameObject.AddComponent<BoxCollider>();
            box.size=new Vector3(w,h,d);box.center=Vector3.up*(h*.5f);
            corners.Add(at);
            ToyStreet.Shadow(at+Vector3.up*.03f,yaw,new Vector2((w+1.2f)*size,(d+1.53f)*size),transform);
        }
        void Shop(float x,float z,float yaw,int k,float s=1)=>Body("Shop"+k,x,z,yaw,s,4.61f,3.308f,1.901f);
        void Slice(float x,float z,float yaw,int k,float s=1)=>Body("Slice"+k,x,z,yaw,s,4.01f,2.638f,1.2f);
        void Round(float x,float z,int k,float scale=1)
        {
            var t=Prop("Round"+k,transform,new Vector3(x,.017f,z),0,scale);
            var col=t.gameObject.AddComponent<CapsuleCollider>();
            col.height=4.24f;col.center=Vector3.up*1.99f;col.radius=2.105f;
            corners.Add(t.position);
            ToyStreet.Shadow(t.position+Vector3.up*.016f,0,new Vector2(6*scale,6*scale),transform);
        }
        void Open(Arena a)
        {
            foreach(Transform t in a.transform)
            {
                var p=t.position;var n=t.name;
                bool sushi=n=="寿司吧",north=n=="北街区公寓"&&Mathf.Abs(p.x+11.5f)<.1f,
                    south=n=="南街区工厂"&&Mathf.Abs(p.x+17.5f)<.1f;
                if(!north&&!south&&!sushi)continue;
                float width=t.localScale.x;
                a.minimapBlocks.RemoveAll(m=>(m.center-new Vector2(p.x,p.z)).sqrMagnitude<.2f&&Mathf.Abs(m.width-width)<.35f);
                t.localScale-=Vector3.up*4.42f;t.position+=Vector3.up*2.21f;
                passages++;
                Vector3 under=new Vector3(p.x,4.292f,p.z);
                Panel(under,new Vector3(width,.208f,t.localScale.z),"FFD393");
                Panel(new Vector3(p.x,.011f,p.z),new Vector3(width,.019f,t.localScale.z),p.z>0?"FFEAC0":"F6AA90");
                for(int j=-1;j<=1;j++)
                    Panel(under+new Vector3(0,-.146f,j*4.8f),new Vector3(width-.26f,.106f,.17f),"FFF7B3");
            }
            // 两家寿司吧各有两侧与后门。隔断把入口错开，新增从内街到外岸的折返路径。
            foreach(int s in new[]{1,-1})
            {
                int k=s==1?1:2;
                Wall(-34,-26,34.5f*s,36.15f*s,k);
                Wall(-34,-33.39f,36*s,38.53f*s,k);
                Wall(-34,-33.39f,42.92f*s,50*s,k);
                Wall(-26.63f,-26,36*s,44.36f*s,k);
                Wall(-26.63f,-26,48.72f*s,50*s,k);
                Wall(-34,-32.24f,49.36f*s,50*s,k);Wall(-27.76f,-26,49.36f*s,50*s,k);
                Slice(-31.64f,s*43.282f,0,k,.986f);
                Door(-34.12f,s*40.72f,-90,k);Door(-25.86f,s*46.54f,90,k);Door(-30,50.05f*s,s==1?0:180,k);
            }
            // 柠檬巷，主街入口在西，北口在东。中段可从西侧退出。
            Wall(-18,-16.41f,10,17.42f,0);Wall(-18,-16.41f,22.02f,30,0);
            Wall(-11.96f,-5,10,17.25f,0);Wall(-16.41f,-11.27f,22.01f,30,0);
            Wall(-6.61f,-5,17.25f,30,0);
            Door(-14.19f,9.89f,180,0);Door(-8.94f,30.08f,0,0);Door(-18.12f,19.72f,-90,0);
            // 草莓后厨，绕过中央柜台经西面门或南街两侧离开。
            Wall(-30,-27.03f,-10,-17.35f,1);Wall(-30,-27.03f,-22,-30,1);
            Wall(-22.47f,-5,-10,-15.04f,1);Wall(-27.03f,-21.21f,-24,-30,1);
            Wall(-16.6f,-5,-24,-30,1);Wall(-10.38f,-5,-15,-24,1);
            Round(-20.61f,-19.48f,1,1.355f);
            Shop(-12.73f,-19.21f,78,2);
            Door(-24.75f,-9.89f,0,1);Door(-18.91f,-30.12f,180,1);Door(-30.16f,-19.668f,-90,1);
        }
        void Rooms()
        {
            // Wall display, quiet checker pattern, festoon. Decoration never enters physics.
            void Window(int k,float x,float z,float yaw)=>Prop("Display"+k,transform,new Vector3(x,.042f,z),yaw,.949f);
            void Rug(int k,float x,float z,float yaw=0,float scale=1)
            {
                Prop("Tiles"+k,transform,new Vector3(x,.003f,z),yaw,scale);
                Prop("Festoon",transform,new Vector3(x,4.063f,z),yaw,scale);
            }
            foreach(int s in new[]{1,-1})
            {
                int k=s>0?1:2;
                Window(k,-29.69f,36.131f*s,s>0?0:180);
                Window(k,-26.628f,39.97f*s,-90);
                Window(k,-33.38f,46.18f*s,90);
                Window(k,-29.91f,34.49f*s,s>0?180:0);
                Rug(k,-29.84f,38.84f*s,0,1.194f);Rug(k,-29.75f,46.53f*s,0,1.219f);
            }
            Window(0,-16.41f,13.61f,90);Window(0,-11.96f,13.77f,-90);
            Window(0,-14.14f,22,180);Window(0,-8.85f,17.26f,0);
            Window(0,-6.61f,24.85f,-90);Window(0,-11.27f,26.71f,90);
            Rug(0,-14.2f,13.78f);Rug(0,-12.35f,19.65f,90);Rug(0,-8.91f,26.04f);
            Window(1,-27.03f,-13.84f,90);Window(1,-22.47f,-12.46f,-90);
            Window(1,-24.17f,-24,0);Window(1,-18.43f,-15.05f,180);
            Window(1,-16.6f,-27.12f,-90);
            Rug(1,-24.79f,-13.95f);Rug(1,-24.9f,-19.43f,90);Rug(1,-18.86f,-26.36f);
        }
        void Dress()
        {
            // 东西入口改成两个半围合转角，留出原有出生门与南北回转线。
            foreach(int s in new[]{1,-1})
            {
                int k=s==1?0:2;
                Round(-68.51f,17.55f*s,k,.96f);Shop(-61.93f,23.64f*s,27*s,k,1.29f);
                Slice(-65.01f,25.49f*s,93,1,1.34f);
                Shop(-72.11f,33.03f*s,-36*s,1,1.58f);
                Round(-61.63f,44.2f*s,1,1.18f);
                Slice(-52.38f,47.04f*s,70*s,k,1.242f);
                Shop(-44.86f,53.06f*s,34*s,1,1.38f);
                Slice(-43.13f,46.43f*s,-18*s,1,1.16f);
                // 东侧两片迂回院子，岛台分流，内街可绕回原目标。
                Round(60.43f,18.8f*s,k,1.24f);
                Shop(55.76f,27.46f*s,25*s,1,1.38f);Slice(52.98f,30.21f*s,92,k,1.23f);
                Shop(66.65f,31.87f*s,-44*s,k,1.66f);Round(59.86f,39.09f*s,1,1.39f);
                Slice(62.36f,42.13f*s,-39*s,k,1.24f);
                Shop(51.97f,45.63f*s,-14*s,k,1.44f);Round(45.89f,40.4f*s,k,.827f);
                Shop(30.32f,51.26f*s,-35*s,1,1.148f);
                Slice(71.21f,53.27f*s,66*s,k,1.53f);
                Slice(-77.69f,8.95f*s,37*s,k,1.484f);
                Slice(78.74f,15.66f*s,-32*s,k,1.37f);
                // 夹心街的横向断面，两端位置错开，保留近墙绕行空间。
                Slice(-22.12f,36.17f*s,-52*s,k,1.061f);
                Shop(-14.91f,37.61f*s,37*s,k,.832f);
                Slice(5.27f,37.75f*s,-36*s,1,1.014f);
            }
            // 中央错位摊位，避免占用门洞、原跳台与转盘。
            Shop(-50.31f,-4.72f,72,0,1.01f);
            Slice(-40.08f,7.37f,-47,1,.96f);
            Slice(-29.01f,-1.62f,58,0,.884f);
            Shop(-7.52f,1.88f,-77,1,.823f);
            Slice(11.28f,-7.82f,9,2,.872f);
            Round(25.326f,5.312f,2,.84f);
            // 新区也有可绕过的转角，河道靠码头的位置不放障碍。
            Slice(-18.23f,58.072f,42,1,.85f);
            Slice(1.28f,56.14f,-59,0,.832f);
            Slice(15.1f,58.186f,46,1,.859f);
            Shop(-23.12f,-57.23f,27,2,.936f);
            Slice(-2.45f,-52.652f,47,2,1.045f);
            Slice(13.683f,-56.281f,-48,1,1.061f);
            Slice(23.34f,-52.654f,52,2,1.068f);
        }
    }
}
