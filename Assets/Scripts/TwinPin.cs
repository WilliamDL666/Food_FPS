using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSiege
{
    // 场景标记走深度测试，不隔墙透出。可领取的物件有微光，取完只留实体底托。
    internal sealed class TwinPin:MonoBehaviour
    {
        internal static Camera inspection;
        TwinSupply stock;
        Transform pin,orbit;
        Material paint,ring;
        Texture available,locked,boxed;
        Color accent;
        public void Init(TwinSupply supply)
        {
            stock=supply;
            Transform Quad(string label,float width,Material mat)
            {
                var q=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
                q.transform.SetParent(transform,false);
                q.GetComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                q.transform.localScale=Vector3.one*width;
                var r=q.GetComponent<MeshRenderer>();r.sharedMaterial=mat;
                r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                return q.transform;
            }
            var shader=Resources.Load<Shader>(ToyStreet.Path+"Twin42Token");
            paint=new Material(shader);
            ring=new Material(shader);
            string key=supply.Cabinet?"locker":supply.Cake?"cake":supply.kind==MarketKit.Tea?"tea":"shield";
            available=Resources.Load<Texture2D>(ToyStreet.Path+"Twin42Pin_"+key);
            if(supply.Cake)boxed=Resources.Load<Texture2D>(ToyStreet.Path+"Twin42Pin_box");
            locked=Resources.Load<Texture2D>(ToyStreet.Path+"Twin42Pin_lock");
            paint.mainTexture=available;
            pin=Quad("领取标记",.68f,paint);
            accent=stock.Cake?Candy.Berry:stock.kind==MarketKit.Toast?Candy.Lemon:Candy.Mint;
            ring.SetFloat("_Halo",1);
            orbit=Quad("可取光圈",stock.Cabinet?3.83f:stock.Cake?2.31f:2.72f,ring);
            orbit.localPosition=new Vector3(0,.039f,0);
            if(stock.Cabinet)orbit.position=TwinWard.Point(TwinWard.I.plan.pickup[stock.point])+Vector3.up*.039f;
            orbit.localEulerAngles=new Vector3(90,0,0);
        }
        void LateUpdate()
        {
            var m=Match.I;
            if(!m || !stock)return;
            var p=m.player;
            bool any=stock.Cabinet?!stock.empty || !TwinWard.I.supplies[stock.point*2+1].empty:!stock.empty;
            bool show=any && p && p.alive && !(m.stroll && m.stroll.Photo) && (!stock.Cabinet || stock.Team==p.team);
            var cam=inspection && inspection.enabled ? inspection : Camera.main;
            if(!cam)show=false;
            bool waiting=(stock.Bonus && (TwinSupply.Seconds>0 || (p && TwinSupply.Claim(p.team)!=0))) ||
                (stock.Cake && p && (TwinSupply.TookSlice(p) || (p.pocket!=0 && p.hp>=Config.MaxHp)));
            if(show && !waiting)
            {
                if(!orbit.gameObject.activeSelf)orbit.gameObject.SetActive(true);
                var color=accent;
                color.a=GameSettings.LowMotion?.72f:.8f+.14f*Mathf.Sin(Time.time*3.08f);
                ring.SetColor("_Tint",color);
            }
            else if(orbit.gameObject.activeSelf)orbit.gameObject.SetActive(false);
            var center=TwinWard.Point(TwinWard.I.plan.pickup[stock.point]);
            float d=cam?Vector3.Distance(center,cam.transform.position):100;
            bool visible=show && d>2.32f && d<22;
            if(pin.gameObject.activeSelf!=visible)pin.gameObject.SetActive(visible);
            if(!visible)return;
            float y=stock.Cabinet?2.73f:stock.Cake?2.15f:waiting?2.36f:stock.kind==MarketKit.Tea?3.02f:2.67f;
            pin.position=center+Vector3.up*(y+(GameSettings.LowMotion?0:.042f*Mathf.Sin(Time.time*2.45f)));
            pin.rotation=cam.transform.rotation;
            paint.mainTexture=waiting?locked:stock.Cake && p && p.hp>=Config.MaxHp && boxed?boxed:available;
            pin.localScale=Vector3.one*Mathf.Clamp(.065f*d,.513f,.934f);
        }
        void OnDestroy(){ if(paint)Destroy(paint);if(ring)Destroy(ring); }
    }
}
