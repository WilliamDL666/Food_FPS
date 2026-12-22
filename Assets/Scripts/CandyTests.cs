using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NeonSiege
{
    public static class CandyTests
    {
        public static void Run(System.Action<string,string,bool,string> check)
        {
            if(!Candy.On)return;
            var f=new CandyFeedback();
            bool order=f.Show(SugarCue.Touch,false,1)&&f.Show(SugarCue.Shell,false,1)&&
                !f.Show(SugarCue.Touch,false,1.02f)&&f.Show(SugarCue.Finish,true,1.04f)&&
                !f.Show(SugarCue.Crisp,true,1.11f)&&f.Result==SugarCue.Finish&&f.Crown;
            f.Clear();
            check("M158","反馈优先级与复位",order&&f.Result==SugarCue.None&&f.Press(3)>f.Press(3.1f),"同帧破甲、收尾、普通事件及连按衰减");
            check("M159","软糖与轻快回弹分离",CandyFeedback.Bounce(.06f,false)>CandyFeedback.Bounce(.06f,true)&&CandyFeedback.Bounce(.55f,false)==0,"主动作之后的装饰回弹会停止");
            var list=new List<string>{"Flour"};
            bool scores=MenuCard.Score(list,out _)==1&&MenuCard.BackToPot(list).Contains("鸡蛋");
            list.Add("Egg");
            scores &= MenuCard.Score(list,out var cake)==3&&cake==FoodForm.Cake;
            list[1]="Tea";scores &= MenuCard.Score(list,out var mismatch)==2&&mismatch==FoodForm.None;
            foreach(var a in Ingredients.All)foreach(var b in Ingredients.All)
            {
                list[0]=a;list[1]=b; int n=MenuCard.Score(list,out var meal);
                scores &= (n==(Ingredients.Recipe(a,b)==FoodForm.Dark?2:3))&&MenuCard.BackToPot(list).Contains("+"+n);
            }
            check("M160","回锅分数和实收使用同一份配方",scores,"单份、成菜、未成菜及全食材对照");
            var book=new MenuCard(); book.Begin();
            book.Link(LinkKind.ColaBounce);book.Record(FoodForm.Cake);book.Record(FoodForm.Cake);
            bool receipt=book.dishes.Count==1&&book.links==1&&book.plates==2&&book.Highlight().Contains("蛋糕");
            book.Begin();
            check("M161","小票按对局重新开始",receipt&&book.firsts.Count==0&&book.dishes.Count==0&&book.plates==0&&book.links==0,"两次做同一道菜，仅点亮一个菜谱");
            int skins=0;
            foreach(var id in new[]{"SugarDeck","BerryTrolley","BobaTrolley","CakeMark","MilkMark","MintFreezer","HoneyCase","SugarDonut","LaceLink"})
            {
                var g=Resources.Load<GameObject>(ToyStreet.Path+id);
                if(g&&g.GetComponentInChildren<MeshRenderer>()&&!g.GetComponentInChildren<Collider>(true))skins++;
            }
            check("M162","近景外观独立，中央保留星章",skins==9&&ToyStreet.Decks==1&&ToyStreet.Ribbons==2&&ToyStreet.Counters==3,
                $"外观 {skins}  糖棒支架 {ToyStreet.Decks}  侧桥 {ToyStreet.Ribbons}  柜台 {ToyStreet.Counters}");
            int clips=0;
            foreach(var key in new[]{"tap","split","finish","ready"})
                if(Resources.Load<AudioClip>("Audio/food_sugar_"+key+"_000"))clips++;
            check("M163","合成音效导入",clips==4,"音效 "+clips+"/4");
            var p=Match.I.player;
            if(p)
            {
                float old=p.stamina; bool lock0=p.exhausted;
                p.stamina=12;p.exhausted=false;
                bool ok=CandyFeedback.Recovery(p)==0;
                p.exhausted=true;
                float wait=CandyFeedback.Recovery(p);
                float rate=Tune.StaminaRegen, delay=Tune.RegenDelay, need=Tune.ExhaustRecover-12;
                float expected=Mathf.Clamp(delay-(Time.time-p.StaminaUsedAt),0,delay)+need/rate;
                bool delays=Mathf.Abs(CandyFeedback.WaitAt(0,0)-(delay+Tune.ExhaustRecover/rate))<.0001f &&
                    Mathf.Abs(CandyFeedback.WaitAt(12,delay/2)-(delay/2+need/rate))<.0001f &&
                    Mathf.Abs(CandyFeedback.WaitAt(12,delay+1)-need/rate)<.0001f && CandyFeedback.WaitAt(Tune.ExhaustRecover,0)==0;
                p.stamina=old;p.exhausted=lock0;
                check("M164","低体力与耗尽恢复分离",ok&&delays&&Mathf.Abs(wait-expected)<.0001f,$"普通低体力 {ok}，耗尽及解锁边界 {delays}，剩余 {wait:F4} 秒，预期 {expected:F4} 秒");
            }
        }

        // 截图协议只在独立命令行进程中执行，演示状态不写入玩家存档。
        static IEnumerator Measure(Fighter p)
        {
            QualitySettings.vSyncCount=0;
            foreach(int cap in new[]{30,60,120})
            {
                Application.targetFrameRate=cap;
                yield return new WaitForSecondsRealtime(1.1f);
                var samples=new List<float>();
                double start=Time.realtimeSinceStartupAsDouble,prev=start;
                int bursts=0,peaks=0;
                float next=.55f,peak=0,peakTime=0,settle=0;
                bool up=false;
                while(Time.realtimeSinceStartupAsDouble-start<6.8)
                {
                    float elapsed=(float)(Time.realtimeSinceStartupAsDouble-start);
                    p.botTrigger=elapsed>=next;
                    if(p.botTrigger){bursts++;next+=1.15f;}
                    yield return null;
                    double now=Time.realtimeSinceStartupAsDouble;
                    samples.Add((float)(1000*(now-prev)));prev=now;
                    if(!up && p.VisualPulse>.03f){peaks++;up=true;peakTime=Time.time;}
                    peak=Mathf.Max(peak,p.VisualPulse);
                    if(up&&p.VisualPulse<.01f){up=false;settle=Mathf.Max(settle,Time.time-peakTime);}
                }
                p.botTrigger=false;
                samples.Sort();
                float total=0,worst=0;
                int tail=Mathf.CeilToInt(samples.Count*.01f);
                for(int i=0;i<samples.Count;i++){total+=samples[i];if(i>=samples.Count-tail)worst+=samples[i];}
                Debug.Log($"NEON_SUGAR_PERF cap={cap} frames={samples.Count} ms={total/samples.Count:F2} low={1000*tail/worst:F1} fps={1000*samples.Count/total:F1} cues={peaks}/{bursts} peak={peak:F4} settle={settle:F3}");
            }
        }
        public static IEnumerator Shots(string dir,System.Func<string,IEnumerator> grab,System.Action<Fighter,Vector3,float> place)
        {
            var m=Match.I;var p=m.player;var ui=m.ui;
            string FileAt(string s)=>Path.Combine(dir,s+".png");
            GameSettings.LowMotion=false;GameSettings.Brisk=false;GameSettings.ClassicStamina=false;
            FoodTips.AutoEnabled=false;
            if(FoodTips.I)FoodTips.I.current=null;
            foreach(var f in m.fighters)if(f!=p)f.enabled=false;
            p.scripted=true;p.AttachCamera();p.SetViewModelVisible(true);
            p.Equip(System.Array.Find(Config.Arsenal,item=>item.id=="SMG-7"));
            m.phase=Phase.Live;m.roundClock=119;ui.ClearBanner();ui.ForceOverlay("");
            place(p,new Vector3(-52.9f,.05f,3.72f),94);p.pitch=-1;
            yield return new WaitForSeconds(1.1f);
            if(System.Environment.CommandLine.Contains("-neonSugarTiming")){yield return Measure(p);yield break;}
            Time.timeScale=0;
            p.stamina=64; p.exhausted=false;
            yield return grab(FileAt("370_street"));
            p.stamina=12;p.exhausted=true;
            yield return grab(FileAt("371_stamina"));
            p.exhausted=false;p.stamina=100;yield return null;p.staminaFullAt=-20;
            p.sugar.Show(SugarCue.Touch,false,Time.time-.066f);
            yield return grab(FileAt("384_touch"));
            p.sugar.Clear();
            p.sugar.Show(SugarCue.Shell,false,Time.time-.098f);
            yield return grab(FileAt("372_shell"));
            p.sugar.Show(SugarCue.Finish,false,Time.time-.094f);
            yield return grab(FileAt("373_star"));
            p.sugar.Clear();
            Time.timeScale=1;
            place(p,new Vector3(-41,.05f,1.7f),55); p.pitch=1;
            SweetBurst.Link(LinkKind.ColaBounce,new Vector3(-37.7f,.38f,4.1f));
            yield return new WaitForSeconds(.19f);
            yield return grab(FileAt("374_counter"));
            place(p,new Vector3(-31.5f,.05f,-2.8f),-73);p.pitch=-3;
            yield return new WaitForSeconds(.7f);
            yield return grab(FileAt("381_return"));
            ui.ForceOverlay("HeroSelect");m.phase=Phase.Prep;m.phaseTimer=14;
            yield return grab(FileAt("375_heroes"));
            ui.ForceOverlay("Buy");
            yield return grab(FileAt("376_shop"));
            ui.ForceOverlay("");ui.preview=2;
            yield return grab(FileAt("377_settings"));
            ui.preview=0;
            Match.Mode=GameMode.Cook;
            m.phase=Phase.Live;m.roundClock=125;
            p.Food.ingredients.Clear();p.Food.ingredients.Add("Flour");
            yield return grab(FileAt("378_cook"));
            p.Food.ingredients.Add("Egg");
            yield return grab(FileAt("379_delivery"));
            m.menu.Begin();m.menu.Record(FoodForm.Cake);m.menu.points=3;m.menu.Link(LinkKind.ColaBounce);
            m.roundsWon[p.team]=20;m.roundsWon[1-p.team]=14;
            m.phase=Phase.MatchEnd;ui.OnMatchEnd();
            yield return grab(FileAt("380_receipt"));
            m.phase=Phase.Live;ui.ForceOverlay("");ui.ClearBanner();Match.Mode=GameMode.Bomb;
            if(p.role!=Role.Falcon)p.ChangeRole(Role.Falcon);
            Tutorial.Begin();var tut=Tutorial.Runner;
            for(int i=0;i<6;i++)tut.Skip();
            place(p,Tutorial.S(6)+new Vector3(-6.7f,.05f,0),90);p.pitch=7;
            yield return new WaitForSeconds(.72f);
            yield return grab(FileAt("382_pad"));
            tut.Skip();
            yield return new WaitForSeconds(.3f);
            bool ready=tut.StartBouncePractice();
            yield return new WaitForSeconds(.5f);
            Debug.Log("NEON_SODA_PRACTICE ready="+ready);
            yield return grab(FileAt("383_cola"));
            bool cast=ready&&Skills.Cast(p,Tutorial.S(6));
            yield return new WaitForSeconds(1.68f);
            Debug.Log("NEON_SODA_PRACTICE cast="+cast+" cola="+tut.ColaComplete+" grounded="+p.grounded+" carry="+V30.Has(p)+" pos="+p.transform.position);
            var device=V30.Place(p);
            Fighter peer=null;
            foreach(var f in m.fighters)
                if(f.team!=p.team&&f.alive&&Vector3.Distance(f.transform.position,Tutorial.S(7))<12)peer=f;
            if(device&&peer)V25.CamSpotted(peer,device);
            yield return new WaitForSeconds(.24f);
            Debug.Log($"NEON_SODA_EXIT device={device!=null} peer={peer!=null} stage={tut.stage}");
            tut.enabled=false;
        }
    }
}
