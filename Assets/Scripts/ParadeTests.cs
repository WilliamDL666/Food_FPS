using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace NeonSiege
{
    internal static class ParadeTests
    {
        static readonly string[] Codes={"P9","SMG7","AR9","LMG2","DMR3","FS12","BR5"};
        static readonly string[] Tags={"冲刺落地","威化墙","布丁盾","啊嚏","蛋糕爆破","棉花糖迷雾"};
        static WeaponSpec Pick(int i)=>Array.Find(Config.Arsenal,w=>w.id.Replace("-","")==Codes[i]);
        internal static IEnumerator Run(Action<string,string,bool,string> check)
        {
            var m=Match.I;var p=m.player;
            var prior=p.weapon;bool old=p.scripted,calm=GameSettings.LowMotion;
            p.scripted=true;p.enabled=true;p.SetViewModelVisible(true);p.AttachCamera();
            p.botMove=Vector3.zero;p.botAim=p.botTrigger=p.botSprint=p.botUse=false;
            GameSettings.LowMotion=false;m.phase=Phase.Live;m.roundClock=Config.RoundTime;m.ui.ForceOverlay("");
            var shapes=new HashSet<int>();float min=2,longest=0,wide=0;
            for(int i=0;i<7;i++)
            {
                var prefab=Resources.Load<GameObject>(ToyStreet.Path+"Shell_"+Codes[i]);
                if(!prefab)continue;
                var mesh=prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
                shapes.Add(mesh.vertexCount);
                var size=mesh.bounds.size;min=Mathf.Min(min,size.z);
                if(i==4)longest=size.z;
                if(i==3)wide=size.x;
            }
            check("M171","七套不同壳体、长串与宽转盘",shapes.Count==7&&longest>min*2.6f&&wide>.25f,
                $"独立网格 {shapes.Count}，最长 {longest:F3}，最短 {min:F3}，宽盘 {wide:F3}");
            var w=Pick(3);p.Equip(w);yield return new WaitForSeconds(w.drawTime+.24f);
            var anim=p.ViewGun.GetComponent<FoodGunAnim>();var drum=anim?anim.drum:null;
            bool started=false,braked=false,display=false;
            if(drum)
            {
                anim.OnShot();yield return new WaitForSeconds(.117f);
                started=drum.Speed>0&&drum.Angle>1;anim.OnShot();
                yield return new WaitForSeconds(.95f);braked=drum.Speed==0;
                var rot=drum.transform.localRotation;
                p.inspection.Trigger(p,false);
                yield return new WaitForSeconds(.89f);
                display=Quaternion.Angle(rot,drum.transform.localRotation)>3;
            }
            check("M172","寿司卷筒起转、惯性收停和检视",started&&braked&&display,$"旋转 {started}，收停 {braked}，检视 {display}");
            bool clear=p.Inspecting;
            foreach(var cb in p.cam.GetCommandBuffers(UnityEngine.Rendering.CameraEvent.BeforeForwardAlpha))
                if(cb.name=="甜点近景")clear=false;
            p.inspection.Stop();
            check("M173","正在检视时不挂背景模糊",clear&&!p.Inspecting,$"背景清晰 {clear}");
            w=Pick(4);p.Equip(w);
            yield return new WaitForSeconds(w.drawTime+.29f);
            bool locked=!p.StepLens(-1);
            p.botAim=true;yield return new WaitForSeconds(.89f);
            float middle=p.cam.fieldOfView;
            bool low=p.StepLens(-1)&&!p.StepLens(-1);
            yield return new WaitForSeconds(.5f);float near=p.cam.fieldOfView;
            bool high=p.StepLens(1,true)&&p.StepLens(1)&&!p.StepLens(1);
            yield return new WaitForSeconds(.5f);float far=p.cam.fieldOfView;
            bool cycled=p.StepLens(1,true)&&p.LensZoom==2;
            m.ui.ForceOverlay("Map");bool blocked=!p.StepLens(1,true);
            m.ui.ForceOverlay("");p.botAim=false;yield return new WaitForSeconds(.4f);
            p.Equip(Pick(0));yield return null;
            bool independent=p.LensZoom==p.W.adsZoom&&w.adsZoom==4&&p.LensIndex==1;
            bool aligned=Mathf.Abs(near-GameSettings.Fov/2)<.75f&&Mathf.Abs(middle-GameSettings.Fov/4)<.75f&&Mathf.Abs(far-GameSettings.Fov/6)<.75f;
            check("M174","三档倍率、边界和切换隔离",low&&high&&cycled&&aligned&&blocked&&locked&&independent,
                $"视场 {near:F1} / {middle:F1} / {far:F1}，循环 {cycled}，阻断 {locked}/{blocked}，复位 {independent}");
            ParadeBurst.Clear();
            var icons=new HashSet<string>();int skills=0,bigs=0;
            Vector3 spot=p.transform.position+p.transform.forward*5;
            for(int j=0;j<6;j++)
            {
                var r=(Role)j;
                SkillFx2.Pop(Tags[j],spot,Vector3.up,Color.white,.67f);
                if(ParadeBurst.Count==1)skills++;
                var fx=ParadeBurst.Make(r,spot,2,true);
                if(fx && fx.Vertices>100 && fx.Icons==7 && fx.Badge && fx.GetComponentsInChildren<Collider>().Length==0)
                {
                    bigs++;icons.Add(fx.Badge.name);
                }
                ParadeBurst.Clear();
            }
            check("M175","六种技能主题与六种大招糖章",skills==6&&bigs==6&&icons.Count==6&&ParadeBurst.Count==0,
                $"普通 {skills}，大招 {bigs}，独立徽记 {icons.Count}");
            GameSettings.LowMotion=true;
            var light=ParadeBurst.Make(Role.Falcon,spot,2);
            bool fewer=light&&light.Icons==2;
            ParadeBurst.Accent(p,true);
            bool quiet=ParadeBurst.Count==1;
            yield return new WaitForSeconds(.85f);
            check("M176","低动态抑制边缘粒子并回收",fewer&&quiet&&ParadeBurst.Count==0,$"简化 {fewer}，边缘关闭 {quiet}，剩余 {ParadeBurst.Count}");
            GameSettings.LowMotion=calm;p.weapon=prior;p.BuildVisuals();p.scripted=old;
        }
        // 只在录制演示时调用。保持玩家版真实相机和 UI，六种大招特效在相同位置展示。
        internal static IEnumerator MoreFilm(string dir,int frame,Action<Fighter,Vector3,float> place)
        {
            var p=Match.I.player;
            for(int i=0;i<8;i++)
            {
                if(i>=2)p.ChangeRole((Role)(i-2));
                p.Equip(i==0?Pick(3):i==1?Pick(4):p.Hero.weapon);
                place(p,new Vector3(-52.9f,.05f,3.72f),94);p.pitch=i<2?0:9;
                p.botAim=false;yield return new WaitForSeconds(p.W.drawTime+.45f);
                if(i==1){p.botAim=true;yield return new WaitForSeconds(.9f);p.StepLens(-1);yield return new WaitForSeconds(.45f);}
                var where=p.transform.position+p.transform.forward*5.8f+Vector3.up*.09f;
                var roll=p.ViewGun.GetComponent<FoodGunAnim>();
                int length=i<2?84:42;
                for(int f=0;f<length;f++)
                {
                    if(i==0 && f>=5 && f<54 && f%5==0)roll.OnShot();
                    if(i==1 && (f==25 || f==53))p.StepLens(1);
                    if(i>=2 && f==1){ParadeBurst.Make(p.role,where,3.2f,true);ParadeBurst.Accent(p,true);}
                    yield return new WaitForEndOfFrame();
                    var t=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(dir,"Roll","s"+(frame++).ToString("D4")+".jpg"),t.EncodeToJPG(96));
                    UnityEngine.Object.Destroy(t);
                }
                p.botAim=false;ParadeBurst.Clear();
            }
            Debug.Log("PARADE_FILM frames="+frame);
        }
        internal static IEnumerator Shots(string dir,Func<string,IEnumerator> grab,Action<Fighter,Vector3,float> place)
        {
            if(Environment.CommandLine.Contains("-paradeTest"))
            {
                yield return Run((id,title,ok,info)=>Debug.Log($"PARADE_CHECK {id} {ok} {info}"));yield break;
            }
            var m=Match.I;var p=m.player;var ui=m.ui;
            GameSettings.LowMotion=false;FoodTips.AutoEnabled=false;if(FoodTips.I)FoodTips.I.current=null;
            foreach(var f in m.fighters)if(f!=p)f.enabled=false;
            p.scripted=true;p.botAim=false;p.AttachCamera();p.SetViewModelVisible(true);
            m.phase=Phase.Live;m.roundClock=120;ui.ClearBanner();ui.ForceOverlay("");
            place(p,new Vector3(-52.9f,.05f,3.72f),94);p.pitch=0;
            string File(int i,string id)=>Path.Combine(dir,i+"_"+id+".png");
            for(int i=0;i<Codes.Length;i++)
            {
                var w=Pick(i);p.Equip(w);yield return new WaitForSeconds(w.drawTime+.4f);
                yield return grab(File(400+i,Codes[i]));
                bool ok=p.inspection.Trigger(p);
                Debug.Log($"PARADE_VIEW {Codes[i]} {ok}");
                yield return new WaitForSeconds(i==3?1.38f:i==5?1.19f:i==2?.953f:i==4?.93f:.743f);
                yield return grab(File(410+i,Codes[i]));
                p.inspection.Stop();
                if(i==4)
                {
                    p.botAim=true; yield return new WaitForSeconds(.9f);
                    p.StepLens(-1);
                    for(int k=0;k<3;k++)
                    {
                        if(k>0)p.StepLens(1);
                        yield return new WaitForSeconds(.54f);
                        yield return grab(File(420+k,"zoom"+p.LensZoom));
                    }
                    p.botAim=false; yield return new WaitForSeconds(.42f);
                }
            }
            for(int i=0;i<6;i++)
            {
                p.ChangeRole((Role)i);p.Equip(p.Hero.weapon);yield return null;
                place(p,new Vector3(-52.9f,.05f,3.72f),94);p.pitch=6;
                p.botAim=false;yield return new WaitForSeconds(p.W.drawTime+.25f);
                var where=p.transform.position+p.transform.forward*4.85f+Vector3.up*.09f;
                ParadeBurst.Accent(p,false);
                SkillFx2.Pop(Tags[i],where,Vector3.up,p.Hero.tint,.78f);
                yield return new WaitForSeconds(.226f);
                yield return grab(File(430+i,p.role.ToString()));
                ParadeBurst.Clear();
                ParadeBurst.Make(p.role,where+p.transform.forward*1.7f,3.2f,true);
                ParadeBurst.Accent(p,true);
                yield return new WaitForSeconds(.36f);
                yield return grab(File(450+i,p.role.ToString()));
                ParadeBurst.Clear();
            }
            m.phase=Phase.Prep;m.phaseTimer=30;ui.ForceOverlay("Buy");
            for(int i=0;i<Codes.Length;i++)
            {
                ui.Showcase(i);yield return new WaitForSeconds(.29f);
                yield return grab(File(440+i,Codes[i]));
            }
            ui.ForceOverlay("");m.phase=Phase.Live;
            Debug.Log("PARADE_SHOTS_DONE");
        }
    }
}
