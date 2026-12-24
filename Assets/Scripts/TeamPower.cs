using UnityEngine;
using UnityEngine.AI;

namespace NeonSiege
{
    // Bomb only. No changes to level geometry or collision during a cast.
    public sealed class TeamPower:MonoBehaviour
    {
        public static readonly string[] Names={"汽水接力","糖衣返场","布丁奶盖","芥末心跳","三拍生日会","静音派对"};
        public static readonly string[] Guide={
            "周围队友回满体力、补一次技能，提速 7 秒",
            "救起最近队友，无人倒下时给残血队友一次续命",
            "附近队友获得 55 点临时护盾，持续 8 秒",
            "连续三次心跳，向全队标记 34 米内敌人",
            "瞄准处连跳三拍，伤害敌人并打断安放和拆除",
            "延迟脉冲，范围内敌人 5 秒无法使用 F 和 X"};
        public static readonly string[] Counter={
            "避开第一波，等加速结束","返场读条时打断施救者，或等糖衣失效","等奶盖消散再接战",
            "听到心跳时蹲下静止","在第一拍前离开光圈","离开紫圈或用冰汽净化"};
        public static readonly Color Mint=new Color(.34f,1f,.79f), Rose=new Color(1,.28f,.39f), Gold=new Color(1,.76f,.16f), Violet=new Color(.77f,.42f,1);
        static readonly string[] icons={"Rush","Aid","Guard","Signal","Pulse","Vapour"};
        static readonly Color[] colors={new Color(.32f,.84f,1),Mint,Gold,new Color(.9f,1,.24f),Rose,Violet};
        static readonly float[] radius={15,18,14,34,4.35f,15};
        static readonly float[] duration={7,8,8,5.4f,2.75f,1.8f};
        Signature cast;
        Fighter caster,patient;
        Transform medal;
        float next;
        public int affected;
        public bool Pending=>patient;
        int Id=>(int)cast.role;
        float Radius=>radius[Id];
        Color Tint=>colors[Id];
        static float Dist(Vector3 p,Vector3 q)=>(p-q).magnitude;
        public bool Inside(Vector3 p)=>Dist(cast.target,p)<=Radius;
        static bool Friend(Fighter a,Fighter b)=>a.team==b.team;
        public static void Pop(Fighter f,string text,Color tint)
        {
            SkillPop.Show(f,text,tint);
            Fx.Shockwave(f.transform.position,.98f,tint,.35f);
            Fx.Burst(f.Chest,Vector3.up,tint,14,2,.062f,.45f,-.4f);
        }
        public static void Clean(Fighter f)
        {
            f.jammedUntil=f.freezeUntil=f.mustardUntil=f.silenceUntil=0;
            f.hiddenFromScanUntil=Time.time+2.2f;
        }
        public static void Boost(Fighter f,float secs)
        {
            f.rushUntil=Mathf.Max(f.rushUntil,Time.time+secs);
            f.stamina=Tune.StaminaMax;f.exhausted=false;
            f.skillCharges=Mathf.Min(f.Hero.skill.maxCharges,f.skillCharges+1);
        }
        public static void Guard(Fighter f,float hp,float secs)
        {
            if(f.Foam>hp)return;
            f.foamHP=hp;f.foamUntil=Time.time+secs;
        }
        public static bool Decide(Fighter f,Fighter enemy)
        {
            if(f.Silenced||f.bombBusy||f.usingInteract!=null)return false;
            bool visible=enemy&&enemy.alive;
            float distance=visible?Dist(f.transform.position,enemy.transform.position):999;
            var m=Match.I;
            float elapsed=Config.RoundTime-m.roundClock;
            if(elapsed<6+f.slot*.62f)return false;
            int allies=0;bool low=false;
            foreach(var a in m.fighters)
            {
                if(!Friend(f,a)||Dist(a.transform.position,f.transform.position)>radius[(int)f.role])continue;
                if(!a.alive){if(f.role==Role.Rivet&&!a.revived41)return true;continue;}
                if(a!=f)allies++;
                if(a.hp<55)low=true;
            }
            switch(f.role)
            {
                case Role.Rivet:return low;
                case Role.Falcon:return allies>0&&(elapsed>10||visible)||visible;
                case Role.Ironwall:return visible||low||allies>0&&elapsed>14;
                case Role.Raven:return distance<33||elapsed>18;
                case Role.Phantom:return distance<13.6f;
                case Role.Ember:return distance<19.2f&&Vector3.Dot(f.AimDir,(enemy.Chest-f.Eye).normalized)>.983f;
                default:return visible;
            }
        }
        public bool Begin(Signature s)
        {
            cast=s;caster=s.owner;
            s.life=duration[Id];
            if(s.role!=Role.Ember)s.target=caster.transform.position;
            else if(NavMesh.SamplePosition(s.target,out var g,2.6f,NavMesh.AllAreas))s.target=g.position;
            medal=Crossroads.Prop(icons[Id],transform,Vector3.zero,0,1);
            s.parts=1;
            switch(s.role)
            {
                case Role.Rivet:
                    ChoosePatient();break;
                case Role.Ironwall:
                case Role.Falcon:
                    foreach(var f in Match.I.fighters)if(f.alive&&Friend(caster,f)&&Inside(f.transform.position))
                    {
                        if(s.role==Role.Ironwall){Guard(f,55,s.life);Pop(f,"奶盖 +55",Tint);}
                        else {Boost(f,s.life);Pop(f,"提速 · 补充技能",Tint);}
                        Attach(f);affected++;
                    }
                    break;
                case Role.Raven:next=.82f;break;
                case Role.Ember:next=.68f;break;
                default:next=1.05f;break;
            }
            if(s.role!=Role.Rivet)
            {
                Fx.Shockwave(s.target,Radius,Tint,.71f);
                UltFx.GroundRing(s.target,Radius,Tint,s.role==Role.Ember?2.52f:s.role==Role.Phantom?1.1f:.73f,.16f);
            }
            SkillSugar.Team(s.role,s.target,s.role==Role.Rivet?1.42f:Radius,Tint,0,caster.human);   // V43：立体碎块标出范围
            Position(0);
            if(Match.I.autoplay)Debug.Log($"NEON_TEAM_X round={Match.I.round} role={s.role} allies={affected} rescue={Pending}");
            return true;
        }
        void ChoosePatient()
        {
            Fighter weak=caster;
            float best=Radius+.01f;
            foreach(var f in Match.I.fighters)
            {
                if(f==caster||!Friend(caster,f)||!Inside(f.transform.position))continue;
                if(f.alive){if(f.hp<=weak.hp)weak=f;continue;}
                float d=Dist(f.transform.position,cast.target);
                if(!f.revived41&&d<best){patient=f;best=d;}
            }
            if(patient)
            {
                cast.target=patient.transform.position;cast.life=1.85f;next=1.45f;
                UltFx.GroundRing(cast.target,1.42f,Tint,1.45f,.16f);
                SkillPop.World(cast.target+Vector3.up*2.4f,"返场中",Tint,null,1.45f);
            }
            else
            {
                weak.hp=Mathf.Min(Config.MaxHp,weak.hp+35);
                weak.pactUntil=Time.time+8;
                Pop(weak,"糖衣续命",Tint);Attach(weak);affected++;
            }
        }
        void Rescue()
        {
            if(!caster.alive||caster.Silenced||patient.alive||patient.revived41||
                Dist(caster.transform.position,cast.target)>Radius+1||
                !NavMesh.SamplePosition(cast.target,out var ground,3.2f,NavMesh.AllAreas))
            {
                if(caster.human)Match.I.Feed("返场被打断",Rose);
                cast.Retire(true);return;
            }
            var f=patient;patient=null;
            var old=new Stats();old.Add(f.stats);int chain=f.roundKills;
            var loadout=f.weapon;
            f.Respawn(ground.position+Vector3.up*.08f,f.yaw);
            if(loadout!=null)f.Equip(loadout);
            f.stats.Add(old);f.roundKills=chain;f.revived41=true;
            f.hp=65;f.armor=0;f.guardUntil=Time.time+.9f;f.skillCharges=0;f.grenades=0;
            f.skillRechargeAt=Time.time+7;
            affected++;cast.deployed=true;Pop(f,"返场！",Mint);
            Match.I.Feed(f.Hero.name+" 重回赛场 · 65 生命",Mint);
            if(Match.I.autoplay)Debug.Log("NEON_TEAM_RESCUE "+f.Hero.name);
        }
        void Position(float age)
        {
            if(!medal)return;
            bool area=cast.role==Role.Ember||cast.role==Role.Phantom||cast.role==Role.Raven||patient;
            medal.gameObject.SetActive(area);
            if(!area)return;
            medal.position=cast.target+Vector3.up*(1.8f+.21f*Mathf.Sin(age*5));
            medal.rotation=Quaternion.Euler(0,age*95,0);
            medal.localScale=Vector3.one*(1.12f+.13f*Mathf.Sin(age*10));
        }
        void Attach(Fighter f)
        {
            if(f.human)return;
            var badge=Crossroads.Prop(icons[Id],transform,Vector3.zero,0,.52f);
            var a=badge.gameObject.AddComponent<PowerBadge>();a.f=f;a.role=cast.role;
            if(cast.role==Role.Ironwall)
            {
                var b=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                b.GetComponent<Collider>().enabled=false;b.transform.SetParent(badge,false);
                b.transform.localScale=new Vector3(3.6f,4.8f,3.6f);
                b.transform.localPosition=Vector3.down*2.6f;
                Harbour.Glass(b.transform,new Color(.26f,.92f,1,.2f));
            }
            cast.parts++;
        }
        void Pulse()
        {
            cast.beats++;
            var role=cast.role;
            if(role==Role.Raven){next+=1.75f;}
            else if(role==Role.Ember){next+=.82f;}
            else next=100;
            if(cast.beats>=3)next=100;
            Fx.Shockwave(cast.target,Radius,Tint,.36f);
            Fx.Burst(cast.target+Vector3.up*.22f,Vector3.up,Tint,36,5,.13f,.53f,-2);
            SkillSugar.Team(role,cast.target,Radius,Tint,cast.beats,caster.human);
            Sfx.Play(role==Role.Ember?"food_confetti":role==Role.Raven?"food_sushi":"glitch",cast.target,.8f,1+cast.beats*.08f,1,42);
            foreach(var f in Match.I.fighters)
            {
                if(!f.alive||Friend(caster,f)||!Inside(f.transform.position))continue;
                if(role==Role.Ember)
                {
                    if(f.bombBusy){Match.I.Cancel(f);Pop(f,"读条中断",Rose);}
                    f.staggerUntil=Time.time+.46f;
                    DamageCtx.Set(DamageKind.Ult,Names[Id]);
                    f.ReceiveDamage(38,caster,cast.target,false);
                }
                else if(role==Role.Raven)
                {
                    if(Time.time<f.hiddenFromScanUntil||((f.crouching||f.prone)&&new Vector2(f.velocity.x,f.velocity.z).sqrMagnitude<.24f))continue;
                    f.revealedUntil=Mathf.Max(f.revealedUntil,Time.time+1.18f);
                    Pop(f,"已被侦察",Tint);
                }
                else
                {
                    f.silenceUntil=Time.time+5;
                    Pop(f,"技能封锁",Tint);
                }
                affected++;
            }
            if(Match.I.autoplay)Debug.Log($"NEON_TEAM_PULSE role={role} beat={cast.beats} total={affected}");
        }
        void Update()
        {
            if(!cast||!Match.I||Match.I.phase!=Phase.Live)return;
            float age=Time.time-cast.born;
            Position(age);
            if(patient)
            {
                if(!caster.alive||caster.Silenced){cast.Retire(true);return;}
                if(age>=next)Rescue();
            }
            if(age>=next&&(cast.role==Role.Raven||cast.role==Role.Ember||cast.role==Role.Phantom))Pulse();
        }
    }
    public sealed class PowerBadge:MonoBehaviour
    {
        internal Fighter f;internal Role role;
        void LateUpdate()
        {
            if(!f||!f.alive||(role==Role.Ironwall&&f.Foam<=0)||(role==Role.Rivet&&Time.time>=f.pactUntil)){gameObject.SetActive(false);return;}
            transform.position=f.transform.position+Vector3.up*(2.32f+.06f*Mathf.Sin(Time.time*5));
            transform.rotation=Quaternion.Euler(0,Time.time*95,0);
        }
    }
}
