using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace NeonSiege
{
    // 每次出场仅更新一张动态彩带网格，搭配立体角色糖章。无碰撞，无额外灯光。
    internal sealed class ParadeBurst:MonoBehaviour
    {
        static readonly Color[] Primary={C(0x16dbff),C(0xff9232),C(0xffca24),C(0x92ef32),C(0xff2854),C(0xec83ff)};
        static readonly Color[] Pop={C(0x66ffbf),C(0xff4164),C(0xff8245),C(0x00d4af),C(0xffb42a),C(0x9374ff)};
        static Color C(int v)=>new Color((v>>16)/255f,((v>>8)&255)/255f,(v&255)/255f);
        static readonly Color Milk=C(0xfff8c9);
        static Material ribbon;
        static readonly List<ParadeBurst> live=new List<ParadeBurst>(12);
        readonly List<Vector3> points=new List<Vector3>(1500);
        readonly List<Color32> colors=new List<Color32>(1500);
        readonly List<int> triangles=new List<int>(2304);
        Transform[] stamps;
        Mesh mesh;
        Camera eye;
        Role role;
        int id;
        float radius,age,duration,t,fade,travel;
        bool special,personal,calm;
        Color a,b;
        Vector3 view,side,up,back;
        internal static int Count=>live.Count;
        internal int Vertices=>points.Count;
        internal int Icons=>stamps?.Length??0;
        internal Transform Badge=>Icons>0?stamps[0]:null;
        internal static void Clear()
        {
            for(int i=live.Count-1;i>=0;i--)if(live[i])live[i].Retire();
            live.Clear();
        }
        void Retire()
        {
            live.Remove(this);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
        void OnDestroy()
        {
            live.Remove(this);
            if(mesh)Destroy(mesh);
        }
        internal static void Accent(Fighter f,bool big)
        {
            if(f && f.human && f.cam && !GameSettings.LowMotion)
                Make(f.role,Vector3.zero,1,big,f.cam);
        }
        internal static void PopAt(string tag,Vector3 at)
        {
            Role r;
            switch(tag)
            {
                case "汽水冲刺": case "冲刺落地":r=Role.Falcon;break;
                case "威化墙":r=Role.Rivet;break;
                case "布丁盾":r=Role.Ironwall;break;
                case "芥末签": case "啊嚏":r=Role.Raven;break;
                case "蛋糕爆破":r=Role.Ember;break;
                case "棉花糖迷雾":r=Role.Phantom;break;
                default:return;
            }
            Make(r,at,tag=="芥末签"?.88f:tag=="汽水冲刺"?.73f:tag=="啊嚏"?2.55f:tag=="棉花糖迷雾"?3.85f:2.16f);
        }
        internal static void Finale(Fighter f,Vector3 site)
        {
            Vector3 at=f.role==Role.Rivet?f.transform.position+f.transform.forward*3:
                (f.role==Role.Ember||f.role==Role.Phantom)?site:f.transform.position;
            Accent(f,true);
            Make(f.role,at+Vector3.up*.09f,f.role==Role.Falcon?2.25f:4.1f,true);
        }
        internal static ParadeBurst Make(Role role,Vector3 at,float scale,bool big=false,Camera owner=null)
        {
            if(!Candy.On||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return null;
            var camera=owner?owner:Camera.main;
            if(!camera||(!owner&&(camera.transform.position-at).sqrMagnitude>4900))return null;
            if(!ribbon)
            {
                var sh=Resources.Load<Shader>(ToyStreet.Path+"ParadeGlow");
                if(!sh||!sh.isSupported)return null;
                ribbon=new Material(sh){name="果汁糖带"};
            }
            if(live.Count>=10)live[0].Retire();
            var go=new GameObject("七味巡游 · "+role,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.position=at;
            var fx=go.AddComponent<ParadeBurst>();
            fx.id=(int)role;fx.role=role;fx.eye=camera;fx.personal=owner!=null;fx.special=big;
            fx.radius=scale;fx.calm=GameSettings.LowMotion;fx.a=Primary[fx.id];fx.b=Pop[fx.id];
            fx.duration=owner?(big?.83f:.54f):fx.calm?.72f:big?1.65f:1.03f;
            fx.mesh=new Mesh{name="糖带轨迹"};fx.mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh=fx.mesh;
            var r=go.GetComponent<MeshRenderer>();
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.sharedMaterial=ribbon;
            fx.stamps=new Transform[owner?0:fx.calm?2:big?7:4];
            for(int i=0;i<fx.stamps.Length;i++)
                fx.stamps[i]=ToyStreet.Add("Parade"+fx.id,go.transform,Vector3.zero);
            live.Add(fx);
            fx.Paint();
            return fx;
        }
        void LateUpdate()
        {
            age+=Time.deltaTime;
            if(!eye||age>=duration){Retire();return;}
            Paint();
        }
        void Put(Vector3 p,Color c,float alpha)
        {
            c.a=Mathf.Clamp01(alpha*fade);points.Add(p);colors.Add(c);
        }
        void Tri(int x,int y,int z){triangles.Add(x);triangles.Add(y);triangles.Add(z);}
        void Strip(Vector3 p,Vector3 q,float w,float w2,Color c,Color d,float alpha=1)
        {
            var right=Vector3.Cross(back,q-p).normalized;
            var offset=right*w;var end=right*w2;
            int start=points.Count;
            Put(p-offset,c,alpha);Put(p+offset,c,alpha);
            Put(q-end,d,alpha);Put(q+end,d,alpha);
            Tri(start,start+1,start+2);Tri(start+2,start+1,start+3);
        }
        void Stroke(Vector3 p,Vector3 q,float width,Color col,float k)
        {
            Strip(p,q,width*2.4f,width*2.4f,col,col,.25f*k);
            Strip(p,q,width*1.24f,width*1.24f,Color.Lerp(col,Color.black,.59f),Color.Lerp(col,Color.black,.47f),.64f*k);
            Strip(p,q,width,width,col,col,.93f*k);
            Strip(p,q,width*.33f,width*.33f,Milk,Milk,.96f*k);
        }
        void Twinkle(Vector3 p,float size,Color c,float angle)
        {
            var rot=Quaternion.AngleAxis(angle,back);
            var x=rot*side*size;
            var y=rot*up*size;
            Strip(p-x,p,.001f,size*.34f,c,c);
            Strip(p,p+x,size*.34f,.001f,c,c);
            Strip(p-y*1.22f,p,.001f,size*.33f,Milk,Milk);
            Strip(p,p+y*1.22f,size*.33f,.001f,Milk,Milk);
        }
        static Vector3 Arc(float angle,float r,float h)=>new Vector3(Mathf.Cos(angle)*r,h,Mathf.Sin(angle)*r);
        Vector3 Track(float k,int lane)
        {
            float pi=Mathf.PI,tau=2*pi,sign=lane%2==0?1:-1;
            float w=sign*travel;
            float angle=k*tau+lane*1.93f;
            switch(role)
            {
                case Role.Falcon:
                    return Arc(angle*.65f+w*4,.44f+.53f*k,.03f+.61f*k+.16f*Mathf.Sin(k*pi*2));
                case Role.Rivet:
                    float x=k*2-1;
                    return view*(x*.94f)+new Vector3(0,.03f+.79f*travel+.27f*lane+.12f*Mathf.Abs(2*Mathf.Repeat(k*6,1)-1),0)+Vector3.Cross(view,Vector3.up)*sign*.4f;
                case Role.Ironwall:
                    float arch=Mathf.Sin(pi*k);
                    return Arc(lane*pi/3+w*.48f,Mathf.Cos(pi*k),.052f+arch*(.76f+.48f*travel));
                case Role.Raven:
                    return Arc(angle*.78f+w*3.2f,.39f+.67f*travel,.08f+.14f*lane+.14f*Mathf.Cos(k*tau+lane));
                case Role.Ember:
                    float star=1-.25f*Mathf.Abs(Mathf.Repeat(10*k+lane,2)-1);
                    return Arc(k*tau+lane*.27f+w*.47f,star*(1.22f-.16f*lane),.035f+.21f*lane+.18f*travel);
                default:
                    return Arc(k*tau*1.25f+lane*2.1f-w*2.6f,.64f+.36f*Mathf.Cos(pi*k),.077f+1.35f*k);
            }
        }
        void Stage()
        {
            float stretch=calm?.89f:.33f+.67f*(1-Mathf.Pow(1-t,4));
            float s=stretch*radius;
            int lines=calm?1:special?5:3;
            for(int j=0;j<lines;j++)
            {
                int n=role==Role.Rivet?24:role==Role.Ember?30:33;
                Vector3 prev=Track(0,j)*s;
                for(int k=1;k<=n;k++)
                {
                    float u=k/(float)n;
                    Vector3 p=Track(u,j)*s;
                    float wave=Mathf.Sin(Mathf.PI*(k-.5f)/n);
                    var col=Color.Lerp(a,b,.5f+.5f*Mathf.Cos(6*u+2*j+travel*3));
                    Stroke(prev,p,radius*(.005f+.018f*wave)*(calm?.68f:1),col,.47f+.53f*wave);
                    prev=p;
                }
            }
            for(int i=0;i<stamps.Length;i++)
            {
                var stamp=stamps[i];if(!stamp)continue;
                float u=(i+.5f)/stamps.Length;
                float theta=u*Mathf.PI*2;
                float rise=(calm?.64f:Mathf.Sin(t*Mathf.PI))*(.54f+.15f*(i%3));
                Vector3 p=Arc(theta+travel*(role==Role.Phantom?2.5f:.93f),.92f,.13f+rise);
                if(role==Role.Rivet)p=view*(u*2-1)*1.18f+Vector3.up*(.41f+rise);
                if(role==Role.Ember)p=Arc(theta,1.03f,.25f+rise*1.51f);
                if(role==Role.Ironwall)p+=Vector3.up*.28f;
                stamp.localPosition=p*s;
                stamp.rotation=eye.transform.rotation*Quaternion.AngleAxis((i%2==0?1:-1)*(9+travel*18),Vector3.forward)*Quaternion.Euler(0,180,0);
                stamp.localScale=Vector3.one*(radius*(special?.24f:.313f)*fade);
            }
            int count=calm?5:special?32:19;
            for(int i=0;i<count;i++)
            {
                float h=Mathf.Repeat(i*.618f,1f);
                float arc=(.16f+h)*Mathf.Sin(t*Mathf.PI);
                var p=Arc(2.4f*i+travel*.32f,.35f+.79f*Mathf.Repeat(i*.354f,1),.045f+arc)*s;
                float pulse=.7f+.3f*Mathf.Sin(i*15+travel*10);
                if(i%3==0 && !calm)Strip(p,p-Vector3.up*radius*.09f,.015f*radius,.008f*radius,b,Milk);
                else Twinkle(p,radius*(.023f+.047f*h)*pulse,i%2==0?a:b,i*27+travel*82);
            }
        }
        void Fringe()
        {
            // 玩家自己的释放提示只占用两侧，中心始终留空。
            float h=.18f*Mathf.Tan(eye.fieldOfView*.5f*Mathf.Deg2Rad);
            float x=h*eye.aspect;
            transform.position=eye.transform.position+eye.transform.forward*.18f;
            for(int sign=-1;sign<=1;sign+=2)
            {
                for(int j=0;j<(special?11:7);j++)
                {
                    float u=(j+.28f)/(special?11:7);
                    float y=(u*1.46f-.83f)*h;
                    float w=(.115f+.146f*Mathf.Sin(j*3.7f+id)+.13f)*(special?1:.87f);
                    Vector3 rim=side*(sign*x*1.05f)+up*y;
                    Vector3 tip=side*(sign*x*(1.015f-w*(1-t)))+up*y*.71f;
                    var col=j%2==0?a:b;
                    Strip(rim,tip,.055f*h,.001f,col,col,.56f);
                    Strip(rim,tip,.016f*h,.001f,Milk,col,.91f);
                    Twinkle(tip,h*(.029f+.016f*Mathf.Sin(j+3*t)),col,t*126+sign*33);
                }
            }
        }
        void Paint()
        {
            t=age/duration;
            fade=Mathf.SmoothStep(0,1,Mathf.Clamp01(t*7+.08f))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.56f)/.44f)));
            travel=calm?.32f:t;
            side=eye.transform.right;up=eye.transform.up;back=eye.transform.forward;
            view=Vector3.ProjectOnPlane(side,Vector3.up).normalized;
            points.Clear();triangles.Clear();colors.Clear();
            if(personal)Fringe();else Stage();
            mesh.Clear();mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(triangles,0,true);
        }
    }
}
