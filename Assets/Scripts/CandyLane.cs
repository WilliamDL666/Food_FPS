using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace NeonSiege
{
    // Blender 模型布局由 Tools/blender_candy_lane.py 导出。独立相机可在主菜单暂停时漫游。
    public sealed class CandyLane : MonoBehaviour
    {
        [System.Serializable] public class Entry
        {
            public string asset;
            public float x,y,z,angle,size;
        }
        [System.Serializable] public class Layout { public Entry[] items; }
        public static Entry[] ReadLayout()
        {
            var text=Resources.Load<TextAsset>(ToyStreet.Path+"LaneLayout");
            return text?JsonUtility.FromJson<Layout>(text.text)?.items:null;
        }
        Camera view;
        PostProcessProfile profile;
        void StyleCamera()
        {
            // 使用项目中已经打包的后处理资源，独立图层不会改动对局相机。
            var resources=Resources.FindObjectsOfTypeAll<PostProcessResources>();
            if(GameSettings.Quality==0 || resources.Length==0)return;
            view.gameObject.SetActive(false);
            view.allowHDR=true;
            var layer=view.gameObject.AddComponent<PostProcessLayer>();
            layer.Init(resources[0]);
            layer.volumeTrigger=view.transform;
            layer.volumeLayer=1<<2;
            layer.antialiasingMode=PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
            layer.fog.enabled=false;
            var volume=view.gameObject.AddComponent<PostProcessVolume>();
            volume.gameObject.layer=2;
            volume.isGlobal=true;
            volume.sharedProfile=profile=ScriptableObject.CreateInstance<PostProcessProfile>();
            var ao=profile.AddSettings<AmbientOcclusion>();
            ao.mode.Override(AmbientOcclusionMode.MultiScaleVolumetricObscurance);
            ao.intensity.Override(1.06f);
            ao.color.Override(new Color(.21f,.04f,.19f));
            ao.ambientOnly.Override(false);
            var bloom=profile.AddSettings<Bloom>();
            bloom.intensity.Override(.74f);
            bloom.threshold.Override(1.075f);
            bloom.diffusion.Override(6.75f);
            var vignette=profile.AddSettings<Vignette>();
            vignette.intensity.Override(.128f);
            vignette.smoothness.Override(.6f);
            view.gameObject.SetActive(true);
        }

        void OnDestroy()
        {
            if(!profile)return;
            foreach(var setting in profile.settings) if(setting)Destroy(setting);
            Destroy(profile);
        }
        Vector3 eye,lastPointer;
        float yaw, pitch;
        public bool clean;
        public int Count {get;private set;}
        // 平面上的障碍轮廓。相机活动范围不会在对局地图上新增碰撞体。
        static readonly Vector3[] obstacles={
            new Vector3(2.219f,-10.171f,1.25f),new Vector3(-2.28f,-12.39f,1.14f),
            new Vector3(-.733f,-36.32f,2.85f),new Vector3(3.84f,-40.636f,1.71f),
            new Vector3(-5.18f,-11.434f,2.05f),new Vector3(-4.84f,-17.975f,1.86f)
        };

        public bool Create(bool hide)
        {
            var items=ReadLayout();
            if(items==null)return false;
            transform.position=new Vector3(0,-600,0);
            clean=hide;
            foreach(var e in items)
            {
                Vector3 p=new Vector3(e.x,e.y,e.z);
                var t=ToyStreet.Add(e.asset,transform,p,e.angle);
                if(!t)return false;
                t.localScale=Vector3.one*e.size;
                Count++;
                Vector2 span=Vector2.zero;
                switch(e.asset)
                {
                    case "JamBakery": case "BobaPalace":span=new Vector2(12,12);p.y=.23f;break;
                    case "TeaWagon": case "CakeStand":span=new Vector2(4.7f,3.3f);p.y=0;break;
                    case "BerrySlice":span=new Vector2(2.95f,1.98f);break;
                    case "CloudMacaron":span=new Vector2(3.39f,3.63f);break;
                }
                if(span!=Vector2.zero)ToyStreet.Shadow(transform.position+p,e.angle,span*e.size,transform);
            }
            view=new GameObject("甜品街镜头").AddComponent<Camera>();
            view.transform.SetParent(transform,false);
            view.depth=250;
            view.clearFlags=CameraClearFlags.Skybox;
            view.nearClipPlane=.055f;
            view.farClipPlane=112;
            view.allowHDR=false;
            view.allowMSAA=true;
            view.useOcclusionCulling=false;
            StyleCamera();
            ResetView();
            Debug.Log($"NEON_LANE placed={Count} post={profile!=null} camera={view.pixelWidth}x{view.pixelHeight}");
            return true;
        }

        public void ResetView()
        {
            Frame(new Vector3(0,1.8f,0),180,0);
        }
        public void Frame(Vector3 p,float direction,float tilt)
        {
            eye=p; yaw=direction; pitch=tilt;
            if(!view)return;
            view.transform.localPosition=eye;
            view.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
            float aspect=view.aspect;
            // 匹配 1672 × 941 构图。窄屏保留完整水平视角。
            float height=Mathf.Max(941,1672/aspect);
            view.fieldOfView=2*Mathf.Atan(height/2688)*Mathf.Rad2Deg;
            var m=Matrix4x4.Perspective(view.fieldOfView,aspect,view.nearClipPlane,view.farClipPlane);
            m.m12=319/height;
            view.projectionMatrix=m;
        }
        public void Drive()
        {
            if(Input.GetKeyDown(KeyCode.Tab))clean=!clean;
            if(Input.GetKeyDown(KeyCode.R)){ResetView();return;}
            float dt=Mathf.Min(Time.unscaledDeltaTime,.06f);
            Vector3 pointer=Input.mousePosition;
            if(Input.GetMouseButton(0)&&!Input.GetMouseButtonDown(0))
            {
                Vector3 diff=(pointer-lastPointer)*(80f/Screen.height);
                yaw+=diff.x; pitch-=diff.y;
            }
            lastPointer=pointer;
            float Axis(KeyCode pos,KeyCode neg)=>(Input.GetKey(pos)?1:0)-(Input.GetKey(neg)?1:0);
            yaw=Mathf.Clamp(yaw+Axis(KeyCode.RightArrow,KeyCode.LeftArrow)*65*dt,118,242);
            pitch=Mathf.Clamp(pitch+Axis(KeyCode.DownArrow,KeyCode.UpArrow)*54*dt,-29,24);
            var local=new Vector3(Axis(KeyCode.D,KeyCode.A),0,Axis(KeyCode.W,KeyCode.S));
            var step=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(local,1);
            eye+=step*(Input.GetKey(KeyCode.LeftShift)?7:3.65f)*dt;
            foreach(var q in obstacles)
            {
                var d=new Vector2(eye.x-q.x,eye.z-q.y);
                if(d.sqrMagnitude<q.z*q.z)
                {
                    d=d.normalized*q.z;
                    eye.x=q.x+d.x;eye.z=q.y+d.y;
                }
            }
            eye.x=Mathf.Clamp(eye.x,-4.45f,4.45f);
            eye.z=Mathf.Clamp(eye.z,-49,0);
            Frame(eye,yaw,pitch);
        }
    }

    public partial class GameUI
    {
        CandyLane tour;
        public CandyLane OpenLane(bool clean=false)
        {
            if(tour)return tour;
            tour=new GameObject("V36 · 草莓奶茶街").AddComponent<CandyLane>();
            if(!tour.Create(clean)){Debug.LogWarning("甜品街资源加载不完整");ExitLane();}
            return tour;
        }
        public void ExitLane()
        {
            if(!tour)return;
            tour.gameObject.SetActive(false);
            Destroy(tour.gameObject);
            tour=null;
        }
        void LaneControls(float w,float h)
        {
            if(tour.clean)return;
            Rect hint=new Rect(w*.5f-444,h-102,888,64);
            Pill(hint,new Color(.26f,.057f,.19f,.87f),Shell,3);
            Middle(hint,"WASD  移动       拖动鼠标  环顾       R  复位       Tab  隐藏界面",23,Shell,true);
            if(Keycap(new Rect(w-239,45,196,60),"返回    Esc",24,Shell,Blush)) ExitLane();
        }
    }
}
