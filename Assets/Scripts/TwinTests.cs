using UnityEngine;
using System;
using System.Collections;
using System.IO;
using UnityEngine.AI;

namespace NeonSiege
{
    internal static partial class TwinTests
    {
        internal static IEnumerator Shots(string dir,Func<string,IEnumerator> grab,Action<Fighter,Vector3,float> place)
        {
            var m=Match.I;var p=m.player;
            foreach(var f in m.fighters)if(f!=p)f.enabled=false;
            p.scripted=true;m.phase=Phase.Live;m.roundClock=120;
            m.ui.ForceOverlay("");m.ui.ClearBanner();m.ui.enabled=false;
            FoodTips.AutoEnabled=false;FoodTips.ResetSession();m.ui.preview=1;
            var link=UnityEngine.Object.FindObjectOfType<LinkHud>();if(link)link.enabled=false;
            p.SetViewModelVisible(false);
            var cam=new GameObject("实机巡游").AddComponent<Camera>();
            cam.CopyFrom(Camera.main);cam.enabled=true;cam.clearFlags=CameraClearFlags.Skybox;
            cam.depth=301;cam.nearClipPlane=.05f;cam.farClipPlane=320;cam.cullingMask=~0;
            cam.allowHDR=true;cam.fieldOfView=62;TwinPin.inspection=cam;
            var orig=Camera.main.GetComponent<UnityEngine.Rendering.PostProcessing.PostProcessLayer>();
            var res=Resources.FindObjectsOfTypeAll<UnityEngine.Rendering.PostProcessing.PostProcessResources>();
            if(orig&&res.Length>0)
            {
                cam.gameObject.SetActive(false);
                var layer=cam.gameObject.AddComponent<UnityEngine.Rendering.PostProcessing.PostProcessLayer>();
                layer.Init(res[0]);layer.volumeLayer=orig.volumeLayer;layer.volumeTrigger=cam.transform;
                layer.antialiasingMode=UnityEngine.Rendering.PostProcessing.PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
                cam.gameObject.SetActive(true);
            }
            IEnumerator Shot(string id,Vector3 eye,Vector3 at,float fov=62)
            {
                cam.transform.position=eye;cam.transform.LookAt(at);cam.fieldOfView=fov;
                yield return null;yield return null;
                yield return grab(Path.Combine(dir,id+".png"));
            }
            m.arena.SetSpawnBarriers(false);
            foreach(var f in m.fighters){if(f.TryGetComponent<Bot>(out var b))b.enabled=false;}
            place(p,new Vector3(66,.08f,18),90);
            p.SetViewModelVisible(false);
            Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
            var lite=Environment.CommandLine.Contains("-neonTwinUi");
            m.liveStartedAt=Time.time-23;
            if(Environment.CommandLine.Contains("-neonTwinFilm"))
            {
                foreach(var f in m.fighters)if(f!=p) f.gameObject.SetActive(false);
                yield return Film(cam,dir,Environment.CommandLine.Contains("-neonScout"));
                TwinPin.inspection=null;
                yield break;
            }
            if(!lite)
            {
                yield return Shot("700_Quay",P(-10,1.91f,36.8f),P(2,3.8f,44.5f),59);
                yield return Shot("701_Factory",P(3,2.02f,-33.6f),P(16,4.05f,-37.8f));
                yield return Shot("702_Clock",P(-17.9f,1.93f,4),P(.4f,4.25f,1.8f));
                yield return Shot("703_Bridge",P(-30.6f,1.81f,32.22f),P(-12,3.7f,36.1f));
                yield return Shot("704_A",P(27.4f,2.87f,40.4f),P(39,1.92f,31),67);
                yield return Shot("705_B",P(24,2.29f,-42),P(40,2.95f,-34),64);
                yield return Shot("706_Mid",P(-13,1.91f,9),P(6,2.19f,10));
                yield return Shot("707_West",P(-61,1.83f,.5f),P(-38,3.45f,0));
                yield return Shot("708_Locker",P(-67.6f,1.64f,-1),P(-71,1.12f,0),50);
                yield return Shot("709_Slice",P(-50.85f,1.49f,33.7f),P(-50,.91f,36),48);
                yield return Shot("710_Tea",P(3.57f,1.648f,14.46f),P(2,1.34f,17),51);
                yield return Shot("711_Cream",P(-1.9f,1.62f,-14.7f),P(-1,1.21f,-17),53);
                yield return Shot("712_Walk",P(50.7f,1.94f,7.5f),P(53,2.18f,22.28f),62);
                yield return Shot("713_East",P(63.0f,1.87f,7.5f),P(53,3.1f,5.9f),66);
                bool fog=RenderSettings.fog;RenderSettings.fog=false;
                cam.orthographic=true;cam.orthographicSize=61;
                yield return Shot("714_Birds",P(0,147,-37),P(0,0,2),56);
                cam.orthographic=false;RenderSettings.fog=fog;
                yield return Shot("715_Stroll",P(-51,2.1f,-25),P(-28,2.4f,-27),62);
                yield return Shot("716_Garden",P(-53.8f,1.77f,24.4f),P(-35,2.7f,27),62);
                yield return Shot("717_Canal",P(29,2.73f,45.6f),P(34,2.14f,54),63);
                yield return Shot("718_Line",P(35,1.85f,-39.84f),P(38,2.63f,-50),60);
                yield return Shot("719_Promenade",P(-57,1.8f,27),P(-40,3.1f,24),63);
                foreach(var item in m.fighters)if(item!=p)item.gameObject.SetActive(false);
                yield return Shot("735_Gateway",P(-66.8f,1.89f,.02f),P(-49,4.24f,0),60);
                yield return Shot("736_Feature",P(-17,1.7f,-4),P(-1,5.1f,0),61);
                yield return Shot("737_Slice",P(-50.1f,1.64f,30),P(-50,1.4f,36),58);
                yield return Shot("738_Lock",P(-65.85f,1.85f,2.8f),P(-71,1.65f,0),54);
                yield return Shot("739_Clock",P(1.55f,1.74f,11.92f),P(0,3.25f,0),66);
                yield return Shot("740_Bakery",P(-62f,1.74f,2.75f),P(-55.8f,3.58f,9.55f),59);
                yield return Shot("741_Mint",P(-62f,1.7f,-3.12f),P(-55.8f,3.26f,-9.9f),58);
                yield return Shot("742_Wharf",P(28.8f,2.8f,45.48f),P(35,2.5f,54),62);
                yield return Shot("743_Fountain",P(-65.37f,1.98f,.28f),P(-49,4.81f,0),68);
                foreach(var item in m.fighters)if(item!=p)item.gameObject.SetActive(true);
                TwinPin.inspection=null;
            }
            FoodTips.ResetSession();cam.enabled=false;Camera.main.enabled=true;
            m.ui.preview=0;m.ui.enabled=true;if(link)link.enabled=true;m.ui.ClearBanner();
            p.SetViewModelVisible(true);p.Food.ult=.65f;p.pocket=0;
            IEnumerator Hud(string id)
            {
                yield return new WaitForSecondsRealtime(.32f);
                yield return grab(Path.Combine(dir,id+".png"));
            }
            place(p,P(-64,.08f,.2f),90);m.liveStartedAt=Time.time;
            m.ui.ForceOverlay("Map");yield return Hud("720_Map");
            m.ui.ForceOverlay("");yield return Hud("721_Spawn");
            place(p,P(-69.01f,.08f,.69f),-90);p.pitch=12;
            yield return Hud("722_Kit");
            place(p,P(-50,.08f,34.25f),0);p.pitch=19;p.hp=61;
            yield return Hud("723_Heal");
            p.hp=100;place(p,P(-12,.08f,37),56);p.pocket=MarketKit.Cloud;
            yield return Hud("724_Soda");
            place(p,P(16,.08f,-41),76);yield return Hud("725_Cocoa");
            place(p,P(2,.08f,15.1f),0);p.pitch=6;p.pocket=0;m.liveStartedAt=Time.time-8;
            yield return Hud("726_Locked");
            m.liveStartedAt=Time.time-24;yield return Hud("727_Unlocked");
            m.ui.ForceOverlay("Map");yield return Hud("728_ReadyMap");
            m.ui.ForceOverlay("");place(p,P(30.52f,.08f,34),90);yield return Hud("729_Circle");
            place(p,P(-14,.08f,9),90);p.pocket=MarketKit.Cloud;p.pocketAt=0;
            MarketKit.Use(p);yield return new WaitForSeconds(1.52f);yield return Hud("730_Milk");
            SteamCloud.ClearTimed();yield return null;
            m.ui.ForceOverlay("Help");m.ui.helpTab=2;yield return Hud("731_Help");
            m.ui.helpTab=1;yield return Hud("733_Paths");
            m.liveStartedAt=Time.time-13;m.ui.ForceOverlay("Map");TwinOrders.Choose(m,1-TwinOrders.site);yield return Hud("734_Redirect");
            m.ui.ForceOverlay("");
            place(p,P(-50,.08f,34.33f),0);p.pitch=19;p.hp=60;
            p.scriptUse=true;yield return new WaitForSeconds(.71f);p.scriptUse=false;
            place(p,P(-50,.08f,31.31f),0);p.pitch=4;
            yield return Hud("744_Empty");
            m.ui.ForceOverlay("Map");yield return Hud("745_Claimed");
            m.ui.ForceOverlay("");TwinWard.I.ResetRound();m.ui.Toast("");m.feed.Clear();
            yield return new WaitForSeconds(1.5f);
            place(p,P(-50,.08f,34.25f),0);p.pitch=19;p.hp=Config.MaxHp;p.pocket=0;
            yield return Hud("746_Box");
            p.scriptUse=true;yield return new WaitForSeconds(.62f);p.scriptUse=false;
            yield return grab(Path.Combine(dir,"770_Inside.png"));
            yield return new WaitForSeconds(.15f);yield return Hud("747_Packed");
            yield return new WaitForSeconds(.84f);
            place(p,P(-50,.08f,31.32f),0);p.pitch=4;
            p.hp=65;m.ui.Toast("");
            yield return Hud("748_OpenBox");
            p.pocketAt=0;MarketKit.Use(p);yield return new WaitForSeconds(.14f);
            yield return Hud("749_Eaten");
            m.ui.preview=1;yield return Hud("732_Menu");
        }
    }
}
