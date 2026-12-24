using UnityEngine;

namespace NeonSiege
{
    // 事件层只消费已经判定的结果。连续命中合并声音，避免同一帧的多个接触抢掉奖励。
    public enum SugarCue { None, Touch, Crisp, Shell, Finish }

    public sealed class CandyFeedback
    {
        public SugarCue Result { get; private set; }
        public float Started { get; private set; } = -10;
        SugarCue pending;
        float lastSound = -10, shotAt = -10;
        public bool Crown { get; private set; }
        public string Gun = "food_hit_p9";   // V43：这一下是哪把枪打的（决定命中声）
        public static float Life(SugarCue kind)
        {
            switch (kind)
            {
                case SugarCue.Finish: return .52f;
                case SugarCue.Shell: return .36f;
                case SugarCue.Crisp: return .25f;
                default: return .19f;
            }
        }
        public float Age => Time.time - Started;
        public float ShotAge => Time.time - shotAt;
        public void Clear()
        {
            Result=pending=SugarCue.None;
            Crown=false;
            Started=lastSound=shotAt=-10;
        }
        public float Press(float now)
        {
            float volume=now-shotAt<.165f?.47f:.68f;
            shotAt=now;
            return volume;
        }
        public bool Show(SugarCue next, bool crown, float now)
        {
            float dt=now-Started;
            if (next==SugarCue.None || (next<Result && dt>=0 && dt<Life(Result)*.76f)) return false;
            if (next==Result && dt>=0 && dt<.044f) return false;
            Started=now; Result=next; Crown=crown;
            if (next>pending) pending=next;
            return true;
        }
        public void Audio()
        {
            var key=pending; pending=SugarCue.None;
            if (key==SugarCue.None || (key<SugarCue.Shell && Time.time-lastSound<.084f)) return;
            float gain=Time.time-lastSound<.16f?.72f:1;
            lastSound=Time.time;
            switch(key)
            {
                case SugarCue.Finish: Sfx.Ui("food_hit_kill",.8f); Sfx.Ui("food_sugar_finish",.42f); if(Crown)Sfx.Ui("food_hit_crit",.5f); break;
                case SugarCue.Shell: Sfx.Ui(Gun,.4f); Sfx.Ui("food_wafer_crunch",.4f,1.24f); Sfx.Ui("food_sugar_split",.7f); break;
                case SugarCue.Crisp: Sfx.Ui(Gun,gain*.42f); Sfx.Ui("food_hit_crit",gain*.6f); break;
                default: Sfx.Ui(Gun,gain*.62f); Sfx.Ui("food_sugar_tap",gain*.22f); break;
            }
        }
        public static bool Calm => Candy.On && GameSettings.LowMotion;
        public static float Bob => Calm ? .18f : 1;
        public static float Bounce(float elapsed, bool brisk)
        {
            if (elapsed<0 || elapsed>.5f) return 0;
            float t=elapsed*(brisk?1.46f:1);
            return Mathf.Sin(t*27)*Mathf.Exp(-t*11.5f)*(brisk?.69f:1f);
        }
        public static float Recovery(Fighter p)
        {
            return p.exhausted ? WaitAt(p.stamina,Time.time-p.StaminaUsedAt) : 0;
        }
        public static float WaitAt(float amount,float age)
        {
            if(amount>=Tune.ExhaustRecover)return 0;
            return Mathf.Max(0,Tune.RegenDelay-Mathf.Max(0,age))+
                (Tune.ExhaustRecover-amount)/Mathf.Max(.01f,Tune.StaminaRegen);
        }
    }

    // 只动软胶外观。杯盖等仍跟随原动画骨架，结束时回到局部原位。
    public sealed class SweetTop : MonoBehaviour
    {
        Fighter owner;
        Transform topping;
        Vector3 rest;
        Quaternion rotation;
        float weight;
        public void Attach(Fighter p,Transform part,string id)
        {
            owner=p; topping=part; rest=part.localPosition; rotation=part.localRotation;
            weight=id=="AR9"?1.32f:id=="FS12"?1.16f:id=="SMG7"?1:.78f;
        }
        void LateUpdate()
        {
            if(!owner||!topping)return;
            float k=CandyFeedback.Calm?0:CandyFeedback.Bounce(owner.sugar.ShotAge-.026f,GameSettings.Brisk);
            k*=weight*(1-owner.adsK);
            topping.localPosition=rest+Vector3.up*(.024f*k);
            topping.localRotation=rotation*Quaternion.Euler(-6*k,0,3.6f*k);
        }
    }

    public partial class GameUI
    {
        static readonly Color Ice=new Color(.43f,.93f,1);
        // 旋转矩阵在每笔后复原，圆角笔触保持不同分辨率完全同心。
        static void Stroke(Vector2 a,Vector2 b,float w,Color c,float border=0)
        {
            var matrix=GUI.matrix; var d=b-a;
            CombatHud.RotP(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
            if(border>0)Candy.Ring(new Rect(a.x-w/2-border,a.y-w/2-border,d.magnitude+w+2*border,w+2*border),Jam,w/2+border,0);
            Candy.Ring(new Rect(a.x-w/2,a.y-w/2,d.magnitude+w,w),c,w/2,0);
            GUI.matrix=matrix;
        }
        static Texture2D sugarStar;
        static Texture2D StarStamp()
        {
            if(sugarStar)return sugarStar;
            const int n=96;
            sugarStar=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,name="金糖星章"};
            var buf=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                Vector2 v=new Vector2(x+.5f-n/2,y+.5f-n/2);
                float a=Mathf.Abs(Mathf.Repeat(Mathf.Atan2(v.x,v.y)+Mathf.PI/5,2*Mathf.PI/5)-Mathf.PI/5);
                float d=v.magnitude*(Mathf.Cos(a)+1.78f*Mathf.Sin(a));
                buf[y*n+x]=d>47?Color.clear:d>39?Jam:d>31?new Color(1,.59f,.09f):y>49?Shell:Candy.Lemon;
            }
            sugarStar.SetPixels32(buf);sugarStar.Apply(false,true);return sugarStar;
        }
        static void Stamp(float x,float y,float r) => GUI.DrawTexture(new Rect(x-r,y-r,2*r,2*r),StarStamp());
        void CandyResult(Fighter p,float x,float y)
        {
            var cue=p.sugar;
            float age=cue.Age, t=age/CandyFeedback.Life(cue.Result);
            if (cue.Result==SugarCue.None || t<0 || t>=1) return;
            bool finish=cue.Result==SugarCue.Finish, split=cue.Result==SugarCue.Shell;
            Color color=split?Ice:finish||cue.Crown?Candy.Lemon:Candy.Cream;
            var prev=GUI.color; GUI.color=new Color(1,1,1,Mathf.Clamp01((1-t)*3.6f));
            float k=CandyFeedback.Calm?.54f:Mathf.Sqrt(t);
            float near=10+(1-k)*18;
            for(int i=0;i<4;i++)
            {
                var d=new Vector2(i%2==0?1:-1,i<2?1:-1).normalized;
                Stroke(new Vector2(x,y)+d*near,new Vector2(x,y)+d*(near+(finish?23:13)),5,color,2);
            }
            if(split)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    var c=new Vector2(x+s*(32+40*k),y+15*t*t);
                    var a=c+new Vector2(-4*s,-22);var b=c+new Vector2(13*s,-13);
                    var d=c+new Vector2(13*s,7);var e=c+new Vector2(-4*s,22);
                    Stroke(a,b,6,Ice,2);Stroke(b,d,6,Ice,2);Stroke(d,e,6,Ice,2);
                    Stroke(c+new Vector2(s*3,-3),c+new Vector2(s*3,5),3,Candy.Cream,1);
                }
                Pill(new Rect(x-55,y-89,110,31),Jam,Ice,2);
                Middle(new Rect(x-55,y-90,110,31),"破甲",18,Ice,true);
            }
            if(finish)
            {
                float h=CandyFeedback.Calm?1:1+.26f*Mathf.Sin(k*Mathf.PI);
                Stamp(x,y-78,28*h);
                if(!CandyFeedback.Calm){Stamp(x-36,y-63-25*k,10);Stamp(x+36,y-63-25*k,10);}
            }
            GUI.color=prev;
        }
        void SodaBar(float w,float h,Fighter p)
        {
            float alpha=CombatHud.StaminaAlpha(p);
            if(alpha<=.01f || !p.alive || TuningPanel.Open || overlay!=Overlay.None)return;
            float max=Mathf.Max(1,Tune.StaminaMax), k=Mathf.Clamp01(p.stamina/max);
            var old=GUI.color; GUI.color=new Color(1,1,1,alpha);
            bool unlocked=Time.time-p.staminaRecoveredAt<Tune.HudRecoverFlash;
            Color fuel=p.exhausted?new Color(1,.39f,.46f):p.stamina<Tune.ExhaustRecover?Candy.Lemon:Soda;
            float cx=w/2,y=h-162, x=cx-157;
            const float full=304;
            Pill(new Rect(cx-210,y-26,420,52),Jam,unlocked?Soda:Shell,3);
            var a=new Vector2(cx-183,y);
            Stroke(a+new Vector2(4,-13),a+new Vector2(-7,1),5,fuel);
            Stroke(a+new Vector2(-7,1),a+new Vector2(7,-1),5,fuel);
            Stroke(a+new Vector2(7,-1),a+new Vector2(-4,13),5,fuel);
            Candy.Ring(new Rect(x,y-9,full,18),new Color(.415f,.243f,.38f),9,0);
            if(k*full>1) Candy.Ring(new Rect(x,y-9,full*k,18),fuel,9,0);
            if(k*full>16)Candy.Ring(new Rect(x+6,y-7,full*k-12,4),new Color(1,1,1,.56f),2,0);
            for(int i=1;i<=3;i++)Candy.Ring(new Rect(x+full*i/4-2,y-9,4,18),Jam,0,0);
            float stop=x+full*Mathf.Clamp01(Tune.ExhaustRecover/max);
            Candy.Ring(new Rect(stop-1.5f,y-11,3,22),Shell,1,0);
            Icons.Draw(new Rect(stop-7,y-22,14,14),Icons.Diamond,Shell);
            Middle(new Rect(cx+149,y-19,52,38),Mathf.FloorToInt(p.stamina).ToString(),21,Shell,true);
            if(p.exhausted||unlocked)
            {
                float by=y-52;
                Pill(new Rect(cx-104,by-20,208,40),Jam,unlocked?Soda:Shell,3);
                if(p.exhausted)Icons.Draw(new Rect(cx-90,by-14,28,28),Icons.Lock,fuel);
                else {
                    Stroke(new Vector2(cx-86,by),new Vector2(cx-79,by+7),4,Soda);
                    Stroke(new Vector2(cx-79,by+7),new Vector2(cx-66,by-8),4,Soda);
                }
                Middle(new Rect(cx-63,by-20,153,40),unlocked?"可以冲刺":"再等 "+(Mathf.Ceil(CandyFeedback.Recovery(p)*10)*.1f).ToString("0.0")+" 秒",20,unlocked?Soda:Shell,true);
            }
            GUI.color=old;
        }
    }
}
