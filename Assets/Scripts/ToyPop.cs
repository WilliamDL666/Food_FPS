using System.Collections.Generic;
using UnityEngine;

namespace NeonSiege
{
    // 镜框、圆点及糖针在同一个正方形坐标系内绘制，避免宽高比和动画产生偏移。
    public static class ToyLens
    {
        static Texture2D overlay;
        public static Rect Bounds(float w,float h)
        {
            float d=Mathf.Min(w,h)*.81f;
            return new Rect((w-d)*.5f,(h-d)*.5f,d,d);
        }
        static readonly Color Shade=new Color(.245f,.055f,.186f,.697f);
        static Texture2D Create()
        {
            const int n=1024;
            var t=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,name="柠檬软胶圆框"};
            var pixels=new Color32[n*n];
            Color peel=new Color(1,.79f,.126f), dark=new Color(.27f,.037f,.176f), pulp=new Color(1,.94f,.724f);
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=x+.5f-n/2,v=y+.5f-n/2;
                float a=Mathf.Abs(u), b=Mathf.Abs(v), r=Mathf.Sqrt(a*a+b*b);
                float hi=Mathf.Max(a,b),lo=Mathf.Min(a,b);
                Color col=Color.clear;
                if(r>505)col=Shade;
                else if(r>468)
                {
                    col=r<473||r>502?dark:Color.Lerp(new Color(1,.553f,.075f),peel,Mathf.Clamp01((r-472)/16));
                    if(r>495&&r<501)col=Color.Lerp(col,pulp,.48f);
                    float gap=Mathf.Min(lo,(hi-lo)*.7071f);
                    if(gap<8+(r-468)*.22f)col=pulp;
                }
                else if(r>446&&lo<7)col=pulp;
                if(r<13)col=r<6?pulp:r<10?dark:pulp;
                if(hi>=41&&hi<75&&lo<5)col=lo<3&&hi>43&&hi<73?pulp:dark;
                pixels[y*n+x]=col;
            }
            t.SetPixels32(pixels);t.Apply(false,true);return t;
        }
        // ---------------- V43：每把枪一个立体食物镜框（Tools/blender_lens_v43.py，贴图边长 = 2.2 个半径）+ 玻璃反光 + 开镜 / 开火 / 变倍动画
        static readonly Dictionary<string,Texture2D> frames=new Dictionary<string,Texture2D>();
        static Texture2D glass,hole; static int seenLens=1; static float turnedAt=-9; static Fighter seen;
        public static Texture2D Frame(string id)
        {
            if(!frames.TryGetValue(id,out var t)){t=Resources.Load<Texture2D>(ToyStreet.Path+"Lens_"+id.Replace("-",""));frames[id]=t;}
            return t;
        }
        public static float Kick(Fighter p)=>CandyFeedback.Calm?0:Mathf.Exp(-Mathf.Max(0,Time.time-p.lastShotAt)*15f)*(HitFeel.Of(p.W).heavy?.055f:.018f)*Mathf.Min(1.2f,HitFeel.Power);
        static void Bake()
        {
            const int n=512; var g=new Color32[n*n]; var m=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=(x+.5f)/n*2-1,v=(y+.5f)/n*2-1,r=Mathf.Sqrt(u*u+v*v),a=Mathf.Atan2(v,u)*Mathf.Rad2Deg;
                float Arc(float mid,float half,float r0,float w)=>Mathf.Clamp01((half-Mathf.Abs(Mathf.DeltaAngle(a,mid)))/14f)*Mathf.Clamp01(1-Mathf.Abs(r-r0)/w);
                float shine=Mathf.Max(Arc(135,34,.79f,.045f)*.5f,Mathf.Max(Arc(118,9,.71f,.028f)*.42f,Arc(-45,24,.81f,.022f)*.3f));
                g[y*n+x]=new Color(1,1,1,shine);
                float rim=Mathf.Clamp01((r-.68f)/.26f); Color s=Shade; s.a=r>.945f?Shade.a:rim*rim*.42f; m[y*n+x]=s;
            }
            glass=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,name="镜片反光"}; glass.SetPixels32(g); glass.Apply(false,true);
            hole=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,name="镜外暗角"}; hole.SetPixels32(m); hole.Apply(false,true);
        }
        // full = 倍镜（镜外压暗）；否则只有一圈小镜框，不挡视野。只画在屏幕正中，中心永远等于弹道方向
        public static bool Frame(float w,float h,Fighter p,float k,bool full)
        {
            var tex=p!=null?Frame(p.W.id):null; if(tex==null)return false;
            if(glass==null)Bake();
            if(seen!=p){seen=p;seenLens=p.LensIndex;}
            if(seenLens!=p.LensIndex){seenLens=p.LensIndex;turnedAt=Time.time;}
            bool calm=CandyFeedback.Calm; float ease=1-(1-k)*(1-k), turn=calm?0:Mathf.Exp(-(Time.time-turnedAt)*9f);
            float d=Bounds(w,h).width*(full?1f:.56f)*(calm?1f:Mathf.Lerp(1.22f,1f,ease)*(1+turn*.07f))*(1+Kick(p));
            var r=new Rect((w-d)*.5f,(h-d)*.5f,d,d); var old=GUI.color; var mx=GUI.matrix; var mid=new Vector2(w*.5f,h*.5f);
            if(full)
            {
                GUI.color=Shade*old; const float o=.4f;
                GUI.DrawTexture(new Rect(0,0,r.x+o,h),Texture2D.whiteTexture); GUI.DrawTexture(new Rect(r.xMax-o,0,w-r.xMax+o,h),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x+o,0,d-2*o,r.y+o),Texture2D.whiteTexture); GUI.DrawTexture(new Rect(r.x+o,r.yMax-o,d-2*o,h-r.yMax+o),Texture2D.whiteTexture);
                GUI.color=old; GUI.DrawTexture(r,hole);
            }
            GUI.color=old;
            if(!calm)GUIUtility.RotateAroundPivot(Mathf.Clamp(Mathf.DeltaAngle(0,p.yaw*.35f),-180,180),mid);   // 转头时反光在镜片上滑动
            GUI.DrawTexture(r,glass); GUI.matrix=mx;
            if(!calm)GUIUtility.RotateAroundPivot(-26f*(1-ease)+turn*90f,mid);
            float b=d*1.1f; GUI.DrawTexture(new Rect((w-b)*.5f,(h-b)*.5f,b,b),tex); GUI.matrix=mx;
            GUI.color=old; return true;
        }
        public static void Draw(float w,float h,Fighter p=null,float k=1)
        {
            if(Frame(w,h,p,k,true))return;
            if(!overlay)overlay=Create();
            var r=Bounds(w,h);
            // 遮片和镜框在非整数 UI 缩放下共享像素边界。
            float px=GUI.matrix.m00;
            if(px>0)
            {
                float size=Mathf.Round(r.width*px)/px;
                r=new Rect((w-size)*.5f,(h-size)*.5f,size,size);
            }
            var old=GUI.color;
            GUI.color=Shade*old;
            GUI.DrawTexture(new Rect(0,0,r.x,h),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.xMax-.38f,0,w-r.xMax+.38f,h),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x,0,r.width,r.y),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x,r.yMax,r.width,h-r.yMax),Texture2D.whiteTexture);
            GUI.color=old;
            GUI.DrawTexture(r,overlay);
        }
    }

    // 漫画描边、速度弧和软糖云使用物体局部空间，跟随生成者回收。
    public sealed class ToyPop : MonoBehaviour
    {
        static Material ink;
        static readonly Color Purple=new Color(.27f,.034f,.251f),Honey=new Color(1,.824f,.175f);
        bool cloud;
        float born;
        Transform puff;
        LineRenderer sweep;
        public static void Land(Transform parent)=>Spawn(parent,false);
        public static void Cloud(Transform parent)=>Spawn(parent,true);
        static void Spawn(Transform owner,bool cloudy)
        {
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
            var host=new GameObject(cloudy?"棉花糖气旋":"饼干弹起").transform;
            host.SetParent(owner,false);
            var fx=host.gameObject.AddComponent<ToyPop>();
            fx.born=Time.time;
            fx.cloud=cloudy;
            if(cloudy)fx.puff=ToyStreet.Add("Floss",host,new Vector3(0,.045f,0));
            fx.sweep=fx.Stroke(cloudy?Candy.Cream:Candy.Mint,.086f,37);
            for(int j=0;j<3;j++)
            {
                float sign=j%2==0?1:-1;
                var center=new Vector3(sign*(.84f+j*.24f),cloudy?.45f+.33f*j:1.36f+.13f*j,.322f);
                int n=8;
                float r=.20f+.042f*j;
                foreach(int k in new[]{0,1})
                {
                    var edge=fx.Stroke(k==0?Purple:Honey,k==0?.066f:.037f,n+1);
                    edge.sortingOrder=k+1;
                    for(int a=0;a<=n;a++)
                    {
                        float d=a%2==0?r:r*.425f;
                        edge.SetPosition(a,center+new Vector3(Mathf.Sin(a*Mathf.PI/4)*d,Mathf.Cos(a*Mathf.PI/4)*d*1.16f,0));
                    }
                }
            }
        }
        LineRenderer Stroke(Color c,float width,int count)
        {
            if(!ink)ink=new Material(Shader.Find("Sprites/Default"));
            var curve=new GameObject("糖丝").AddComponent<LineRenderer>();
            curve.transform.SetParent(transform,false);
            curve.sharedMaterial=ink;curve.useWorldSpace=false;
            curve.positionCount=count;curve.startColor=curve.endColor=c;
            curve.startWidth=curve.endWidth=width;curve.numCapVertices=3;
            curve.numCornerVertices=3;
            curve.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return curve;
        }
        void Update()
        {
            float t=Time.time-born;
            if(!cloud&&t>.56f){Destroy(gameObject);return;}
            float k=Mathf.SmoothStep(0,1,t/.15f)*(cloud?1:1-Mathf.SmoothStep(0,1,(t-.27f)/.29f));
            transform.localScale=Vector3.one*Mathf.Max(.001f,k);
            if(cloud)
            {
                transform.localRotation=Quaternion.Euler(0,t*32,0);
                if(puff)puff.localScale=Vector3.one*(.75f+.05f*Mathf.Sin(t*4));
            }
            for(int j=0;j<37;j++)
            {
                float u=j/36f;
                float a=u*5.58f+t*(cloud?2.22f:8);
                float r=cloud?1.06f:.9f+t*1.88f;
                sweep.SetPosition(j,new Vector3(r*Mathf.Cos(a),.074f+u*u*(cloud?1.16f:.72f),r*Mathf.Sin(a)));
            }
        }
    }
}
