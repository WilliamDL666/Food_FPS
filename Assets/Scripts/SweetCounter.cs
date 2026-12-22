using UnityEngine;
namespace NeonSiege
{
    // 预览台与玩家库存分开，只在打开商店时渲染。
    internal sealed class SweetCounter
    {
        readonly GameObject studio;
        readonly Camera lens;
        readonly RenderTexture target;
        Transform turntable;
        float yaw,tilt,zoom=1;
        bool dragging,dirty;
        int rendered=-1;
        float updated;
        internal TreatAct Toy {get; private set;}
        internal bool Spinning => Toy!=null && Toy.Active;
        internal float Yaw=>yaw;
        internal SweetCounter()
        {
            studio=new GameObject("甜品陈列台");
            studio.transform.position=new Vector3(0,-350,10);
            var mount=new GameObject("陈列镜头").transform;
            mount.SetParent(studio.transform,false);
            mount.localPosition=Vector3.back*1.9f;
            lens=mount.gameObject.AddComponent<Camera>();
            lens.enabled=false;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Color.clear;
            lens.nearClipPlane=.06f;lens.farClipPlane=3;
            lens.allowHDR=false;lens.allowMSAA=false;lens.orthographic=true;
            lens.useOcclusionCulling=false;
            target=new RenderTexture(1200,490,24,RenderTextureFormat.ARGB32);
            target.Create();
            lens.targetTexture=target;
            lens.aspect=target.width/(float)target.height;
        }
        internal void Choose(string code)
        {
            if(Toy!=null && Toy.Code==code)return;
            if(turntable){turntable.gameObject.SetActive(false);Object.Destroy(turntable.gameObject);}
            turntable=new GameObject("展示").transform;
            turntable.SetParent(studio.transform,false);
            ToyStreet.Add("Shell_"+code,turntable,Vector3.zero);
            ToyStreet.Add("Charm_"+code,turntable,Vector3.zero);
            Toy=new TreatAct(turntable,code);
            if(code=="DMR3")
                for(int j=0;j<5;j++)ToyStreet.Add("Haw",turntable,new Vector3(0,.108f,TreatAct.Fruit(j)));
            Reset();
        }
        internal void Spin(float dx,float dy)
        {
            yaw=Mathf.Repeat(yaw+dx*.6f+180,360)-180;
            tilt=Mathf.Clamp(tilt-dy*.38f,-36,58);
            Toy.Nudge(Mathf.Clamp01(Mathf.Abs(dx)*.019f)*.64f);
            dirty=true;updated=Time.unscaledTime;
        }
        internal void Reset()
        {
            yaw=tilt=0;zoom=1;dragging=false;dirty=true;updated=Time.unscaledTime;
            Toy?.Stop();
        }
        internal void Play()
        {
            if(Toy==null || (Spinning && Toy.Elapsed<.34f))return;
            Toy.Begin();dirty=true;updated=Time.unscaledTime;
        }
        internal void Keys()
        {
            if(Input.GetKeyDown(TreatDisplay.Key))Play();
            if(Input.GetKeyDown(KeyCode.Home))Reset();
            float dx=(Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0);
            float dy=(Input.GetKey(KeyCode.DownArrow)?1:0)-(Input.GetKey(KeyCode.UpArrow)?1:0);
            if(dx!=0||dy!=0)Spin(dx*Time.unscaledDeltaTime*176,dy*Time.unscaledDeltaTime*156);
        }
        internal void Draw(Rect r)
        {
            var ev=Event.current;
            bool inside=r.Contains(ev.mousePosition);
            if(ev.type==EventType.MouseDown && inside && ev.button==0)
            {
                dragging=true;
                if(ev.clickCount>1)Reset();
                ev.Use();
            }
            else if(ev.type==EventType.MouseDrag && dragging)
            {
                Spin(ev.delta.x,ev.delta.y);ev.Use();
            }
            else if(ev.rawType==EventType.MouseUp)dragging=false;
            else if(ev.type==EventType.ScrollWheel && inside)
            {
                zoom=Mathf.Clamp(zoom-.04f*ev.delta.y,.8f,1.27f);
                dirty=true;ev.Use();
            }
            if(ev.type!=EventType.Repaint || !lens)return;
            if(rendered!=Time.frameCount && (dirty||Spinning||Time.unscaledTime-updated<2 || !target.IsCreated()))Paint();
            GUI.DrawTexture(r,target,ScaleMode.ScaleToFit,true);
        }
        void Paint()
        {
            rendered=Time.frameCount;dirty=false;
            if(Spinning)updated=Time.unscaledTime;
            Toy.Step(Time.unscaledDeltaTime);
            Quaternion q=Quaternion.AngleAxis(Toy.Drive*4,Vector3.forward)*Quaternion.Euler((Toy.Flavor==3?-31:Toy.Flavor==4?-8:-14)-tilt,0,0)*Quaternion.Euler(0,(Toy.Flavor==4?-79:-64)+yaw+Toy.Turn,0);
            turntable.localRotation=q;
            turntable.localPosition=-(q*new Vector3(0,Toy.CenterY,Toy.Length*.5f-.055f));
            turntable.localPosition+=Vector3.up*Toy.ShopOffset*Mathf.Cos(tilt*Mathf.Deg2Rad);
            float scale=Toy.ShopHeight;
            lens.orthographicSize=(scale+Mathf.Abs(tilt)*(Toy.Flavor==4?.0061f:.0032f)+(Toy.Flavor==5?.062f:.036f)*Toy.Mix)/zoom;
            var saved=RenderTexture.active;
            lens.Render();
            RenderTexture.active=saved;
        }
        internal void Dispose()
        {
            if(lens)lens.targetTexture=null;
            if(studio)Object.Destroy(studio);
            if(target){target.Release();Object.Destroy(target);}
        }
    }

    public partial class GameUI
    {
        internal SweetCounter Counter {get;private set;}
        void DropCounter()
        {
            if(Counter==null)return;
            Counter.Dispose();
            Counter=null;
        }
        void OnDestroy(){DropCounter();}
        internal void Showcase(int index){toyPick=Mathf.Clamp(index,0,6);}
        void CounterPreview(WeaponSpec pick,float left,float top,float bob)
        {
            Rect R(float x,float y,float w,float h)=>new Rect(left+x,top+y,w,h);
            string code=pick.id.Replace("-","");
            if((Counter?.Toy==null || Counter.Toy.Code!=code) && !TreatAct.Available(code))
            {
                var icon=GunIcon(pick,true);
                if(icon)GUI.DrawTexture(R(555,273+bob,862,349),icon,ScaleMode.ScaleToFit);
                else Tile(R(852,310,251,251),toyPick);
                return;
            }
            if(Counter==null)Counter=new SweetCounter();
            Counter.Choose(code);
            Counter.Draw(R(549,283,876,347));
            string text=Counter.Spinning?Counter.Toy.Again:"检视";
            if(Keycap(R(591,744,170,54),"I   "+text,20,Candy.Lemon,Blush))Counter.Play();
            Middle(R(1227,728,169,36),"拖动旋转 · 滚轮缩放",16,Jam,true);
            Middle(R(1227,762,169,36),"双击复位",16,Jam);
        }
        void ShowLens(float w,float h,Fighter p)
        {
            // 留出正下方的交互提示。窄窗口把标签收进柠檬框下缘。
            var ring=ToyLens.Bounds(w,h);
            bool side=w-ring.xMax>258;
            float yy=side?h*.65f:h*.77f;
            float xx=side?(w+ring.xMax)*.5f-111:w*.5f-111;
            var band=new Rect(xx,yy,222,46);
            Pill(band,Jam,Shell,3);
            for(int j=0;j<3;j++)
            {
                var r=new Rect(xx+6+70*j,yy+5,69,36);
                bool selected=p.LensIndex==j;
                if(selected)Pill(r,Candy.Lemon,Jam,1);
                float factor=j==1?p.W.adsZoom:j==0?2:6;
                Middle(r,factor.ToString("0.#")+"×",21,selected?Jam:Shell,true);
            }
        }
        void InspectNote(float w,float h,TreatAct show)
        {
            var r=new Rect(w/2-197,h-119,394,64);
            Pill(r,Jam,Shell,3);
            Stamp(r.x+33,r.center.y,21);
            Middle(new Rect(r.x+56,r.y,165,64),show.Name,22,Shell,true);
            var act=new Rect(r.x+227,r.y+10,154,44);
            Pill(act,Soda,Candy.MintDark,2);
            Middle(act,"I   "+show.Again,18,Jam,true);
        }
    }
}
