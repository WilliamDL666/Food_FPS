using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSiege
{
    // 每种联动沿用自己的主色。短暂的环带不挂在烘焙场景下，也不参与碰撞。
    public sealed class SweetBurst : MonoBehaviour
    {
        static Material icing;
        static int count;
        static readonly Color[] palette={Candy.Mint,Candy.Peach,Candy.Sky,Candy.Lemon,Candy.Berry,
            new Color(1,.68f,.89f),Candy.Cream,Candy.Orange,Candy.Grape};
        LineRenderer wave;
        Color hue;
        float start, width, reach;
        int lobes;
        public static Color Tint(LinkKind k)=>palette[(int)k];
        public static void Link(LinkKind k,Vector3 point)
        {
            Spawn(point,Tint(k),1.32f,k==LinkKind.ColaBounce?3:k==LinkKind.WaferPatch?4:6);
        }
        public static void Delivery(Vector3 point,bool dish)
        {
            Spawn(point+Vector3.up*.12f,dish?Candy.Lemon:Candy.Mint,1.1f,dish?5:3);
        }
        public static void Pickup(Vector3 point,Color c)=>Spawn(point,c,.58f,4);
        static void Spawn(Vector3 point,Color color,float size,int petals)
        {
            if(!Candy.On || SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null || count>=14)return;
            if(!icing)
            {
                var shader=Shader.Find("Sprites/Default");
                if(!shader||!shader.isSupported)return;
                icing=new Material(shader){name="汽水糖带"};
            }
            var fx=new GameObject("甜品涟漪").AddComponent<SweetBurst>();
            count++; fx.transform.position=point;
            fx.wave=fx.gameObject.AddComponent<LineRenderer>();
            var line=fx.wave;
            line.sharedMaterial=icing; line.useWorldSpace=false; line.positionCount=40;
            line.shadowCastingMode=ShadowCastingMode.Off; line.receiveShadows=false;
            line.loop=true;line.numCornerVertices=2;
            fx.start=Time.time;fx.hue=color;fx.reach=size;fx.lobes=petals;fx.width=size*.056f;
            if(!CandyFeedback.Calm)Fx.Burst(point,Vector3.up,color,size<1?6:16,2*size,.071f,.48f,.3f);
            fx.Update();
        }
        void Update()
        {
            bool quiet=CandyFeedback.Calm;
            float t=(Time.time-start)/(quiet?.27f:.57f);
            if(t>=1){Destroy(gameObject);return;}
            float d=quiet?.6f:Mathf.Sqrt(Mathf.Clamp01(t));
            var c=Color.Lerp(hue,Candy.Cream,.16f);
            c.a=Mathf.Clamp01((1-t)*2.3f);
            wave.startColor=wave.endColor=c;
            wave.startWidth=wave.endWidth=width*(1-.57f*t);
            for(int i=0;i<40;i++)
            {
                float a=i*Mathf.PI/20;
                float r=reach*(.32f+d*.72f)*(.92f+.1f*Mathf.Sin(a*lobes+d*7));
                wave.SetPosition(i,new Vector3(r*Mathf.Cos(a),.04f+reach*d*(.6f+.18f*Mathf.Cos(a*lobes+d*5)),r*Mathf.Sin(a)));
            }
        }
        void OnDestroy(){count=Mathf.Max(0,count-1);}
    }
}
