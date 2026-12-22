using UnityEngine;
namespace NeonSiege
{
    // 临时调整相机下的可见模型。游戏读取下一帧输入前恢复它。
    internal sealed class TreatDisplay : MonoBehaviour
    {
        internal TreatAct Act;
        Transform model;
        Quaternion original;
        Vector3 prior;
        float scale,hurt=-20;
        bool posed,foundMitts;
        Transform left,right;
        Quaternion leftRest,rightRest;
        static void Follow(Transform paw,Transform camera,float side,float mix)
        {
            if(!paw)return;
            // 旋转手腕而保留掌心接触点，长款检视时让袖口自然落向画面下缘。
            var axis=paw.TransformDirection(new Vector3(.27f*side,-.51f,-.87f));
            var fall=camera.TransformDirection(new Vector3(.24f*side,-.82f,-.71f));
            var target=Quaternion.FromToRotation(axis,fall)*paw.rotation;
            paw.rotation=Quaternion.Slerp(paw.rotation,target,mix);
        }
        internal bool Playing => Act!=null && Act.Active;
        internal const KeyCode Key=KeyCode.I;
        internal void ResetView()
        {
            if(!posed||!model)return;
            model.localPosition=prior;model.localRotation=original;
            if(left)left.localRotation=leftRest;
            if(right)right.localRotation=rightRest;
            posed=false;
        }
        internal void Stop(bool hurtNow=false)
        {
            if(hurtNow)hurt=Time.time;
            ResetView();
            if(Playing)Act.Stop();
        }
        void OnDisable(){Stop();}
        bool CanPlay(Fighter p)
        {
            var m=Match.I;
            return Candy.On && isActiveAndEnabled && p && p.human && p.alive && p.cam && !p.aiming &&
                p.adsK<.015f && !p.IsReloading && p.CanFireNow && !p.Mantling && !p.Dashing && !p.Sliding &&
                !p.bombBusy && !p.UseHeld && p.usingInteract==null && !CamView.Active && !Skills.Previewing(p) &&
                Time.time-hurt>.25f && p.sugar.ShotAge>.18f && Time.timeScale>0 &&
                m && (m.phase==Phase.Live || m.phase==Phase.Prep) &&
                m.ui && m.ui.Started && !m.ui.HudOverlayOpen && !m.ui.Blocking;
        }
        internal bool Trigger(Fighter p,bool sound=true)
        {
            if(!CanPlay(p) || (Playing && Act.Elapsed<.34f))return false;
            Act.Begin(sound);return true;
        }
        static bool OtherInput()
        {
            return Input.GetKey(KeyCode.R)||Input.GetKey(KeyCode.F)||Input.GetKey(KeyCode.G)||
                   Input.GetKey(KeyCode.Alpha4)||Input.GetKeyDown(KeyCode.X)||Input.GetKeyDown(KeyCode.V)||
                   Input.GetKeyDown(KeyCode.Alpha6)||Input.GetKeyDown(KeyCode.Alpha5)||
                   Input.GetKeyDown(KeyCode.B)||Input.GetKeyDown(KeyCode.Escape)||
                   Input.GetMouseButton(0)||Input.GetMouseButton(1);
        }
        internal void Tick(Fighter p,bool busy)
        {
            bool request=!p.scripted && Input.GetKeyDown(Key);
            if(Playing || request)
            {
                if(busy || !CanPlay(p) || (!p.scripted && OtherInput()))Stop();
                else if(request)Trigger(p);
            }
            Act.Step(Time.deltaTime);
        }
        internal void Place(Fighter p,Transform view)
        {
            if(!Playing)return;
            if(!CanPlay(p)){Stop();return;}
            if(!model){model=view;var skin=view.Find("model");scale=skin?skin.localScale.x:1;}
            if(!foundMitts)
            {
                foreach(var part in view.GetComponentsInChildren<Transform>())
                {
                    if(part.name=="PawL")left=part;
                    else if(part.name=="PawR")right=part;
                }
                foundMitts=true;
            }
            if(left)leftRest=left.localRotation;
            if(right)rightRest=right.localRotation;
            prior=view.localPosition;original=view.localRotation;
            posed=true;
            float mix=Act.Mix;
            var cam=p.cam;
            var c=cam.transform;
            var look=c.rotation*Act.Pose;
            // 绕甜品中心翻转。构图随视场角、比例和甜品长度调整。
            float half=Act.HalfHeight;
            half=Mathf.Max(half,(Act.Length+.177f)*.71f/Mathf.Max(.7f,cam.aspect));
            float tan=Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
            float z=Mathf.Max(.322f,half*scale/(tan*.723f));
            var center=new Vector3(0,Act.CenterY,Act.Length*.5f-.052f)*scale;
            var next=c.TransformPoint(new Vector3((.042f+.061f*Act.Drive)*tan*z,
                (-.072f+.041f*Act.Drive)*tan*z,z))-look*center;
            view.SetPositionAndRotation(Vector3.Lerp(view.position,next,mix),Quaternion.Slerp(view.rotation,look,mix));
            Follow(left,c,-1,mix);
            Follow(right,c,1,mix);
        }
    }
}
