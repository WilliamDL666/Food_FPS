using UnityEngine;
namespace NeonSiege
{
    // 独立的三色寿司卷，转速只参与模型表现。
    internal sealed class ParadeDrum : MonoBehaviour
    {
        internal float Speed {get;private set;}
        internal float Angle {get;private set;}
        float show;
        internal static ParadeDrum Add(Transform root)
        {
            var part=ToyStreet.Add("Roller39",root,new Vector3(0,.009f,.299f));
            return part?part.gameObject.AddComponent<ParadeDrum>():null;
        }
        internal void Pulse()
        {
            Speed=Mathf.Min(1050,Speed+430);
        }
        internal void Step(float dt)
        {
            if(Speed<=0)return;
            float next=Mathf.MoveTowards(Speed,0,dt*1420);
            float t=Mathf.Min(dt,Speed/1420);
            Angle=Mathf.Repeat(Angle+(Speed+next)*.5f*t*(CandyFeedback.Calm?.28f:1),360);
            Speed=next;Apply();
        }
        internal void Display(float mix,float turns)
        {
            show=GameSettings.LowMotion?24*mix:720*turns;
            Apply();
        }
        void Apply(){transform.localRotation=Quaternion.AngleAxis(Angle+show,Vector3.forward);}
        void OnDisable(){Speed=0;}
    }
}
