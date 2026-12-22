using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSiege
{
    // V35 深莓夜市。只放装饰，不注册交互和碰撞，不挤占 Arena 烘焙序号。
    public static class BerryMarket
    {
        public const string Path = "Toon/Market/";
        static Material glaze, lettering;
        static readonly string[,] Menu = {
            { "草莓千层", "布丁杯", "抹茶卷" },
            { "番茄汤底", "鲜虾滑", "菌菇拼盘" },
            { "珍珠鲜奶", "蜜桃乌龙", "柠檬红茶" }
        };
        static readonly Dictionary<Material, Material> finishes = new Dictionary<Material, Material>();
        public static Transform Root { get; private set; }
        public static int Windows, Cases, Signs, Lamps, CartCount, Stages, Boards, Seals;
        public static Material Glaze
        {
            get
            {
                if (glaze == null)
                {
                    var shader = Resources.Load<Shader>(Path + "MarketGlaze");
                    if (shader != null && shader.isSupported)
                        glaze = new Material(shader) { name = "莓果糖衣", enableInstancing = true };
                }
                return glaze;
            }
        }

        public static Transform Model(string name, Transform parent, Vector3 at, float yaw = 0)
        {
            var prefab = Resources.Load<GameObject>(Path + name);
            if (prefab == null) return null;
            var t = Object.Instantiate(prefab, parent, false).transform;
            t.name = name;
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
            {
                if (Glaze != null) r.sharedMaterial = Glaze;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            return t;
        }

        // 原始贴图保持不变，只对第一人称和展示用图标使用糖衣光照。
        public static void Finish(Transform model)
        {
            if (Glaze == null) return;
            foreach (var mesh in model.GetComponentsInChildren<MeshRenderer>())
            {
                var src = mesh.sharedMaterial;
                const string key = "baseColorTexture";
                if (src == null || !src.HasProperty(key) || src.GetTexture(key) == null) continue;
                if (!finishes.TryGetValue(src, out var mat) || mat == null)
                {
                    mat = new Material(Glaze) { name = "奶油柔光", mainTexture = src.GetTexture(key),
                        mainTextureScale = src.GetTextureScale(key), mainTextureOffset = src.GetTextureOffset(key) };
                    mat.SetFloat("_UseTexture", 1);
                    mat.SetFloat("_Gloss", .12f);
                    finishes[src] = mat;
                }
                mesh.sharedMaterial = mat;
            }
        }

        // 各公仔底托都根据原模型曲面独立摆放。番茄跟随原有可动网格。
        public static void Decorate(Transform model, string code, Transform moving, bool firstPerson)
        {
            if (!ToonAssets.Available) return;
            if (firstPerson) Finish(model);
            var topping = Model("Top_" + code, model, Vector3.zero);
            if (topping != null && moving != null && code != "P9") topping.SetParent(moving, true);
            (float z, float y, float r) seat = code switch
            {
                "P9" => (.048f, .110f, .022f),
                "AR9" => (-.051f, .075f, .027f),
                "SMG7" => (-.027f, .081f, .025f),
                "LMG2" => (-.048f, .085f, .029f),
                "DMR3" => (-.067f, .075f, .024f),
                "FS12" => (-.068f, .029f, .028f),
                _ => (.015f, .061f, .021f)
            };
            var t = Model("Charm_" + code, model, new Vector3(0, seat.y, seat.z), 216);
            if (t == null) return;
            t.localScale = Vector3.one * seat.r;
            if (code == "P9" && moving != null) t.SetParent(moving, true);
        }

        public static void Dress()
        {
            if (!ToonAssets.Available) return;
            if (Root != null) Object.Destroy(Root.gameObject);
            Root = new GameObject("V35 莓果夜市").transform;
            Windows = Cases = Signs = Lamps = CartCount = Stages = Boards = Seals = 0;
        }

        public static void Interior()
        {
            if (Root == null || Arena.V32Root == null) return;
            foreach (var r in Arena.V32Root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled) continue;
                int flavour = r.name.StartsWith("甜品工坊") ? 0 : r.name.StartsWith("火锅楼") ? 1 : r.name.StartsWith("奶茶店") ? 2 : -1;
                if (flavour < 0) continue;
                var b = r.bounds;
                if (r.name.EndsWith(" 柜台") || r.name.EndsWith(" 货架") || r.name.EndsWith(" 货架墙"))
                    FitShelves(b, flavour);
                else if (r.name.EndsWith(" 吊灯"))
                {
                    var p = b.center;
                    for (int i = -1; i <= 1; i += 2)
                        if (Model("Pendant", Root, p + Vector3.right * i * .68f) != null) Lamps++;
                }
                else if (r.name.EndsWith(" 隔墙") || r.name.EndsWith(" 外墙"))
                    Wall(r, flavour);
            }
            Debug.Log($"NEON_MARKET windows={Windows} cases={Cases} lamps={Lamps} signs={Signs} boards={Boards} seals={Seals} carts={CartCount}");
        }

        static void FitShelves(Bounds b, int flavour)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(b.size.x / 2.4f));
            int tiers = b.size.y > 1.5f ? 2 : 1;
            for (int s = -1; s <= 1; s += 2)
                for (int j = 0; j < count; j++)
                    for (int tier = 0; tier < tiers; tier++)
                    {
                        var pos = new Vector3(b.min.x + (j + .5f) * b.size.x / count,
                            b.min.y + tier * b.size.y / tiers, b.center.z + s * b.extents.z);
                        var t = Model("Display" + flavour, Root, pos, s > 0 ? 0 : 180);
                        if (t == null) continue;
                        t.localScale = new Vector3(b.size.x / count / 2.4f, b.size.y / tiers, .68f);
                        Cases++;
                    }
        }

        static readonly Color[] Bands = { new Color(.69f,.19f,.36f), new Color(.64f,.16f,.12f), new Color(.08f,.54f,.54f) };
        static readonly string[] Shops = { "甜品工坊", "火锅楼", "奶茶店" };
        static void Wall(MeshRenderer r, int flavour)
        {
            var b = r.bounds;
            bool alongX = b.size.x > b.size.z;
            float wide = alongX ? b.size.x : b.size.z;
            if (wide < .5f || b.size.y < 1) return;
            bool divider = r.name.EndsWith(" 隔墙");
            foreach (var room in Arena.Rooms)
            {
                float floor = room.floor * Arena.FloorTop;
                if (!room.name.StartsWith(Shops[flavour]) || b.min.y > floor + .1f || b.max.y < floor + 1) continue;
                float dir = Mathf.Sign(alongX ? room.r.center.y - b.center.z : room.r.center.x - b.center.x);
                Vector3 n = (alongX ? Vector3.forward : Vector3.right) * dir;
                var point = new Vector3(b.center.x, floor, b.center.z);
                float thick = alongX ? b.extents.z : b.extents.x;
                Trim(point + n * thick, n, wide, flavour);
                if (divider) Trim(point - n * thick, -n, wide, flavour);
                if (wide < 3 || b.max.y < floor + 2.75f) continue;
                var sign = point + n * (thick + .08f) + Vector3.up * 2.06f;
                // 供餐区挂菜单，长墙穿插店名或食物浮雕。同一面墙在两层用不同设计。
                int choice = (Signs + Boards + Seals + room.floor) % 3;
                if (divider) choice = ((alongX ? b.center.x : b.center.z) < (alongX ? room.r.center.x : room.r.center.y) ? 0 : 1) ^ room.floor;
                if (choice == 2) Marquee(Root, sign, n, Shops[flavour], flavour);
                else
                {
                    var decor = Model((choice == 0 ? "Board" : "Seal") + flavour, Root, sign, Quaternion.LookRotation(n).eulerAngles.y);
                    if (decor == null) continue;
                    if (choice == 0)
                    {
                        for (int row=0; row<3; row++)
                            Letter(decor, Menu[flavour,row], new Vector3(-.40f, .178f-.261f*row, .152f), .030f);
                        Boards++;
                    }
                    else Seals++;
                }
            }
        }

        static Mesh cube;
        static void Strip(Transform parent, Vector3 p, Vector3 n, Vector3 size, Color color)
        {
            if (cube == null) cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var o = new GameObject("镶边");
            o.transform.SetParent(parent, false);
            o.transform.position = p;
            o.transform.rotation = Quaternion.LookRotation(n);
            o.transform.localScale = size;
            o.AddComponent<MeshFilter>().sharedMesh = cube;
            var mr = o.AddComponent<MeshRenderer>();
            mr.sharedMaterial = V31.Solid(color, .25f);
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }
        static void Trim(Vector3 p, Vector3 normal, float width, int flavour)
        {
            Strip(Root, p + Vector3.up * .40f, normal, new Vector3(width, .8f, .048f), Bands[flavour]);
            Strip(Root, p + Vector3.up * .808f, normal, new Vector3(width, .065f, .089f), Candy.Lemon);
        }

        public static bool Marquee(Transform parent, Vector3 p, Vector3 normal, string title, int flavour)
        {
            var t = Model("Marquee" + flavour, parent, p, Quaternion.LookRotation(normal).eulerAngles.y);
            if (t == null) return false;
            Letter(t, title, new Vector3(0, 0, .151f), .059f);
            Signs++;
            return true;
        }

        static void Letter(Transform parent, string label, Vector3 pos, float size)
        {
            var text = new GameObject("灯箱文字").AddComponent<TextMesh>();
            text.transform.SetParent(parent, false);
            text.transform.localPosition = pos;
            text.transform.localRotation = Quaternion.Euler(0, 180, 0);
            text.font = Candy.BodyFont;
            // 不复用旧字体的字形贴图。以原来的世界文字材质为模板，保留深度遮挡。
            if (lettering == null)
            {
                var src = Resources.Load<Material>("Materials/WorldText");
                lettering = new Material(src != null ? src : text.font.material) { name = "灯牌文字" };
            }
            lettering.mainTexture = text.font.material.mainTexture;
            text.GetComponent<MeshRenderer>().sharedMaterial = lettering;
            text.anchor = TextAnchor.MiddleCenter;
            text.characterSize = size;
            text.fontSize = 64;
            text.text = label;
            text.color = Candy.Cream;
        }

        public static bool Cart(Transform parent, string label)
        {
            bool milk=label=="棉花糖" || label=="冰淇淋" || label=="章鱼烧";
            var skin=ToyStreet.Add(milk?"BobaTrolley":"BerryTrolley",parent,Vector3.zero);
            if(!skin && Model("Cart", parent, Vector3.zero) == null)return false;
            if(skin)
            {
                ToyStreet.Shadow(parent.position,parent.eulerAngles.y,new Vector2(3.36f,1.96f),parent);
                for(int j=-1;j<2;j+=2)for(int s=-1;s<2;s+=2)
                    ToyStreet.Shadow(parent.TransformPoint(new Vector3(.796f*j,.005f,.545f*s)),parent.eulerAngles.y,new Vector2(.69f,.436f),parent);
            }
            Letter(parent, label, new Vector3(0, 2.661f, .206f), .053f);
            CartCount++;
            return true;
        }

        public static void UpperWindow(Vector3 p, Vector3 normal)
        {
            if (Root == null) return;
            var yaw = Quaternion.LookRotation(normal);
            var o = p + normal * .35f;
            if (!Physics.Raycast(o, -normal, out var hit, .54f, ~0, QueryTriggerInteraction.Ignore)) return;
            if (Vector3.Dot(hit.normal, normal) < .96f) return;
            if (Model("Window", Root, hit.point + normal * .02f, yaw.eulerAngles.y) != null) Windows++;
        }

        public static void Training(Transform parent, int index, string title)
        {
            if (!ToonAssets.Available) return;
            var group = new GameObject("第 " + (index + 1) + " 摊").transform;
            group.SetParent(parent, false);
            var c = Tutorial.S(index);
            int type = index == 5 ? 0 : index % 3;
            Vector3 end = c + Vector3.right * (Tutorial.Len * .5f - .24f);
            var sign = Model("Marquee" + type, group, end + Vector3.up * 3.72f, 270);
            if (sign != null)
            {
                sign.localScale = Vector3.one * 1.48f;
                Letter(sign, (index+1).ToString("00") + "  " + title, new Vector3(0, 0, .156f), .04f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var n = Vector3.forward * -s;
                var side = c - n * 5.785f;
                Strip(group, side + Vector3.up * .46f, n, new Vector3(9.99f, .92f, .04f), Bands[type]);
                Strip(group, side + Vector3.up * 3.66f, n, new Vector3(9.99f, .22f, .08f), Bands[type]);
                for (int j = -1; j <= 1; j++)
                {
                    var pos = side + Vector3.right * (j * 3);
                    if (index == 5 || index == 8) Model("Display" + type, group, pos + Vector3.up * 1.03f, s > 0 ? 180 : 0);
                    else Model("Window", group, pos + Vector3.up * 2.16f, s > 0 ? 180 : 0);
                    Model("Lantern", group, pos + n * .58f + Vector3.up * 3.81f);
                }
                for (int j = 0; j < 4; j++)
                {
                    var at = end + Vector3.forward * (s * (2.5f + j * .91f));
                    Model("Lantern", group, at + Vector3.up * 3.89f);
                }
                Strip(group, end + Vector3.up * 2.02f + n * 5.67f, Vector3.left, new Vector3(.29f, 4.04f, .21f), Bands[type]);
            }
            Stages++;
        }
    }
}
