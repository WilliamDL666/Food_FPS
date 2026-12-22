using System.Collections.Generic;
using UnityEngine;

namespace NeonSiege
{
    // ================================================================ V34：新手训练营（拍板：独立小场地，11 关，每关先说一句、自己做、做到才开下一道门）
    //   场地建在城市外面（z = 320，一条 10 m 宽的走廊，每关 10 m），不碰城市的光照 / 寻路。
    //   从主菜单"新手训练营"进；Esc 暂停里能"跳过这一关 / 退出教学"；全部完成写 PlayerPrefs ns_tut_done = 1。
    public static class Tutorial
    {
        public static bool Active { get { return Runner != null && Runner.enabled; } }
        public static TutorialRunner Runner;
        public static readonly Vector3 O = new Vector3(0, 0, 320);
        public const float Len = 10f;
        public static bool Done { get { return PlayerPrefs.GetInt("ns_tut_done", 0) == 1; } }
        public static Vector3 S(int i) { return O + new Vector3(Len * i + Len / 2, 0, 0); }   // 第 i 关（0 起）中心
        public static void Begin()
        {
            var m = Match.I; if (m == null || m.player == null) return;
            if (Runner == null) Runner = m.gameObject.AddComponent<TutorialRunner>();
            Runner.enabled = true; Runner.StartAll();
        }
    }

    public class TutorialRunner : MonoBehaviour
    {
        static Vector3 O { get { return Tutorial.O; } }
        const float Len = Tutorial.Len;
        static Vector3 S(int i) { return Tutorial.S(i); }
        public struct Stage { public string title, line1, line2; }
        public static readonly Stage[] Stages =
        {
            new Stage { title = "走起来", line1 = "WASD 移动，鼠标看方向", line2 = "走到 3 个发光的糖果上" },
            new Stage { title = "跑酷巷", line1 = "Space 翻上箱子；Ctrl / C 蹲下钻过矮棚（冲刺中按 = 滑铲）", line2 = "走到巷子尽头" },
            new Stage { title = "射击摊", line1 = "左键开枪，右键开镜，R 换弹；打头伤害更高", line2 = "打倒 5 个靶子，至少 1 个爆头" },
            new Stage { title = "炸桥", line1 = "按住 4 瞄准、松开扔汽水手雷；二楼桥子弹打不断，2 颗手雷炸断一段", line2 = "把前面这段饼干桥炸断" },
            new Stage { title = "技能台", line1 = "F 放技能，X 放大招（训练营里大招直接充满）", line2 = "各用一次" },
            new Stage { title = "食材厨房", line1 = "走过去自动捡食材，两样凑成一道菜就会变身", line2 = "捡面粉 + 鸡蛋，变成蛋糕" },
            new Stage { title = "机关街", line1 = "先走上粉色果冻弹床。猎隼到达糖果台后，可按 T 练习可乐弹射。", line2 = "踩上粉色弹床，到达糖果台" },
            new Stage { title = "监控角", line1 = "地上捡到监控后按 6 放下，扫到敌人全队都能看见；按 5 看画面", line2 = "放下监控，让它扫到前面的假人" },
            new Stage { title = "小卖部", line1 = "准备阶段按 B 买枪；小费靠击杀 / 安放 / 回合奖励", line2 = "按 B，购买一件付费装备后关闭菜单" },
            new Stage { title = "蛋糕点", line1 = "进攻方：在包点按住 G 放蛋糕；防守方：按住 G 吹灭蜡烛", line2 = "先放下蛋糕，再把它拆掉" },
            new Stage { title = "毕业赛", line1 = "1 对 1：前面有个慢一点的电脑", line2 = "打倒它就毕业！" },
        };
        public int stage; public float stageStart, allStart; public bool finished;
        int finishSeconds;
        public readonly List<float> times = new List<float>();
        Fighter p, foe; GameObject root; readonly List<GameObject> gates = new List<GameObject>();
        // 各关的状态
        readonly List<GameObject> markers = new List<GameObject>(); readonly List<TutTarget> targets = new List<TutTarget>();
        BridgeSegment seg; int skill0; bool ultFull; TutPad pad; int padPhase; bool buyOpened, bought; float diedAt = -1, okAt = -9, foeShootAt;
        public static int Completed, Skipped;
        JumpPad practice;
        bool practiceActive, queuedRetry, missedPad;
        public bool ColaComplete {get;private set;}
        float practiceSince;
        // 第七关过关之后，可随时离开加练道。途经这里不会意外触发第二次弹跳。
        public bool StartBouncePractice()
        {
            if(stage!=7 || p.role!=Role.Falcon || !p.alive || p.Dashing || !practice || !p.grounded)return false;
            practice.transform.parent.gameObject.SetActive(true);
            p.StopMantle();
            p.cc.enabled=false;
            p.transform.position=S(6)+new Vector3(-6.7f,.035f,-3.55f);
            p.cc.enabled=true;
            p.yaw=90;p.pitch=8;p.transform.rotation=Quaternion.Euler(0,90,0);
            p.velocity=Vector3.zero;
            p.skillCharges=Mathf.Max(1,p.skillCharges);
            ColaComplete=false;
            practiceSince=Time.time;
            practiceActive=true;queuedRetry=missedPad=false;
            return true;
        }
        public void PadResult(Fighter who, JumpPad pad, bool linked)
        {
            if(who!=p || stage!=7 || !practiceActive || pad!=practice)return;
            if(linked)
            {
                ColaComplete=true;practiceActive=queuedRetry=false;
                Debug.Log("NEON_TUT cola success elapsed="+(Time.time-practiceSince).ToString("0.00"));
            }
            else missedPad=true;
        }
        void PracticeInput()
        {
            if(p.role!=Role.Falcon || !m_ui || m_ui.Blocking || m_ui.HudOverlayOpen)return;
            if(Input.GetKeyDown(KeyCode.T))queuedRetry=true;
            if(queuedRetry && p.grounded && !p.Dashing)StartBouncePractice();
            if(practiceActive && p.transform.position.x>S(7).x-4)practiceActive=false;
        }

        internal void Leave()
        {
            enabled=false;
            if(root) { root.SetActive(false); Destroy(root); }
            Tutorial.Runner=null;
            Destroy(this);
        }
        public void StartAll()
        {
            var m = Match.I; p = m.player; foe = null;
            foreach (var f in m.fighters) if (!f.human) { var b = f.GetComponent<Bot>(); if (b != null) b.enabled = false; f.botMove = Vector3.zero; f.botTrigger = false; if (foe == null && f.team != p.team) foe = f; }
            Build();
            m.phase = Phase.Live; m.roundClock = Config.RoundTime;
            foreach (var f in m.fighters) if (!f.human) f.Respawn(Park(f), 0);
            allStart = Time.time; stage = -1; times.Clear(); finished = false;
            Next();
        }
        Vector3 Park(Fighter f) { return O + new Vector3(-30 - f.slot * 3 - f.team * 10, .05f, 40); }   // 场地外的小平台上（看不见）

        // ---------------------------------------------------------------- 场地
        GameObject Box(string n, Vector3 c, Vector3 s, Color col, bool collider = true, float emit = 0)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube); o.name = n; o.transform.SetParent(root.transform, false); o.transform.position = c; o.transform.localScale = s;
            o.GetComponent<Renderer>().sharedMaterial = V31.Solid(col, .4f, emit); if (!collider) Destroy(o.GetComponent<Collider>()); return o;
        }
        void Label(string text, Vector3 p0, float size = .08f, Color? c = null)
        {
            var t = new GameObject("字").AddComponent<TextMesh>(); t.transform.SetParent(root.transform, false); t.transform.position = p0; t.transform.rotation = Quaternion.Euler(0, 90, 0);
            var font = Resources.Load<Font>("NotoSansSC"); t.font = font; if (font != null) t.GetComponent<MeshRenderer>().sharedMaterial = Arena.WorldText(font);
            t.text = text; t.anchor = TextAnchor.MiddleCenter; t.fontSize = 64; t.characterSize = size; t.color = c ?? Color.white;
        }
        void PadMat(Transform parent, Color color)
        {
            var rim=Box("软糖地垫",parent.position+Vector3.down*.01f,new Vector3(2.34f,.075f,2.34f),color,false,.14f);
            rim.transform.SetParent(parent,true);
            for(int j=0;j<3;j++)
            for(int side=-1;side<=1;side+=2)
            {
                var spot=parent.position+new Vector3(-1.42f-j*.43f,0,side*.13f);
                var tick=Box("冲刺方向",spot,new Vector3(.12f,.065f,.36f),color,false,.21f);
                tick.transform.rotation=Quaternion.Euler(0,-side*38,0);
                tick.transform.SetParent(parent,true);
            }
        }
        void Build()
        {
            if (root != null) Destroy(root);
            root = new GameObject("新手训练营"); gates.Clear(); markers.Clear(); targets.Clear();
            int n = Stages.Length; float total = Len * (n + 1);
            Color floorA = new Color(1f, .88f, .9f), floorB = new Color(.9f, .95f, 1f), wall = new Color(1f, .75f, .82f);
            for (int i = 0; i < n + 1; i++) Box("地板", O + new Vector3(Len * i + Len / 2, -.25f, 0), new Vector3(Len, .5f, 12f), i % 2 == 0 ? floorA : floorB);
            Box("地板（毕业场）", O + new Vector3(Len * (n + 1) + Len / 2, -.25f, 0), new Vector3(Len, .5f, 12f), floorB);
            Box("停人台", O + new Vector3(-40, -.25f, 40), new Vector3(30, .5f, 12f), floorA);
            for (int s = -1; s <= 1; s += 2) Box("围墙", O + new Vector3(total / 2 + Len / 2 - Len / 2, 2f, s * 6f), new Vector3(total + Len, 4f, .4f), wall);
            Box("起点墙", O + new Vector3(-.2f, 2f, 0), new Vector3(.4f, 4f, 12f), wall);
            Box("终点墙", O + new Vector3(total + Len + .2f, 2f, 0), new Vector3(.4f, 4f, 12f), wall);
            for (int i = 1; i <= n; i++)
            {
                var g = Box("糖果门 " + i, O + new Vector3(Len * i, 2f, 0), new Vector3(.3f, 4f, 11.6f), new Color(.55f, .85f, 1f, 1f), true, .6f);
                gates.Add(g);
                BerryMarket.Training(root.transform, i - 1, Stages[i - 1].title);
            }
            if (!ToonAssets.Available) for (int i = 0; i < n; i++) Label((i + 1) + " · " + Stages[i].title, S(i) + new Vector3(-Len / 2 + .3f, 3.4f, 0), .09f);
            var l = new GameObject("训练营灯").AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.type = LightType.Directional; l.intensity = .5f; l.color = new Color(1f, .9f, .85f); l.transform.rotation = Quaternion.Euler(60, 30, 0);
            for (int i = 0; i < n + 1; i += 2) { var pl = new GameObject("灯").AddComponent<Light>(); pl.transform.SetParent(root.transform, false); pl.transform.position = S(i) + Vector3.up * 3.6f; pl.range = 14; pl.intensity = 1.2f; pl.color = new Color(1f, .85f, .7f); }

            // 1 走起来：三颗发光糖果
            foreach (var d in new[] { new Vector3(-2.5f, 0, -3.5f), new Vector3(.5f, 0, 3.5f), new Vector3(3f, 0, -2f) }) { var mk = Marker(S(0) + d); markers.Add(mk); }
            // 2 跑酷：1.1 m 箱子（翻越）+ 1.35 m 高的矮棚（蹲 / 滑铲）
            Box("翻越箱", S(1) + new Vector3(-2.5f, .55f, 0), new Vector3(1.2f, 1.1f, 11.6f), new Color(1f, .8f, .4f));
            Box("矮棚顶", S(1) + new Vector3(1.5f, 1.35f + .2f, 0), new Vector3(3f, .4f, 11.6f), new Color(.6f, .9f, .75f));
            // 3 射击：5 个靶子
            for (int i = 0; i < 5; i++) targets.Add(TutTarget.Make(root.transform, S(2) + new Vector3(3.5f, 0, -4f + i * 2f), false));
            // 4 炸桥：一段饼干桥（两头有台子）
            Box("桥台", S(3) + new Vector3(2f, 1.25f, -4.6f), new Vector3(2f, 2.5f, 2f), new Color(.93f, .75f, .45f));
            Box("桥台", S(3) + new Vector3(2f, 1.25f, 4.6f), new Vector3(2f, 2.5f, 2f), new Color(.93f, .75f, .45f));
            {
                var go = new GameObject("训练用饼干桥"); go.transform.SetParent(root.transform, false); go.transform.position = S(3) + new Vector3(2f, 2.5f, 0); go.transform.rotation = Quaternion.identity;
                seg = go.AddComponent<BridgeSegment>(); seg.Build(7.2f, 2f, V31.Solid(new Color(.98f, .82f, .5f), .4f), V31.Solid(new Color(.6f, .38f, .25f), .4f)); seg.bridgeName = "训练用饼干桥";
            }
            // 6 食材：面粉 + 鸡蛋 —— 进这一关时再刷（Enter 里）
            // 7 机关：弹射板 → 3 m 台子
            Box("糖果台子", S(6) + new Vector3(3f, 1.5f, 0), new Vector3(3f, 3f, 4f), new Color(1f, .6f, .75f));
            {
                var pg = new GameObject("弹射板"); pg.transform.SetParent(root.transform, false); pg.transform.position = S(6) + new Vector3(-2.5f, .05f, 0);
                var jp = pg.AddComponent<JumpPad>(); jp.Build(new Color(1f, .45f, .3f)); jp.AimAt(S(6) + new Vector3(3f, 3f, 0));
                PadMat(pg.transform,Candy.Berry);
                var lane=new GameObject("汽水加练道");lane.transform.SetParent(root.transform,false);
                var other=new GameObject("薄荷果冻弹床");other.transform.SetParent(lane.transform,false);
                other.transform.position=S(6)+new Vector3(-2.2f,.05f,-3.55f);
                practice=other.AddComponent<JumpPad>();practice.Build(Candy.Mint);
                practice.AimAt(S(6)+new Vector3(1.45f,.08f,-3.55f),2.65f);
                PadMat(other.transform,Candy.Mint);
                for(int i=0;i<14;i++)
                {
                    var a=2*Mathf.PI*i/14;
                    var spot=S(6)+new Vector3(3.08f+1.36f*Mathf.Cos(a),.03f,-3.55f+1.18f*Mathf.Sin(a));
                    var dot=Box("可乐落点",spot,new Vector3(.24f,.045f,.24f),i%2==0?Candy.Lemon:Candy.Mint,false,.36f);
                    dot.transform.SetParent(lane.transform,true);
                }
                lane.SetActive(false);
            }
            // 10 蛋糕点
            pad = TutPad.Make(root.transform, S(9));
            Physics.SyncTransforms();
        }
        GameObject Marker(Vector3 at)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Sphere); o.name = "糖果目标"; Destroy(o.GetComponent<Collider>()); o.transform.SetParent(root.transform, false);
            o.transform.position = at + Vector3.up * .6f; o.transform.localScale = Vector3.one * .6f; o.GetComponent<Renderer>().sharedMaterial = V31.Solid(new Color(1f, .8f, .3f), .6f, 2f);
            o.AddComponent<Spin>().bob = .15f; return o;
        }

        // ---------------------------------------------------------------- 流程
        void Next()
        {
            if (stage >= 0) { times.Add(Time.time - stageStart); Debug.Log("NEON_TUT stage " + (stage + 1) + " " + (Time.time - stageStart).ToString("0.0") + "s"); }
            stage++; stageStart = Time.time;
            if (stage >= Stages.Length) { Finish(); return; }
            if (stage > 0 && stage - 1 < gates.Count && gates[stage - 1] != null) gates[stage - 1].SetActive(false);
            Enter(stage);
        }
        public void Pass() { Completed++; okAt = Time.time; Sfx.Ui("food_tutorial_ok", .8f, 1f); Sfx.Play("food_tutorial_ok", p != null ? p.transform.position : Vector3.zero, .8f, 1f, 0f, 50f); Next(); }
        public void Skip() { Skipped++; Next(); }
        void Enter(int i)
        {
            var m = Match.I;
            if (i == 0) p.Respawn(S(0) + new Vector3(-3.5f, .05f, 0), 90);
            if (i == 3) p.grenades = Mathf.Max(p.grenades, 3);
            if (i == 4) { skill0 = p.stats.skillUses; p.Food.ult = 1f; ultFull = true; p.skillCharges = Mathf.Max(p.skillCharges, 1); }
            if (i == 5) { IngredientPickup.Spawn("Flour", S(5) + new Vector3(-1.5f, 0, -2f), null); IngredientPickup.Spawn("Egg", S(5) + new Vector3(1.5f, 0, 2f), null); }
            if (i == 6) { p.skillCharges = Mathf.Max(p.skillCharges,1); ColaComplete=practiceActive=queuedRetry=missedPad=false; }
            if (i == 8 && practice)practice.transform.parent.gameObject.SetActive(false);
            if (i == 7) { V30.Give(p); if (foe != null) { foe.Respawn(S(7) + new Vector3(4f, .05f, 0), -90); Hush(foe); foe.hp = 9999; } }
            if (i == 8) { p.credits = Mathf.Max(p.credits, 4000); buyOpened = bought = false; }
            if (i == 9) padPhase = 0;
            if (i == 10 && foe != null) { foe.Respawn(S(10) + new Vector3(Len, .05f, 0), -90); Hush(foe); foe.hp = Config.MaxHp; foeShootAt = Time.time + 2f; }
        }
        static void Hush(Fighter f) { var b = f.GetComponent<Bot>(); if (b != null) b.enabled = false; f.botMove = Vector3.zero; f.botTrigger = false; f.botSprint = f.botCrouch = f.botAim = false; }
        void Finish()
        {
            finished = true; PlayerPrefs.SetInt("ns_tut_done", 1); PlayerPrefs.Save();
            float tot = Time.time - allStart; finishSeconds = Mathf.RoundToInt(tot); Debug.Log("NEON_TUT done total=" + tot.ToString("0.0") + "s");
            if (Match.I != null) Match.I.Feed("毕业啦！用时 " + (finishSeconds / 60) + " 分 " + (finishSeconds % 60) + " 秒 · 按 Esc 回主菜单", new Color(1f, .8f, .3f));
        }

        void Update()
        {
            var m = Match.I; if (m == null || p == null) return;
            m.roundClock = Config.RoundTime; if (m.phase != Phase.Live && !finished) m.phase = Phase.Live;
            if (!p.alive) { if (diedAt < 0) diedAt = Time.time; if (Time.time - diedAt > 2f) { p.Respawn(S(Mathf.Max(0, stage)) + new Vector3(-Len / 2 + 1.5f, .05f, 0), 90); diedAt = -1; } return; }
            if (finished) return;
            if (Done(stage)) Pass();
            if (stage == 7) PracticeInput();
            if (stage == 10) DriveFoe();
            if (stage == 7 && foe != null && foe.alive) { foe.botMove = new Vector3(0, 0, Mathf.Sin(Time.time * .8f)) * .6f; }
        }
        public void RecordPurchase() { if (stage == 8) bought = true; }
        public bool Done(int i)
        {
            switch (i)
            {
                case 0:
                    foreach (var mk in markers) if (mk != null && mk.activeSelf && Vector3.Distance(Flat(mk.transform.position), Flat(p.transform.position)) < 1.2f) { mk.SetActive(false); Sfx.Ui("click", .5f, 1.4f); }
                    foreach (var mk in markers) if (mk != null && mk.activeSelf) return false; return true;
                case 1: return p.transform.position.x > S(1).x + 3.6f;
                case 2: { int down = 0; bool head = false; foreach (var t in targets) { if (t.down) down++; if (t.headHit) head = true; } return down >= 5 && head; }
                case 3: return seg != null && seg.Broken;
                case 4: return p.stats.skillUses > skill0 && ultFull && p.Food.ult < .5f;
                case 5: return p.Food.Transformed;
                case 6: return p.transform.position.y > 2.6f && Mathf.Abs(p.transform.position.x - (S(6).x + 3f)) < 1.8f;
                case 7: return foe != null && !V30.Has(p) && V25.SpottedFor(foe, p.team, Mathf.Min(2f,Time.time-stageStart));
                case 8:
                    if (m_ui != null && m_ui.BuyOpen) buyOpened = true;
                    return buyOpened && bought && m_ui != null && !m_ui.BuyOpen;
                case 9:
                    if (padPhase == 0 && pad.Hold(p, 3f)) { padPhase = 1; pad.SetPlanted(true); Sfx.Play("food_cake_plant", pad.transform.position, 1f, 1f, 0f, 30f); }
                    else if (padPhase == 1 && pad.Hold(p, 4f)) { padPhase = 2; pad.SetPlanted(false); Sfx.Play("food_defused", pad.transform.position, 1f, 1f, 0f, 30f); }
                    return padPhase == 2;
                case 10: return foe != null && !foe.alive;
            }
            return false;
        }
        GameUI m_ui { get { return Match.I != null ? Match.I.ui : null; } }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        // 毕业赛的电脑：左右走位，看得见就点射（瞄准带误差，比正式电脑慢）
        void DriveFoe()
        {
            if (foe == null || !foe.alive) return;
            Vector3 to = p.Chest - foe.Eye; float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            foe.yaw = Mathf.MoveTowardsAngle(foe.yaw, yaw + Mathf.Sin(Time.time * 1.7f) * 5f, 140 * Time.deltaTime); foe.pitch = pitch + Mathf.Cos(Time.time * 2.1f) * 3f;
            foe.botMove = Quaternion.Euler(0, foe.yaw + 90, 0) * Vector3.forward * Mathf.Sin(Time.time * .9f) * .7f;
            bool see = Skills.SightClear(foe.Eye, p.Chest, p);
            foe.botTrigger = see && Time.time > foeShootAt && Mathf.Repeat(Time.time, 1.6f) < .45f;
        }

        // ---------------------------------------------------------------- HUD
        GUIStyle st, st2;
        void OnGUI()
        {
            if (p == null || Match.I == null || Match.I.ui == null || Match.I.ui.Blocking || Match.I.ui.HudOverlayOpen) return;
            if (st == null)
            {
                st = new GUIStyle(GUI.skin.label) { fontSize = 23, alignment = TextAnchor.MiddleCenter, font = Candy.DisplayFont };
                st2 = new GUIStyle(st) { fontSize = 16, font = Candy.BodyFont };
            }
            float scale = Candy.Scale(Screen.width, Screen.height);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float W = Screen.width / scale; var r = new Rect(W / 2 - 340, 54, 680, 123);
            if (finished)
            {
                Candy.Card(r, 18); Candy.TopBar(r, Candy.Lemon, 260);
                Candy.Txt(new Rect(r.x, r.y + 14, r.width, 40), "毕业啦！   "+(finishSeconds / 60)+" 分 "+(finishSeconds % 60)+" 秒", st, Candy.Lemon);
                Candy.Txt(new Rect(r.x, r.y + 56, r.width, 30), "按 Esc → 退出教学，回主菜单开一局吧", st2, Candy.Cream); return;
            }
            if (stage < 0 || stage >= Stages.Length) return;
            var s = Stages[stage];
            if(stage==7 && p.role==Role.Falcon)
            {
                if(practiceActive)
                {
                    s.title="可乐弹射  ·  加练";
                    bool missed=missedPad || (p.grounded && p.transform.position.x>practice.transform.position.x+1.2f);
                    s.line1=missed?"没有在冲刺中踩到弹床，按 T 可重新站到起点。":"对准薄荷弹床按 F，看看你能否弹进前方糖圈。";
                    s.line2="冲刺踩弹床，或往前走继续监控练习";
                }
                else if(ColaComplete && Time.time-practiceSince<5)s.line1="可乐弹射成功！继续向前，按 6 放下监控。";
                else if(!ColaComplete && p.transform.position.x<S(7).x-3)s.line2="按 6 放监控，或按 T 加练可乐弹射";
            }
            Candy.Card(r, 18); Candy.TopBar(r, Candy.Berry, 220);
            float segment = (r.width-52)/Stages.Length;
            int stepShown=stage==7 && practiceActive?6:stage;
            for (int i = 0; i < Stages.Length; i++)
                Candy.Ring(new Rect(r.x+29+i*segment,r.yMax-18,segment-6,6), i < stepShown ? Candy.Mint : i == stepShown ? Candy.Lemon : Candy.PlumHi,3,0);
            Candy.Txt(new Rect(r.x, r.y + 10, r.width, 34), "第 " + (stepShown + 1) + " / " + Stages.Length + " 关 · " + s.title, st, Candy.Lemon);
            Candy.Txt(new Rect(r.x + 16, r.y + 44, r.width - 32, 26), s.line1, st2, Candy.Cream);
            Candy.Txt(new Rect(r.x + 16, r.y + 70, r.width - 32, 26), "目标：" + s.line2 + "（Esc 可跳过）", st2, Candy.Mint);
            if (stage == 9 && pad != null && pad.progress > 0) Candy.Bar(new Rect(W / 2 - 160, Screen.height / scale * .62f, 320, 14), pad.progress, padPhase == 0 ? Candy.Berry : Candy.Sky);
            if (Time.time - okAt < 1.2f) Candy.Outline(new Rect(0, Screen.height / scale * .36f, W, 60), "过关！", new GUIStyle(st) { fontSize = 46 }, Candy.Lemon, 2.6f);
        }
        void OnDisable() { if (root != null) Destroy(root); }
    }

    // ---------------------------------------------------------------- 训练靶：身体 + 头（打头记爆头）
    public class TutTarget : MonoBehaviour, IDamageable
    {
        public bool down, headHit; Transform body;
        public static TutTarget Make(Transform parent, Vector3 at, bool explosiveOnly)
        {
            var go = new GameObject("训练靶"); go.transform.SetParent(parent, false); go.transform.position = at; go.transform.rotation = Quaternion.Euler(0, -90, 0);
            var t = go.AddComponent<TutTarget>();
            t.body = new GameObject("靶身").transform; t.body.SetParent(go.transform, false);
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.transform.SetParent(t.body, false); b.transform.localPosition = new Vector3(0, 1f, 0); b.transform.localScale = new Vector3(.6f, 1.1f, .2f); b.GetComponent<Renderer>().sharedMaterial = V31.Solid(new Color(1f, .55f, .65f), .4f);
            var h = GameObject.CreatePrimitive(PrimitiveType.Sphere); h.transform.SetParent(t.body, false); h.transform.localPosition = new Vector3(0, 1.8f, 0); h.transform.localScale = Vector3.one * .42f; h.GetComponent<Renderer>().sharedMaterial = V31.Solid(new Color(1f, .9f, .5f), .5f);
            h.AddComponent<TutHead>().t = t;
            if (ToonAssets.Available && BerryMarket.Model("Biscuit", t.body, Vector3.zero) != null)
            {
                b.GetComponent<Renderer>().enabled = false;
                h.GetComponent<Renderer>().enabled = false;
            }
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(pole.GetComponent<Collider>()); pole.transform.SetParent(go.transform, false); pole.transform.localPosition = new Vector3(0, .25f, 0); pole.transform.localScale = new Vector3(.08f, .25f, .08f);
            return t;
        }
        public bool TakeDamage(float amount, Fighter source, bool explosive) { return Hit(false); }
        public bool Hit(bool head)
        {
            if (down) return false; down = true; headHit |= head;
            body.localRotation = Quaternion.Euler(-80, 0, 0);
            Fx.Burst(transform.position + Vector3.up * 1.2f, Vector3.up, head ? new Color(1f, .85f, .3f) : new Color(1f, .5f, .6f), head ? 18 : 10, 3f, .07f, .4f, 1f);
            Sfx.Play(head ? "food_confetti" : "food_squish", transform.position, .7f, 1.1f, 0f, 30f); return true;
        }
    }
    public class TutHead : MonoBehaviour, IDamageable { public TutTarget t; public bool TakeDamage(float amount, Fighter source, bool explosive) { return t != null && t.Hit(true); } }

    // ---------------------------------------------------------------- 训练蛋糕点：圈里按住 G
    public class TutPad : MonoBehaviour
    {
        public float progress; GameObject cake;
        public static TutPad Make(Transform parent, Vector3 at)
        {
            var go = new GameObject("训练蛋糕点"); go.transform.SetParent(parent, false); go.transform.position = at;
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(ring.GetComponent<Collider>()); ring.transform.SetParent(go.transform, false); ring.transform.localScale = new Vector3(3.2f, .02f, 3.2f);
            ring.GetComponent<Renderer>().sharedMaterial = V31.Solid(new Color(1f, .5f, .3f), .5f, .8f);
            var t = go.AddComponent<TutPad>();
            t.cake = Arena.Model("Toon/Food/BigCake");
            if (t.cake != null) { foreach (var c in t.cake.GetComponentsInChildren<Collider>()) Destroy(c); Arena.Fit(t.cake, new Vector3(0, .7f, 0)); t.cake.transform.SetParent(go.transform, false); t.cake.transform.localPosition = Vector3.zero; t.cake.SetActive(false); }
            return t;
        }
        public void SetPlanted(bool on) { progress = 0; if (cake != null) cake.SetActive(on); }
        public bool Hold(Fighter f, float secs)
        {
            bool inside = Vector3.Distance(new Vector3(f.transform.position.x, 0, f.transform.position.z), new Vector3(transform.position.x, 0, transform.position.z)) < 1.6f;
            if (inside && f.UseHeld) progress += Time.deltaTime / secs; else progress = Mathf.MoveTowards(progress, 0, Time.deltaTime);
            if (progress >= 1f) { progress = 0; return true; }
            return false;
        }
    }
}
