using UnityEngine;

namespace NeonSiege
{
    // 检视和商店使用同一套甜点、曲线与声音。局内只操作可见模型。
    internal sealed class TreatAct
    {
        internal const float Duration=3.35f, Start=.56f, Interval=.43f;
        static readonly string[] Names={"番茄比心","珍珠摇滚","爆米花开派对","寿司转转乐","糖葫芦摘星","蒸笼开花","奶油旋舞"};
        static readonly string[] Replay={"再弹一次","再摇一次","再爆一次","再转一次","再摘一次","再蒸一次","再旋一次"};
        static readonly string[] Clips={"squeeze","bubble","corn","roll","chime","puff","swirl"};
        static readonly int[] Beats={2,4,4,3,3,2,3};
        static readonly int[] Quantity={3,4,6,0,5,4,5};
        static readonly float[] Depths={.055f,.108f,.102f,.172f,.014f,.046f,.068f};
        // 每款的中心与构图按新外轮廓设置，避免长串和机台在旋转时出框。
        static readonly float[] Lengths={.295f,.37f,.512f,.65f,.88f,.45f,.37f};
        static readonly float[] Heights={.215f,.254f,.255f,.308f,.448f,.282f,.263f};
        static readonly float[] ShopHeights={.219f,.265f,.23f,.289f,.293f,.292f,.246f};
        // 商店镜头的中心补偿独立于持握姿势。宽盘、双层蒸笼需要给下方吊牌留空间。
        static readonly float[] ShopOffsets={.006f,.009f,.026f,.078f,.006f,.078f,.029f};
        internal float ShopOffset=>ShopOffsets[Flavor];
        static readonly float[] Side={.074f,.069f,.076f,.129f,.043f,.116f,.085f};
        static readonly float[] Down={.018f,.059f,.028f,.055f,.022f,.081f,.038f};
        internal float HalfHeight=>Heights[Flavor];
        internal float ShopHeight=>ShopHeights[Flavor];
        internal readonly ParadeDrum Drum;
        internal static float Fruit(int i)=>.742f-i*.116f;
        internal readonly int Flavor;
        internal readonly string Code;
        internal string Name => Names[Flavor];
        internal string Again => Replay[Flavor];
        internal string Sound => "food_treat_"+Clips[Flavor];
        internal float Length => Lengths[Flavor];
        internal readonly Transform Top, Pet;
        readonly Transform tag, lid;
        readonly Transform[] sweets;
        internal readonly PearlCup Pearls;
        internal float Elapsed {get; private set;} = Duration;
        internal bool Active => Elapsed<Duration;
        internal float Strength => GameSettings.LowMotion?.19f:1f;
        internal int Fired {get;private set;}
        internal float Mix => Smooth(0,.41f,Elapsed)*(1-Smooth(Duration-.51f,Duration,Elapsed));
        internal float Turn {get;private set;}
        internal float Drive {get;private set;}
        float swing,spin,spinSpeed,quiet,beatClock;
        static int Index(string code) => code switch {
            "P9"=>0,"SMG7"=>1,"AR9"=>2,"LMG2"=>3,"DMR3"=>4,"FS12"=>5,"BR5"=>6,_=>-1 };
        static float Smooth(float a,float b,float v) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));
        internal static bool Available(string code)
        {
            if(Index(code)<0)return false;
            return Resources.Load<GameObject>(ToyStreet.Path+"Pet_"+code) &&
                Resources.Load<GameObject>(ToyStreet.Path+"Tag_"+code) &&
                Resources.Load<GameObject>(ToyStreet.Path+"Shell_"+code);
        }
        internal TreatAct(Transform root,string code)
        {
            Code=code;
            Flavor=Index(code);
            if(Flavor==3)Drum=ParadeDrum.Add(root);
            tag=ToyStreet.Add("Tag_"+code,root,new Vector3(-Side[Flavor],-Down[Flavor],.035f));
            var twin=ToyStreet.Add("Tag_"+code,root,new Vector3(Side[Flavor],-Down[Flavor],.035f));
            twin.localRotation=Quaternion.Euler(0,102,19);
            Top=new GameObject("Top_"+code).transform;
            Top.SetParent(root,false);
            var home=new Vector3(0,Flavor==4?.176f:Flavor==6?.14f:.103f,Depths[Flavor]);
            Top.localPosition=home;
            Pet=ToyStreet.Add("Pet_"+code,Top,Vector3.zero);
            if(Flavor==1)Pearls=new PearlCup(Pet);
            if(Flavor==5)lid=ToyStreet.Add("SteamCap",Top,Vector3.up*.095f);
            sweets=new Transform[Quantity[Flavor]];
            for(int i=0;i<sweets.Length;i++)
            {
                string part=Flavor==1?(i%2==0?"MintNote":"PinkNote"):Flavor==2?"PopFlake":Flavor==5?"SteamCloudlet":"SugarSpark";
                sweets[i]=ToyStreet.Add(part,Top,Vector3.zero);
                sweets[i].gameObject.SetActive(false);
            }
            SetPose();
        }
        internal void Begin(bool sound=true)
        {
            bool repeating=Active&&Elapsed>.39f&&Elapsed<Duration-.46f;
            Elapsed=repeating?Start-.12f:0;
            Fired=0;quiet=0;
            if(sound)Sfx.Ui("food_treat_lift",.38f,repeating?1.2f:1f);
        }
        internal void Stop()
        {
            Elapsed=Duration;Turn=Drive=swing=0;
            spin=spinSpeed=beatClock=0;
            SetPose();
        }
        internal void Nudge(float amount)
        {
            quiet=0;
            spinSpeed+=amount*170;
            Pearls?.Tap(1,amount*Strength);
        }
        internal void Step(float dt,float lean=0,bool sound=true)
        {
            dt=Mathf.Clamp(dt,0,.1f);
            if(!Active && quiet>2 && Mathf.Abs(spinSpeed)<.01f)return;
            quiet+=dt;
            if(Active)
            {
                Elapsed=Mathf.Min(Duration,Elapsed+dt);
                if(Elapsed>=Start+Fired*Interval && Fired<Beats[Flavor])
                {
                    int k=Fired++;
                    if(sound)Sfx.Ui(Sound,(Flavor==1?.68f:.52f)/(1+.12f*k),1+k*.067f);
                    Pearls?.Tap(k,Strength*(1-.043f*k));
                    spinSpeed+=(k%2==0?1:-1)*141*Strength;
                    quiet=0;
                }
                if(!Active)Stop();
            }
            beatClock=(Elapsed-Start)/Interval;
            float envelope=Smooth(-.34f,.08f,beatClock)*(1-Smooth(Beats[Flavor]-.5f,Beats[Flavor]+.83f,beatClock));
            Drive=Mathf.Cos(beatClock*Mathf.PI)*Strength*envelope;
            float sway=Mathf.Sin((Elapsed-.34f)*2.3f);
            Turn=Mix*Strength*(-sway*12+Drive*(Flavor==1?9:4));
            swing=Mix*Strength*(Mathf.Cos(Elapsed*3.4f)*5+Drive*(Flavor==1?13:5));
            // 吊牌使用阻尼摆。移动视角本身不改角色速度。
            float delta=dt*.5f;
            for(int j=0;j<2;j++)
            {
                spinSpeed+=(-95*spin-7*spinSpeed)*delta;
                spin+=spinSpeed*delta;
            }
            spin=Mathf.Clamp(spin,-28,28);
            Pearls?.Tick(dt,Mathf.Clamp(lean+swing*.04f,-1,1),Drive);
            SetPose();
        }
        internal float CenterY => Flavor==4?.049f:Flavor==5?.086f:Flavor==1?.075f:Flavor==6?.078f:.047f;
        internal Quaternion Pose => Quaternion.AngleAxis(-7+swing,Vector3.forward)*
            Quaternion.Euler((Flavor==3?-32:Flavor==2?-24:Flavor==5?-27:Flavor==4?-11:-16)+3*Drive,0,0)*Quaternion.Euler(0,(Flavor==4?-78:Flavor==3?-56:-64)+Turn,0);
        void SetPose()
        {
            tag.localRotation=Quaternion.Euler(spin-swing*.72f,-106,-22);
            float e=Elapsed,k=Strength*Mix;
            float tap=k*Mathf.Sin(Mathf.PI*2*beatClock);
            float time=Smooth(.42f,2.65f,e);
            if(Drum)Drum.Display(Mix,time);
            float bounce=Mathf.Abs(tap);
            Pet.localPosition=Vector3.zero;
            Pet.localScale=Vector3.one;
            Pet.localRotation=Quaternion.identity;
            switch(Flavor)
            {
                case 0:
                    float up=.047f*bounce;
                    Pet.localPosition=Vector3.up*up;
                    Pet.localScale=new Vector3(1-tap*.13f,1+tap*.21f,1-tap*.13f);
                    Pet.localRotation=Quaternion.Euler(0,7*tap,-10*Drive);
                    break;
                case 1:
                    Pet.localRotation=Quaternion.Euler(2*Drive,5*tap,-4*Drive);
                    break;
                case 2:
                    Pet.localScale=new Vector3(1-.045f*tap,1+.085f*tap,1-.045f*tap);
                    break;
                case 3:
                    Pet.localRotation=Quaternion.Euler(0,GameSettings.LowMotion?22*k:360*time+8*tap,0);
                    break;
                case 4:
                    Pet.localRotation=Quaternion.Euler(8*tap,0,-13*Drive);
                    break;
                case 5:
                    float open=Smooth(.35f,.91f,e)*(1-Smooth(2.17f,2.78f,e));
                    float f=open*(GameSettings.LowMotion?.49f:1);
                    lid.localPosition=new Vector3(.039f*f,.096f+.07f*f+.007f*tap*f,.012f*f);
                    lid.localRotation=Quaternion.Euler(9*f,35*f,-23*f);
                    break;
                case 6:
                    Pet.localRotation=Quaternion.Euler(0,GameSettings.LowMotion?23*k:-360*time,0);
                    Pet.localScale=Vector3.one+new Vector3(-.068f*tap,.24f*bounce,-.068f*tap);
                    break;
            }
            for(int j=0;j<sweets.Length;j++)Float(j,k);
        }
        void Float(int i,float k)
        {
            var item=sweets[i];
            float u=Flavor==1?(Elapsed-Start+.025f-Interval*i)/.73f:(Elapsed-.43f-.116f*i)/(Flavor==2?.73f:1.22f);
            bool active=k>0&&u>0&&u<1;
            if(active!=item.gameObject.activeSelf)item.gameObject.SetActive(active);
            if(!active)return;
            float arc=Mathf.Sin(u*Mathf.PI),a=i*2.4f+u*.48f;
            float x=Mathf.Cos(a),z=Mathf.Sin(a);
            Vector3 center;
            float scale=1;
            if(Flavor==1)
            {
                float sign=i%2==0?1:-1;
                center=new Vector3(.046f*sign,.075f+u*.092f*Strength,
                    sign*(.092f+.036f*arc*Strength));
                scale=GameSettings.LowMotion?.73f:1.04f;
            }
            else if(Flavor==2)
            {
                center=new Vector3(x*.052f,.071f+(.054f+.018f*(i%3))*arc*Strength,z*.04f);
                scale=1.23f;
            }
            else if(Flavor==5)
            {
                center=new Vector3(x*.054f-.017f,.079f+.073f*u*Strength,z*.059f);
                scale=.9f+u*.53f;
            }
            else if(Flavor==4)
            {
                center=new Vector3(-.045f,-.009f+arc*.039f*Strength,Fruit(i)-Depths[Flavor]);
                scale=1.31f;
            }
            else
            {
                a+=Elapsed*Strength*3;
                center=new Vector3(.084f*Mathf.Cos(a),.04f+.076f*u,.084f*Mathf.Sin(a));
            }
            item.localPosition=center;
            item.localScale=Vector3.one*(scale*Smooth(0,.19f,u)*(1-Smooth(.68f,1,u)));
            item.localRotation=Quaternion.Euler(Flavor==2?u*337*Strength:0,-113,24*Mathf.Cos(a));
        }
    }
}

