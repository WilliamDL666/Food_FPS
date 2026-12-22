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
        public static void Draw(float w,float h)
        {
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
