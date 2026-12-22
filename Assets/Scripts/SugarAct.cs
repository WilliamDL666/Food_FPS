using UnityEngine;
namespace NeonSiege
{
    // 技能小机关直接挂在原有的触发实体上，随其销毁，避免额外计时器。
    public sealed class SugarAct : MonoBehaviour
    {
        Role role;
        Transform[] parts;
        float born;
        public static void Attach(Transform root,Role r)
        {
            if(!Harbour.I)return;
            var a=root.gameObject.AddComponent<SugarAct>();
            a.born=Time.time;a.role=r;
            a.Setup();
        }
        Transform Add(string id,Vector3 p,float size=1)=>Harbour.Model(id,transform,p,0,size);
        void Setup()
        {
            switch(role)
            {
                case Role.Falcon:
                    parts=new[]{Add("Cap",Vector3.zero)};
                    Destroy(gameObject,.62f);break;
                case Role.Rivet:
                    parts=new Transform[3];
                    for(int j=0;j<3;j++)
                    {
                        parts[j]=Add("Waffle",Vector3.right*((j-1)*.332f));
                        parts[j].localScale=new Vector3(.287f,.544f,2.35f);
                    }
                    break;
                case Role.Ironwall:
                    var shield=Add("Shield",Vector3.zero);
                    var frame=Add("Edge",Vector3.zero);
                    frame.localScale=shield.localScale=new Vector3(1/4.36f,1/1.89f,1.17f);
                    Harbour.Glass(shield,new Color(1,.509f,.056f,.26f));
                    break;
                case Role.Raven:
                    float s=1/Mathf.Max(.03f,transform.lossyScale.x);
                    var mascot=Add("Wasabi",Vector3.zero,s);
                    parts=new[]{mascot,Add("Scent",Vector3.up*.44f*s,s)};
                    break;
                case Role.Ember:
                    parts=new[]{Add("Fire",Vector3.up*.37f,.72f)};
                    break;
                case Role.Phantom:
                    parts=new Transform[GameSettings.LowMotion?5:11];
                    for(int j=0;j<parts.Length;j++)
                    {
                        var p=parts[j]=Add("Puff",Vector3.zero);
                        Harbour.Glass(p,new Color(1,.411f,.723f,.244f));
                    }
                    break;
            }
        }
        void LateUpdate()
        {
            float age=Time.time-born;
            if(role==Role.Ironwall)return;
            if(role==Role.Falcon)
            {
                parts[0].localPosition=new Vector3(age*.82f,age*4-age*8*age,-age*1.39f);
                parts[0].localRotation=Quaternion.Euler(720*age,0,120*age);
            }
            else if(role==Role.Rivet)
            {
                if(age>.84f)return;
                for(int j=0;j<parts.Length;j++)
                {
                    float t=Mathf.SmoothStep(0,1,(age-.074f*j)/.29f);
                    parts[j].localPosition=new Vector3((j-1)*.332f,-.5f+.5f*t,0);
                    parts[j].localScale=new Vector3(.287f,.544f*t,2.35f);
                }
            }
            else if(role==Role.Raven)
            {
                var cam=Camera.main;
                if(cam)
                {
                    Vector3 v=Vector3.ProjectOnPlane(cam.transform.position-transform.position,Vector3.up);
                    if(v.sqrMagnitude>.001f)parts[0].rotation=Quaternion.LookRotation(v);
                }
                float k=.83f+.175f*Mathf.Sin(age*5);
                parts[1].rotation=Quaternion.Euler(0,16+22*Mathf.Sin(age*2),8*Mathf.Cos(3*age));
                parts[1].localScale=Vector3.one*(k/Mathf.Max(.03f,transform.lossyScale.x));
            }
            else if(role==Role.Ember)
            {
                float s=Mathf.Max(.05f,1-age/.9f);
                parts[0].localScale=new Vector3(.64f,s,.64f)/Mathf.Max(.09f,transform.lossyScale.x);
                parts[0].position=transform.position+Vector3.up*(.338f+.13f*s);
                parts[0].rotation=Quaternion.Euler(Mathf.Sin(age*27)*14,0,13*Mathf.Cos(age*21));
            }
            else for(int j=0;j<parts.Length;j++)
            {
                float a=j*2.4f+age*.133f;
                float r=(.26f+.69f*j/parts.Length)*Config.NoiseRadius*Mathf.SmoothStep(0,1,age*2.4f);
                var t=parts[j];
                t.localPosition=new Vector3(r*Mathf.Cos(a),.021f+.052f*Mathf.Cos(3*a),r*Mathf.Sin(a));
                t.localRotation=Quaternion.Euler(0,90-a*Mathf.Rad2Deg,0);
                t.localScale=new Vector3(2.94f,.377f+.17f*Mathf.Sin(j+age*2),.853f);
            }
        }
    }
}
