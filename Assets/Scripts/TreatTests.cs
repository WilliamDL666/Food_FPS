using System;
using System.IO;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace NeonSiege
{
    internal static class TreatTests
    {
        static readonly string[] List={"SMG-7","AR-9","FS-12","LMG-2","P-9","DMR-3","BR-5"};
        static WeaponSpec Pick(string id)=>Array.Find(Config.Arsenal,w=>w.id==id);
        internal static IEnumerator Run(Action<string,string,bool,string> check)
        {
            if(!ToonAssets.Available)yield break;
            var m=Match.I;var p=m.player;var before=p.weapon;
            bool old=p.scripted,calm=GameSettings.LowMotion;
            int money=p.credits,clips=0,plays=0,finished=0;
            var names=new HashSet<string>();
            var root=new GameObject("甜品验证");
            float error=0,low=1,high=0,landed=0;
            GameSettings.LowMotion=false;
            foreach(string id in List)
            {
                var a=new TreatAct(root.transform,id.Replace("-",""));
                names.Add(a.Name);
                if(Resources.Load<AudioClip>("Audio/"+a.Sound+"_000"))clips++;
                a.Begin(false);
                for(int k=0;k<276;k++)a.Step(1f/60,0,false);
                if(!a.Active && a.Mix==0 && a.Fired>0)finished++;
                if(a.Pearls!=null)
                {
                    error=a.Pearls.Error;landed=a.Pearls.Height;high=a.Pearls.Excursion;
                    GameSettings.LowMotion=true;
                    var b=new TreatAct(root.transform,"SMG7");b.Begin(false);
                    for(int k=0;k<134;k++)b.Step(1f/30,0,false);
                    low=b.Pearls.Excursion;
                    GameSettings.LowMotion=false;
                }
            }
            check("M166","七个检视主题和独立音效",names.Count==7 && clips==7 && finished==7 && Resources.Load<AudioClip>("Audio/food_treat_lift_000")!=null,
                $"主题 {names.Count} / 声音 {clips} / 自动收起 {finished}");
            var glass=Resources.Load<Shader>(ToyStreet.Path+"SipGlass");
            var focus=Resources.Load<Shader>(ToyStreet.Path+"TreatFocus");
            check("M167","杯内约束与低动态",glass&&glass.isSupported&&focus&&focus.isSupported&&error<.0001f && high>.057f && landed<.05f && low<high-.009f,
                $"越界 {error:F5}，最高 {high:F4}，回落 {landed:F4}，低动态 {low:F4}");
            root.SetActive(false);UnityEngine.Object.Destroy(root);
            p.scripted=true;p.enabled=true;p.SetViewModelVisible(true);p.AttachCamera();
            p.botMove=Vector3.zero;p.botAim=p.botTrigger=p.botSprint=p.botUse=false;
            m.phase=Phase.Live;m.roundClock=Config.RoundTime;m.ui.ForceOverlay("");
            int ammoBefore=0,ammoAfter=0;
            foreach(string id in List)
            {
                var w=Pick(id);p.Equip(w);
                yield return new WaitForSeconds(w.drawTime+.24f);
                ammoBefore+=p.ammo;
                bool began=p.inspection && p.inspection.Trigger(p,false);
                yield return new WaitForSeconds(.46f);
                if(began && p.Inspecting && p.inspection.Act.Mix>.9f && p.inspection.Act.Code==id.Replace("-",""))plays++;
                ammoAfter+=p.ammo;
            }
            check("M168","实机逐件检视，保持资源",plays==7 && ammoAfter==ammoBefore && p.credits==money,
                $"展开 {plays} / 7，余量 {ammoBefore} → {ammoAfter}，余额 {money} → {p.credits}");
            bool repeat=p.inspection && p.inspection.Trigger(p,false);
            yield return null;
            bool repeated=p.Inspecting;
            p.botAim=true;yield return null;yield return null;
            bool back=!p.Inspecting;p.botAim=false;yield return new WaitForSeconds(.52f);
            bool reopened=p.inspection && p.inspection.Trigger(p,false);
            m.ui.ForceOverlay("Map");yield return null;yield return null;
            bool stopped=p.inspection && !p.Inspecting && !p.inspection.Trigger(p,false);m.ui.ForceOverlay("");
            bool cleared=true;
            foreach(var cb in p.cam.GetCommandBuffers(UnityEngine.Rendering.CameraEvent.BeforeForwardAlpha))
                if(cb.name=="甜点近景")cleared=false;
            check("M169","再按重播，切换视角及打开地图可打断",repeat&&repeated&&back&&reopened&&stopped&&cleared,
                $"重播 {repeat}/{repeated}，收起 {back}，重新展开 {reopened}，菜单阻断 {stopped}，景深撤销 {cleared}");
            var preview=new SweetCounter();
            preview.Choose("SMG7");preview.Spin(62,31);bool turned=preview.Yaw>35;
            preview.Play();bool previewing=preview.Spinning;preview.Reset();
            check("M170","预览旋转复位，未购买也能展示",turned&&previewing&&preview.Yaw==0&&!preview.Spinning&&p.W.id==List[6]&&p.credits==money,
                $"旋转 {turned}，展示 {previewing}，复位 {preview.Yaw}，余额 {p.credits}");
            preview.Dispose();
            GameSettings.LowMotion=calm;
            p.weapon=before;p.BuildVisuals();p.scripted=old;
        }
        internal static IEnumerator Shots(string dir,Func<string,IEnumerator> grab,Action<Fighter,Vector3,float> place)
        {
            bool film=Environment.CommandLine.Contains("-neonTreatFilm");
            if(Environment.CommandLine.Contains("-neonTreatCheck"))
            {
                yield return Run((id,title,ok,info)=>Debug.Log($"NEON_CHECK {id} {ok} {info}"));
                yield break;
            }
            var m=Match.I;var ui=m.ui;var p=m.player;
            GameSettings.LowMotion=false;
            FoodTips.AutoEnabled=false;
            if(FoodTips.I)FoodTips.I.current=null;
            foreach(var f in m.fighters)if(f!=p)f.enabled=false;
            p.scripted=true;p.AttachCamera();p.SetViewModelVisible(true);
            m.phase=Phase.Live;m.roundClock=120;ui.ClearBanner();ui.ForceOverlay("");
            place(p,new Vector3(-52.9f,.05f,3.72f),94);p.pitch=-1;
            int frame=0;
            if(film){Time.captureFramerate=24;Directory.CreateDirectory(Path.Combine(dir,"Roll"));}
            for(int k=0;k<List.Length;k++)
            {
                var w=Pick(List[k]);p.Equip(w);yield return new WaitForSeconds(w.drawTime+.43f);
                if(k==0 && !film)yield return grab(Path.Combine(dir,"380_idle.png"));
                bool ok=p.inspection && p.inspection.Trigger(p);
                Debug.Log($"NEON_TREAT {w.id} start={ok} frame={frame} active={p.Inspecting}");
                if(!ok)continue;
                if(film)
                {
                    for(int f=0;f<84;f++)
                    {
                        yield return new WaitForEndOfFrame();
                        var t=ScreenCapture.CaptureScreenshotAsTexture();
                        File.WriteAllBytes(Path.Combine(dir,"Roll","s"+(frame++).ToString("D4")+".jpg"),t.EncodeToJPG(96));
                        UnityEngine.Object.Destroy(t);
                    }
                }
                else
                {
                    if(k==0)
                    {
                        yield return new WaitForSeconds(.39f);
                        yield return grab(Path.Combine(dir,"388_hold.png"));
                    }
                    float goal=k==2?1.27f:k==3?1.53f:k==1?1.023f:k==5?.961f:k==0?.716f:.673f;
                    for(float t=0;t<2 && p.Inspecting && p.inspection.Act.Elapsed<goal;t+=Time.deltaTime)yield return null;
                    yield return grab(Path.Combine(dir,(381+k)+"_"+w.id.Replace("-","")+".png"));
                    if(k==0)
                    {
                        yield return new WaitForSeconds(.36f);
                        yield return grab(Path.Combine(dir,"389_shake.png"));
                    }
                }
                p.inspection.Stop();
            }
            if(film && Environment.CommandLine.Contains("-paradeFilm"))
                yield return ParadeTests.MoreFilm(dir,frame,place);
            if(film){Time.captureFramerate=0;Debug.Log("NEON_TREAT_FILM frames="+frame);yield break;}
            m.phase=Phase.Prep;m.phaseTimer=14;ui.ForceOverlay("Buy");ui.Showcase(1);
            yield return new WaitForSeconds(.4f);
            yield return grab(Path.Combine(dir,"390_shop.png"));
            if(ui.Counter!=null)
            {
                ui.Counter.Spin(-21,-3);ui.Counter.Play();yield return new WaitForSeconds(.71f);
                yield return grab(Path.Combine(dir,"391_pearls.png"));
                ui.Showcase(5);yield return new WaitForSeconds(.28f);
                ui.Counter.Play();yield return new WaitForSeconds(1.14f);
                yield return grab(Path.Combine(dir,"392_basket.png"));
            }
            ui.ForceOverlay("");m.phase=Phase.Live;
            Debug.Log("NEON_TREAT_SHOTS_DONE");
        }
    }
}

