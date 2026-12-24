using System.Collections.Generic;
using UnityEngine;

namespace NeonSiege
{
    // ================================================================ V28：枪械表现 + 建模
    //   1) 第一人称构图：每把枪自己的缩放 / 腰射位置 / 3/4 侧转（露出枪身造型，开镜时转正对准星）
    //   2) 后坐弹簧：每把枪自己的上跳 / 后坐 / 侧滚 / 回弹（叠加在原有 viewKick 上，只管"性格"）
    //   3) 拔枪动作：从下方转上来，时长 = 规则里的 drawTime
    //   4) 换弹动作：可动件跟着换弹进度走 —— 弹匣掉出 / 插回、蒸笼开盖拉抽屉、套筒空仓挂机、奶茶回满、山楂一颗颗回来
    //   5) 每枪开火小动作 + 枪口食物特效（爆米花跳、蒸汽、番茄酱、奶茶滴、米粒、糖霜闪、奶油雾）
    //   可动件由 Tools/blender_foodgun_parts.py 从整块网格里拆出：Mag / Hop / Lid / Slide / Nozzle（V21 已有 TeaLevel / Spin / Haw0..4）
    //   调参：Build/NeonSiegeDemo_Data/StreamingAssets/Data/viewpose.csv（可选，id,scale,hx,hy,hz,pitch,yaw,roll），不用重新打包
    public static class V28
    {
        public struct Pose { public float scale; public Vector3 hip, euler; }
        public struct Kick { public float up, back, roll, side, k, zeta; public bool alt; }

        // 腰射构图（hip = 握把在相机空间的位置，米；euler = 3/4 侧转，度；scale = 模型缩放，旧版统一 .62 / (.2,-.2,.42) / 无侧转）
        //   V28 第二轮（用户：枪可以大一点）：缩放 ×1.18、往右下挪 1.2 cm
        //   侧转 15–19°：枪管斜指准星方向，玩家能看到枪身左侧的招牌造型（爆米花机 / 寿司转盘 / 糖葫芦 / 蒸笼），开镜时转正
        static readonly Dictionary<string, Pose> Poses = new Dictionary<string, Pose>
        {
            { "P-9",   new Pose { scale = 0.97f, hip = new Vector3(0.182f, -0.182f, 0.42f), euler = new Vector3(-3, -16, -7) } },
            { "SMG-7", new Pose { scale = 0.90f, hip = new Vector3(0.212f, -0.202f, 0.46f), euler = new Vector3(-3, -17, -8) } },
            { "AR-9",  new Pose { scale = 0.87f, hip = new Vector3(0.222f, -0.212f, 0.48f), euler = new Vector3(-3, -18, -8) } },
            { "LMG-2", new Pose { scale = 0.8f, hip = new Vector3(0.265f, -0.238f, 0.54f), euler = new Vector3(-3, -29, -8) } },
            { "DMR-3", new Pose { scale = 0.8f, hip = new Vector3(0.239f, -0.23f, 0.54f), euler = new Vector3(-2, -15, -6) } },
            { "FS-12", new Pose { scale = 0.87f, hip = new Vector3(0.222f, -0.217f, 0.48f), euler = new Vector3(-3, -19, -9) } },
            { "BR-5",  new Pose { scale = 0.90f, hip = new Vector3(0.207f, -0.205f, 0.48f), euler = new Vector3(-3, -18, -8) } },
        };
        // 后坐性格（up / roll / side：度；back：米；k 刚度、zeta 阻尼比 → 越小越"沉"、回得越慢；alt = 左右交替侧滚）
        static readonly Dictionary<string, Kick> Kicks = new Dictionary<string, Kick>
        {
            { "P-9",   new Kick { up = 4.5f, back = .016f, roll = 2f,  side = .8f, k = 420, zeta = .5f } },
            { "SMG-7", new Kick { up = 1.2f, back = .007f, roll = 2.2f, side = 1.2f, k = 650, zeta = .55f, alt = true } },
            { "AR-9",  new Kick { up = 2f,   back = .011f, roll = 1.5f, side = .9f, k = 470, zeta = .5f } },
            { "LMG-2", new Kick { up = 1f,   back = .009f, roll = 1f,  side = .7f, k = 560, zeta = .6f, alt = true } },
            { "DMR-3", new Kick { up = 6f,   back = .028f, roll = 3f,  side = .8f, k = 210, zeta = .45f } },
            { "FS-12", new Kick { up = 9f,   back = .04f,  roll = 5f,  side = 1.2f, k = 160, zeta = .42f } },
            { "BR-5",  new Kick { up = 2f,   back = .011f, roll = 1.8f, side = .7f, k = 500, zeta = .5f } },
        };
        static readonly Pose DefaultPose = new Pose { scale = .62f, hip = new Vector3(.2f, -.2f, .42f), euler = Vector3.zero };
        static bool loaded;
        static void LoadOverrides()
        {
            if (loaded) return; loaded = true;
            try
            {
                string f = System.IO.Path.Combine(Application.streamingAssetsPath, "Data/viewpose.csv");
                if (!System.IO.File.Exists(f)) return;
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                foreach (var line in System.IO.File.ReadAllLines(f))
                {
                    var c = line.Split(','); if (c.Length < 8 || !Poses.ContainsKey(c[0].Trim())) continue;
                    float F(int i) => float.Parse(c[i].Trim(), ci);
                    Poses[c[0].Trim()] = new Pose { scale = F(1), hip = new Vector3(F(2), F(3), F(4)), euler = new Vector3(F(5), F(6), F(7)) };
                    Debug.Log("NEON_V28POSE override " + line);
                }
            }
            catch (System.Exception e) { Debug.LogWarning("NEON_V28POSE " + e.Message); }
        }
        public static Pose PoseFor(string id) { LoadOverrides(); return Poses.TryGetValue(id ?? "", out var p) ? p : DefaultPose; }
        public static Kick KickFor(string id) { return Kicks.TryGetValue(id ?? "", out var k) ? k : Kicks["AR-9"]; }
        public static float FpScale(string id) { return PoseFor(id).scale; }

        public static int Seated, Drops, PartShots;

        // Fighter.BuildViewModel 调用：挂上 V28Gun，返回这把枪的腰射位置
        public static Vector3 Seat(Fighter f, Transform viewGun, Vector3 hip)
        {
            if (viewGun == null || !ToonAssets.Available) return hip;
            var g = viewGun.gameObject.AddComponent<V28Gun>(); g.owner = f; g.Init();
            Seated++;
            return PoseFor(f.W.id).hip;
        }

        // Fighter 开枪时调用（只有玩家第一人称）
        public static void Muzzle(WeaponSpec w, Transform muzzle, Transform eject, Transform cam)
        {
            if (w == null || muzzle == null) return;
            V28Fx.Flash(w, muzzle.position, muzzle.forward, muzzle);   // 第二轮：星形火光
            Vector3 p = muzzle.position, fw = muzzle.forward, up = cam != null ? cam.up : Vector3.up, right = cam != null ? cam.right : Vector3.right;
            Vector3 ej = eject != null ? eject.position : p - fw * .2f;
            var me = Match.I != null ? Match.I.player : null; if (me != null && me.FoodAim) return;   // V43：开镜时枪模收起，枪口碎块也不画，免得飘进镜头
            HitFeel.Muzzle(w, p, fw, ej, right, up);   // V43：立体云团 + 抛出一粒食物；下面只留番茄酱和蒸汽两种液态效果
            if (w.id != "P-9" && w.id != "FS-12") return;
            switch (w.id)
            {
                case "AR-9":   // 爆米花从枪口蹦出来 + 右边弹出玉米壳
                    Fx.Burst(p, (fw + up * .8f).normalized, new Color(1f, .96f, .82f), 3, 2.6f, .026f, .4f, 1.6f, Fx.Smoke);
                    Fx.Burst(ej, (right + up * .6f).normalized, new Color(1f, .82f, .3f), 2, 2.2f, .012f, .45f, 2.2f, Fx.Smoke); break;
                case "FS-12":  // 一团蒸汽
                    Fx.Burst(p, fw, new Color(1f, 1f, 1f, .7f), 7, 1.7f, .1f, .6f, -.35f, Fx.Smoke);
                    Fx.Burst(p, fw, new Color(1f, .96f, .86f), 4, 4f, .018f, .3f, 1.4f, Fx.Smoke); break;
                case "P-9":    // 番茄酱滋出一股
                    Fx.Burst(p, fw, new Color(.92f, .1f, .08f), 9, 6.5f, .02f, .2f, 1.4f, Fx.Smoke); break;
                case "SMG-7":  // 奶茶滴
                    Fx.Burst(p, fw, new Color(.8f, .58f, .4f), 4, 3.2f, .016f, .25f, 1.6f, Fx.Smoke); break;
                case "LMG-2":  // 右边掉米粒
                    Fx.Burst(ej, (right + up * .5f).normalized, Color.white, 3, 2.2f, .01f, .4f, 2.4f, Fx.Smoke); break;
                case "DMR-3":  // 糖霜闪一下
                    Fx.Burst(p, fw, new Color(1f, .92f, .85f), 9, 3.6f, .014f, .3f, .2f, Fx.Smoke); break;
                case "BR-5":   // 一小团奶油雾
                    Fx.Burst(p, fw, new Color(1f, .7f, .85f, .8f), 4, 1.3f, .06f, .4f, .15f, Fx.Smoke); break;
            }
        }
    }

    // ================================================================ 第一人称枪上的表现层（挂在 viewGun = 枪 pivot 上，pivot 的位置 / 旋转只归它管）
    public class V28Gun : MonoBehaviour
    {
        public Fighter owner;
        public Transform mag, hop, lid, slide, nozzle, tea, spin; public Transform[] haws;
        Vector3 magRest, hopRest, slideRest, teaScale; Quaternion lidRest, nozzleRest;
        public Vector3 magOut = Vector3.down;    // 弹匣退出方向（父空间）；FS12 抽屉 = 往侧面拉
        public float magDist = .09f;
        V28.Pose pose; V28.Kick kick;
        Vector3 rot, rotV, pos, posV;            // 弹簧：rot = (pitch, yaw, roll) 度；pos = 相机空间米
        float born, hopV, hopY, slideK, nozzleA, nozzleT, lidPump = -9, lastReloadP; int lastShots = -1, alt = 1;
        bool dropped, inBump, slideLocked, nozzleSpun; string id;
        // 测试读
        public float DrawAngle, SpringAngle, PoseAngle, MagOffset, LidAngle, SlideBack; public bool MagHidden; public bool SlideLocked => slideLocked;
        public Quaternion PoseRot => Quaternion.Euler(pose.euler);
        public float PoseAngleAt(float adsK) => Quaternion.Angle(Quaternion.Slerp(Quaternion.Euler(pose.euler), Quaternion.identity, Mathf.SmoothStep(0, 1, adsK)), Quaternion.identity);   // 美食模式开镜会把枪模整个藏起来（组件停更），测试按开镜进度直接算

        static Transform Find(Transform t, string n) { if (t.name == n) return t; foreach (Transform c in t) { var f = Find(c, n); if (f != null) return f; } return null; }

        public void Init()
        {
            if (ToonAssets.Available)
            {
                var part = Find(transform,"Top_"+owner.W.id.Replace("-",""));
                if (part && !part.GetComponent<SweetTop>()) part.gameObject.AddComponent<SweetTop>().Attach(owner,part,owner.W.id.Replace("-",""));
            }
            id = owner.W.id; pose = V28.PoseFor(id); kick = V28.KickFor(id); born = Time.time;
            mag = Find(transform, "Mag"); hop = Find(transform, "Hop"); lid = Find(transform, "Lid"); slide = Find(transform, "Slide");
            nozzle = Find(transform, "Nozzle"); tea = Find(transform, "TeaLevel"); spin = Find(transform, "Spin");
            if (Find(transform, "Haw0") != null) { haws = new Transform[5]; for (int i = 0; i < 5; i++) haws[i] = Find(transform, "Haw" + i); }
            if (mag != null)
            {
                magRest = mag.localPosition;
                if (id == "FS-12") { magOut = new Vector3(Mathf.Sign(magRest.x == 0 ? -1 : magRest.x), 0, 0); magDist = .05f; }
            }
            if (hop != null) hopRest = hop.localPosition;
            if (slide != null) slideRest = slide.localPosition;
            if (lid != null) lidRest = lid.localRotation;
            if (nozzle != null) nozzleRest = nozzle.localRotation;
            if (tea != null) teaScale = tea.localScale;
            lastShots = owner.stats.shots;
            Apply(0);
        }

        static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

        void Impulse(float up, float back, float roll, float side)
        {
            float w = Mathf.Sqrt(kick.k);
            rotV += new Vector3(-up, side, roll) * w; posV += new Vector3(0, 0, -back) * w;
        }

        void OnShot()
        {
            V28.PartShots++;
            if(owner.inspection)owner.inspection.Act.Nudge(.19f);
            float ads = owner.adsK, m = Mathf.Lerp(1f, .35f, ads);
            float roll = kick.roll * (kick.alt ? (alt = -alt) : (Random.value < .7f ? 1 : -1));
            Impulse(kick.up * m, kick.back * m, roll * m, Random.Range(-kick.side, kick.side) * m);
            hopV += 1.2f; slideK = 1f; nozzleT += 45f;
            if (slide != null && owner.ammo <= 0) slideLocked = true;
            if (id == "FS-12") lidPump = Time.time + .22f;    // 打完一枪"拉一下"蒸笼盖（泵动）
        }

        void LateUpdate()
        {
            if (owner == null) return;
            if (owner.stats.shots != lastShots) { if (lastShots >= 0 && owner.stats.shots > lastShots) OnShot(); lastShots = owner.stats.shots; }
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            // 弹簧积分（半隐式欧拉）
            float c = 2f * kick.zeta * Mathf.Sqrt(kick.k);
            rotV += (-kick.k * rot - c * rotV) * dt; rot += rotV * dt;
            posV += (-kick.k * pos - c * posV) * dt; pos += posV * dt;
            Apply(dt);
            if(owner.Inspecting && owner.ViewGun==transform)owner.inspection.Place(owner,transform);
        }

        void Apply(float dt)
        {
            var f = owner; var w = f.W;
            float ads = Mathf.SmoothStep(0, 1, f.adsK);
            // 拔枪：从下方转上来，时长 = drawTime
            float dk = Mathf.Clamp01((Time.time - born) / Mathf.Max(.05f, w.drawTime));
            float down = (1f - dk) * (1f - dk) - .06f * Mathf.Sin(dk * Mathf.PI) * dk;   // 先快后慢，最后轻轻过冲一点（枪口微微上扬再落定）
            DrawAngle = 55f * down;
            Quaternion drawRot = Quaternion.Euler(55f * down, 0, -18f * down);
            Vector3 drawPos = new Vector3(0, -.14f * Mathf.Max(0, down), 0);
            Quaternion poseRot = Quaternion.Slerp(Quaternion.Euler(pose.euler), Quaternion.identity, ads);
            PoseAngle = Quaternion.Angle(poseRot, Quaternion.identity);
            transform.localRotation = drawRot * poseRot * Quaternion.Euler(rot * CandyFeedback.Bob);
            // 软糖样式保留第二拍，轻快样式更快回到静止位。
            float wave = CandyFeedback.Bounce(owner.sugar.ShotAge, GameSettings.Brisk) * (1-ads);
            if(Candy.On && !CandyFeedback.Calm)
                transform.localRotation *= Quaternion.Euler(-2.4f*wave,0,1.55f*wave);
            transform.localPosition = drawPos + pos * CandyFeedback.Bob;
            if(Candy.On && !CandyFeedback.Calm)
                transform.localPosition += new Vector3(.005f,-.006f,-.019f)*wave;
            SpringAngle = rot.magnitude;

            // ---- 换弹进度驱动可动件
            float p = f.IsReloading ? f.ReloadProgress : 1f;
            bool rel = f.IsReloading;
            if (!rel) { dropped = false; inBump = false; nozzleSpun = false; }
            MagOffset = 0; MagHidden = false;
            if (mag != null)
            {
                float off = 0; bool hide = false;
                if (rel && id == "FS-12") off = S(.15f, .3f, p) * (1f - S(.66f, .8f, p));             // 抽屉拉出 → 推回
                else if (rel)
                {
                    off = S(.1f, .3f, p);
                    if (p >= .3f && p < .5f) hide = true;
                    if (p >= .5f) off = 1.25f * (1f - S(.5f, .76f, p));
                    if (p >= .3f && !dropped) { dropped = true; Drop(); }
                }
                mag.localPosition = magRest + magOut * magDist * off;
                if (mag.gameObject.activeSelf == hide) mag.gameObject.SetActive(!hide);
                MagOffset = magDist * off; MagHidden = hide;
                if (rel && id != "FS-12" && p >= .76f && !inBump) { inBump = true; Impulse(2.5f, .006f, -1.5f, 0); Sfx.Ui("click", .35f, 1.25f); }
            }
            if (lid != null)
            {
                float open = 0;
                if (rel) open = 70f * S(.04f, .18f, p) * (1f - S(.8f, .92f, p));
                float pump = Time.time - lidPump; if (pump > 0 && pump < .35f) open = Mathf.Max(open, 28f * Mathf.Sin(pump / .35f * Mathf.PI));
                lid.localRotation = lidRest * Quaternion.Euler(-open, 0, 0);
                LidAngle = open;
                if (rel && p >= .92f && !inBump) { inBump = true; Impulse(3f, .008f, 2f, 0); Sfx.Play("food_bamboo_thunk", transform.position, .5f, 1.1f, 0, 8f); }
                if (rel && id == "FS-12" && Mathf.Floor(p * 12f) != Mathf.Floor(lastReloadP * 12f) && p > .32f && p < .64f && mag != null)
                    Fx.Burst(mag.position + transform.up * .06f, -transform.up, new Color(1f, .97f, .88f), 2, .8f, .03f, .25f, 1.5f, Fx.Smoke);   // 饺子一个个落进抽屉
            }
            if (slide != null)
            {
                if (rel && p >= .86f && slideLocked) { slideLocked = false; Impulse(2f, .006f, 0, 0); Sfx.Ui("click", .35f, 1.5f); }
                slideK = Mathf.MoveTowards(slideK, 0, dt * 18f);
                float back = slideLocked ? 1f : slideK;
                slide.localPosition = slideRest + Vector3.back * .022f * back;
                SlideBack = .022f * back;
            }
            if (hop != null)
            {
                hopV += (-260f * hopY - 14f * hopV) * dt; hopY += hopV * dt;
                float lift = rel ? .02f * S(.2f, .35f, p) * (1f - S(.7f, .85f, p)) : 0;
                hop.localPosition = hopRest + Vector3.up * (Mathf.Max(0, hopY) * .012f + lift);
                if (rel && Mathf.Floor(p * 10f) != Mathf.Floor(lastReloadP * 10f) && p > .35f && p < .7f)
                    Fx.Burst(hop.position + transform.up * .03f, -transform.up, new Color(1f, .96f, .82f), 2, .7f, .02f, .25f, 1.4f, Fx.Smoke);   // 爆米花倒进机器
            }
            if (nozzle != null)
            {
                if (rel && p > .8f && !nozzleSpun) { nozzleSpun = true; nozzleT += 180f; }   // 换完拧紧裱花嘴
                nozzleA = Mathf.MoveTowards(nozzleA, nozzleT, dt * 900f);
                nozzle.localRotation = nozzleRest * Quaternion.Euler(0, 0, nozzleA);
            }
            if (rel)
            {
                float fill = S(.32f, .82f, p);
                float frac = w.magazine > 0 ? Mathf.Clamp01((float)f.ammo / w.magazine) : 1f;
                if (tea != null) tea.localScale = new Vector3(teaScale.x, teaScale.y * Mathf.Max(.04f, Mathf.Lerp(frac, 1f, fill)), teaScale.z);
                if (haws != null)
                {
                    int show = Mathf.CeilToInt(Mathf.Lerp(frac, 1f, fill) * haws.Length);
                    for (int i = 0; i < haws.Length; i++) if (haws[i] != null) haws[i].gameObject.SetActive(i >= haws.Length - show);
                }
                if (spin != null && p > .3f && p < .82f) spin.Rotate(0, 0, 520f * dt, Space.Self);
            }
            lastReloadP = rel ? p : 0;
        }

        // 旧弹匣掉下去（世界空间的一份拷贝，落 0.9 s 后删掉）
        void Drop()
        {
            if (mag == null) return;
            var c = Instantiate(mag.gameObject, mag.position, mag.rotation); c.name = "掉落弹匣";
            c.transform.localScale = mag.lossyScale; c.SetActive(true);
            foreach (var col in c.GetComponentsInChildren<Collider>()) Destroy(col);
            foreach (var r in c.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var d = c.AddComponent<V28Drop>(); d.v = -transform.up * .6f + transform.right * .25f + owner.velocity * .9f; d.spin = new Vector3(Random.Range(-200, 200), 0, Random.Range(120, 260));
            V28.Drops++;
            Sfx.Ui("click", .3f, .9f);
        }
    }

    public class V28Drop : MonoBehaviour
    {
        public Vector3 v, spin; float t;
        void Update()
        {
            t += Time.deltaTime; v += Physics.gravity * Time.deltaTime;
            transform.position += v * Time.deltaTime; transform.Rotate(spin * Time.deltaTime, Space.Self);
            if (t > .9f) Destroy(gameObject);
        }
    }
}
