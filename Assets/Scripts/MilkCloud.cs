using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSiege
{
    public sealed class MilkCloud:MonoBehaviour
    {
        static Material milk;
        static Texture3D noise;
        SteamArea field;
        Transform source;
        MeshRenderer shell;
        MaterialPropertyBlock block;
        int mode;
        static void Prepare()
        {
            if(milk)return;
            var sh=Resources.Load<Shader>(ToyStreet.Path+"MilkCloud");
            if(!sh||!sh.isSupported||!SystemInfo.supports3DTextures)return;
            const int size=32;
            var rng=new System.Random(7163);
            var c=new Color32[size*size*size];var data=new float[c.Length];
            for(int count=4;count<=16;count*=2)
            {
                var g=new float[count*count*count];for(int i=0;i<g.Length;i++)g[i]=(float)rng.NextDouble();
                float Node(int x,int y,int z)=>g[(x%count)+count*((y%count)+count*(z%count))];
                float Curve(float t)=>t*t*(3-2*t);
                int j=0;
                for(int z=0;z<size;z++)for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                {
                    float a=x*count/(float)size,b=y*count/(float)size,h=z*count/(float)size;
                    int u=(int)a,v=(int)b,w=(int)h;
                    float Slice(int k)=>Mathf.Lerp(Mathf.Lerp(Node(u,v,k),Node(u+1,v,k),Curve(a-u)),
                        Mathf.Lerp(Node(u,v+1,k),Node(u+1,v+1,k),Curve(a-u)),Curve(b-v));
                    data[j++]+=Mathf.Lerp(Slice(w),Slice(w+1),Curve(h-w))*(count==4?.625f:count==8?.25f:.125f);
                }
            }
            for(int i=0;i<c.Length;i++){byte v=(byte)Mathf.Clamp((data[i]-.5f)*381+128,0,255);c[i]=new Color32(v,v,v,255);}
            noise=new Texture3D(size,size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            noise.SetPixels32(c);noise.Apply(false,true);milk=new Material(sh);milk.SetTexture("_Swirl",noise);
        }
        public static bool Make(Transform origin,int kind,SteamArea area=null)
        {
            if(!Crossroads.I||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return false;
            Prepare();if(!milk)return false;
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.name="奶云 · 流动体积";
            var col=cube.GetComponent<BoxCollider>();col.enabled=false;Destroy(col);
            // 动态雾的半径由 SteamArea 控制。避免继承旧图的激活状态或源对象的二次缩放。
            if(kind!=0)cube.transform.SetParent(Crossroads.I.transform,false);
            var v=cube.AddComponent<MilkCloud>();v.field=area;v.source=origin;v.mode=kind;
            v.shell=cube.GetComponent<MeshRenderer>();v.shell.sharedMaterial=milk;
            v.shell.receiveShadows=false;v.shell.shadowCastingMode=ShadowCastingMode.Off;
            v.block=new MaterialPropertyBlock();v.LateUpdate();return true;
        }
        public static void Dress(Arena arena)
        {
            foreach(var pot in HotpotHazard.All)if(pot&&Make(pot.transform,1))
                foreach(var p in SteamCloud.particles)
                    if(p&&(pot.transform.position-p.transform.position).sqrMagnitude<3)p.GetComponent<ParticleSystemRenderer>().enabled=false;
            foreach(Transform t in arena.transform)
                if(t.name=="蒸汽"&&t.TryGetComponent<ParticleSystem>(out var p)&&Make(t,2))p.GetComponent<ParticleSystemRenderer>().enabled=false;
        }
        void OnWillRenderObject(){if(Camera.current)Camera.current.depthTextureMode|=DepthTextureMode.Depth;}
        void LateUpdate()
        {
            if(!source){Destroy(gameObject);return;}
            bool active=mode==0?field&&field.Alive:!SteamCloud.SuppressedAt(source.position);
            if(!active){shell.enabled=false;return;}
            Vector3 p=source.position;
            float r=mode==1?2.32f:1.06f,h=mode==1?4.33f:1.98f,s=mode==1?1.21f:.239f;
            if(mode==0)
            {
                p=field.center;p.y=field.baseY;
                r=field.Radius;h=SteamArea.Height;s=2.64f;
            }
            else if(mode==1)p.y+=.633f;
            if(mode>0&&Camera.main&&(Camera.main.transform.position-p).sqrMagnitude>(mode==2?1482:4900))
                {shell.enabled=false;return;}
            shell.enabled=r>.041f;
            transform.position=p+Vector3.up*h*.5f;
            transform.localScale=new Vector3(r*2.202f,h*1.19f,r*2.202f);
            block.SetVector("_BaseRadius",new Vector4(p.x,p.y,p.z,r));
            block.SetVector("_Steam",new Vector4(h,field&&field.Candy?1:0,GameSettings.LowMotion?.29f:1,s));
            shell.SetPropertyBlock(block);
        }
    }
}
