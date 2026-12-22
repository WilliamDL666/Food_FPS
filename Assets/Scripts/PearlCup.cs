using UnityEngine;

namespace NeonSiege
{
    // 厘米级杯内模拟。只影响局部外观，与场景物理、全局随机序列无关。
    internal sealed class PearlCup
    {
        const int Count = 14;
        const float Radius = .0105f, Step = 1f/120, Floor = .0158f, Ceiling = .089f;
        readonly Transform[] pearls = new Transform[Count];
        readonly Vector3[] point = new Vector3[Count], speed = new Vector3[Count];
        readonly Transform straw;
        readonly Renderer glass;
        readonly MaterialPropertyBlock props = new MaterialPropertyBlock();
        static readonly int Wave = Shader.PropertyToID("_Wave");
        static Material cup;
        float remainder, phase, slosh, velocity, idle;
        internal float Excursion {get;private set;}
        internal float Error {get;private set;}
        internal float Height {get;private set;}
        internal PearlCup(Transform parent)
        {
            straw=ToyStreet.Add("SipStraw",parent,new Vector3(0,.139f,0));
            var window=ToyStreet.Add("SipWindow",parent,Vector3.zero);
            glass=window.GetComponentInChildren<MeshRenderer>();
            if(!cup)
            {
                var shader=Resources.Load<Shader>(ToyStreet.Path+"SipGlass");
                if(shader && shader.isSupported)cup=new Material(shader);
            }
            if(cup)glass.sharedMaterial=cup;
            else glass.enabled=false;
            for(int i=0;i<Count;i++)
            {
                float a=(i%9)*Mathf.PI*2/9+(i/9)*.31f;
                var p=new Vector3(Mathf.Cos(a)*.0387f,Floor+i/9*.022f,Mathf.Sin(a)*.0387f);
                point[i]=p;
                pearls[i]=ToyStreet.Add("SipPearl",parent,p);
            }
        }

        // 手腕摆动为珠子提供初速度。不同起跳相位使它们相互错开。
        internal void Tap(int beat,float strength)
        {
            idle=0;
            float dir=(beat&1)==0?1:-1;
            velocity+=dir*strength*3.8f;
            for(int i=0;i<Count;i++)
            {
                float angle=i*2.4f+beat*1.8f;
                speed[i]+=new Vector3(dir*.25f+.17f*Mathf.Cos(angle),.64f+.26f*Mathf.Sin(angle),.26f*Mathf.Sin(angle+.7f))*strength;
            }
        }
        static void Contact(ref Vector3 s,Vector3 n)
        {
            float inward=Vector3.Dot(s,n);
            if(inward<0)s-=1.39f*inward*n;
        }
        void Wall(int k)
        {
            Vector3 p=point[k],v=speed[k];
            if(p.y<Floor)
            {
                p.y=Floor;
                v.y=v.y<-.115f?-v.y*.34f:Mathf.Max(0,v.y);
                v.x*=.965f;v.z*=.965f;
            }
            if(p.y>Ceiling){p.y=Ceiling;Contact(ref v,Vector3.down);}
            Vector3 flat=new Vector3(p.x,0,p.z);
            float len=flat.magnitude;
            float outer=.051f+.091f*p.y-Radius;
            float inner=Mathf.Min(outer-.001f,.024f+Radius+.54f*Mathf.Max(0,p.y-.04f));
            if(len>outer || len<inner)
            {
                var unit=len>.0001f?flat/len:Vector3.right;
                p+=unit*(Mathf.Clamp(len,inner,outer)-len);
                Contact(ref v,len<inner?unit:-unit);
            }
            point[k]=p; speed[k]=v;
        }
        void Solve()
        {
            for(int i=0;i<Count;i++)
            for(int j=i+1;j<Count;j++)
            {
                var d=point[i]-point[j];
                float len2=d.sqrMagnitude;
                if(len2>=4*Radius*Radius || len2<1e-11f)continue;
                float length=Mathf.Sqrt(len2);
                var n=d/length;
                var offset=(Radius-.5f*length)*n;
                point[i]+=offset; point[j]-=offset;
                float delta=Vector3.Dot(n,speed[i]-speed[j]);
                if(delta>=0)continue;
                Vector3 impulse=n*(-.69f*delta);
                speed[i]+=impulse; speed[j]-=impulse;
            }
            for(int i=0;i<Count;i++)Wall(i);
        }
        internal void Tick(float dt,float lean,float drive)
        {
            if(idle>1.8f && Mathf.Abs(drive)<.008f)return;
            idle+=dt;
            remainder+=Mathf.Min(.1f,dt);
            while(remainder>=Step)
            {
                remainder-=Step;
                phase+=Step*9;
                velocity+=(-176*(slosh-lean*.24f)-9*velocity)*Step;
                slosh+=velocity*Step;
                slosh=Mathf.Clamp(slosh,-.36f,.36f);
                Vector3 gravity=new Vector3(lean*3.6f+drive*3.6f,-5.7f,-drive*2.6f);
                for(int i=0;i<Count;i++)
                {
                    speed[i]=Vector3.ClampMagnitude((speed[i]+gravity*Step)*.986f,1.25f);
                    point[i]+=speed[i]*Step;
                }
                Solve();Solve();Solve();
            }
            Height=0;
            for(int i=0;i<Count;i++)
            {
                var p=point[i];
                pearls[i].localPosition=p;
                Height=Mathf.Max(Height,p.y);
                float err=new Vector2(p.x,p.z).magnitude+Radius-.052f-.091f*p.y;
                Error=Mathf.Max(Error,Mathf.Max(err,Mathf.Max(Floor-p.y,p.y-Ceiling)));
            }
            Excursion=Mathf.Max(Excursion,Height);
            props.SetVector(Wave,new Vector4(slosh,slosh*-.36f,phase,0));
            glass.SetPropertyBlock(props);
            straw.localRotation=Quaternion.Euler(3*drive,9*drive,slosh*35);
        }
    }
}

