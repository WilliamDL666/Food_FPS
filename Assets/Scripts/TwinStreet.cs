using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine.AI;

namespace NeonSiege
{
    // 食品陈列用固定实体。移动的船与糖块只在已标明的护栏和传送带区域内播放。
    internal sealed class TwinStreet : MonoBehaviour
    {
        sealed class Line
        {
            internal readonly Transform[] pieces=new Transform[5];
            internal Transform belt;
            internal float sign;
            internal void SetTime(float time)
            {
                for(int i=0;i<pieces.Length;i++)
                {
                    float u=Mathf.Repeat(time*.133f+i*.2f,1);
                    float drop=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Abs(.5f-u)-.423f)*14));
                    var t=pieces[i];
                    t.localPosition=new Vector3(sign*(u-.5f)*10, .692f-drop*.4f,0);
                    t.localScale=new Vector3(.88f,.87f,.88f)*(1-.97f*drop);
                }
            }
        }
        readonly List<Line> lines=new List<Line>(7);
        readonly Transform[] boats=new Transform[3];
        Material water;
        internal static void Create(TwinWard w,List<NavMeshBuildSource> sources)
        {
            var street=w.Node("摊位与码头",Vector3.zero).gameObject.AddComponent<TwinStreet>();
            street.Assemble(w,sources);
        }
        void Assemble(TwinWard w,List<NavMeshBuildSource> sources)
        {
            w.Model("Terraces",transform,Vector3.zero);
            w.Model("Railings",transform,Vector3.zero);
            w.Model("Kerbs",transform,Vector3.zero);
            // 所有街面物件均向导航和物理使用同一份尺寸，不依赖导入器生成的包围盒。
            // 三处门廊的糖棒脚与 Blender 的 Railings 同尺寸，移动与寻路共用位置。
            void Arch(float x,float z,float span)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    var foot=new Vector3(x,0,z+side*(span*.5f-.28f));
                    var post=w.Node("糖棒桥柱",foot);
                    var pole=post.gameObject.AddComponent<CapsuleCollider>();
                    pole.center=Vector3.up*2.46f;pole.height=4.92f;pole.radius=.31f;
                    sources.Add(new NavMeshBuildSource{
                        shape=NavMeshBuildSourceShape.ModifierBox,area=1,
                        size=new Vector3(.64f,4,.64f),
                        transform=Matrix4x4.TRS(foot,Quaternion.identity,Vector3.one)
                    });
                }
            }
            Arch(-55,0,10.87f);
            Arch(20,42,12.15f);
            Arch(23,-41.75f,8.77f);
            int n=0;
            foreach(var spec in w.plan.stalls)
            {
                // 碰撞体留在外层不动，外观挂在里面晃（V44）。
                var t=new GameObject(spec.id).transform;
                t.SetParent(transform,false);t.localPosition=spec.Position;t.localRotation=Quaternion.Euler(0,spec.yaw,0);
                StreetToy.Dress(t,n,spec.id,spec.Size,(key,parent,at)=>w.Piece(key,parent,at,0,key.StartsWith("Toy44")&&!key.Contains("Cap")||key==spec.id));
                t.name="陈列 "+(n++)+" · "+spec.area+" "+spec.id;
                t.localScale=Vector3.one*spec.scale;
                var box=t.gameObject.AddComponent<BoxCollider>();
                box.size=spec.Size/spec.scale;
                box.center=Vector3.up*box.size.y*.5f;
                sources.Add(new NavMeshBuildSource{
                    shape=NavMeshBuildSourceShape.ModifierBox,area=1,
                    size=new Vector3(spec.width,4,spec.depth),
                    transform=Matrix4x4.TRS(spec.Position,t.rotation,Vector3.one)
                });
                // 投影与摊位位置由 Twin42Edges 同步生成。
                if(spec.id=="H40Belt")Conveyor(w,t,n%2==1?-1:1);
            }
            Transform Place(string key,float x,float y,float z,float yaw=0,float size=1)
            {
                var part=w.Piece(key,transform,new Vector3(x,y,z),yaw);
                part.localScale=Vector3.one*size;
                return part;
            }
            // 运河的对岸、码头和往来的汽水游船。
            var river=new GameObject("汽水运河",typeof(MeshFilter),typeof(MeshRenderer));
            river.transform.SetParent(transform,false);
            river.transform.localPosition=new Vector3(20,-.067f,54.47f);
            river.transform.localRotation=Quaternion.Euler(90,0,0);
            river.transform.localScale=new Vector3(65,13.88f,1);
            river.GetComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            water=new Material(Resources.Load<Shader>(ToyStreet.Path+"SugarSurface"));
            water.SetFloat("_Mode",1);
            water.SetColor("_Hue",new Color(.015f,.715f,.8f));
            water.SetColor("_Other",new Color(.35f,1f,.925f));
            var surf=river.GetComponent<MeshRenderer>();surf.sharedMaterial=water;
            surf.shadowCastingMode=ShadowCastingMode.Off;
            for(int i=0;i<9;i++)
            {
                float x=-12+i*8.75f;
                string key=i==4?"H40Bottle":i==7?"H40Burger":"H40House"+(i%4);
                Place(key,x,-.31f,65.68f+(i%2)*.42f,180,1.04f);
                if(i<8)Place("H40Lights",x+4,8.1f,62.36f,180,.72f);
            }
            // 将两岸拐角封到可见水域外，低视角不会直接看到水面边缘。
            for(int sign=-1;sign<=1;sign+=2)
            {
                Place(sign>0?"H40House3":"H40House1",20+sign*36.47f,-.23f,57.14f,-sign*90,1.46f);
                Place("H40House0",20+sign*37.31f,-.18f,66.21f,180,1.24f);
            }
            boats[0]=Place("Twin42Cruise0",34,.027f,52.91f,180,1.16f);
            boats[1]=Place("Twin42Cruise1",14,.027f,54.25f,180,1.01f);
            boats[2]=Place("H40Ferry",6,.027f,58.08f,180,1.2f);
            // 工厂外的烘烤线、储罐和糕饼楼。活动部分与玩家之间有饼干护栏。
            for(int i=0;i<5;i++)
            {
                float x=5.56f+10.91f*i;
                var t=Place("H40Belt",x,.29f,-50.62f,0,.936f);
                Conveyor(w,t,i%2==1?-1:1);
                Place("H40Vat",x,.14f,-55.45f,0,1.12f);
                Place(i==3?"H40Flan":"H40House"+i%4,x,1.13f,-61.52f,0,1.31f);
            }
            // 标志性的甜品屋顶。仅布置在已有不可进入建筑的屋面或外圈。
            Place("JamBakery",-74.47f,.27f,20.61f,132,1.56f);
            Place("JamBakery",-49,6.96f,12.08f,195,1.02f);
            Place("BobaPalace",-41,7.3f,-12.87f,-15,1.09f);
            Place("Shortcake",-65,-.3f,-35.71f,46,1.49f);
            Place("H40Flan",-11.23f,5.51f,-23.32f,-36,.91f);
            Place("H40Burger",-2.4f,6.82f,27,177,.853f);
            Place("DonutLoft",39,7.59f,6.8f,-138,.879f);
            Place("BobaPalace",31.87f,8.06f,-13.59f,149,.86f);
            Place("Shortcake",70,-.1f,31.62f,-105,1.67f);
            Place("BobaPalace",72,-.1f,-32,-79,1.82f);
            Place("Shortcake",82,-.52f,-1,-90,2.26f);
            Place("DonutLoft",-83,-.28f,5,94,1.94f);
            Place("TwistBridge",-38,.1f,7,90,.864f);
            Place("TwistBridge",-45,.2f,24.9f,90,1.04f);
            Place("TwistBridge",-41,-.17f,-24.51f,90,.974f);
            Place("TwistBridge",56.54f,-.1f,-7.69f,0,1.17f);
            gameObject.AddComponent<ToyDirector>();
            // 链接楼面的串灯。比地面高，完全独立于可拾取道具。
            Debug.Log($"NEON_TWIN_SCENE fixed={n} boats={boats.Length} belts={lines.Count}");
            Animate(0);
        }
        void Conveyor(TwinWard w,Transform t,float direction)
        {
            var line=new Line{belt=t,sign=direction};
            for(int j=0;j<line.pieces.Length;j++)line.pieces[j]=w.Piece("H40Bar",t,Vector3.zero);
            lines.Add(line);
        }
        internal void Animate(float seconds)
        {
            foreach(var line in lines)line.SetTime(seconds);
            for(int i=0;i<boats.Length;i++)
            {
                float k=seconds*(.215f+i*.03f)+i*.7f;
                var v=boats[i].position;
                v.x=(i==0?35.7f:i==1?15.57f:12.26f)+Mathf.Sin(k)*(i==0?6.16f:i==1?5.35f:15.2f);
                v.y=.011f+Mathf.Sin(k*7.1f+i)*.053f;
                boats[i].position=v;
                boats[i].localRotation=Quaternion.Euler(0,180,1.69f*Mathf.Sin(k*5.6f+i));
            }
        }
        void Update()
        {
            if(Time.deltaTime<=0 || SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null || GameSettings.LowMotion)return;
            Animate(Time.time);
        }
        void OnDestroy(){if(water)Destroy(water);}
    }
}
