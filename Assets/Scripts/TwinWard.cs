using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System;

namespace NeonSiege
{
    // V42。平面数据、可走面、墙和导航使用同一套世界坐标。模型不参与二次烘焙。
    public sealed class TwinWard : MonoBehaviour
    {
        const string Dir = "Toon/Playset/Twin42";
        [Serializable] public class Ring { public int[] ids; }
        [Serializable] public class PathData { public Vector2[] p; }
        [Serializable] public sealed class Display
        {
            public string id,area;
            public float x,z,yaw,scale,width,depth,height;
            public Vector3 Position=>new Vector3(x,0,z);
            public Vector3 Size=>new Vector3(width,height,depth);
        }
        [Serializable] public class Layout
        {
            public Vector2[] vertices, pickup;
            public int[] triangles;
            public Ring[] rings;
            public PathData[] paths;
            public Display[] stalls;
            public int[] openings;
        }
        public static TwinWard I { get; private set; }
        public static bool Active => I && I.isActiveAndEnabled;
        internal static bool LegacyFixture;
        internal readonly List<TwinSupply> supplies = new List<TwinSupply>(10);
        internal readonly List<GameObject> legacy = new List<GameObject>();
        internal Layout plan;
        internal Vector3[][] routes;
        internal bool ready;
        public static Vector3 Point(Vector2 p) => new Vector3(p.x,0,p.y);
        public static Vector2 Flat(Vector3 p) => new Vector2(p.x,p.z);
        readonly List<MeshRenderer> blocks=new List<MeshRenderer>();
        internal TwinView visibility;
        GameObject gates;
        NavMeshData nav;
        NavMeshDataInstance instance;
        Mesh floor, walls;
        Texture2D field;
        Material floorMat,glaze,lamps,backdrop;
        TwinLighting lightRig;
        Arena source;
        internal bool NewNav => instance.valid;
        static readonly float[] storeys={7.2f,3.5f,8.6f,8.4f,3.05f,8,7.5f,6.9f,4.4f,7.7f,8.35f};
        static Arena.Zone Zone(string label,string note,float x0,float z0,float x1,float z1,Color c)
        {
            return new Arena.Zone {name=label, foodName=label, hint=note, color=c, mapPriority=2, area=Rect.MinMaxRect(x0,z0,x1,z1)};
        }
        public static readonly Arena.Zone[] Zones={
            Zone("A · 汽水港","汽水栈桥与检票口相接",21,24,53,53,Candy.Mint),
            Zone("B · 巧克力工厂","装箱间与分拣口相接",26,-50,53,-24,Candy.Lemon),
            Zone("莓果西站","蓝莓柜与奶雾柜",-82,-13,-52,13,Candy.Berry),
            Zone("薄荷东站","两侧通往东廊",54,-13,82,13,Candy.Mint),
            Zone("北街 · 回廊","切片藏在侧巷",-80,14,-33,45,Candy.Berry),
            Zone("南街 · 回廊","切片藏在侧巷",-80,-45,-33,-14,Candy.Berry),
            Zone("北弯","经钟塔可转南街",-33,17,-16,44,Candy.Sky),
            Zone("南弯","经钟塔可转北街",-33,-46,-16,-14,Candy.Lemon),
            Zone("珍珠亭","开场 20 秒后开放",-5,13,8,24,Candy.Mint),
            Zone("奶盖亭","开场 20 秒后开放",-8,-24,5,-13,Candy.Lemon),
            Zone("钟塔中庭","绕钟塔通往另一侧",-21,-14,20,14,Candy.Sky),
            Zone("北栈桥","沿汽水亭通向 A",-16,29,21,55,Candy.Mint),
            Zone("分拣线","绕过糖砖通向 B",-16,-51,26,-24,Candy.Lemon),
            Zone("东侧回廊","可往返两区",43,-46,80,45,Candy.Sky),
            Zone("检票口","中庭通向 A",-16,14,43,29,Candy.Mint),
            Zone("装箱口","中庭通向 B",-16,-24,43,-14,Candy.Lemon),
            Zone("西侧连廊","通往钟塔",-80,-14,-21,14,Candy.Berry),
            Zone("东侧连廊","通往钟塔",20,-14,43,14,Candy.Mint)
        };

        internal static void Prepare(Arena arena,GameObject[] before,bool legacyTests)
        {
            LegacyFixture=legacyTests;
            if(!ToonAssets.Available)return;
            var old = new HashSet<GameObject>(before);
            var now = SceneManager.GetActiveScene().GetRootGameObjects();
            var root=new GameObject("莓果夜市 · 双环街区");
            root.SetActive(false);
            I=root.AddComponent<TwinWard>();
            I.source=arena;
            foreach(var o in now)
            {
                if(old.Contains(o) || !o.activeSelf || (RenderSettings.sun && o==RenderSettings.sun.gameObject))continue;
                // 全局录音、BGM 和相机不归属于任一街区。
                if(o.GetComponent<Camera>() || o.GetComponent<AudioListener>() || o.GetComponent<Match>())continue;
                if(o.GetComponent<AudioSource>() && !o.GetComponent<Renderer>() && !o.GetComponent<Collider>())continue;
                I.legacy.Add(o);
            }
            Select(Match.Mode);
        }

        internal static void Select(GameMode mode)
        {
            if(!I)return;
            bool want=mode==GameMode.Bomb && !LegacyFixture;
            if(want==Active)return;
            SteamCloud.ResetSuppression();
            V30.ClearCams();
            foreach(var p in IngredientPickup.Live.ToArray())if(p)Retire(p.gameObject);
            foreach(var p in WeaponDrop.Live.ToArray())if(p)Retire(p.gameObject);
            foreach(var p in DeliveryCrate.Live.ToArray())if(p)Retire(p.gameObject);
            if(want)
            {
                if(!I.ready)I.Build();
                foreach(var o in I.legacy)if(o)o.SetActive(false);
                I.source.LegacyNav(false);
                I.gameObject.SetActive(true);
                I.lightRig.Enable();
                I.instance=NavMesh.AddNavMeshData(I.nav);
                I.source.navReady=I.instance.valid;
            }
            else
            {
                if(I.instance.valid)I.instance.Remove();
                I.lightRig.Restore();
                I.gameObject.SetActive(false);
                foreach(var o in I.legacy)if(o)o.SetActive(true);
                I.source.LegacyNav(true);
            }
            Physics.SyncTransforms();
        }
        static void Retire(GameObject o) { o.SetActive(false); Destroy(o); }
        void OnDestroy()
        {
            if(instance.valid)instance.Remove();
            if(floor)Destroy(floor);
            if(walls)Destroy(walls);
            if(field)Destroy(field);
            if(floorMat)Destroy(floorMat);
            if(nav)Destroy(nav);
            if(glaze)Destroy(glaze);
            if(lamps)Destroy(lamps);
            if(backdrop)Destroy(backdrop);
            lightRig?.Dispose();
            if(I==this)I=null;
        }
        internal Transform Node(string label,Vector3 point)
        {
            var t=new GameObject(label).transform;
            t.SetParent(transform,false);t.localPosition=point;
            return t;
        }
        internal Transform Model(string name,Transform parent,Vector3 at,float yaw=0)
        {
            return Piece("Twin42"+name,parent,at,yaw);
        }
        internal Transform Piece(string key,Transform parent,Vector3 at,float yaw=0,bool still=false)
        {
            var t=ToyStreet.Add(key,parent,at,yaw);
            if(!t)throw new InvalidOperationException("双环街区模型缺失 "+key);
            bool distant=key=="Twin42Horizon";
            bool fixedPart=!ready && (still || key.StartsWith("Twin42Wall") || key=="Twin42Kerbs" ||
                (parent.GetComponent<TwinStreet>() && !key.Contains("Cruise") && key!="H40Ferry" &&
                 key!="Twin42Terraces" && key!="Twin42Railings"));
            foreach(var r in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(fixedPart)blocks.Add(r);
                r.sharedMaterial=distant?backdrop:key=="Twin42Strings" || key=="Twin42Railings" || key=="Garland"?lamps:glaze;
                r.receiveShadows=true;
                r.shadowCastingMode=distant || key=="Twin42Strings"?ShadowCastingMode.Off:ShadowCastingMode.TwoSided;
            }
            return t;
        }
        void Build()
        {
            lightRig=new TwinLighting(gameObject);
            glaze=new Material(Resources.Load<Shader>(Dir+"Glaze"));
            lamps=new Material(glaze);lamps.SetFloat("_Pendant",1);
            backdrop=new Material(glaze);backdrop.SetFloat("_Horizon",1);
            plan=JsonUtility.FromJson<Layout>(Resources.Load<TextAsset>(Dir+"Plan").text);
            routes=Array.ConvertAll(plan.paths,p=>Array.ConvertAll(p.p,Point));
            var points = Array.ConvertAll(plan.vertices,Point);
            floor=new Mesh{name="双环街区 · 路面",vertices=points,triangles=plan.triangles};
            floor.RecalculateNormals();floor.RecalculateBounds();
            var street=Node("拼图软垫",Vector3.zero).gameObject;
            street.AddComponent<MeshCollider>().sharedMesh=floor;
            street.AddComponent<MeshFilter>().sharedMesh=floor;
            var mr=street.AddComponent<MeshRenderer>();
            field=new Texture2D(1344,960,TextureFormat.RGB24,false,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            field.LoadRawTextureData(Resources.Load<TextAsset>(Dir+"Edges").bytes);
            field.Apply(false,true);
            floorMat=new Material(Resources.Load<Shader>(Dir+"Floor"));
            floorMat.SetTexture("_Field",field);
            mr.sharedMaterial=floorMat;mr.shadowCastingMode=ShadowCastingMode.Off;
            var verts=new List<Vector3>();var tris=new List<int>();
            for(int j=0;j<plan.rings.Length;j++)
            {
                var ids=plan.rings[j].ids;
                for(int i=0;i<ids.Length;i++)
                {
                    var a=points[ids[i]];var b=points[ids[(i+1)%ids.Length]];
                    float y=storeys[j];
                    if(j==0 && plan.openings[i]!=0)y=2.42f;
                    int k=verts.Count;
                    verts.Add(a-Vector3.up*.3f); verts.Add(b-Vector3.up*.3f);
                    verts.Add(b+Vector3.up*y); verts.Add(a+Vector3.up*y);
                    tris.Add(k);tris.Add(k+1);tris.Add(k+2);
                    tris.Add(k);tris.Add(k+2);tris.Add(k+3);
                }
                Model("Wall"+j.ToString("00"),transform,Vector3.zero);
            }
            walls=new Mesh{name="双环街区 · 连续边界"};
            walls.SetVertices(verts);walls.SetTriangles(tris,0);walls.RecalculateBounds();
            Node("沿街外墙",Vector3.zero).gameObject.AddComponent<MeshCollider>().sharedMesh=walls;
            Model("Sights",transform,Vector3.zero);
            Model("Horizon",transform,Vector3.zero);
            Model("Strings",transform,Vector3.zero);
            var geometry=new List<NavMeshBuildSource> {
                new NavMeshBuildSource {shape=NavMeshBuildSourceShape.Mesh,sourceObject=floor,transform=Matrix4x4.identity,area=0}
            };
            TwinStreet.Create(this,geometry);
            TwinSupply.Build(this,geometry);
            var settings=NavMesh.GetSettingsByID(0);
            settings.agentRadius=.50f;settings.agentHeight=1.8f;settings.agentClimb=.35f;
            settings.overrideVoxelSize=true;settings.voxelSize=.13f;
            nav=NavMeshBuilder.BuildNavMeshData(settings,geometry,new Bounds(Vector3.zero,new Vector3(168,18,120)),Vector3.zero,Quaternion.identity);
            if(!nav)throw new InvalidOperationException("双环街区导航失败");
            gates=Node("准备倒计时",Vector3.zero).gameObject;
            void Gate(float x,float z,float w,float d)
            {
                var go=source.TwinBarrier(new Vector3(x,2,z),new Vector3(w,4,d));
                go.transform.SetParent(gates.transform,true);
            }
            Gate(-53,0,.24f,13);Gate(-64,12,14,.24f);Gate(-64,-12,14,.24f);
            Gate(55.8f,0,.24f,27);
            TwinSigns.Build(this);
            visibility=gameObject.AddComponent<TwinView>();
            visibility.Bind(plan,storeys,blocks);
            blocks.Clear();
            ready=true;
            Debug.Log($"NEON_TWIN ready rings={plan.rings.Length} paths={routes.Length} items={supplies.Count} legacy={legacy.Count}");
        }
        internal void Barriers(bool on) => gates.SetActive(on);
        internal void ResetRound()
        {
            foreach(var s in supplies)s.ResetRound();
            StreetToy.ResetAll();
            TwinSupply.ResetStock();
            SteamCloud.ResetSuppression();
            V30.ClearCams();
        }
        internal bool AllowBuild(Vector3 p)
        {
            if(Arena.SiteAt(p)>=0||Mathf.Abs(p.x)>69||Mathf.Abs(p.z)>52)return false;
            foreach(var s in plan.pickup)if((s-Flat(p)).sqrMagnitude<12.25f)return false;
            return NavMesh.SamplePosition(p,out _,.8f,NavMesh.AllAreas);
        }
    }

    public partial class Arena
    {
        NavMeshData originalNavigation;
        internal bool OldNav => navInstance.valid;
        internal void LegacyNav(bool on)
        {
            if(!on && navInstance.valid)navInstance.Remove();
            if(on && !navInstance.valid && originalNavigation)navInstance=NavMesh.AddNavMeshData(originalNavigation);
            navReady=navInstance.valid;
        }
        internal GameObject TwinBarrier(Vector3 at,Vector3 size) => Barrier(at,size);
    }
}
