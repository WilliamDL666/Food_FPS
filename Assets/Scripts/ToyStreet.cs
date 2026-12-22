using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace NeonSiege
{
    // V36 ｜ 软胶甜品街。装饰独立于烘焙树，不改变场景碰撞或玩法逻辑。
    public static class ToyStreet
    {
        public const string Path = "Toon/Playset/";
        public static Transform Root { get; private set; }
        public static int Carts, Shops, Links, Counters, Decks, Ribbons;
        static Material sky, tiles, vinyl, shade, bulbs,garland;
        static Mesh quad;
        public static void Shadow(Vector3 p, float yaw, Vector2 span, Transform group=null)
        {
            if(!shade)
            {
                var shader=Resources.Load<Shader>(Path+"SoftShade");
                if(!shader||!shader.isSupported)return;
                shade=new Material(shader);
            }
            if(!quad)quad=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var decal=new GameObject("软胶投影",typeof(MeshFilter),typeof(MeshRenderer));
            decal.GetComponent<MeshFilter>().sharedMesh=quad;
            var renderer=decal.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=shade; renderer.shadowCastingMode=ShadowCastingMode.Off;
            decal.transform.SetParent(group?group:Root,false);
            decal.transform.SetPositionAndRotation(p+Vector3.up*.029f,Quaternion.Euler(90,yaw,0));
            decal.transform.localScale=new Vector3(span.x,span.y,1);
        }

        static readonly Dictionary<string,GameObject> cache = new Dictionary<string,GameObject>();
        static GameObject Load(string name)
        {
            if (!cache.TryGetValue(name,out var asset) || !asset)
                cache[name] = asset = Resources.Load<GameObject>(Path+name);
            return asset;
        }
        public static Transform Add(string name,Transform parent,Vector3 pos,float yaw=0)
        {
            var prefab = Load(name);
            if (!prefab) return null;
            var t = Object.Instantiate(prefab,parent,false).transform;
            t.name = name;
            t.localPosition=pos;
            t.localRotation=Quaternion.Euler(0,yaw,0);
            if (!vinyl)
            {
                var sh=Resources.Load<Shader>(Path+"ToyPlastic");
                vinyl=sh && sh.isSupported? new Material(sh){enableInstancing=true}:BerryMarket.Glaze;
            }
            // -nographics 没有可用着色器。模型仍可加载，跳过全部材质副本。
            if(!vinyl)return t;
            var mat=vinyl;
            if(name.StartsWith("Bulb"))
            {
                if(!bulbs){bulbs=new Material(vinyl);bulbs.SetFloat("_Lamp",1f);}
                mat=bulbs;
            }
            else if(name=="Garland")
            {
                if(!garland){garland=new Material(vinyl);garland.SetFloat("_Garland",1f);}
                mat=garland;
            }
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial=mat;
                r.shadowCastingMode=parent.GetComponent<CandyLane>()?ShadowCastingMode.On:ShadowCastingMode.Off;
            }
            return t;
        }
        // 原始动画骨架不变。新壳、主题配料和侧面笑脸分别导出，便于单独更换。
        public static bool DressToy(Transform rig,string id,bool personal=false)
        {
            if (!ToonAssets.Available || !Load("Shell_"+id) || !Load("Top_"+id) || !Load("Charm_"+id)) return false;
            Transform Node(string n)
            {
                foreach (var t in rig.GetComponentsInChildren<Transform>(true)) if (t.name==n) return t;
                return null;
            }
            var root=Node("AnimRoot")??rig;
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
            Add("Shell_"+id,root,Vector3.zero);
            Add("Charm_"+id,root,Vector3.zero);
            if(personal && TreatAct.Available(id))
            {
                var display=root.gameObject.AddComponent<TreatDisplay>();
                display.Act=new TreatAct(root,id);
            }
            else
            {
                if(id=="LMG2")ParadeDrum.Add(root);
                var treat=id=="DMR3"?Add("Pet_DMR3",root,new Vector3(0,.176f,.014f)):Add("Top_"+id,root,Vector3.zero);
                string part = id switch { "P9"=>"Slide","SMG7"=>"TeaLevel","AR9"=>"Hop","LMG2"=>"Spin","FS12"=>"Lid","BR5"=>"Mag",_=>null };
                var anchor=part==null?null:Node(part);
                if(anchor) treat.SetParent(anchor,true);
            }
            if(id=="DMR3")
            {
                for (int j=0;j<5;j++)
                {
                    var slot=Node("Haw"+j);
                    if(!slot) continue;
                    var fruit=Add("Haw",root,new Vector3(0,.108f,TreatAct.Fruit(j)));
                    fruit.SetParent(slot,true);
                }
            }
            return true;
        }

        static Transform Place(string key,Vector3 p,float yaw=0,float size=1)
        {
            var t=Add(key,Root,p,yaw);
            if(t) t.localScale=Vector3.one*size;
            return t;
        }
        static Material jamFacade,teaFacade;
        static void FaceBuildings(Arena arena)
        {
            var sh=Resources.Load<Shader>(Path+"IcingFacade");
            if(!sh||!sh.isSupported)return;
            if(!jamFacade)
            {
                jamFacade=new Material(sh);
                jamFacade.SetColor("_Jam",new Color(.98f,.36f,.54f));
                teaFacade=new Material(sh);
                teaFacade.SetColor("_Jam",new Color(.385f,.839f,.756f));
            }
            foreach(Transform block in new[]{arena.transform,Arena.V32Root})
            {
                if(!block)continue;
                foreach(Transform t in block)
                {
                    string name=t.name;
                    if(name.StartsWith("霓虹招牌 ") && t.TryGetComponent<TextMesh>(out var letters))
                    {
                        string text=letters.text.Replace("\n","");
                        string next=text switch {
                            "机械维修"=>"奶茶工坊","义体改造"=>"糖果铺","药房24H"=>"甜筒24H",
                            "网吧"=>"甜点","军事管制区 · 旧港夜市"=>"甜品街   ·   莓果夜市",_=>null};
                        if(next!=null) letters.text=letters.text.Contains("\n")?string.Join("\n",next.ToCharArray()):next;
                        continue;
                    }
                    bool jam=name=="北街区公寓"||name=="甜品工坊 外墙"||name=="甜品工坊 上层楼体";
                    bool tea=name=="南街区工厂"||name=="火锅楼 外墙"||name=="火锅楼 上层楼体";
                    if((jam||tea)&&t.TryGetComponent<MeshRenderer>(out var renderer))
                        renderer.sharedMaterial=jam?jamFacade:teaFacade;
                }
            }
        }
        static void RoundFacade(string name,float x,float side,float yaw,float scale)
        {
            // 圆楼只沿墙面法线压缩，正立面的窗口和招牌保留原有宽高。
            var mount=new GameObject("糖霜楼面").transform;
            mount.SetParent(Root,false);
            mount.localPosition=new Vector3(x,3.41f,side*10.944f);
            mount.localScale=new Vector3(1,1,.432f);
            var shop=Add(name,mount,Vector3.zero,yaw);
            if(!shop)return;
            shop.localScale=Vector3.one*scale;
            Shops++;
        }
        public static void Build(Arena arena)
        {
            if(!ToonAssets.Available || !Load("Shortcake")) return;
            if(Root) Object.Destroy(Root.gameObject);
            Root=new GameObject("V36 玩具甜品街").transform;
            Carts=Shops=Links=Counters=Decks=Ribbons=0;
            FaceBuildings(arena);
            // 更换外观，保留原碰撞体、交互和光照序号。
            var tower=arena.transform.Find("狙击台 主街水塔（攻）");
            if(tower && Place("SugarDeck",tower.position))
            {
                Decks++;
                foreach(var r in tower.GetComponentsInChildren<MeshRenderer>())
                    if(r.name.StartsWith("狙击台")) r.enabled=false;
                foreach(Transform ob in arena.transform)
                    if(ob.name=="狙击台斜撑" && Vector3.Distance(ob.position,tower.position+Vector3.up*3)<2 &&
                        ob.TryGetComponent<MeshRenderer>(out var brace))brace.enabled=false;
            }
            void Counter(string shop,string meshName,Vector3 pos)
            {
                string prefix="外摆棚 · "+shop;
                if(!arena.transform.Find(prefix)||!Place(meshName,pos))return;
                foreach(Transform ob in arena.transform)
                {
                    if(ob.name.StartsWith(prefix)&&ob.TryGetComponent<MeshRenderer>(out var r))r.enabled=false;
                }
                Shadow(pos,0,new Vector2(6.3f,7.2f)); Counters++;
            }
            Counter("冰饮","MintFreezer",new Vector3(-36,0,7.5f));
            Counter("甜甜圈","SugarDonut",new Vector3(-10,0,-7.5f));
            Counter("烤肠","HoneyCase",new Vector3(-10,0,7.5f));
            foreach(float x in new[]{-54.7f,-42.2f,-26.7f})
                Place("CakeMark",new Vector3(x,2.42f,9.681f),180,1.19f);
            foreach(float x in new[]{-54.7f,-43.6f,-29.6f})
                Place("MilkMark",new Vector3(x,2.42f,-9.681f),0,1.19f);
            var backdrop=Resources.Load<Shader>(Path+"BerrySky");
            if(backdrop && backdrop.isSupported)
            {
                if(!sky) sky=new Material(backdrop);
                RenderSettings.skybox=sky;
                RenderSettings.fogColor=new Color(1,.687f,.806f);
                RenderSettings.fogDensity=.009f;
                foreach(var cam in Camera.allCameras)
                    if(cam.CompareTag("MainCamera"))cam.clearFlags=CameraClearFlags.Skybox;
            }
            var road=Resources.Load<Shader>(Path+"PuzzleMat");
            if(road && road.isSupported && !tiles) tiles=new Material(road);
            if(tiles && V31.Root)
                foreach(var r in V31.Root.GetComponentsInChildren<MeshRenderer>())
                    if(r.name=="主街车道"||r.name=="长街车道") r.sharedMaterial=tiles;

            foreach(Transform t in arena.transform)
            {
                if(t.name.StartsWith("夜市摊位 "))
                {
                    string key=t.name.Contains("奶茶")?"TeaWagon":t.name.Contains("甜品")?"CakeStand":"BunCart";
                    var cart=Place(key,t.position,t.eulerAngles.y);
                    if(!cart)continue;
                    if(key=="TeaWagon")cart.localPosition+=Vector3.up*.085f;
                    foreach(var r in t.GetComponentsInChildren<MeshRenderer>()) r.enabled=false;
                    Shadow(t.position,t.eulerAngles.y,new Vector2(5.9f,3.97f));
                    Carts++;
                }
                else if(t.name=="远景楼宇")
                    foreach(var r in t.GetComponentsInChildren<Renderer>()) r.enabled=false;
                else if(t.name.StartsWith("高摊位岛") && t.GetComponent<MeshRenderer>() is MeshRenderer m) m.enabled=false;
                else if(tiles && t.name=="地面 · 沥青路" && t.TryGetComponent<MeshRenderer>(out var ground))ground.sharedMaterial=tiles;
            }
            Place("LayerCake",new Vector3(-19,0,0));
            Shadow(new Vector3(-19,0,0),90,new Vector2(16,14));
            // 建筑下沿只在实墙区域放置橱窗，门洞保留原来的通行宽度。
            foreach(float x in new float[]{-48.95f,-36,-31.97f,-10,-6.85f,4.12f,9.7f})
                Place("BakeWindow",new Vector3(x,.05f,9.775f),180);
            foreach(float x in new float[]{-49,-38.1f,-20,-15,-10,4.2f,10.1f})
                Place("BakeWindow",new Vector3(x,.05f,-9.775f));
            foreach(float x in new float[]{-52,-40.5f})
                Place("Arch",new Vector3(x,.05f,9.72f),180);
            foreach(float x in new float[]{-52,-46})
                Place("Arch",new Vector3(x,.05f,-9.72f));
            if(V31.Root)
                foreach(var r in V31.Root.GetComponentsInChildren<Renderer>())
                    if((r.name=="灯串电线"||r.name=="灯泡")&&Mathf.Abs(r.bounds.center.z)<10&&r.bounds.center.x<13)r.enabled=false;
            foreach(var segment in Arena.Bridges)
            {
                if(!segment || segment.bridgeName!="威化饼桥")continue;
                var host=segment.transform.Find("外观");
                if(!host)continue;
                var old=host.GetComponentsInChildren<MeshRenderer>();
                bool edge=Mathf.Abs(segment.transform.position.z)>3;
                var skin=Add(edge?"LaceLink":"WaferLink",host,Vector3.zero);
                if(edge&&skin) Ribbons++;
                if(!skin) continue;
                foreach(var r in old)r.enabled=false;
                Links++;
            }
            // 大门和二层窗口上方才开始做立体楼冠。实心墙的店面落到一层。
            void Shop(string name,float x,float z,float y,float scale)
            {
                float sign=z>0?1:-1;
                if(Place(name,new Vector3(x,y,z-sign*.21f),z>0?180:0,scale))Shops++;
            }
            // 沿桥两端的店铺均有可进入的二层。圆楼置于原天花板上方。
            if(Place("JamBakery",new Vector3(-42.1f,7.03f,14.78f),217,1.61f))Shops++;
            Shop("DonutLoft",-29,10,7.03f,.95f);
            if(Place("BobaPalace",new Vector3(-42.15f,7.03f,-14.75f),-24,1.54f))Shops++;
            RoundFacade("JamBakery",-11.5f,1,217,1.338f);
            RoundFacade("BobaPalace",-22.5f,-1,-24,1.39f);
            Shop("DonutLoft",7,10,2.98f,1.19f);
            Shop("Shortcake",7,-10,3.21f,1.19f);
            for(int i=0;i<11;i++)
            {
                string name=i%3==0?"DonutLoft":i%3==1?"Shortcake":"BobaHouse";
                foreach(int s in new[]{1,-1})
                    Shop(name,-60+12*i,(Harbour.I?65:50)*s,Harbour.I?6.02f:4.51f,1.18f);
            }
            foreach(int s in new[]{-1,1})
            {
                for(int j=0;j<6;j++)Place("Curb",new Vector3(-49+j*10,.002f,7.28f*s));
                for(int j=0;j<13;j++)
                {
                    float x=-93+j*15;
                    float k=1.47f+.54f*Mathf.Sin(5.76f*j+s);
                    Place("Bonbon"+(j%3),new Vector3(x,0,73*s),0,k);
                    if(j%2==0) Place("Puff",new Vector3(x,22+4*Mathf.Sin(j+s),46*s),0,4);
                }
                for(int j=0;j<8;j++)
                    Place("Bonbon"+(j%3),new Vector3(94*s,0,j*16-56),0,1.44f+.51f*Mathf.Cos(4.31f*j));
            }
            for(int j=0;j<7;j++)
                Place("Garland",new Vector3(-51+9.7f*j,8.58f+(j%2)*.81f,0),90);
            for(int j=0;j<6;j++)Place("Puff",new Vector3(36+j*12,15+j%3*3,j*13-33),90,3.43f);
            // 两端屋顶上的马卡龙标志。
            Place("CloudMacaron",new Vector3(-29,14,15),0,2.61f);
            Place("BerrySlice",new Vector3(-49,13,-17),-22,3.32f);
            Debug.Log($"NEON_SUGAR decks={Decks} ribbons={Ribbons} counters={Counters}");
            Debug.Log($"NEON_TOYS shops={Shops} carts={Carts} links={Links}");
        }
    }
}
