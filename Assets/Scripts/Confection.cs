using UnityEngine;
using System.Collections.Generic;

namespace NeonSiege
{
    // 特效读现有逻辑和冷却，挂在机关上，随换点、重置一起移动。
    public sealed class Confection:MonoBehaviour
    {
        public enum Mode{Ready,Active,Cooling}
        public static readonly List<Confection> All=new List<Confection>();
        public JumpPad pad;
        public HotpotHazard pot;
        public SteamValve valve;
        public Mode state{get;private set;}
        Transform[] clouds;
        Transform jelly,dots,lid,soup,floss;
        bool prev,prevRefill,pink;
        float eventAt=-20,fillAt=-20,lastBubble;
        Transform mount;
        void Awake(){mount=new GameObject("机关外观 · "+name).transform;mount.SetParent(Harbour.I.transform,false);Align();}
        void Align(){mount.SetPositionAndRotation(transform.position,transform.rotation);}
        void OnEnable(){All.Add(this);if(mount)mount.gameObject.SetActive(true);}
        void OnDisable(){All.Remove(this);if(mount)mount.gameObject.SetActive(false);}
        void OnDestroy(){if(mount)Destroy(mount.gameObject);}
        public static void Build(Arena a)
        {
            void Hide(Transform t)
            {
                foreach(var r in t.GetComponentsInChildren<MeshRenderer>())r.enabled=false;
            }
            foreach(var p in JumpPad.All)
            {
                if(!p||p.GetComponent<Confection>()||p.transform.position.z>90)continue;
                Hide(p.transform);
                var k=p.gameObject.AddComponent<Confection>();k.pad=p;
                k.Add("Pad",0,.857f); k.dots=k.Add("Dots",0,.86f);
                k.jelly=k.Add("Jelly",.374f,.868f);
            }
            if(FoodScenery.Root)foreach(Transform v in FoodScenery.Root.transform)
                if(v.name.StartsWith("火锅（换皮）"))v.gameObject.SetActive(false);
            foreach(var h in HotpotHazard.All)
            {
                if(!h||h.GetComponent<Confection>())continue;
                foreach(Transform t in a.transform)if(t.name=="可攀爬美食 HotPot"&&(t.position-h.transform.position).sqrMagnitude<.35f)Hide(t);
                var k=h.gameObject.AddComponent<Confection>();k.pot=h;
                k.Add("Pot",0,.91f);k.soup=k.Add("Soup",.889f,.91f);
                k.lid=k.Add("Lid",.924f,.898f);k.lid.gameObject.SetActive(false);
                k.Puffs(new Color(1,.564f,.021f,.38f));
            }
            foreach(var h in SteamValve.Valves)
            {
                if(!h||h is HotpotKnob||h.GetComponent<Confection>())continue;
                Hide(h.transform);
                var k=h.gameObject.AddComponent<Confection>();k.valve=h;
                k.Add("Tank",0,.935f);
                k.floss=k.Add("Floss",.62f,.912f);
                Harbour.Glass(k.Add("Glass",0,.933f),new Color(1,.691f,.873f,.103f));
                k.Puffs(new Color(1,.576f,.82f,.381f));
            }
        }
        Transform Add(string id,float y,float scale=1)=>Harbour.Model(id,mount,Vector3.up*y,0,scale);
        void Puffs(Color tint)
        {
            clouds=new Transform[GameSettings.LowMotion?3:6];
            for(int i=0;i<clouds.Length;i++)
            {
                var p=clouds[i]=Add("Puff",0);
                Harbour.Glass(p,tint);p.gameObject.SetActive(false);
            }
        }
        public void ResetToy()
        {
            prev=prevRefill=pink=false;eventAt=fillAt=-20;
            state=Mode.Ready;
            if(clouds!=null)foreach(var c in clouds)c.gameObject.SetActive(false);
        }
        public void Bounce(Vector3 direction)
        {
            eventAt=Time.time;
            Sfx.Play("harbour_spring",transform.position,.688f,1.12f,1,28);
            Fx.Burst(transform.position+Vector3.up*.45f,direction.normalized,new Color(.51f,1,.21f),GameSettings.LowMotion?5:18,4.6f,.079f,.52f,.54f);
        }
        void LateUpdate()
        {
            if(!mount||!Match.I)return;
            Align();
            if(Time.deltaTime<=0)return;
            float clock=Time.time,age=clock-eventAt;
            if(pad)
            {
                state=age<.301f?Mode.Active:age<1?Mode.Cooling:Mode.Ready;
                float k=state==Mode.Active?1+.562f*Mathf.Sin(age*16.1f):
                    state==Mode.Cooling?.149f+.851f*Mathf.SmoothStep(0,1,(age-.58f)/.42f):1+.041f*Mathf.Sin(3*clock);
                jelly.localPosition=Vector3.up*(.273f+.115f*k);
                jelly.localScale=new Vector3(.88f-.093f*(k-1),k*.836f,.88f-.093f*(k-1));
                dots.gameObject.SetActive(state!=Mode.Cooling);
                return;
            }
            if(pot)
            {
                bool refill=V24.PotRefilling(pot);
                bool hot=Links.PotBusy(pot);
                if(hot&&!prev||refill&&!prevRefill)
                {
                    eventAt=clock;age=0;
                    Sfx.Play("harbour_pot",transform.position,.89f,1,1,28);
                }
                if(prev&&!hot)fillAt=clock;
                prev=hot;prevRefill=refill;
                Mode mode=hot||age<.91f?Mode.Active:refill||clock-fillAt<.922f?Mode.Cooling:Mode.Ready;
                if(state!=mode&&mode==Mode.Cooling)Sfx.Play("harbour_lid",transform.position,.684f,1,1,19);
                state=mode;
                lid.gameObject.SetActive(mode==Mode.Cooling);
                lid.localPosition=Vector3.up*(.925f+.023f*Mathf.Sin(clock*17));
                float toss=mode==Mode.Active?Mathf.Abs(Mathf.Sin(age*6))*.565f:0;
                soup.localPosition=Vector3.up*(.889f+toss+.034f*Mathf.Sin(clock*4));
                soup.localRotation=Quaternion.Euler(toss*29,clock*26,0);
                soup.gameObject.SetActive(mode!=Mode.Cooling);
                if(mode==Mode.Active&&clock>lastBubble)
                {
                    lastBubble=clock+.31f;
                    Fx.Burst(transform.position+Vector3.up,Vector3.up,new Color(1,.62f,.012f),7,3,.086f,.623f,1);
                }
                Vapour(mode==Mode.Active,false);
            }
            else if(valve)
            {
                bool on=valve.Active,combo=on&&valve.area&&valve.area.Candy;
                if(on&&!prev||combo&&!pink)
                {
                    eventAt=clock;Sfx.Play("harbour_cotton",transform.position,.816f,combo?1.32f:.95f,1,31);
                }
                pink=combo;prev=on;
                state=on?Mode.Active:valve.CooldownLeft>0?Mode.Cooling:Mode.Ready;
                float fill=on?Mathf.Clamp01((valve.area.until-clock)/Mathf.Max(1,SteamValve.Duration)):1-Mathf.Clamp01(valve.CooldownLeft/Mathf.Max(1,SteamValve.Cooldown));
                floss.localScale=new Vector3(.915f,.914f*Mathf.Max(.068f,fill),.915f);
                floss.localRotation=Quaternion.Euler(0,clock*(on?209:29),0);
                Vapour(combo,true);
            }
        }
        void Vapour(bool on,bool horizontal)
        {
            for(int j=0;j<clouds.Length;j++)
            {
                Transform p=clouds[j];if(p.gameObject.activeSelf!=on)p.gameObject.SetActive(on);
                if(!on)continue;
                float k=Mathf.Repeat((Time.time-eventAt)*.891f+j/(float)clouds.Length,1);
                float a=j*2.396f+Time.time;
                p.localPosition=horizontal?new Vector3(Mathf.Sin(a)*.65f,.882f+.329f*k,.94f+2.53f*k):
                     new Vector3(Mathf.Cos(a)*k,.881f+1.823f*k,Mathf.Sin(a)*k);
                p.localScale=Vector3.one*((.63f+1.037f*k)*Mathf.Sin(k*Mathf.PI));
            }
        }
    }
}
