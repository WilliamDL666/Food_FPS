using UnityEngine;

namespace NeonSiege
{
    public static class MarketTests
    {
        public static void Run(System.Action<string,string,bool,string> check)
        {
            int count = 0, toys=0;
            foreach (var w in Config.Arsenal)
            {
                var t = DessertGuns.Create(w, new GunParts(), true);
                bool charm = false, topping = false;
                string code = w.id.Replace("-", "");
                foreach (var child in t.GetComponentsInChildren<Transform>())
                {
                    if (child.name=="Shell_"+code && child.GetComponentInChildren<MeshRenderer>() is MeshRenderer mr && mr.enabled) toys++;
                    if (child.name != "Charm_" + code && child.name != "Top_" + code) continue;
                    var mesh = child.GetComponentInChildren<MeshFilter>();
                    if (mesh != null && mesh.sharedMesh.vertexCount > 100 &&
                        mesh.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color) &&
                        mesh.GetComponent<MeshRenderer>().enabled && child.GetComponentInChildren<Collider>() == null)
                    {
                        if (child.name == "Charm_" + code) charm = true;
                        else topping = true;
                    }
                }
                if (charm && topping) count++;
                t.gameObject.SetActive(false); Object.Destroy(t.gameObject);
            }
            check("M146","七款第一人称甜品公仔及配料独立网格和顶点色", count == 7 && BerryMarket.Glaze != null, count + "/7");

            int corners = 0;
            foreach (float x in new float[]{-Arena.HalfX,Arena.HalfX})
            foreach (float z in new float[]{-Arena.HalfZ,Arena.HalfZ})
            {
                var pos = new Vector3(x,0,z);
                var v = new MapView { worldCenter = MapUI.MiniFocus(pos), rotDeg = 61, clipRadius = 125, pxPerM = 125 / MapUI.MiniRadius };
                var arrow = v.Map(pos);
                if (v.Inside(arrow, 40) && Vector3.Distance(pos, v.Unmap(arrow)) < .01f) corners++;
            }
            check("M150","小地图四角箭头边距及旋转坐标往返", corners == 4, corners + "/4");

            int portraits = 0;
            foreach (var h in Config.Heroes)
                if (Portraits.hero.TryGetValue(h.role, out var tex) && tex != null && tex.width == 384 &&
                    Resources.Load<GameObject>(BerryMarket.Path+"Hat_"+ToonAssets.HatFor(h.role)) != null) portraits++;
            bool fonts = Candy.DisplayFont.HasCharacter('霓') && Candy.BodyFont.HasCharacter('封');
            var cover = Resources.Load<Texture2D>(BerryMarket.Path+"MarketDusk");
            check("M147","六套海报角色、帽子、中文双字重和夜市主视觉", portraits == 6 && fonts && Candy.BodyFont != Candy.DisplayFont && cover != null && cover.width >= 1600,
                $"肖像 {portraits}/6，字体 {fonts}，主视觉 {cover?.width} px");

            var parade=Resources.Load<Texture2D>(ToyStreet.Path+"Parade");
            var atlas=Resources.Load<Texture2D>(ToyStreet.Path+"SnackStickers");
            check("M153","七件软胶主体与两张游戏 UI 美术资源读取",toys==7&&parade&&atlas&&parade.width>=1600&&atlas.width>=1600,
                $"软胶主体 {toys}/7，主菜单 {parade?.width}，贴纸 {atlas?.width}");
            int hits=ToyStreet.Root?ToyStreet.Root.GetComponentsInChildren<Collider>(true).Length:-1;
            check("M154","装饰无碰撞，三段威化饼桥和五辆主街摊车就位",
                hits==0&&ToyStreet.Shops>=7&&ToyStreet.Carts>=5&&ToyStreet.Links==3,
                $"立面 {ToyStreet.Shops}，摊车 {ToyStreet.Carts}，桥段 {ToyStreet.Links}，碰撞 {hits}");
            bool exact=true;
            foreach(var size in new[]{new Vector2(1280,720),new Vector2(1600,900),new Vector2(1440,1080),new Vector2(3440,1440)})
            {
                var r=ToyLens.Bounds(size.x,size.y);
                exact&=r.width==r.height && (r.center-size*.5f).sqrMagnitude<.000001f;
            }
            check("M155","四种分辨率下柠檬圆框保持正圆且与屏幕同心",exact,"1280×720、1600×900、1440×1080、3440×1440");
            check("M156","饼干墙与棉花糖的玩具外观资源就绪",Resources.Load<GameObject>(ToyStreet.Path+"Waffle")&&
                Resources.Load<GameObject>(ToyStreet.Path+"Floss"),"Waffle / Floss");

            var layout=CandyLane.ReadLayout();
            var parts=new System.Collections.Generic.HashSet<string>();
            int instances=0;
            if(layout!=null)foreach(var item in layout)
            {
                var asset=Resources.Load<GameObject>(ToyStreet.Path+item.asset);
                if(asset&&asset.GetComponentInChildren<MeshRenderer>()&&!asset.GetComponentInChildren<Collider>(true))
                { instances++; parts.Add(item.asset); }
            }
            check("M157","草莓奶茶街可加载全部 Blender 布局与无碰撞模型",instances==37&&parts.Count==21&&
                parts.Contains("JamBakery")&&parts.Contains("BobaPalace")&&parts.Contains("TwistBridge"),
                $"布局 {instances}/37，模型 {parts.Count}/21");

            int obstacles = BerryMarket.Root == null ? -1 : BerryMarket.Root.GetComponentsInChildren<Collider>().Length;
            bool scene = BerryMarket.Windows > 0 && BerryMarket.Cases > 0 && BerryMarket.Lamps >= 6 && BerryMarket.Signs > 0 && BerryMarket.Boards > 0 && BerryMarket.Seals > 0 && BerryMarket.CartCount == V31.Stalls;
            check("M148","夜市陈列、楼面窗、吊灯和店招无新增碰撞", scene && obstacles == 0,
                $"楼窗 {BerryMarket.Windows}，陈列 {BerryMarket.Cases}，吊灯 {BerryMarket.Lamps}，灯牌 {BerryMarket.Signs}，菜单 {BerryMarket.Boards}，墙章 {BerryMarket.Seals}，餐车 {BerryMarket.CartCount}，碰撞 {obstacles}");
        }
    }
}
