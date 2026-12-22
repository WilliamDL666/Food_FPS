using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSiege
{
    internal static class TwinSigns
    {
        static Material signPaint;
        internal static TextMesh Caption(Transform parent,string label,Vector3 local,float yaw,float size,Color tint,bool flat=false)
        {
            var obj=new GameObject("门牌 · "+label);
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition=local;
            obj.transform.localRotation=Quaternion.Euler(flat?90:0,yaw,0);
            var text=obj.AddComponent<TextMesh>();
            text.font=Candy.DisplayFont;
            text.text=label;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;
            text.fontSize=96;text.characterSize=size;text.color=tint;
            var r=obj.GetComponent<MeshRenderer>();
            if(text.font)
            {
                if(!signPaint) signPaint=new Material(Resources.Load<Material>("Materials/WorldText"));
                signPaint.mainTexture=text.font.material.mainTexture;
                r.sharedMaterial=signPaint;
            }
            r.shadowCastingMode=ShadowCastingMode.Off;
            return text;
        }
        internal static void Build(TwinWard w)
        {
            var thread=Arena.Glow(Candy.Plum,.34f);
            void Cord(Transform t,Vector3 a,Vector3 b,float radius)
            {
                var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                g.name="棉线";Arena.Kill(g.GetComponent<Collider>());
                g.transform.SetParent(t,false);
                g.transform.localPosition=(a+b)*.5f;
                g.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
                g.transform.localScale=new Vector3(radius,(a-b).magnitude*.5f,radius);
                var mr=g.GetComponent<MeshRenderer>();mr.sharedMaterial=thread;mr.shadowCastingMode=ShadowCastingMode.Off;
            }
            float Edge(Vector3 pos,Vector3 ray)
            {
                float d=30;
                foreach(var ring in w.plan.rings)
                for(int n=0;n<ring.ids.Length;n++)
                {
                    Vector3 a=TwinWard.Point(w.plan.vertices[ring.ids[n]])-pos;
                    Vector3 b=TwinWard.Point(w.plan.vertices[ring.ids[(n+1)%ring.ids.Length]])-pos;
                    float dot=Vector3.Cross(ray,b-a).y;
                    if(Mathf.Abs(dot)<.00001f)continue;
                    float t=Vector3.Cross(a,b-a).y/dot;
                    float u=Vector3.Cross(a,ray).y/dot;
                    if(t>0 && u>=0 && u<=1)d=Mathf.Min(d,t);
                }
                return d+.08f;
            }
            void Sign(string label,float x,float z,float yaw,Color ink,float y=4.1f,float scale=1f)
            {
                var pos=new Vector3(x,y,z);
                var t=w.Model("Board",w.transform,pos,yaw);
                t.localScale=Vector3.one*scale;
                var a=Vector3.left*Edge(pos,-t.right)/scale+Vector3.up*1.52f;
                var b=Vector3.right*Edge(pos,t.right)/scale+Vector3.up*1.52f;
                Cord(t,a,b,.053f);
                for(int s=-1;s<=1;s+=2)
                {
                    Cord(t,new Vector3(s*1.41f,.48f,0),new Vector3(s*1.41f,1.54f,0),.056f);
                    Caption(t,label,new Vector3(0,.049f,.215f*s),s==-1?0:180,.054f,ink);
                }
            }
            Sign("A  汽水港",-64,14,0,Candy.Mint);
            Sign("B  巧克力厂",-64,-14,0,Candy.Lemon);
            Sign("钟塔中庭",-49,0,90,Candy.Cream);
            Sign("A  北栈桥",-9,38,90,Candy.Mint);
            Sign("B  分拣线",-10,-30,90,Candy.Lemon);
            Sign("A  检票口",15,16,0,Candy.Mint);
            Sign("B  装箱口",15,-16,0,Candy.Lemon);
            Sign("A  汽水港",56.9f,25,0,Candy.Mint);
            Sign("B  巧克力厂",56.9f,-25,0,Candy.Lemon);
            Sign("钟塔中庭",31,-7,90,Candy.Cream);
            Sign("A  汽水港",37,46.8f,0,Candy.Mint,4.3f,1.24f);
            Sign("B  巧克力厂",37,-45.4f,0,Candy.Lemon,4.3f,1.24f);
            Sign("北弯",-24,23,0,Candy.Cream,3.95f,.82f);
            Sign("南弯",-24,-23,0,Candy.Cream,3.95f,.82f);
            for(int i=0;i<2;i++)
            {
                string mark=i==0?"A":"B";var center=Arena.SiteCenter(i);
                Caption(w.transform,mark,center+Vector3.up*.033f,90,.274f,Candy.Cream,true);
            }
        }
    }
}
