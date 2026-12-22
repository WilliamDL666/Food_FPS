using System.Collections;
using System.IO;
using UnityEngine;

namespace NeonSiege
{
    // 只在 -neonShots -neonTwinShots -neonTwinFilm 下运行。沿实际场地渲染，不加载平面素材。
    internal static partial class TwinTests
    {
        static IEnumerator Film(Camera cam,string dir,bool scout)
        {
            const int fps=30;
            int count=0,frameBase=0,w=Screen.width,h=Screen.height;
            int oldRate=Time.captureFramerate;
            Time.captureFramerate=fps;
            var street=TwinWard.I.GetComponentInChildren<TwinStreet>();
            street.enabled=false;
            cam.enabled=false;
            var source=Camera.main;
            if(source)source.enabled=false;
            string folder=Path.Combine(dir,scout?"TestRoll":"TwinRoll");
            Directory.CreateDirectory(folder);
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.DefaultHDR);
            var result=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var pixels=new Texture2D(w,h,TextureFormat.RGB24,false);
            var screen=new Rect(0,0,w,h);
            var rollStart=Time.time;
            IEnumerator Slide(string name,int frames,Vector3 from,Vector3 to,Vector3 focus,Vector3 end,float wide,float narrow)
            {
                Debug.Log($"NEON_TWIN_SCENE_CUT {name} start={count} frames={frames}");
                for(int j=0;j<frames;j++)
                {
                    if(scout && j!=0 && j!=frames/2 && j!=frames-1)continue;
                    yield return new WaitForEndOfFrame();
                    float u=j/(frames-1f);
                    float t=Mathf.Lerp(u,Mathf.SmoothStep(0,1,u),.49f);
                    street.Animate((frameBase+j)/(float)fps+16.4f);
                    cam.transform.position=Vector3.Lerp(from,to,t);
                    cam.transform.LookAt(Vector3.Lerp(focus,end,t));
                    cam.fieldOfView=Mathf.Lerp(wide,narrow,t);
                    var last=RenderTexture.active;
                    cam.targetTexture=rt;cam.Render();cam.targetTexture=null;
                    Graphics.Blit(rt,result);
                    RenderTexture.active=result;
                    pixels.ReadPixels(screen,0,0,false);pixels.Apply(false);
                    RenderTexture.active=last;
                    string file=(scout?"v":"s")+count.ToString("D4")+(scout?".png":".jpg");
                    File.WriteAllBytes(Path.Combine(folder,file),scout?pixels.EncodeToPNG():pixels.EncodeToJPG(96));
                    count++;
                }
                frameBase+=frames;
            }
            Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
            yield return Slide("草莓西站",120,P(-66.8f,2.29f,.58f),P(-60,1.81f,-.68f),
                P(-51,4.03f,0),P(-48,2.64f,0),59,64);
            yield return Slide("太妃街",90,P(-53.14f,2.17f,-24.96f),P(-47.16f,1.58f,-25.31f),
                P(-34,2.96f,-25.43f),P(-33,2.7f,-26.17f),62,62);
            yield return Slide("草莓钟塔",120,P(-17.8f,1.82f,-4.08f),P(-15.9f,3.31f,2.9f),
                P(-.89f,4.92f,-.5f),P(0,5.8f,.1f),60,66);
            yield return Slide("北栈桥",90,P(-11,1.93f,36.18f),P(-5.5f,2.59f,37.1f),
                P(1.9f,3.6f,44.24f),P(6.59f,3.63f,43.33f),59,62);
            yield return Slide("汽水运河",120,P(28.12f,2.68f,45.61f),P(31.44f,3.14f,46.36f),
                P(34.01f,2.11f,54.13f),P(38.87f,2.13f,54.8f),61,57);
            yield return Slide("可可分拣线",90,P(2.91f,2.17f,-33.72f),P(7.04f,1.88f,-36.96f),
                P(16.4f,3.94f,-38.1f),P(20.37f,3.33f,-40),66,61);
            yield return Slide("巧克力工厂",105,P(31.32f,2.02f,-40.76f),P(36.46f,2.22f,-40.58f),
                P(37.24f,3.09f,-49.23f),P(39.07f,3.04f,-50.18f),63,62);
            yield return Slide("草莓切片",75,P(-50.9f,1.82f,31.13f),P(-49.45f,1.23f,33.56f),
                P(-50,1.29f,36),P(-50,1.19f,36),55,51);
            yield return Slide("夜市灯火",90,P(-54.1f,1.83f,24.53f),P(-49.86f,2.1f,24.77f),
                P(-35,2.31f,27.15f),P(-38,3.77f,25),62,61);
            RenderTexture.ReleaseTemporary(rt);RenderTexture.ReleaseTemporary(result);
            Object.Destroy(pixels);
            Time.captureFramerate=oldRate;
            street.enabled=true;
            if(source)source.enabled=true;
            Debug.Log($"NEON_TWIN_FILM frames={count} size={w}x{h} duration={Time.time-rollStart:0.00} scout={scout}");
        }
    }
}
