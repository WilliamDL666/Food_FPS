using System.Collections.Generic;
using UnityEngine;

namespace NeonSiege
{
    public class Stats
    {
        public int kills, deaths, assists, headshots, shots, hits, skillUses, skillEffective, doorsOpened, coverDestroyed, plants, defuses;
        public int chestHits, stomachHits, armHits, legHits, pierced;   // V20：部位命中、穿墙命中
        public int swallowedShots, exhaustCount;   // V22：冲刺转开火等待中按开火（吞键）次数、体力耗尽次数
        public float damage, captureTime, armorDamage;
        public void Clear() { kills = deaths = assists = headshots = shots = hits = skillUses = skillEffective = doorsOpened = coverDestroyed = plants = defuses = 0; chestHits = stomachHits = armHits = legHits = pierced = 0; swallowedShots = exhaustCount = 0; damage = captureTime = armorDamage = 0; }
        public void Add(Stats o)
        {
            kills += o.kills; deaths += o.deaths; assists += o.assists; headshots += o.headshots; shots += o.shots; hits += o.hits;
            skillUses += o.skillUses; skillEffective += o.skillEffective; doorsOpened += o.doorsOpened; coverDestroyed += o.coverDestroyed;
            plants += o.plants; defuses += o.defuses; damage += o.damage; captureTime += o.captureTime;
            chestHits += o.chestHits; stomachHits += o.stomachHits; armHits += o.armHits; legHits += o.legHits; pierced += o.pierced; armorDamage += o.armorDamage;
            swallowedShots += o.swallowedShots; exhaustCount += o.exhaustCount;
        }
    }

    [RequireComponent(typeof(CharacterController))]
    public partial class Fighter : MonoBehaviour, IDamageable
    {
        public int team, slot;
        public bool human, alive;
        public Role role;
        public HeroSpec Hero { get { return Config.Hero(role); } }
        public WeaponSpec weapon;            // bought this round (null = hero's signature weapon, used by tests)
        public int credits = Config.StartCredits, lossStreak;
        WeaponSpec builtFor;
        public WeaponSpec W { get { return weapon ?? Hero.weapon; } }

        public bool Buy(WeaponSpec w)
        {
            if (Match.I == null || w == W) return false;
            bool practice = Tutorial.Active && this == Match.I.player && Match.I.ui != null && Match.I.ui.BuyOpen;
            if (Match.I.phase != Phase.Prep && !practice) return false;
            int price = Config.Price(Hero, w);
            if (credits < price) return false;
            credits -= price; Equip(w);
            if (practice && price > 0) Tutorial.Runner.RecordPurchase();
            if (human) Sfx.Ui("confirmation", .45f, 1.1f);
            return true;
        }
        public void Equip(WeaponSpec w)
        {
            lensIndex=1;
            weapon = w; ammo = W.magazine; reloadEndAt = 0; bloom = 0; sprayShots = 0;
            drawUntil = Time.time + W.drawTime;   // V20：拔枪时间
            BuildVisuals();
        }
        public float hp = Config.MaxHp, armor = Config.MaxArmor;
        public int ammo, skillCharges;
        public float skillRechargeAt, guardUntil;
        public float foamHP, foamUntil, rushUntil, silenceUntil, pactUntil, staggerUntil, pocketAt, teaUntil;
        public bool revived41;
        public int pocket;
        public bool Silenced=>Time.time<silenceUntil;
        public float Foam=>Time.time<foamUntil?foamHP:0;
        public readonly Stats stats = new Stats();
        public readonly Stats matchStats = new Stats();
        public CharacterController cc;
        public Camera cam;
        public FighterAvatar avatar;
        public float yaw, pitch;
        public bool crouching, aiming, sprinting, grounded;
        public Vector3 velocity;
        public float revealedUntil, hiddenFromScanUntil, jammedUntil, mustardUntil;   // V23 d：mustardUntil = 在敌方芥末呛雾里
        // V18：美食大作战（食材、变身、大招……都在 FoodState 里）
        public float freezeUntil; FoodState food; bool crouchToggle;
        // V20：角色 / 枪械 / 3C
        public int armorClass = 3, helmetClass = 2, armorOverride = -1;
        public float stamina = 100f; public bool exhausted, prone; public float adsK;
        float staminaUsedAt, sprintEndedAt = -9, drawUntil, proneChangeUntil, jumpBufferedAt = -9, lastGroundedAt = -9, reloadDuration = 2f; bool wasSprinting;
        public readonly List<HitRecord> damageLog = new List<HitRecord>();
        // V22 第一期（只改表现）：状态带 / 冲刺转开火 / 死亡回顾要读的状态
        public float staminaFullAt = -100f, staminaRecoveredAt = -100f, exhaustedAt = -100f, swallowedAt = -100f, fireRevealUntil;
        bool staminaWasFull = true; float proneChangeAt = -100f, proneCamFrom = 1.62f, sprintPose; Vector3 viewExtra; Quaternion viewExtraRot = Quaternion.identity;
        public Fighter recapKiller; public float recapKillerHp, recapKillerArmor, recapDealt;
        public bool scripted;   // 测试用：玩家角色也读 bot* 输入（不读键鼠）
        public float StaminaUsedAt { get { return staminaUsedAt; } }
        public float SprintEndedAt { get { return sprintEndedAt; } }
        // 冲刺转开火的抬枪进度：冲刺结束后在本枪 sprintToFire 秒内从 0 走到 1
        public float SprintRaiseK { get { return sprinting ? 0f : W.sprintToFire <= 0f ? 1f : Mathf.Clamp01((Time.time - sprintEndedAt) / W.sprintToFire); } }
        // 所有"不能开火"等待里最慢的那一个的进度（冲刺转开火 / 拔枪 / 趴下切换），CanFireNow 为真时 = 1
        public float FireReadyK
        {
            get
            {
                if (CanFireNow) return 1f;
                if (sprinting) return 0f;
                float k = SprintRaiseK;
                if (Time.time < drawUntil) k = Mathf.Min(k, 1f - (drawUntil - Time.time) / Mathf.Max(.05f, W.drawTime));
                if (Time.time < proneChangeUntil) k = Mathf.Min(k, ProneChangeK);
                return Mathf.Clamp01(k);
            }
        }
        public float ProneChangeK { get { return Time.time >= proneChangeUntil ? 1f : Mathf.Clamp01(1f - (proneChangeUntil - Time.time) / Mathf.Max(.01f, Tune.ProneTransition)); } }
        public float ViewSprintPose { get { return sprintPose; } }
        public Vector3 ViewPivotLocal { get { return viewPivot != null ? viewPivot.localPosition : Vector3.zero; } }
        public Vector3 ViewAdsLocal { get { return viewAds; } }
        internal TreatDisplay inspection;
        internal bool Inspecting => inspection && inspection.Playing;
        public bool HasViewModel { get { return viewPivot != null; } }
        // 只因为站在焦糖火里而暴露（芥末签 / 夜鸦被动 / 大招等其它来源延长了暴露时间时为 false）
        public bool RevealedByFireOnly { get { return Revealed && fireRevealUntil >= revealedUntil - .001f; } }
        public bool Prone { get { return prone; } }
        public string MoveStateName { get { return !alive ? "阵亡" : mantling ? "翻越" : Sliding ? "滑铲" : !grounded ? "空中" : prone ? "趴下" : crouching ? "蹲下" : sprinting ? "冲刺" : aiming ? "开镜" : new Vector2(velocity.x, velocity.z).magnitude > .5f ? "行走" : "站立"; } }
        public bool leanHeadHit(Vector3 p) { return leanHead != null && leanHead.enabled && Vector3.Distance(p, leanHead.transform.position) < leanHead.radius + .05f || headBox != null && headBox.enabled && Vector3.Distance(p, headBox.transform.position) < headBox.radius + .03f && p.y > headBox.transform.position.y - .1f; }
        public bool CanFireNow { get { return Time.time >= drawUntil && Time.time - sprintEndedAt >= W.sprintToFire && Time.time >= proneChangeUntil && !sprinting; } }
        public void SetProne(bool on)
        {
            if (prone == on) return;
            if (!on && CeilingBlocked(.4f, 1.4f)) return;   // 头顶没空间站不起来
            prone = on; proneChangeUntil = Time.time + Tune.ProneTransition;
            proneChangeAt = Time.time; proneCamFrom = cam != null && human ? cam.transform.localPosition.y : camHeight;   // V22：镜头按规则时长过渡
            if (on) { crouching = false; cc.height = .7f; cc.center = new Vector3(0, .35f, 0); }
            else SetHeight(false);
        }
        // 头顶净空检查。V22 修：忽略自己身上的碰撞体 —— 头部判定球（头部判定 / 探头判定）挡住了这条射线，蹲下后永远站不起来、也就不能冲刺
        bool CeilingBlocked(float fromY, float dist)
        {
            foreach (var h in Physics.SphereCastAll(transform.position + Vector3.up * fromY, .3f, Vector3.up, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.distance <= 0f && h.point == Vector3.zero) continue;   // 起点就重叠的（和 SphereCast 的规则一致）
                if (h.collider.transform.IsChildOf(transform)) continue;
                return true;
            }
            return false;
        }
        public FoodState Food { get { if (food == null) { food = GetComponent<FoodState>() ?? gameObject.AddComponent<FoodState>(); food.f = this; } return food; } }
        public bool FoodAim { get { return ToonAssets.Available && aiming && adsK > .85f; } }
        public void Freeze(float t) { freezeUntil = Mathf.Max(freezeUntil, Time.time + t); }
        public float lastDamageAt; public Vector3 lastDamageFrom; public float lastArmorBreakAt = -10;
        public readonly CandyFeedback sugar = new CandyFeedback();
        public float hitMarkerUntil; public bool hitMarkerKill, hitMarkerHead; public float armorBreakMarkAt = -10; float fovKick, lastPulse;
        internal float VisualPulse => lastPulse;
        // V23：大招 / 技能的镜头反馈（轻微点头 + 视野脉冲 + 震动），幅度统一乘 Tune.ShakeScale（设置里的"镜头震动幅度"）；AI 不做
        float ultFov; public float UltFovPulse { get { return ultFov; } }
        public void ViewNudge(float pitchDeg, float fovAdd, float shake)
        {
            if (!human) return;
            punchPitch -= pitchDeg * Tune.ShakeScale; ultFov = Mathf.Max(ultFov, fovAdd * Tune.ShakeScale);
            if (shake > 0) Fx.shake = Mathf.Max(Fx.shake, shake);   // Fx.shake 在应用时已乘 ShakeScale
        }
        public float killBannerUntil; public string killBanner = "";
        public Fighter lastVictim; public bool lastKillHead; public int roundKills; public float hitPunchAt = -10;
        public float lastShotAt = -10f, lastSeenByEnemyAt = -10f;
        public float shieldActiveUntil, dashUntil, aimRecoveryUntil;
        public Vector3 lastDashDir = Vector3.forward;   // V22 第三期：可乐弹射沿冲刺方向飞
        public Interactable usingInteract;
        public bool UseHeld;   // V21：本帧是否按住 G（食材"按住才捡"用）
        public bool bombBusy;            // planting / defusing — locks movement
        public string routeName = "";
        public readonly Dictionary<Fighter, float> damagedBy = new Dictionary<Fighter, float>();
        public bool IsAttacker { get { return Match.I != null && team == Match.I.AttackingTeam; } }

        // Bot input (set every frame by Bot)
        public Vector3 botMove; public bool botSprint, botCrouch, botTrigger, botAim, botJump, botUse;
        public bool scriptUse;   // test harness: hold E regardless of input source

        float verticalSpeed, nextShotAt, reloadEndAt, bloom, footstepAt;
        int burstLeft; float nextBurstAt; bool triggerWasHeld;
        float camHeight = 1.62f, viewBob, punchPitch, punchYaw;
        Transform viewPivot, viewGun, muzzle, ejectPort, bolt; Light muzzleLight; Renderer muzzleFlash; GunParts viewParts;
        Vector3 viewHip = new Vector3(.19f, -.2f, .36f), viewAds = new Vector3(0, -.115f, .26f);
        float viewKick, boltKick; Vector3 viewSway;
        public float mouseSensitivity = 2.0f;
        public bool adsToggle;            // V4：右键切换开镜
        float aimedAt = -1;
        // 甜品镜片使用每位玩家自己的档位，切换外观时回到默认倍率。
        int lensIndex=1;
        internal int LensIndex=>lensIndex;
        internal bool HasCandyLens=>human && W.id=="DMR-3" && Candy.On;
        internal float LensZoom=>HasCandyLens && lensIndex!=1?(lensIndex==0?2f:6f):W.adsZoom;
        internal bool StepLens(int direction,bool cycle=false)
        {
            var m=Match.I;
            if(!HasCandyLens||!alive||!aiming||adsK<.6f||direction==0||!m||!m.ui||m.ui.HudOverlayOpen||
                m.ui.Blocking||CamView.Active||Skills.Previewing(this)||Time.timeScale<=0)return false;
            int next=cycle?(lensIndex+1)%3:Mathf.Clamp(lensIndex+(direction>0?1:-1),0,2);
            if(next==lensIndex)return false;
            lensIndex=next;
            if(!scripted)Sfx.Ui("food_treat_chime",.19f,.82f+.14f*lensIndex);
            return true;
        }
        public bool Scoped { get { return aiming && W.sight == "scope" && aimedAt > 0 && Time.time - aimedAt > .12f; } }

        public bool IsReloading { get { return reloadEndAt > 0; } }
        public float ReloadProgress { get { return IsReloading ? 1f - (reloadEndAt - Time.time) / Mathf.Max(.05f, reloadDuration) : 0f; } }
        public Vector3 Eye { get { return transform.position + Vector3.up * camHeight + LeanOffset; } }
        // V13：Q/E 探头 —— 头和枪向侧面探出 0.38 m 并倾斜 14°，身体留在掩体后
        public float lean; public int botLean;   // -1 左 · 0 · +1 右
        public Vector3 LeanOffset { get { return transform.right * (lean * .38f) + Vector3.down * (Mathf.Abs(lean) * .06f); } }
        SphereCollider leanHead, headBox;
        void UpdateLean(int want)
        {
            if (sprinting || Sliding || mantling || !grounded || bombBusy) want = 0;
            if (want != 0)
            {
                // don't lean the head into a wall
                Vector3 side = transform.right * want;
                if (Physics.SphereCast(transform.position + Vector3.up * camHeight, .15f, side, out RaycastHit wallHit, .45f, ~0, QueryTriggerInteraction.Ignore) && wallHit.collider.GetComponentInParent<Fighter>() == null) want = 0;
            }
            lean = Mathf.MoveTowards(lean, want, Time.deltaTime * 6f);
            if (leanHead == null)
            {
                var hg = new GameObject("探头判定"); hg.transform.SetParent(transform, false);
                leanHead = hg.AddComponent<SphereCollider>(); leanHead.radius = .2f;
                Physics.IgnoreCollision(cc, leanHead);
            }
            leanHead.enabled = Mathf.Abs(lean) > .2f;
            leanHead.transform.localPosition = new Vector3(lean * .38f, camHeight - Mathf.Abs(lean) * .06f, 0);
            // V20：统一的头部判定球（所有干员一样，和帽子 / 外观无关），跟着姿态上下移动
            if (headBox == null)
            {
                var hb = new GameObject("头部判定"); hb.transform.SetParent(transform, false);
                headBox = hb.AddComponent<SphereCollider>(); headBox.radius = .2f;
                Physics.IgnoreCollision(cc, headBox);
            }
            headBox.enabled = alive && Mathf.Abs(lean) <= .2f;
            headBox.transform.localPosition = new Vector3(0, prone ? .52f : crouching ? 1.1f : 1.65f, prone ? .25f : 0f);
        }
        public Vector3 Chest { get { return transform.position + Vector3.up * (prone ? .4f : crouching ? .9f : 1.32f); } }
        public Vector3 Head { get { return transform.position + Vector3.up * (prone ? .6f : crouching ? 1.15f : 1.72f); } }
        public Vector3 AimDir { get { return Quaternion.Euler(pitch, yaw, 0) * Vector3.forward; } }
        public bool Dashing { get { return Time.time < dashUntil; } }
        public bool ShieldUp { get { return Time.time < shieldActiveUntil; } }
        public bool Revealed { get { return Time.time < revealedUntil && Time.time >= hiddenFromScanUntil; } }

        public void Init(int t, bool isHuman, Role r, int s)
        {
            team = t; human = isHuman; role = r; slot = s;
            if (ToonAssets.Available)
            {
                Food.f=this;
                if(!GetComponent<StreetHistory>())gameObject.AddComponent<StreetHistory>();
            }
            cc = GetComponent<CharacterController>();
            cc.height = 1.92f; cc.radius = .4f; cc.center = new Vector3(0, .96f, 0); cc.stepOffset = .45f; cc.slopeLimit = 45;
            if (human)
            {
                cam = Camera.main;
                if (cam == null) { cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; }
                if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
                cam.nearClipPlane = .02f; cam.fieldOfView = GameSettings.Fov; cam.allowHDR = true;
                cam.renderingPath = RenderingPath.DeferredShading;
                AttachCamera();
            }
            BuildVisuals();
        }

        // The scene owns the camera and listener. Only the first-person rig belongs to this roster.
        internal void RetireFromMatch()
        {
            if (usingInteract != null) usingInteract.Release(this);
            if (grenadeArc) Destroy(grenadeArc.gameObject);
            if (human && cam)
            {
                cam.transform.SetParent(null, true);
                ReleaseView();
                if (viewPan) { viewPan.gameObject.SetActive(false); Destroy(viewPan.gameObject); }
            }
            alive=false;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
        internal void LeaveLobbyView()
        {
            // Lobby flyover writes world coordinates. Start the next frame at eye height.
            camHeight=1.62f;
            AttachCamera();
            if (cam) cam.fieldOfView=GameSettings.Fov;
            SetViewModelVisible(true);
        }
        public void AttachCamera()
        {
            if (cam == null) return;
            cam.transform.SetParent(transform, false);
            cam.transform.localPosition = new Vector3(0, camHeight, 0);
            cam.transform.localRotation = Quaternion.identity;
        }

        public void BuildVisuals()
        {
            if (avatar != null) Destroy(avatar.transform.parent != null ? avatar.transform.parent.gameObject : avatar.gameObject);
            avatar = FighterAvatar.Create(this, !human);
            if (human) BuildViewModel();
            builtFor = W;
        }

        // V12：FPSSample 第一人称手臂 + 武器（真实持枪、换弹、开镜、冲刺动画）
        public FPSViewModel fpsView;
        void SetFlashTint(Renderer target, Color color)
        {
            muzzleFlash = target;
            muzzleFlash.sharedMaterial = Fx.Additive;
            var block = new MaterialPropertyBlock();
            block.SetColor("_TintColor", color);
            muzzleFlash.SetPropertyBlock(block);
        }
        void ReleaseView()
        {
            if (viewPivot) { viewPivot.gameObject.SetActive(false); Destroy(viewPivot.gameObject); }
        }

        void BuildViewModel()
        {
            inspection=null;
            ReleaseView();
            viewPivot = new GameObject("第一人称武器").transform;
            viewPivot.SetParent(cam.transform, false);
            fpsView = FPSAssets.Available && !ToonAssets.Available ? FPSViewModel.Create(this, viewPivot) : null;
            if (fpsView != null)
            {
                viewHip = new Vector3(.01f, -.035f, .07f); viewAds = new Vector3(0, -.01f, .04f); viewPivot.localPosition = viewHip;   // push the arms a little forward/down so the stock stays out of the face
                viewGun = fpsView.transform;
                viewParts = new GunParts { muzzle = fpsView.muzzle, eject = fpsView.slide, laser = fpsView.muzzle };
                muzzle = fpsView.muzzle != null ? fpsView.muzzle : fpsView.gun; ejectPort = fpsView.slide; bolt = null;
                muzzleLight = muzzle.gameObject.AddComponent<Light>(); muzzleLight.type = LightType.Point; muzzleLight.range = 5;
                muzzleLight.color = new Color(1f, .8f, .5f); muzzleLight.intensity = 0; muzzleLight.shadows = LightShadows.None;
                var fl = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(fl.GetComponent<Collider>());
                fl.transform.SetParent(muzzle, false); fl.transform.localScale = Vector3.one * (W.muzzleDevice == "suppressor" ? .08f : .2f);
                SetFlashTint(fl.GetComponent<Renderer>(), new Color(1f, .75f, .4f));
                muzzleFlash.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; muzzleFlash.enabled = false;
                return;
            }
            viewHip = ToonAssets.Available ? new Vector3(.2f, -.2f, .42f) : new Vector3(.19f, -.2f, .36f);
            viewPivot.localPosition = viewHip;
            viewGun = GunModel.Create(W, out viewParts, Hero.tint, true);
            viewGun.SetParent(viewPivot, false);
            if(human && ToonAssets.Available)inspection=viewGun.GetComponentInChildren<TreatDisplay>();
            var vAnim = viewGun.GetComponent<FoodGunAnim>(); if (vAnim != null) vAnim.owner = this;
            viewHip = V28.Seat(this, viewGun, viewHip); viewPivot.localPosition = viewHip;   // V28：分枪构图 + 后坐弹簧 / 拔枪 / 换弹可动件
            if (viewParts.arms != null) FighterAvatar.TintFPArms(viewParts.arms, Config.TeamColor(team), Hero.tint);   // V22：袖子 = 队伍色，罗纹袖口 = 英雄色
            if (ToonAssets.Available && viewPan == null)   // V17：近战改成平底锅
            {
                var pf = Resources.Load<GameObject>("Toon/FoodGuns/Pan");
                if (pf != null)
                {
                    viewPan = Instantiate(pf, viewPivot.parent, false).transform; viewPan.name = "平底锅";
                    foreach (var r in viewPan.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    viewPan.gameObject.SetActive(false);
                }
            }
            foreach (var r in viewGun.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            muzzle = viewParts.muzzle; ejectPort = viewParts.eject; bolt = viewParts.bolt;
            viewAds = -viewParts.sightLocal + new Vector3(0, 0, W.sight == "scope" ? .2f : .26f);
            muzzleLight = muzzle.gameObject.AddComponent<Light>(); muzzleLight.type = LightType.Point; muzzleLight.range = 5;
            muzzleLight.color = Color.Lerp(Hero.tint, new Color(1f, .8f, .5f), .5f); muzzleLight.intensity = 0; muzzleLight.shadows = LightShadows.None;
            var flash = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(flash.GetComponent<Collider>());
            flash.transform.SetParent(muzzle, false); flash.transform.localScale = Vector3.one * (W.muzzleDevice == "suppressor" ? .08f : .2f);
            SetFlashTint(flash.GetComponent<Renderer>(), Color.Lerp(Hero.tint, new Color(1f, .75f, .4f), .6f));
            muzzleFlash.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; muzzleFlash.enabled = false;
        }

        public void ChangeRole(Role r)
        {
            role = r; ammo = W.magazine; skillCharges = Hero.skill.maxCharges; skillRechargeAt = 0;
            BuildVisuals();
        }

        public void Respawn(Vector3 pos, float faceYaw)
        {
            // survivors keep their gun; the fallen start the next round with the free pistol
            bool survived = alive;
            if (Match.I != null && Match.I.testMode) weapon = null;
            else if (!survived || weapon == null) weapon = Config.Pistol;
            cc.enabled = false; transform.position = pos; cc.enabled = true;
            yaw = faceYaw; pitch = 0; transform.rotation = Quaternion.Euler(0, yaw, 0);
            alive = true; hp = Config.MaxHp; armor = Config.MaxArmor; ammo = W.magazine; skillCharges = Hero.skill.maxCharges; skillRechargeAt = 0; guardUntil = 0;
            reloadEndAt = 0; bloom = 0; verticalSpeed = 0; velocity = Vector3.zero; mantling = false; slideUntil = 0; recoilDebt = 0; landDip = 0; lean = 0; botLean = 0; grenades = 1; sprayShots = 0; meleeUntil = 0; crouching = aiming = sprinting = false; adsToggle = false;
            revealedUntil = hiddenFromScanUntil = jammedUntil = shieldActiveUntil = dashUntil = aimRecoveryUntil = mustardUntil = 0;
            foamHP=foamUntil=rushUntil=silenceUntil=pactUntil=staggerUntil=pocketAt=teaUntil=0; pocket=0;
            damagedBy.Clear(); usingInteract = null; burstLeft = 0; bombBusy = false; roundKills = 0;
            stats.Clear();
            if (avatar != null) avatar.Revive();
            if (builtFor != W) BuildVisuals();
            if (human) { AttachCamera(); if (viewPivot != null) viewPivot.gameObject.SetActive(true); }
            prone = false; SetHeight(false); freezeUntil = 0;
            // 复活时同时清除上次移动指令，否则下一次取输入时会重新蹲下。
            botMove=Vector3.zero;
            botCrouch=botSprint=botJump=botUse=false;
            lensIndex=1;
            stamina = Tune.StaminaMax; exhausted = false; adsK = 0; damageLog.Clear(); drawUntil = 0; proneChangeUntil = 0;
            sugar.Clear(); hitMarkerUntil=killBannerUntil=0; armorBreakMarkAt=-10;
            staminaWasFull = true; staminaFullAt = staminaRecoveredAt = exhaustedAt = swallowedAt = -100f; fireRevealUntil = 0; sprintPose = 0; recapKiller = null;
            armorClass = armorOverride >= 0 ? armorOverride : Hero.armorClass; helmetClass = armorOverride >= 0 ? armorOverride : Hero.helmetClass;
            if (ToonAssets.Available) Food.OnRespawn();
        }

        void SetHeight(bool crouch)
        {
            crouching = crouch;
            cc.height = crouch ? 1.28f : 1.92f; cc.center = new Vector3(0, cc.height / 2, 0);
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            if(inspection)inspection.ResetView();
            if (!alive || Match.I == null) return;
            bool canAct = Match.I.CanAct;
            bool frozen = Match.I.phase == Phase.RoundEnd || Match.I.phase == Phase.MatchEnd || (human && Match.I.ui != null && Match.I.ui.Blocking) || (human && CamView.Active);   // V25：看监控时不能动
            if (IsReloading && Time.time >= reloadEndAt) { ammo = W.magazine; reloadEndAt = 0; }
            if (skillCharges < Hero.skill.maxCharges && Match.I.CanAct)
            {
                if (skillRechargeAt <= 0) skillRechargeAt = Time.time + Hero.skill.cooldown;
                else if (Time.time >= skillRechargeAt)
                {
                    skillCharges++; skillRechargeAt = skillCharges < Hero.skill.maxCharges ? Time.time + Hero.skill.cooldown : 0;
                    if (human) Sfx.Ui("maximize", .35f, 1.5f);
                }
            }
            bloom = Mathf.MoveTowards(bloom, 0, Time.deltaTime * (W.maxBloom > 0 ? W.maxBloom * 2.2f : 1));

            Vector3 wish = Vector3.zero; bool wantSprint = false, wantCrouch = false, jump = false, trigger = false, ads = false, use = false;
            if (!frozen)
            {
                if (human && !scripted)
                {
                    if(aiming && HasCandyLens && !Input.GetMouseButtonDown(1))
                    {
                        float wheel=Input.mouseScrollDelta.y;
                        if(Input.GetKeyDown(KeyCode.J))StepLens(1,true);
                        else if(Mathf.Abs(wheel)>.001f)StepLens(wheel>0?1:-1);
                    }
                    mouseSensitivity = GameSettings.Sensitivity;
                    if (Cursor.lockState == CursorLockMode.Locked)
                    {
                        // V20：开镜灵敏度按视野换算（屏幕中心手感一致），再乘玩家设置的倍率
                        float adsMul = adsK > .01f ? Mathf.Lerp(1f, Mathf.Tan(GameSettings.Fov / LensZoom * .5f * Mathf.Deg2Rad) / Mathf.Tan(GameSettings.Fov * .5f * Mathf.Deg2Rad) * GameSettings.AdsSensitivity, adsK) : 1f;
                        float my = Input.GetAxis("Mouse Y") * mouseSensitivity * adsMul;
                        yaw += Input.GetAxis("Mouse X") * mouseSensitivity * adsMul;
                        pitch = Mathf.Clamp(pitch - my, -85, 85);
                        if (my < 0) recoilDebt = Mathf.Max(0, recoilDebt + my);   // player pulled down: they compensated themselves
                    }
                    float x = Input.GetAxisRaw("Horizontal"), z = Input.GetAxisRaw("Vertical");
                    wish = Quaternion.Euler(0, yaw, 0) * new Vector3(x, 0, z);
                    wantSprint = Input.GetKey(KeyCode.LeftShift) && z > .1f;
                    if (Tune.CrouchHold) wantCrouch = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
                    else { if (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.C)) crouchToggle = !crouchToggle; wantCrouch = crouchToggle; }
                    if (Input.GetKeyDown(KeyCode.Z) && grounded && !mantling) { SetProne(!prone); crouchToggle = false; }   // V20：Z 趴下 / 起身
                    jump = Input.GetKeyDown(KeyCode.Space);
                    trigger = Input.GetMouseButton(0) && canAct;
                    if (Input.GetMouseButtonDown(1) && !Skills.Previewing(this)) { adsToggle = !adsToggle; if (adsToggle) Sfx.Ui("click", .25f, 1.6f); }
                    if (wantSprint && wish.sqrMagnitude > .1f) adsToggle = false;
                    ads = Tune.AdsHold ? Input.GetMouseButton(1) && !Skills.Previewing(this) : adsToggle;
                    use = (Input.GetKey(KeyCode.G) || scriptUse) && (canAct || (TwinWard.Active && Match.I.phase==Phase.Prep));
                    if (Input.GetKeyDown(KeyCode.R)) Reload();
                    UpdateLean((Input.GetKey(KeyCode.E) ? 1 : 0) - (Input.GetKey(KeyCode.Q) ? 1 : 0));
                    if (canAct && grenades > 0 && Input.GetKey(KeyCode.Alpha4)) PreviewGrenade(true);
                    if (Input.GetKeyUp(KeyCode.Alpha4)) { PreviewGrenade(false); if (canAct && grenades > 0) ThrowGrenade(Grenade.HumanVelocity(this)); }
                    if (canAct && Input.GetKeyDown(KeyCode.V)) Melee();
                    if (canAct && Input.GetMouseButtonDown(2)) Pings.FromAim(this);   // V22 第三期：中键团队标记（敌人 / 这里 / 这儿能联动）
                    if (ToonAssets.Available)
                    {
                        if (canAct && Input.GetKeyDown(KeyCode.K)) { if(Crossroads.Five)MarketKit.Use(this);else Signature.Board(this); }
                        if (canAct && Input.GetKeyDown(KeyCode.X)) Food.TryUlt();   // V18：大招
                        if (Input.GetKeyDown(KeyCode.Alpha1)) Food.Emote("Wave");    // 表情
                        if (Input.GetKeyDown(KeyCode.Alpha2)) Food.Emote("Yes");
                        if (Input.GetKeyDown(KeyCode.Alpha3)) Food.Emote("No");
                    }
                    Skills.HumanInput(this, canAct);
                }
                else
                {
                    wish = botMove; wantSprint = botSprint; wantCrouch = botCrouch; jump = botJump; trigger = botTrigger && canAct; ads = botAim; use = (botUse || scriptUse) && (canAct || (TwinWard.Active && Match.I.phase==Phase.Prep));
                    botJump = false;
                    UpdateLean(botLean);
                }
            }
            HandleUse(use);
            if (bombBusy || usingInteract != null) { wish = Vector3.zero; trigger = false; }
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (prone && (jump || wantSprint && wish.sqrMagnitude > .1f)) { SetProne(false); jump = false; }   // 跳 / 冲刺会起身
            if (prone) wantCrouch = false;
            if (wantCrouch != crouching && grounded && !Dashing && !prone)
            {
                if (wantCrouch || !CeilingBlocked(.5f, 1.2f))
                    SetHeight(wantCrouch);
            }
            // Slide: crouch while sprinting. Mantle: jump into a ledge between 0.55 m and 2 m.
            if (human && !frozen && wantCrouch && sprinting && grounded && !Sliding && Time.time >= slideReadyAt && !bombBusy) StartSlide();
            if (Sliding && jump) slideUntil = 0;
            if (human && !frozen && jump && !mantling && TryMantle()) jump = false;
            if (mantling) { UpdateMantle(); wish = Vector3.zero; trigger = false; jump = false; }
            bool wasAiming = aiming;
            aiming = ads && !Dashing && !IsReloading && grounded && !bombBusy && !Sliding && !mantling && Time.time >= proneChangeUntil;
            if (aiming && !wasAiming) aimedAt = Time.time;
            if (!aiming) aimedAt = -1;
            if (human && (IsReloading || bombBusy || Dashing)) adsToggle = false;
            sprinting = wantSprint && !aiming && (!crouching || Sliding) && !trigger && wish.sqrMagnitude > .1f && !ShieldUp && !mantling && !prone && !exhausted && stamina > 0;
            // V20：体力 —— 冲刺消耗，停下一会儿后恢复；耗尽后要恢复到一定值才能再冲刺
            if (sprinting && !Sliding) { stamina = Mathf.Max(0, stamina - Tune.SprintDrain * (Time.time < mustardUntil ? Config.MustardSprintDrain : 1f) * Time.deltaTime); staminaUsedAt = Time.time; if (stamina <= 0) { if (!exhausted) { stats.exhaustCount++; exhaustedAt = Time.time; } exhausted = true; } }
            else if (Time.time - staminaUsedAt > Tune.RegenDelay) stamina = Mathf.Min(Tune.StaminaMax, stamina + Tune.StaminaRegen * Time.deltaTime);
            if (exhausted && stamina >= Tune.ExhaustRecover) { exhausted = false; staminaRecoveredAt = Time.time;
                if(human && ToonAssets.Available) Sfx.Ui("food_sugar_ready",.36f); }   // V22：过线那一刻状态带闪一下
            bool staminaFull = stamina >= Tune.StaminaMax - .5f;
            if (staminaFull && !staminaWasFull) staminaFullAt = Time.time;   // 回满后 HudStaminaFade 秒淡出
            staminaWasFull = staminaFull;
            if (wasSprinting && !sprinting) sprintEndedAt = Time.time;
            wasSprinting = sprinting;
            // V20：开镜有时间（受负重影响），散布、视野都按开镜进度过渡
            float adsT = Mathf.Max(.03f, Ballistics.AdsTime(this));
            adsK = Mathf.MoveTowards(adsK, aiming ? 1f : 0f, Time.deltaTime / (aiming ? adsT : adsT * .7f));
            Move(wish, jump);
            if (Dashing) trigger = false;
            HandleTrigger(trigger);
            if(inspection)inspection.Tick(this,frozen||trigger||ads||use||Time.time<meleeUntil);
            if (human) UpdateView();
        }

        void Move(Vector3 wish, bool jump)
        {
            if (Dashing || mantling) return;
            float speed = sprinting ? Config.SprintSpeed : prone ? Tune.ProneSpeed : crouching ? Config.CrouchSpeed : Config.WalkSpeed;
            if (!prone && Signature.Driving(this)) speed *= 1.48f;
            if (aiming) speed *= Mathf.Lerp(1f, Tune.AdsMoveMul, adsK);
            if(Time.time<rushUntil)speed*=1.32f;
            else if(Time.time<teaUntil)speed*=1.15f;
            speed *= W.moveMultiplier * Ballistics.WeightSpeedMul(this);
            if (Time.time < proneChangeUntil) speed *= .2f;
            if (ShieldUp) speed *= Config.ShieldMoveMultiplier;
            if (ShieldWall.Docked.Count > 0 && ShieldWall.InCurtain(transform.position)) speed *= Config.ShieldDockPassSlow;   // V22 第三期：穿过果冻门帘时变慢
            if (Time.time < jammedUntil) speed *= Config.NoiseSlow;
            if (Time.time < mustardUntil) speed *= Config.MustardSlow;   // V23 d：芥末呛雾减速
            if (Time.time < creamUntil) speed *= .85f;
            if (ToonAssets.Available) speed *= Food.SpeedMul();
            if (Time.time < freezeUntil) speed *= .1f;   // 被冰淇淋冻住
            int sauce = grounded ? SauceZone.At(transform.position) : SauceZone.None;
            if (sauce == SauceZone.Chocolate) speed *= .7f;   // V17：巧克力酱黏脚
            else if (sauce == SauceZone.Butter) speed *= 1.1f;
            if (Match.I.BombCarrier == this) speed *= .96f;
            speed *= V24.SpeedMul(this);   // V24：果冻挂身 ×0.85 / 队友气泡带 ×1.1
            Vector3 target = Vector3.ClampMagnitude(wish, 1f) * speed;
            float accel = grounded ? (sauce == SauceZone.Butter ? (SauceZone.SlickAt(transform.position) ? 2f : 4.5f) : Tune.Accel) : Tune.AirAccel;   // 黄油地面打滑
            accel *= V24.AccelMul(this);   // V24：可乐水洼 / 冰面 / 红油 / 奶油滑地
            Vector3 planar = new Vector3(velocity.x, 0, velocity.z);
            // 弹射板飞行中保持惯性（不按方向键就不减速），保证能落到高台上
            if (launched && !grounded) { if (wish.sqrMagnitude > .01f) planar = Vector3.MoveTowards(planar, planar + target * .25f, 2f * Time.deltaTime); }
            else planar = Vector3.MoveTowards(planar, target, accel * Time.deltaTime);
            if (Sliding && grounded)
            {
                float k = Mathf.Clamp01((slideUntil - Time.time) / .8f);
                Vector3 steer = Vector3.ClampMagnitude(wish, 1f) * .25f;
                planar = (slideDir + steer).normalized * Mathf.Lerp(Config.WalkSpeed * .8f, slideSpeed, Mathf.Sqrt(k));
            }
            grounded = cc.isGrounded;
            if (grounded) lastGroundedAt = Time.time;
            if (jump) jumpBufferedAt = Time.time;   // V20：输入缓冲 + 离地宽限
            if (grounded && verticalSpeed < 0) verticalSpeed = -2f;
            bool canJump = (grounded || Time.time - lastGroundedAt < Tune.CoyoteTime) && verticalSpeed <= 0 && !crouching && !prone && !bombBusy && stamina >= Tune.JumpCost * .5f;
            if (Time.time - jumpBufferedAt < Tune.JumpBuffer && canJump)
            {
                verticalSpeed = Tune.JumpSpeed; jumpBufferedAt = -9; lastGroundedAt = -9;
                stamina = Mathf.Max(0, stamina - Tune.JumpCost); staminaUsedAt = Time.time;
            }
            verticalSpeed = V24.Vertical(this, verticalSpeed);   // V24：= 原来的 "-= Gravity * dt"；被可乐托起时改成托举 / 悬浮 / 羽毛缓降
            if(Signature.Live.Count>0&&!bombBusy&&!prone&&!mantling)planar=Signature.Flow(this,planar,wish);
            velocity = planar + Vector3.up * verticalSpeed;
            var flags = cc.Move(velocity * Time.deltaTime);
            if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0) verticalSpeed = 0;
            bool wasGrounded = grounded;
            grounded = cc.isGrounded;
            if (grounded && verticalSpeed <= 0) launched = false;
            if (!wasGrounded && grounded && human) { landDip = Mathf.Clamp(-verticalSpeedBeforeLand * .012f, .02f, .12f); punchPitch += 1.5f + landDip * 10f; Footstep(.45f, .8f); }
            if (!grounded) verticalSpeedBeforeLand = verticalSpeed;
            if (grounded && planar.magnitude > 3.2f && !crouching && Time.time >= footstepAt)
            {
                footstepAt = Time.time + (sprinting ? .32f : .42f);
                Footstep(human ? .25f : .6f, sprinting ? 1.05f : .95f);
            }
        }

        public void ApplyDash(Vector3 delta) { cc.Move(delta); }
        float verticalSpeedBeforeLand;
        Vector3 ultCamOff;
        // V24：大招特写期间让自己的身体可见（第一人称平时只投影子）
        public void ShowSelf(float secs) { if (avatar != null) avatar.ShowFor(secs); }

        // Surface-aware footsteps: metal floors / plates ring, everything else is concrete.
        void Footstep(float vol, float pitchMul)
        {
            string group = "footstep_concrete"; float pitchK = 1f;
            if (Physics.Raycast(transform.position + Vector3.up * .3f, Vector3.down, out RaycastHit h, .8f, ~0, QueryTriggerInteraction.Ignore))
            {
                var r = h.collider.GetComponent<Renderer>();
                string m = r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "";
                if (m.Contains("Metal") || m.Contains("Plate") || m.Contains("Sheet") || m.Contains("Corrugated") || m.Contains("Rusty")) { group = "impactMetal_light"; pitchK = 1.35f; vol *= .55f; }
            }
            if (PopcornCrackle.Masks(transform.position)) vol *= .25f;   // V24：爆米花噼啪声盖住脚步
            Sfx.Play(group, transform.position, vol, pitchMul * pitchK, human ? 0f : 1f, 28f);
        }

        // Raycast that ignores this fighter and other fighters.
        bool EnvCast(Vector3 o, Vector3 d, float len, out RaycastHit best)
        {
            best = default; bool any = false;
            foreach (var h in Physics.RaycastAll(o, d, len, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(transform) || h.collider.GetComponentInParent<Fighter>() != null) continue;
                if (!any || h.distance < best.distance) { best = h; any = true; }
            }
            return any;
        }

        public void ThrowGrenade(Vector3 velocity)
        {
            if (grenades <= 0 || !alive) return;
            grenades--;
            Grenade.Throw(this, velocity);
            if (Match.I != null) Match.I.Feed(Config.TeamName(team) + " " + Hero.name + " 投出了手雷", new Color(1f, .6f, .3f));
        }

        void PreviewGrenade(bool on)
        {
            if (!on) { if (grenadeArc != null) grenadeArc.enabled = false; return; }
            if (grenadeArc == null)
            {
                grenadeArc = new GameObject("手雷轨迹").AddComponent<LineRenderer>();
                grenadeArc.material = Fx.Additive; grenadeArc.startWidth = .04f; grenadeArc.endWidth = .02f;
                grenadeArc.startColor = grenadeArc.endColor = new Color(1f, .55f, .2f, .8f);
                grenadeArc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            grenadeArc.enabled = true;
            var pts = new List<Vector3>(); Vector3 pos = Eye + AimDir * .5f + Vector3.down * .15f, v = Grenade.HumanVelocity(this);
            pts.Add(pos);
            for (int i = 0; i < 60; i++)
            {
                Vector3 next = pos + v * .04f; v += Physics.gravity * .04f;
                if (Physics.Linecast(pos, next, out RaycastHit h, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(transform)) { pts.Add(h.point); break; }
                pts.Add(next); pos = next;
            }
            grenadeArc.positionCount = pts.Count; grenadeArc.SetPositions(pts.ToArray());
        }

        // 枪托近战：1.9 m 内 55 伤害，从背后打 120（背刺）
        public bool Melee()
        {
            if (Time.time < meleeReadyAt || !alive) return false;
            meleeReadyAt = Time.time + .75f; meleeUntil = Time.time + .3f;
            Sfx.Play("impactGeneric_light", transform.position, .4f, .7f, human ? 0f : 1f, 15f);
            Fighter best = null; float bestD = 1.9f;
            foreach (var e in Match.I.fighters)
            {
                if (!e.alive || e.team == team) continue;
                Vector3 to = e.Chest - Eye; float d = to.magnitude;
                if (d > bestD || Vector3.Angle(AimDir, to) > 35f) continue;
                if (!Skills.SightClear(Eye, e.Chest, e)) continue;
                best = e; bestD = d;
            }
            if (best == null) { if (ToonAssets.Available) StreetToy.Slap(this); return false; }   // V44：没拍到人就拍陈列
            bool back = Vector3.Angle(best.transform.forward, transform.forward) < 60f;
            float dmg = back ? 120f : 55f;
            DamageCtx.Set(DamageKind.Melee, ToonAssets.Available ? (back ? "平底锅背刺" : "平底锅") : (back ? "背刺" : "枪托近战"));
            bool killed = best.ReceiveDamage(dmg, this, transform.position, false);
            Sfx.Play(ToonAssets.Available ? "food_bonk" : "impactPunch_heavy", best.Chest, 1f, back ? .8f : 1f, human ? 0f : 1f, 20f);
            if (HitFeel.On)
            {
                var hitAt = best.Chest - transform.forward * .2f;
                SugarBits.Rays(hitAt, -transform.forward, back ? 12 : 9, back ? .8f : .6f, .2f, back ? HitFeel.Gold : HitFeel.Berry);
                SugarBits.Fly(Bit.Star, hitAt, Vector3.up - transform.forward * .4f, back ? 6 : 4, 4.6f, .15f, .8f, HitFeel.Gold); Sfx.Play("food_hit_pan", best.Chest, .8f, back ? .9f : 1f, human ? 0f : 1f, 25f);
                if (human) { punchRoll -= 3.2f * HitFeel.Power; HitFeel.Stop(killed ? HitFeel.Beat.MeleeKill : HitFeel.Beat.Melee); }
            }
            else Fx.Burst(best.Chest, -transform.forward, new Color(1f, .2f, .15f), 14, 3f, .06f, .3f, .8f);
            if (human)
            {
                hitMarkerUntil = Time.time + (killed ? .4f : .2f); hitMarkerHead = back; hitMarkerKill = killed; hitPunchAt = Time.time;
                Fx.AddNumber(best.Chest, dmg, back, false, killed, best); punchPitch -= 3f; Fx.shake = Mathf.Max(Fx.shake, .25f);
                if (killed) { killBanner = (back ? "背刺击杀 " : "近战击杀 ") + best.Hero.name; killBannerUntil = Time.time + 2.2f; lastVictim = best; lastKillHead = back; roundKills++; }
            }
            return true;
        }

        public void StartSlide()
        {
            Vector3 flat = new Vector3(velocity.x, 0, velocity.z);
            slideDir = flat.sqrMagnitude > .5f ? flat.normalized : transform.forward;
            slideSpeed = Mathf.Max(flat.magnitude, Config.SprintSpeed) * 1.3f;
            slideUntil = Time.time + .8f; slideReadyAt = Time.time + 1.1f;
            if (!crouching) SetHeight(true);
            Sfx.Play("impactGeneric_light", transform.position, .5f, .55f, 0f); fovKick += 2f;
        }
        public bool DebugMantle() { return TryMantle(); }
        public void StopMantle() { if (mantling) { mantling = false; cc.enabled = true; } }
        // V17：AI 翻越美食方块
        public bool BotMantle(Vector3 dir)
        {
            if (mantling || !grounded) return false;
            float oldYaw = yaw; yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            if (TryMantle()) return true;
            yaw = oldYaw; return false;
        }

        bool TryMantle()
        {
            Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward, feet = transform.position;
            bool wall = EnvCast(feet + Vector3.up * .9f, fwd, 1.1f, out RaycastHit w) || EnvCast(feet + Vector3.up * .6f, fwd, 1.1f, out w) || EnvCast(feet + Vector3.up * 1.5f, fwd, 1.1f, out w);
            if (!wall) return false;
            Vector3 probe = new Vector3(w.point.x, feet.y + 2.4f, w.point.z) + fwd * .45f;
            if (!EnvCast(probe, Vector3.down, 2.4f, out RaycastHit top)) return false;
            float h = top.point.y - feet.y;
            if (h < .55f || h > 2.05f || top.normal.y < .7f) return false;
            Vector3 dest = top.point + Vector3.up * .04f;
            float r = cc.radius * .9f;
            if (Physics.CheckCapsule(dest + Vector3.up * (r + .1f), dest + Vector3.up * (1.8f - r), r, ~0, QueryTriggerInteraction.Ignore)) return false;
            mantling = true; mantleT = 0; mantleFrom = feet; mantleTo = dest;
            stamina = Mathf.Max(0, stamina - Tune.MantleCost); staminaUsedAt = Time.time;
            cc.enabled = false; velocity = Vector3.zero; verticalSpeed = 0; slideUntil = 0;
            if (human) { Sfx.Play("impactSoft_heavy", feet, .45f, .9f, 0f); punchPitch -= 3f; }
            return true;
        }

        void UpdateMantle()
        {
            mantleT += Time.deltaTime / .38f;
            float k = Mathf.Clamp01(mantleT);
            float up = Mathf.SmoothStep(0, 1, Mathf.Clamp01(k / .6f)), fwd = Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - .35f) / .65f));
            Vector3 p = new Vector3(Mathf.Lerp(mantleFrom.x, mantleTo.x, fwd), Mathf.Lerp(mantleFrom.y, mantleTo.y + .08f, up), Mathf.Lerp(mantleFrom.z, mantleTo.z, fwd));
            transform.position = p;
            if (k >= 1f)
            {
                mantling = false; cc.enabled = true; grounded = true;
                velocity = Quaternion.Euler(0, yaw, 0) * Vector3.forward * 2f;
                if (human) Footstep(.4f, .9f);
            }
        }

        bool launched;
        // V9 movement feel: slide, mantle, recoil recovery, camera tilt
        float slideUntil, slideReadyAt, slideSpeed; Vector3 slideDir;
        public bool Sliding { get { return Time.time < slideUntil; } }
        bool mantling; float mantleT; Vector3 mantleFrom, mantleTo;
        public bool Mantling { get { return mantling; } }
        float recoilDebt, camRoll, landDip;
        // V11（借鉴 AssaultCube）：连射后坐递增、开镜稳定时间、手雷、近战
        public int sprayShots; public int grenades = 1;
        float meleeReadyAt; public float meleeUntil; public float creamUntil; Transform viewPan; LineRenderer grenadeArc;
        public float ScopeSettle { get { return aiming && W.adsZoom >= 2f && aimedAt > 0 ? Mathf.Clamp01((Time.time - aimedAt) / .35f) : 1f; } }
        public void Launch(Vector3 v)
        {
            velocity = new Vector3(v.x, 0, v.z); verticalSpeed = v.y; grounded = false; launched = true;
            cc.Move(Vector3.up * .1f);
            if (human) { punchPitch -= 4f; Fx.shake = Mathf.Max(Fx.shake, .3f); }
        }

        void HandleUse(bool held)
        {
            UseHeld = held;
            // Bomb first (plant / defuse), then world interactables.
            if (Match.I.CanAct && Match.I.BombAction(this, held, Time.deltaTime)) { if (usingInteract != null) { usingInteract.Release(this); usingInteract = null; } return; }
            Interactable near = held ? Interactable.Nearest(this) : null;
            if (near != null) { if(usingInteract && usingInteract!=near)usingInteract.Release(this); usingInteract = near; if (near.Hold(this, Time.deltaTime)) usingInteract = null; }
            else if (usingInteract != null) { usingInteract.Release(this); usingInteract = null; }
        }

        // ------------------------------------------------------------------ weapon
        void HandleTrigger(bool held)
        {
            bool pressed = held && !triggerWasHeld;
            triggerWasHeld = held;
            if (burstLeft > 0 && Time.time >= nextBurstAt) { FireBullet(); burstLeft--; nextBurstAt = Time.time + W.burstInterval; }
            // V22：等待中（冲刺转开火 / 拔枪 / 趴下切换）按下开火 = 吞键：不缓冲（拍板 4b 甲），只记次数 + 准星中心闪灰点
            if (pressed && !CanFireNow && Time.time >= nextShotAt && !IsReloading && burstLeft <= 0 && !Skills.Previewing(this)) { stats.swallowedShots++; swallowedAt = Time.time; }
            if (!held || Time.time < nextShotAt || IsReloading || burstLeft > 0 || Skills.Previewing(this) || !CanFireNow) return;
            if (!W.automatic && !pressed) return;
            if (ammo <= 0) { Reload(); if (human) Sfx.Ui("click", .4f, 1.6f); return; }
            nextShotAt = Time.time + W.ShotInterval;
            if (W.burst > 1) { burstLeft = Mathf.Min(W.burst, ammo) - 1; FireBullet(); nextBurstAt = Time.time + W.burstInterval; }
            else FireBullet();
        }

        public float CurrentSpread()
        {
            float s = Mathf.Lerp(W.hipSpread, aiming ? Mathf.Lerp(W.hipSpread * .5f, W.adsSpread, ScopeSettle) : W.adsSpread, adsK);
            float move = new Vector2(velocity.x, velocity.z).magnitude;
            if (move > .6f) s += aiming ? .5f : 1.3f;
            if (!grounded) s += 3f;
            if (crouching) s *= Tune.CrouchSpreadMul;
            if (prone) s *= Tune.ProneSpreadMul;
            if (Time.time < aimRecoveryUntil) s += 3f;
            if (Time.time < jammedUntil) s *= Config.NoiseSpread;
            s += V24.SpreadAdd(this);   // V24：可乐悬浮中能开枪，但散布 +2°
            return s + bloom;
        }

        void FireBullet()
        {
            if (ammo <= 0) return;
            if (Time.time - lastShotAt > .28f) sprayShots = 0;
            sprayShots++;
            ammo--; stats.shots++; lastShotAt = Time.time;
            if (ToonAssets.Available && Food.InfiniteAmmo) ammo++;   // 奶茶杯形态：开火不耗弹药
            Vector3 origin = human ? cam.transform.position : Eye;   // Eye/camera include the lean offset
            Vector3 dir = human ? cam.transform.forward : AimDir;
            float spread = CurrentSpread();
            Vector3 visualStart = human && muzzle != null ? muzzle.position : (avatar != null ? avatar.MuzzlePosition : origin);
            Color tc = ToonAssets.Available ? DessertGuns.Candy(stats.shots) : Color.Lerp(Hero.tint, new Color(1f, .85f, .5f), .35f);   // candy-coloured rounds
            for (int p = 0; p < W.pellets; p++)
            {
                Vector2 rnd = Random.insideUnitCircle * Mathf.Tan(spread * Mathf.Deg2Rad);
                Vector3 d = (dir + Quaternion.LookRotation(dir) * new Vector3(rnd.x, rnd.y, 0)).normalized;
                Bullet.Fire(this, origin, visualStart, d, tc);
            }
            bloom = Mathf.Min(W.maxBloom, bloom + W.bloomPerShot * (W.automatic && sprayShots <= 2 ? .4f : 1f));
            bool suppressed = W.muzzleDevice == "suppressor";
            if (ToonAssets.Available) Sfx.Play(FoodFx.For(W).sound, visualStart, human ? sugar.Press(Time.time) : .9f, Random.Range(.94f, 1.08f), human ? .1f : 1f, 70f);   // V17：噗、啵、咕叽
            else Sfx.Play(W.sound, visualStart, (human ? .55f : .85f) * (suppressed ? .55f : 1f), W.soundPitch * (suppressed ? 1.15f : 1f), human ? .1f : 1f, suppressed ? 45f : 90f);
            // V13：远处听到的是带回声的远场枪声（Sonniss 远距离录音），近处的干声随距离被盖过
            if (!human && Camera.main != null && !suppressed && !ToonAssets.Available)
            {
                float d = Vector3.Distance(Camera.main.transform.position, visualStart);
                if (d > 28f) Sfx.Play("gun_far", visualStart, Mathf.Clamp01((d - 28f) / 30f) * .8f, Random.Range(.92f, 1.05f) * (W.pellets > 1 ? .85f : 1f), 1f, 260f);
            }
            if (human && W.pellets == 1 && !ToonAssets.Available && Random.value < .35f) Sfx.Play("shell", transform.position + Vector3.down * .2f, .18f, Random.Range(.9f, 1.15f), 0f);
            Match.I.NoiseAt(this, transform.position);
            if (human)
            {
                // V20：固定弹道（可学习）+ 少量随机，姿态和开镜会减小后坐
                float settle = Mathf.Lerp(1f, .33f, W.sight == "scope" && aiming ? ScopeSettle : 0f);      // a settled scope kicks a third as much
                float stanceMul = prone ? Tune.ProneRecoilMul : crouching ? Tune.CrouchRecoilMul : 1f;
                Vector2 step = Ballistics.RecoilStep(W, sprayShots) * settle * stanceMul * (aiming ? .7f : 1f);
                float kick = step.y;
                pitch -= kick; yaw += step.x;
                if (sprayShots == 1) Range.Spray.Clear();
                Range.Spray.Add((Range.Spray.Count > 0 ? Range.Spray[Range.Spray.Count - 1] : Vector2.zero) + step);
                recoilDebt += kick * .6f;   // Apex-style: most of the climb settles back after the spray
                punchPitch -= kick * .6f;
                viewKick = Mathf.Min(viewKick + .025f + W.recoil * .015f, .12f); boltKick = 1f;
                fovKick += .35f + W.recoil * .25f; punchYaw += Random.Range(-.3f, .3f) * W.recoil;
                if (muzzleLight != null) { muzzleLight.intensity = suppressed ? 1f : 4f; muzzleFlash.enabled = true; muzzleFlash.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360)); }
                if (ejectPort != null && W.pellets == 1 && !ToonAssets.Available) Fx.Shell(ejectPort.position, cam.transform.right, cam.transform.up);
                if (fpsView != null) fpsView.OnShot();
                HitFeel.Fire(this, W);   // V43：侧滚 + 视野 + 低频开火声（不改弹道）
                if (ToonAssets.Available) { V28.Muzzle(W, muzzle, ejectPort, cam.transform); }   // 枪口喷出一点酱汁 + V28 每枪的食物特效
                else Fx.Burst(muzzle.position, muzzle.forward, new Color(1f, .7f, .35f), suppressed ? 2 : 6, 4, .03f, .12f, 0);
            }
            else if (avatar != null)
            {
                avatar.MuzzleFlash();
                if (ToonAssets.Available) V28Fx.Flash(W, avatar.MuzzlePosition, transform.forward, null, .8f);   // V28：电脑 / 别的玩家也有星形火光
                if (W.pellets == 1 && !ToonAssets.Available && Camera.main != null && Vector3.Distance(Camera.main.transform.position, transform.position) < 15f)
                    Fx.Shell(avatar.MuzzlePosition - transform.forward * .4f, transform.right, Vector3.up);
            }
        }

        // Called by Bullet for each collider on its path. Returns true if the bullet stops here.
        public bool Resolve(RaycastHit h, Vector3 dir, float distance, WeaponSpec w)
        {
            var f = h.collider.GetComponentInParent<Fighter>();
            if (f != null)
            {
                if (f == this || f.team == team || !f.alive) return false;
                if (ToonAssets.Available && Time.time < f.meleeUntil + .05f && Vector3.Angle(f.transform.forward, -dir) < 70f)
                {
                    // V17：平底锅挥动的瞬间能挡住正面打来的子弹
                    Sfx.Play("food_bonk", h.point, .8f, Random.Range(1.05f, 1.25f), 1f, 30f);
                    Fx.Sparks(h.point, -dir, new Color(1f, .95f, .6f), 8);
                    return true;
                }
                // V20：统一判定（部位只看胶囊体里的相对位置）+ 护甲等级 / 穿透
                float falloff = Falloff(distance, w) * (Bullet.Current != null ? Bullet.Current.dmgMul : 1f);
                var part = Ballistics.PartOf(f, h.point); bool head = part == HitPart.Head;
                Ballistics.Split(w, part, f, falloff, out float hpDmg, out float armorDmg, out int cls);
                float dmg = hpDmg + armorDmg, before = dmg;
                if (!FoodState.Incoming(f, this, dir, ref dmg)) return true;   // 幻频甩糖 / 汉堡盾
                if (before > 0) { float r = dmg / before; hpDmg *= r; armorDmg *= r; }
                bool armorHit = f.armor > 0 && cls > 0;
                var rec = new HitRecord { attacker = Hero.name, weapon = w.id + "「" + w.name + "」", part = part, hp = hpDmg, armor = Mathf.Min(armorDmg, f.armor), distance = distance, time = Time.time, pen = w.pen, cls = f.armor > 0 ? cls : 0, kind = DamageKind.Gun, source = this, gun = w, hasPart = true };
                f.damageLog.Add(rec); if (f.damageLog.Count > 30) f.damageLog.RemoveAt(0);
                if (human) Range.LastHit = rec;
                bool killed = f.ReceiveDamage(hpDmg, this, transform.position, head, false, armorDmg);
                bool shellGone = armorHit && f.armor <= 0 && !killed;
                stats.hits++; if (head) stats.headshots++;
                if (part == HitPart.Chest) stats.chestHits++; else if (part == HitPart.Stomach) stats.stomachHits++; else if (part == HitPart.Arm) stats.armHits++; else if (part == HitPart.Leg) stats.legHits++;
                if (Bullet.Current != null && Bullet.Current.dmgMul < 1f) stats.pierced++;
                stats.armorDamage += rec.armor;
                FoodState.OnHit(this, f, dmg);
                V25.OnGunHit(this, f, h.point);   // V25：珍珠弹打中减速 10%
                if (ToonAssets.Available) { V28Fx.BodyHit(h.point, -dir, w, head, armorHit, killed); HitFeel.Body(h.point, -dir, w, head, armorHit, shellGone, f); }   // V28：命中溅射 + 星形闪（爆头金星）
                if (killed && ToonAssets.Available) { if (human) Collection.AddKill(); else if (Random.value < .35f) Food.Emote("Wave"); }
                if (ToonAssets.Available && w.id == "BR-5") f.creamUntil = Time.time + .8f;   // 奶油糊在身上：短暂减速
                if (human)
                {
                    hitMarkerUntil = Time.time + (killed ? .4f : .18f); hitMarkerHead = head; hitMarkerKill = killed;
                    bool broke = armorHit && f.armor <= 0 && !killed;
                    if(ToonAssets.Available)
                    {
                        sugar.Gun=HitFeel.Of(w).hit;
                        sugar.Show(killed?SugarCue.Finish:broke?SugarCue.Shell:head?SugarCue.Crisp:SugarCue.Touch,head,Time.time);
                        if(broke)
                        {
                            armorBreakMarkAt=Time.time;
                        }
                    }
                    else
                    {
                        float heavy = Mathf.Clamp01(dmg / 60f);
                        if (armorHit) Sfx.Ui("impactMetal_light", .42f, Mathf.Lerp(1.9f, 1.25f, heavy)); else Sfx.Ui("hit_body", .6f, Mathf.Lerp(1.2f, .85f, heavy));
                        if (head) Sfx.Ui("impactBell_heavy", .28f, 1.9f);
                        if (broke) { Sfx.Ui("impactGlass_heavy", .6f, 1.25f); armorBreakMarkAt = Time.time; Fx.Burst(f.Chest, -dir, new Color(.35f, .75f, 1f), 40, 6f, .05f, .6f, 1.2f); Fx.Flash(f.Chest, new Color(.35f, .7f, 1f), 3f, 4f, .2f); }
                        if (killed) Sfx.Ui("confirmation", .5f, 1f);
                    }
                    fovKick += head ? 1.4f : .7f;
                    if (ToonAssets.Available) HitFeel.Stop(HitFeel.Judge(w, head, shellGone, killed));
                    Fx.AddNumber(h.point, dmg, head, armorHit, killed, f); hitPunchAt = Time.time;
                    if (killed) { killBanner = (head ? "爆头击杀 " : "击杀 ") + f.Hero.name; killBannerUntil = Time.time + 2.2f; lastVictim = f; lastKillHead = head; roundKills++; if(!ToonAssets.Available) Match.I.RequestHitstop(); if(!ToonAssets.Available) Sfx.Ui("impactBell_heavy", .45f, .7f); if(!CandyFeedback.Calm) punchPitch -= 2f; }
                }
                if (ToonAssets.Available)
                {
                    V24.HitFood(h.point, -dir, w, head, f);   // V24：命中溅对应的食物（珍珠 / 爆米花 / 番茄酱…），爆头"啵"+ 冒星星
                    if (!human) Sfx.Play("food_squish", h.point, .45f, Random.Range(.9f, 1.1f), 1f, 25f);
                }
                else Fx.Burst(h.point, -dir, armorHit ? new Color(.4f, .8f, 1f) : new Color(1f, .15f, .15f), head ? 16 : 9, 3f, .06f, .3f, .8f);
                return true;
            }
            var target = h.collider.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                if (ToonAssets.Available && w.id == "BR-5" && target is WallPiece wp && wp.wall != null && wp.wall.layers != null)
                {   // 奶油打到蛋糕墙：把旁边打掉的块补回来
                    wp.wall.RepairNear(wp); FoodFx.Impact(h.point, h.normal, w); return true;
                }
                float coverDmg = w.bodyDamage * Falloff(distance, w) * (role == Role.Ironwall ? 1.25f : 1f);
                if (target.TakeDamage(coverDmg, this, false))
                {
                    if (human && !ToonAssets.Available) { hitMarkerUntil = Time.time + .1f; hitMarkerHead = false; hitMarkerKill = false; }
                    if (ToonAssets.Available) FoodFx.Impact(h.point, h.normal, w); else Fx.Sparks(h.point, h.normal, new Color(.5f, .9f, 1f), 6);
                    return true;
                }
                return false;
            }
            StreetToy.OnShot(this, h, dir, w);   // V44：街面陈列有反应
            // V20：薄墙可以打穿（伤害打折）
            if (w.wallPen > 0 && h.normal.y < .6f && Bullet.Current != null && Bullet.Current.pierces < 1)
            {
                float probe = w.wallPen + .05f;
                if (Physics.Raycast(h.point + dir * probe, -dir, out RaycastHit exit, probe, ~0, QueryTriggerInteraction.Ignore) && exit.collider == h.collider)
                {
                    float thick = probe - exit.distance;
                    if (thick <= w.wallPen)
                    {
                        Bullet.Current.pierces++; Bullet.Current.dmgMul *= Mathf.Lerp(.75f, .45f, thick / Mathf.Max(.01f, w.wallPen));
                        if (ToonAssets.Available) FoodFx.Impact(h.point, h.normal, w); else Fx.BulletHole(h.point, h.normal, false);
                        return false;
                    }
                }
            }
            if (ToonAssets.Available) { var jg = h.collider.GetComponentInParent<FoodJiggle>(); if (jg != null) jg.Hit(); FoodReact.OnImpact(this, h, w); FoodFx.Impact(h.point, h.normal, w); return true; }   // V17：墙上地上留下酱汁
            Fx.Sparks(h.point, h.normal, new Color(1f, .75f, .4f), 7);
            Fx.Burst(h.point, h.normal, new Color(.5f, .5f, .52f, .5f), 4, 1.2f, .12f, .6f, .1f, Fx.Smoke);
            Fx.BulletHole(h.point, h.normal, Random.value < .3f);
            if (Random.value < .55f)
            {
                var hr = h.collider.GetComponent<Renderer>(); string mn = hr != null && hr.sharedMaterial != null ? hr.sharedMaterial.name : "";
                bool metal = mn.Contains("Metal") || mn.Contains("Plate") || mn.Contains("Sheet") || mn.Contains("Corrugated") || mn.Contains("Rusty") || mn.Contains("Gun");
                Sfx.Play(metal ? "hit_metal" : "hit_concrete", h.point, metal ? .45f : .5f, Random.Range(.9f, 1.12f), 1f, 30f);
            }
            return true;
        }

        static float Falloff(float d, WeaponSpec w)
        {
            if (d <= w.fullRange) return 1f;
            return Mathf.Lerp(1f, w.minFalloff, Mathf.InverseLerp(w.fullRange, w.falloffRange, d));
        }

        public void Reload()
        {
            if (IsReloading || ammo >= W.magazine || !alive) return;
            reloadDuration = (ammo > 0 ? W.reloadTac : W.reloadEmpty) * V25.ReloadMul(this);   // V20：战术换弹（还有子弹）比空仓换弹快；V25：加料奶茶期间快 30%
            reloadEndAt = Time.time + reloadDuration; burstLeft = 0;
            Sfx.Play(W.pellets > 1 ? "reload_shotgun" : W.id == "SMG-7" || W.id == "P-9" ? "reload_pistol" : W.id == "DMR-3" ? "reload_dmr" : "reload_rifle", transform.position, human ? .6f : .7f, W.reload < 2f ? 1.1f : 1f, human ? 0 : 1, 18f);
            if (human && viewParts != null && viewParts.mag != null)
            {
                var drop = Instantiate(viewParts.mag.gameObject, viewParts.mag.position, viewParts.mag.rotation);
                drop.transform.localScale = viewParts.mag.lossyScale;
                foreach (var r in drop.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var b = drop.AddComponent<Ballistic>(); b.velocity = -cam.transform.up * 1.5f + cam.transform.forward * .5f; b.life = 3f; b.bounce = true;
                Invoke(nameof(ReloadClick), W.reload * .6f);
            }
        }
        void ReloadClick() { Sfx.Ui("click", .45f, .8f); }

        // ------------------------------------------------------------------ damage
        public bool TakeDamage(float amount, Fighter source, bool explosive)
        {
            return ReceiveDamage(amount, source, source != null ? source.transform.position : transform.position, false, explosive);
        }

        // Armor absorbs damage first (有效生命 150). Returns true if this hit killed.
        public bool ReceiveDamage(float amount, Fighter source, Vector3 from, bool head, bool explosive = false, float armorShare = -1f)
        {
            bool hasCtx = DamageCtx.Take(out DamageKind ck, out string cn);   // 先取走，免得串到下一次
            if (!alive || Match.I.phase != Phase.Live) return false;
            if(inspection && amount>0)inspection.Stop(true);
            if (Time.time < guardUntil) amount *= 1f - Config.DashDamageReduction;
            if (explosive && ToonAssets.Available && role == Role.Ironwall) amount *= .5f;   // 铁幕被动
            float impact=amount+Mathf.Max(0,armorShare);
            if(Foam>0 && impact>0)
            {
                float absorbed=Mathf.Min(Foam,impact);
                float k=1-absorbed/impact;
                foamHP-=absorbed; amount*=k;
                if(armorShare>0)armorShare*=k;
                Fx.Burst(Chest,Vector3.up,TeamPower.Mint,foamHP<=0?16:5,2,.08f,.3f,.1f);
                if(foamHP<=0)SkillPop.Show(this,"奶盖破裂",TeamPower.Mint);
                if(k<=0){lastDamageAt=Time.time;lastDamageFrom=from;return false;}
            }
            float total = amount;
            float toArmor;
            if (armorShare >= 0) { toArmor = Mathf.Min(armor, armorShare); armor -= toArmor; }   // V20：子弹 —— 生命 / 护甲的分配已经按穿透算好
            else { toArmor = Mathf.Min(armor, amount); armor -= toArmor; amount -= toArmor; }
            if (toArmor > 0 && armor <= 0) { lastArmorBreakAt = Time.time; Sfx.Play("impactGlass_heavy", Chest, human ? .5f : .7f, 1.6f, human ? 0 : 1, 25f); }
            float dealt = Mathf.Min(hp, amount) + toArmor;
            // V22：非子弹伤害也写受击记录（子弹在 Resolve 里已经写过，带部位）——死亡回顾和击杀播报都读它
            if (armorShare < 0)
            {
                if (!hasCtx) { ck = source == null ? DamageKind.Env : explosive ? DamageKind.Grenade : DamageKind.Gun; cn = source == null ? "环境伤害" : explosive ? "爆炸" : source.W.id + "「" + source.W.name + "」"; }
                var rec = new HitRecord { attacker = source != null ? source.Hero.name : "环境", weapon = cn, kind = ck, source = source, gun = ck == DamageKind.Gun && source != null ? source.W : null,
                    part = HitPart.Chest, hasPart = false, hp = Mathf.Max(0, Mathf.Min(hp, amount)), armor = toArmor, time = Time.time,
                    distance = Vector3.Distance(source != null && source != this ? source.transform.position : from, transform.position) };
                damageLog.Add(rec); if (damageLog.Count > 30) damageLog.RemoveAt(0);
            }
            hp -= amount;
            lastDamageAt = Time.time; lastDamageFrom = from;
            if (source != null && source != this)
            {
                source.stats.damage += dealt; damagedBy[source] = Time.time;
                Skills.NotifyDamage(source, this, dealt);
                Match.I.OnHit(source, this);
                if (TryGetComponent(out Bot bot)) bot.Hear(source, from, 2f);
            }
            if (avatar != null)
            {
                avatar.Flinch();
                Vector3 push = transform.position - from; push.y = 0;
                avatar.Knock(push, Mathf.Clamp((total + Mathf.Max(0, toArmor) * .5f) / 45f, .35f, 1.8f) * (explosive ? 1.5f : 1f), head);   // V43：往子弹飞的方向仰
            }
            if (human)
            {
                Sfx.Ui(toArmor > 0 ? "impactPlate_heavy" : "hit_body", toArmor > 0 ? .5f : .75f, toArmor > 0 ? 1.2f : .9f);
                if (fpsView != null) fpsView.OnHit();
                Vector3 local = transform.InverseTransformDirection((transform.position - from).normalized);
                punchPitch -= 2.5f + total * .06f; punchYaw += local.x * 3f; punchRoll -= local.x * Mathf.Clamp(total * .12f, 1.2f, 4.5f) * HitFeel.Power;   // V43：从哪边挨打就往哪边歪
                Fx.shake = Mathf.Max(Fx.shake, explosive ? .7f : .18f);
            }
            if (hp > 0) return false;
            if(Time.time<pactUntil && ck!=DamageKind.Bomb)
            {
                pactUntil=0;hp=28;guardUntil=Time.time+.45f;
                TeamPower.Pop(this,"续命！",TeamPower.Mint);
                return false;
            }
            Die(source, head);
            return true;
        }

        void Die(Fighter killer, bool head)
        {
            hp = 0; alive = false; stats.deaths++; bombBusy = false;
            // V22：死亡回顾快照 —— 真实击杀者、他还剩多少、你打了他多少
            recapKiller = killer; recapKillerHp = killer != null ? Mathf.Max(0, killer.hp) : 0; recapKillerArmor = killer != null ? Mathf.Max(0, killer.armor) : 0; recapDealt = 0;
            if (killer != null && killer != this) foreach (var r in killer.damageLog) if (r.source == this) recapDealt += r.hp + r.armor;
            if (ToonAssets.Available) Food.OnDeath();
            if (ToonAssets.Available) { HitFeel.Finisher(this, head); Sfx.Play("food_confetti", Chest, 1f, Random.Range(.95f, 1.08f), 1f, 40f); }   // V43：立体收尾（落地时再"噗"成彩带）
            else
            {
                Fx.Burst(Chest, Vector3.up, Config.TeamColor(team), 60, 5, .1f, 1.1f, -.2f);
                Fx.Sparks(Chest, Vector3.up, Color.Lerp(Config.TeamColor(team), Color.white, .4f), 30);
            }
            Fx.Flash(Chest, Config.TeamColor(team), 4f, 6f, .4f);
            if (usingInteract != null) { usingInteract.Release(this); usingInteract = null; }
            cc.enabled = false;
            if (avatar != null)
            {
                float launch = HitFeel.Force(this, out _, out bool blast, out _); Vector3 src = blast ? lastDamageFrom : killer != null ? killer.transform.position : transform.position + transform.forward;
                Vector3 away = transform.position - src; away.y = 0; away = away.sqrMagnitude > .01f ? away.normalized : -transform.forward;
                avatar.Die(away); if (ToonAssets.Available) avatar.Launch(away, launch * Mathf.Lerp(.75f, 1.25f, Mathf.InverseLerp(.4f, 1.4f, HitFeel.Power)), (blast ? 5.2f : 3.1f) + (head ? .9f : 0f));   // V43：按武器力度打飞
            }
            if (human && viewPivot != null) viewPivot.gameObject.SetActive(false);
            foreach (var kv in damagedBy)
                if (kv.Key != killer && kv.Key.team != team && Time.time - kv.Value < 6f) kv.Key.stats.assists++;
            if (killer != null && killer.team != team) killer.stats.kills++;
            Skills.NotifyKill(killer, this);
            Match.I.OnKilled(this, killer, head);
        }

        // ------------------------------------------------------------------ first-person presentation
        void UpdateView()
        {
            landDip = Mathf.MoveTowards(landDip, 0, Time.deltaTime * .5f);
            float eye = (prone ? .45f : crouching ? 1.08f : 1.62f) - (Sliding ? .12f : 0f) - landDip;
            Vector3 camTarget = new Vector3(lean * .38f, eye - Mathf.Abs(lean) * .06f, 0);
            Vector3 camLp = Vector3.Lerp(cam.transform.localPosition - ultCamOff, camTarget, Time.deltaTime * (mantling ? 20f : 14f));   // V24：先去掉上一帧的大招特写偏移
            // V22：趴下 / 起身的镜头高度按 ProneTransition（0.45 s，前快后慢）走完，和"切换期间不能开火"同步
            if (Time.time < proneChangeUntil && Tune.ProneTransition > .01f)
            {
                float pk = Mathf.Clamp01((Time.time - proneChangeAt) / Tune.ProneTransition);
                camLp.y = Mathf.Lerp(proneCamFrom, camTarget.y, 1f - (1f - pk) * (1f - pk));
            }
            ultCamOff = V24.UltCamOffset(this);   // V24：放大招 0.4 s 镜头拉出再拉回
            cam.transform.localPosition = camLp + ultCamOff;
            if (Time.time - lastShotAt > .14f && recoilDebt > 0)
            {
                float step = Mathf.Min(recoilDebt, Time.deltaTime * Mathf.Max(3f, recoilDebt * 7f));
                pitch = Mathf.Clamp(pitch + step, -85, 85); recoilDebt -= step;
            }
            Vector3 localVel = transform.InverseTransformDirection(velocity);
            float rollTarget = -Mathf.Clamp(localVel.x, -6, 6) * .35f + (Sliding ? 5f : 0f);
            camRoll = Mathf.Lerp(camRoll, rollTarget, Time.deltaTime * 8f);
            camHeight = cam.transform.localPosition.y - ultCamOff.y;
            punchPitch = Mathf.Lerp(punchPitch, 0, Time.deltaTime * 9f); punchYaw = Mathf.Lerp(punchYaw, 0, Time.deltaTime * 9f);
            Fx.shake = Mathf.MoveTowards(Fx.shake, 0, Time.deltaTime * 1.6f); punchRoll *= Mathf.Exp(-11f * Time.deltaTime);
            Vector3 shakeOff = Fx.shake > 0 ? new Vector3(Mathf.PerlinNoise(Time.time * 25, 0) - .5f, Mathf.PerlinNoise(0, Time.time * 25) - .5f, 0) * Fx.shake * 6f * Tune.ShakeScale * CandyFeedback.Bob : Vector3.zero;
            cam.transform.localRotation = Quaternion.Euler(pitch + punchPitch + shakeOff.y, punchYaw + shakeOff.x, shakeOff.x * .5f + camRoll * CandyFeedback.Bob - lean * 14f + Mathf.Clamp(punchRoll, -7f, 7f));
            float baseFov = GameSettings.Fov;
            float targetFov = adsK > 0 ? Mathf.Lerp(baseFov, baseFov / LensZoom, adsK) : Sliding ? baseFov + Tune.SlideFovAdd : sprinting ? baseFov + Tune.SprintFovAdd : baseFov;
            if (Dashing) targetFov = 92f;
            ultFov = Mathf.Lerp(ultFov, 0f, Time.deltaTime * 5f); targetFov += ultFov;   // V23：大招视野脉冲
            fovKick = ToonAssets.Available ? Mathf.Min(fovKick,4f) :
                Mathf.Lerp(Mathf.Min(fovKick, 4f), 0, Time.deltaTime * 12f);
            // V22：开镜过程中视野直接跟 adsK（和枪模、散布同一个进度），其它情况保持平滑过渡
            float fovNow = adsK > 0f && adsK < 1f && !Dashing ? targetFov : Mathf.Lerp(cam.fieldOfView, targetFov, Time.deltaTime * 14f);
            if (ToonAssets.Available)
            {
                // 视野反馈与上帧基准分离，不累加显示偏移。
                float rest = cam.fieldOfView - lastPulse;
                float follow = 1-Mathf.Exp(-14*Time.deltaTime);
                fovNow = adsK>0 && adsK<1 && !Dashing ? targetFov : Mathf.Lerp(rest,targetFov,follow);
                lastPulse = CandyFeedback.Calm?0:Mathf.Min(.85f,fovKick*.4f)*(aiming?.3f:1f);
                cam.fieldOfView = fovNow + lastPulse;
                fovKick*=Mathf.Exp(-12*Time.deltaTime); // 先画首帧，再衰减，避免低帧率削低峰值。
            }
            else cam.fieldOfView = fovNow + fovKick * (aiming ? .3f : 1f) * Time.deltaTime * 10f;
            if (viewPivot == null) return;
            float move = new Vector2(velocity.x, velocity.z).magnitude;
            viewBob += Time.deltaTime * move * 1.6f;
            Vector3 bob = (grounded ? new Vector3(Mathf.Sin(viewBob) * .008f, Mathf.Abs(Mathf.Cos(viewBob)) * .01f, 0) * (aiming ? .2f : 1f) * Mathf.Clamp01(move / 5f) : new Vector3(0, -.02f, 0)) * Tune.BobScale * CandyFeedback.Bob;
            if (Cursor.lockState == CursorLockMode.Locked)
                viewSway = Vector3.Lerp(viewSway, new Vector3(-Input.GetAxis("Mouse X"), -Input.GetAxis("Mouse Y"), 0) * (aiming ? .002f : .006f), Time.deltaTime * 8f);
            viewKick = Mathf.MoveTowards(viewKick, 0, Time.deltaTime * .5f);
            boltKick = Mathf.MoveTowards(boltKick, 0, Time.deltaTime * 14f);
            if (bolt != null) bolt.localPosition = viewParts.boltRest - new Vector3(0, 0, boltKick * .05f);
            // V22：表现时长 = 规则时长。枪模的主位置不再用固定插值速度，而是直接读规则进度：
            //   开镜位 = Lerp(腰射位, 开镜位, adsK)，和视野、散布同一个进度（负重越重举得越慢）；
            //   冲刺姿势权重在冲刺结束后按本枪 sprintToFire 秒线性收回，收回完成的那一刻 CanFireNow 变真。
            sprintPose = sprinting ? Mathf.MoveTowards(sprintPose, 1f, Time.deltaTime / .15f) : Mathf.Min(sprintPose, 1f - SprintRaiseK);
            Vector3 core = Vector3.Lerp(viewHip, viewAds, Mathf.SmoothStep(0f, 1f, adsK));
            if (fpsView == null) core += new Vector3(-.05f, -.05f, -.05f) * sprintPose;
            Vector3 basePos = Vector3.zero;   // 下面这些是次要的手部动作（换弹、近战、翻越……），仍然平滑跟随
            if (fpsView == null && IsReloading) basePos += new Vector3(0, -.12f * Mathf.Sin(ReloadProgress * Mathf.PI), 0);
            if (bombBusy) basePos += new Vector3(0, -.3f, 0);
            if (mantling) basePos += new Vector3(.05f, -.22f, -.05f);
            if (Time.time < meleeUntil) { float mk = Mathf.Sin((1f - (meleeUntil - Time.time) / .3f) * Mathf.PI); basePos += viewPan != null ? new Vector3(.08f * mk, -.25f * mk, -.05f * mk) : new Vector3(-.12f * mk, .05f * mk, .28f * mk); }
            if (viewPan != null)
            {
                bool swing = Time.time < meleeUntil + .06f; viewPan.gameObject.SetActive(swing);
                if (swing)
                {
                    float k = Mathf.Clamp01(1f - (meleeUntil - Time.time) / .3f);
                    viewPan.localPosition = new Vector3(Mathf.Lerp(.35f, -.05f, k), Mathf.Lerp(-.05f, -.28f, k), Mathf.Lerp(.35f, .5f, Mathf.Sin(k * Mathf.PI)));
                    viewPan.localRotation = Quaternion.Euler(Mathf.Lerp(-70f, 30f, k), Mathf.Lerp(40f, -20f, k), Mathf.Lerp(60f, 90f, k)) * Quaternion.Euler(90, 0, 0);
                }
            }
            basePos += new Vector3(-localVel.x * .004f, -landDip * .6f, 0);   // weapon trails strafing and dips on landing
            viewExtra = Vector3.Lerp(viewExtra, basePos + bob + viewSway + new Vector3(0, 0, -viewKick * (aiming ? .5f : 1f)), Time.deltaTime * 18f);
            viewPivot.localPosition = core + viewExtra;
            Quaternion extraRot = fpsView != null
                ? Quaternion.Euler(-viewKick * (aiming ? 12f : 35f), 0, 0)   // FPSSample clips already pose sprint / reload
                : Quaternion.Euler(-viewKick * (aiming ? 30f : 90f) + (IsReloading ? Mathf.Sin(ReloadProgress * Mathf.PI) * 25f : 0), 0, IsReloading ? Mathf.Sin(ReloadProgress * Mathf.PI) * -20f : 0);
            viewExtraRot = Quaternion.Slerp(viewExtraRot, extraRot, Time.deltaTime * 14f);
            Quaternion sprintRot = fpsView != null ? Quaternion.identity : Quaternion.Euler(0, -18f * sprintPose, 12f * sprintPose);   // 冲刺斜持枪 → 抬平，时长 = sprintToFire
            viewPivot.localRotation = sprintRot * viewExtraRot;
            if (viewParts != null && viewParts.armL != null && viewGun != null)   // V22：换弹时左手离开护木往下探（摸弹匣）再回来
            {
                float rk = IsReloading ? Mathf.Sin(Mathf.Clamp01((ReloadProgress - .15f) / .6f) * Mathf.PI) : 0f;
                var hand = GetComponent<SkillHand>(); Vector3 skillOff = hand != null ? hand.Offset() : Vector3.zero;   // V23：技能的左手动作（只动左手，枪照常开火）
                viewParts.armL.position = viewGun.TransformPoint(viewParts.armLRest + new Vector3(-.02f, -.09f, -.04f) * rk + skillOff);
                if (hand != null) hand.Place(viewGun, viewParts.palmLTarget + skillOff, Quaternion.identity);
            }
            if (viewParts != null && viewParts.mag != null) viewParts.mag.gameObject.SetActive(!IsReloading || ReloadProgress > .55f);
            // Through a magnified optic the weapon model is hidden and the UI draws the scope picture.
            if (viewGun != null) viewGun.gameObject.SetActive(!Scoped && !FoodAim);   // V18：开镜时枪模收起，换成美食准镜
            if (muzzleLight != null && muzzleLight.intensity > 0) { muzzleLight.intensity = Mathf.MoveTowards(muzzleLight.intensity, 0, Time.deltaTime * 70f); if (muzzleLight.intensity <= 0) muzzleFlash.enabled = false; }
        }

        public void SetViewModelVisible(bool v) { if (viewPivot != null) viewPivot.gameObject.SetActive(v); }
        public GunParts ViewParts { get { return viewParts; } }   // V22：测试读第一人称手臂
        public Transform ViewGun { get { return viewGun; } }
        public Transform LaserOrigin { get { return human && viewParts != null ? viewParts.laser : avatar != null ? avatar.LaserOrigin : null; } }
    }

    public class GunParts
    {
        public Transform muzzle, eject, bolt, mag, laser;
        public Vector3 sightLocal, foregrip, boltRest;
        public Transform arms, armL; public Vector3 armLRest, palmLTarget;   // V22：第一人称手臂（DessertGuns.AttachArms），armLRest / palmLTarget 在枪 pivot 空间
    }

    // Normalises the Quaternius gun FBX (muzzle +Z, grip at pivot, real length) and dresses it with
    // procedural attachments: rail, optic, muzzle device, magazine, bolt, tactical laser and neon accents.
    public static class GunModel
    {
        static Material metal, dark, polymer;

        public static float Length(WeaponSpec w)
        {
            switch (w.id) { case "SMG-7": return .62f; case "AR-9": return .88f; case "LMG-2": return 1.02f; case "DMR-3": return 1.1f; case "FS-12": return .98f; default: return .76f; }
        }

        static void Mats()
        {
            if (metal != null) return;
            var tri = Resources.Load<Material>("Materials/GunMetal");
            metal = tri != null ? tri : new Material(Shader.Find("Standard")) { color = new Color(.18f, .19f, .21f) };
            dark = new Material(Shader.Find("Standard")) { color = new Color(.05f, .05f, .06f) }; dark.SetFloat("_Glossiness", .35f); dark.SetFloat("_Metallic", .3f);
            polymer = new Material(Shader.Find("Standard")) { color = new Color(.12f, .13f, .14f) }; polymer.SetFloat("_Glossiness", .2f);
        }

        static Transform Part(Transform p, PrimitiveType t, Vector3 lp, Vector3 s, Material m, Vector3? euler = null)
        {
            var o = GameObject.CreatePrimitive(t); Object.Destroy(o.GetComponent<Collider>());
            o.transform.SetParent(p, false); o.transform.localPosition = lp; o.transform.localScale = s;
            if (euler.HasValue) o.transform.localRotation = Quaternion.Euler(euler.Value);
            o.GetComponent<Renderer>().sharedMaterial = m;
            return o.transform;
        }

        // V5: high-detail downloaded gun (glTF). Any axis/units: find the long axis, the thinner (muzzle) end,
        // rotate it to +Z, scale to real length, keep the model's own PBR materials, derive sight/muzzle points.
        // V10：卡通色枪模 → 写实 PBR。按原色分类：深色=黑色聚合物，灰/白=磷化枪钢，棕/黄=沙色护木，其它鲜艳色=军绿配件。
        static readonly Dictionary<int, Material> gunMats = new Dictionary<int, Material>();
        static void RealisticGunMaterials(GameObject model)
        {
            var baseMetal = Resources.Load<Material>("Materials/GunMetal");
            Material Get(int kind)
            {
                if (gunMats.TryGetValue(kind, out var m) && m != null) return m;
                m = baseMetal != null ? new Material(baseMetal) : new Material(Shader.Find("Standard"));
                switch (kind)
                {
                    case 0: m.color = new Color(.045f, .047f, .052f); m.SetFloat("_Metallic", .15f); m.SetFloat("_Glossiness", .32f); break;  // black polymer
                    case 1: m.color = new Color(.12f, .125f, .13f); m.SetFloat("_Metallic", .5f); m.SetFloat("_Glossiness", .42f); break;   // parkerized steel
                    case 2: m.color = new Color(.2f, .2f, .17f); m.SetFloat("_Metallic", 0f); m.SetFloat("_Glossiness", .22f); break;       // FDE furniture
                    default: m.color = new Color(.2f, .22f, .16f); m.SetFloat("_Metallic", .05f); m.SetFloat("_Glossiness", .25f); break;  // olive accessories
                }
                gunMats[kind] = m; return m;
            }
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i]; if (src == null) continue;
                    Color c = src.HasProperty("baseColorFactor") ? src.GetColor("baseColorFactor") : src.HasProperty("_Color") ? src.color : Color.gray;
                    Color.RGBToHSV(c, out float h, out float sat, out float v);
                    int kind = v < .2f ? 0 : sat < .25f ? 1 : (h > .04f && h < .17f) ? 2 : 3;
                    mats[i] = Get(kind);
                }
                r.sharedMaterials = mats;
            }
        }

        static Transform CreateDetailed(WeaponSpec w, Transform pivot, GunParts parts, Color accent, bool firstPerson)
        {
            var model = Arena.Model("Guns2/" + w.model2);
            RealisticGunMaterials(model);
            float len = Length(w);
            model.transform.position = Vector3.zero; model.transform.rotation = Quaternion.identity;
            var rs = model.GetComponentsInChildren<Renderer>();
            Bounds b = VertexBounds(model, true);  // glTF accessor min/max can be wrong in older exports
            var pts = new List<Vector3>();
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh; var mr = mf.GetComponent<Renderer>();
                if (mesh == null || !mesh.isReadable || (mr != null && !mr.enabled)) continue;
                var verts = mesh.vertices; int step = Mathf.Max(1, verts.Length / 3000);
                for (int i = 0; i < verts.Length; i += step) { var wv = mf.transform.TransformPoint(verts[i]) - b.center; if (b.Contains(wv + b.center)) pts.Add(wv); }
            }
            // 1) barrel axis = longest extent; muzzle = the slimmer end
            Vector3 sz = b.size; Vector3 ax = sz.x >= sz.y && sz.x >= sz.z ? Vector3.right : sz.y >= sz.z ? Vector3.up : Vector3.forward;
            float half = Vector3.Dot(sz, ax) / 2; float thinP = 0, thinM = 0;
            foreach (var v in pts)
            {
                float t = Vector3.Dot(v, ax); float rad = (v - ax * t).magnitude;
                if (t > half * .8f) thinP = Mathf.Max(thinP, rad); else if (t < -half * .8f) thinM = Mathf.Max(thinM, rad);
            }
            Quaternion q = Quaternion.FromToRotation(thinP <= thinM ? ax : -ax, Vector3.forward);
            // 2) roll around the barrel so the weapon is taller (grip / magazine) than it is wide
            Quaternion bestQ = q; float bestScore = float.MinValue;
            for (int r = 0; r < 4; r++)
            {
                Quaternion qr = Quaternion.AngleAxis(r * 90, Vector3.forward) * q;
                float minY = 0, maxY = 0, minX = 0, maxX = 0, sumY = 0; int n = 0;
                foreach (var v in pts) { var w2 = qr * v; minY = Mathf.Min(minY, w2.y); maxY = Mathf.Max(maxY, w2.y); minX = Mathf.Min(minX, w2.x); maxX = Mathf.Max(maxX, w2.x); if (w2.z > half * .75f) { sumY += w2.y; n++; } }
                float barrelY = n > 0 ? sumY / n : 0;
                // taller than wide, and the barrel sits in the upper part (stuff hangs below it)
                float score = (maxY - minY) - (maxX - minX) + ((barrelY - minY) - (maxY - barrelY)) * .5f;
                if (score > bestScore) { bestScore = score; bestQ = qr; }
            }
            var holder = new GameObject("model").transform;
            model.transform.SetParent(holder, true);
            model.transform.localPosition = -b.center;
            float scale = len / Vector3.Dot(sz, ax);
            holder.localScale = Vector3.one * scale;
            holder.localRotation = bestQ;
            holder.SetParent(pivot, false);
            Bounds rb0 = VertexBounds(model);
            holder.localPosition = new Vector3(-rb0.center.x, -rb0.center.y + rb0.size.y * .12f, len * .12f - rb0.center.z);
            foreach (var c in model.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            // bounds in pivot space (pivot is at the origin with identity rotation while building)
            Bounds pb = VertexBounds(model);
            parts.sightLocal = new Vector3(pb.center.x, pb.max.y + .004f, pb.center.z - len * .08f);
            parts.muzzle = new GameObject("muzzle").transform; parts.muzzle.SetParent(pivot, false);
            parts.muzzle.localPosition = new Vector3(pb.center.x, pb.center.y + pb.extents.y * .35f, pb.max.z + .01f);
            parts.eject = new GameObject("抛壳口").transform; parts.eject.SetParent(pivot, false); parts.eject.localPosition = new Vector3(pb.max.x, pb.center.y + pb.extents.y * .3f, pb.center.z);
            parts.mag = new GameObject("弹匣").transform; parts.mag.SetParent(pivot, false); parts.mag.localPosition = new Vector3(pb.center.x, pb.min.y, pb.center.z);
            parts.bolt = new GameObject("枪栓").transform; parts.bolt.SetParent(pivot, false); parts.bolt.localPosition = new Vector3(pb.max.x, pb.center.y, pb.center.z);
            parts.boltRest = parts.bolt.localPosition;
            parts.foregrip = new Vector3(pb.center.x, pb.center.y - pb.extents.y * .2f, pb.center.z + len * .22f);
            // neon accent so each hero's weapon still reads at a glance
            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(strip.GetComponent<Collider>());
            strip.transform.SetParent(pivot, false); strip.transform.localPosition = new Vector3(pb.max.x + .002f, pb.center.y, pb.center.z + len * .1f);
            strip.transform.localScale = new Vector3(.003f, .006f, len * .3f); strip.GetComponent<Renderer>().sharedMaterial = Arena.Glow(accent, 2f);
            if (w.laser)
            {
                parts.laser = new GameObject("激光").transform; parts.laser.SetParent(pivot, false);
                parts.laser.localPosition = new Vector3(pb.max.x + .01f, pb.center.y - pb.extents.y * .2f, pb.center.z + len * .25f);
                var beam = parts.laser.gameObject.AddComponent<LaserBeam>(); beam.color = new Color(1f, .15f, .2f); beam.firstPerson = firstPerson;
            }
            return pivot;
        }

        // Robust bounds from vertices (1st–99th percentile per axis). Parts whose centre lies outside the
        // robust box (stray props bundled in some downloaded kits) are hidden.
        static Bounds VertexBounds(GameObject go, bool hideOutliers = false)
        {
            var xs = new List<float>(); var ys = new List<float>(); var zs = new List<float>();
            var mfs = go.GetComponentsInChildren<MeshFilter>();
            foreach (var mf in mfs)
            {
                var mesh = mf.sharedMesh; if (mesh == null || !mesh.isReadable) continue;
                var verts = mesh.vertices; int step = Mathf.Max(1, verts.Length / 3000);
                for (int i = 0; i < verts.Length; i += step) { Vector3 wv = mf.transform.TransformPoint(verts[i]); xs.Add(wv.x); ys.Add(wv.y); zs.Add(wv.z); }
            }
            if (xs.Count == 0) { var rs = go.GetComponentsInChildren<Renderer>(); Bounds rb = rs[0].bounds; foreach (var r in rs) rb.Encapsulate(r.bounds); return rb; }
            xs.Sort(); ys.Sort(); zs.Sort();
            int lo = (int)(xs.Count * .01f), hi = Mathf.Max(lo, (int)(xs.Count * .99f) - 1);
            var min = new Vector3(xs[lo], ys[lo], zs[lo]); var max = new Vector3(xs[hi], ys[hi], zs[hi]);
            var b = new Bounds((min + max) / 2, max - min);
            if (hideOutliers)
            {
                var grow = new Bounds(b.center, b.size * 1.3f);
                foreach (var mf in mfs)
                {
                    var r = mf.GetComponent<Renderer>(); if (r == null) continue;
                    if (!grow.Contains(r.bounds.center)) r.enabled = false;
                }
            }
            return b;
        }

        public static Transform Create(WeaponSpec w, out GunParts parts, Color accent, bool firstPerson)
        {
            Mats();
            parts = new GunParts();
            if (ToonAssets.Available) return DessertGuns.Create(w, parts, firstPerson);   // V14：甜品风武器（代码建模）
            var pivot = new GameObject("武器 " + w.id).transform;
            if (!string.IsNullOrEmpty(w.model2) && Resources.Load<GameObject>("Models/Guns2/" + w.model2) != null)
                return CreateDetailed(w, pivot, parts, accent, firstPerson);
            var model = Arena.Model("Weapons/" + w.model);
            float len = Length(w);
            float h = .16f;
            if (model != null)
            {
                model.transform.position = Vector3.zero; model.transform.rotation = Quaternion.identity;
                var rs = model.GetComponentsInChildren<Renderer>();
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float thinPlus = 0, thinMinus = 0; int nPlus = 0, nMinus = 0;
                foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
                {
                    var mesh = mf.sharedMesh; if (mesh == null || !mesh.isReadable) continue;
                    foreach (var v in mesh.vertices)
                    {
                        Vector3 wv = mf.transform.TransformPoint(v);
                        float t = Mathf.InverseLerp(b.min.x, b.max.x, wv.x);
                        if (t > .9f) { thinPlus = Mathf.Max(thinPlus, Mathf.Abs(wv.y - b.center.y)); nPlus++; }
                        if (t < .1f) { thinMinus = Mathf.Max(thinMinus, Mathf.Abs(wv.y - b.center.y)); nMinus++; }
                    }
                }
                bool muzzlePlusX = nPlus > 0 && nMinus > 0 ? thinPlus < thinMinus : b.center.x < 0;
                float scale = len / b.size.x;
                var holder = new GameObject("model").transform;
                model.transform.SetParent(holder, true);
                model.transform.localPosition = -b.center;
                holder.localScale = Vector3.one * scale;
                holder.localRotation = Quaternion.Euler(0, muzzlePlusX ? -90 : 90, 0);
                holder.SetParent(pivot, false);
                h = b.size.y * scale;
                holder.localPosition = new Vector3(0, h * .12f, len * .12f);
                foreach (var r in rs)
                {
                    var mats = r.materials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var src = mats[i];
                        var m = new Material(metal);
                        float lum = src.color.grayscale;
                        m.SetColor("_Color", lum > .06f ? new Color(.2f, .15f, .11f) : new Color(.09f, .095f, .105f));
                        mats[i] = m;
                    }
                    r.materials = mats;
                }
                foreach (var c in model.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            }
            else Part(pivot, PrimitiveType.Cube, new Vector3(0, 0, len * .3f), new Vector3(.06f, .1f, len), metal);

            float top = h * .55f;
            float muzzleZ = len * .62f;
            // Picatinny rail with teeth
            Part(pivot, PrimitiveType.Cube, new Vector3(0, top, len * .12f), new Vector3(.028f, .012f, len * .42f), dark);
            for (int i = 0; i < 9; i++) Part(pivot, PrimitiveType.Cube, new Vector3(0, top + .009f, -len * .07f + i * len * .045f), new Vector3(.03f, .006f, .01f), dark);
            // Optic
            Vector3 sight = new Vector3(0, top + .045f, len * .05f);
            if (w.sight == "scope")
            {
                Part(pivot, PrimitiveType.Cylinder, new Vector3(0, top + .05f, len * .05f), new Vector3(.042f, len * .2f, .042f), dark, new Vector3(90, 0, 0));
                Part(pivot, PrimitiveType.Cylinder, new Vector3(0, top + .05f, len * .05f + len * .2f), new Vector3(.055f, .025f, .055f), dark, new Vector3(90, 0, 0));
                Part(pivot, PrimitiveType.Cylinder, new Vector3(0, top + .05f, len * .05f - len * .19f), new Vector3(.05f, .02f, .05f), dark, new Vector3(90, 0, 0));
                var lens = Part(pivot, PrimitiveType.Cylinder, new Vector3(0, top + .05f, len * .05f + len * .222f), new Vector3(.046f, .002f, .046f), Arena.Glow(new Color(.3f, .6f, 1f), 1.4f), new Vector3(90, 0, 0));
                Part(pivot, PrimitiveType.Cube, new Vector3(0, top + .02f, len * .0f), new Vector3(.02f, .025f, .02f), dark);
                Part(pivot, PrimitiveType.Cube, new Vector3(0, top + .02f, len * .1f), new Vector3(.02f, .025f, .02f), dark);
                sight = new Vector3(0, top + .05f, len * .05f);
            }
            else if (w.sight == "holo")
            {
                Part(pivot, PrimitiveType.Cube, new Vector3(0, top + .02f, len * .06f), new Vector3(.045f, .02f, .07f), dark);
                Part(pivot, PrimitiveType.Cube, new Vector3(-.022f, top + .05f, len * .06f + .025f), new Vector3(.006f, .05f, .02f), dark);
                Part(pivot, PrimitiveType.Cube, new Vector3(.022f, top + .05f, len * .06f + .025f), new Vector3(.006f, .05f, .02f), dark);
                Part(pivot, PrimitiveType.Cube, new Vector3(0, top + .076f, len * .06f + .025f), new Vector3(.05f, .006f, .02f), dark);
                var glass = Part(pivot, PrimitiveType.Cube, new Vector3(0, top + .05f, len * .06f + .03f), new Vector3(.04f, .045f, .002f), new Material(Resources.Load<Material>("Materials/Holo") ?? Fx.Additive));
                glass.GetComponent<Renderer>().material.SetColor("_Color", new Color(.15f, .3f, .35f));
                Part(pivot, PrimitiveType.Sphere, new Vector3(0, top + .05f, len * .06f + .031f), new Vector3(.004f, .004f, .001f), Arena.Glow(new Color(1f, .15f, .15f), 8f));
                sight = new Vector3(0, top + .05f, len * .06f);
            }
            else if (w.sight == "reddot")
            {
                Part(pivot, PrimitiveType.Cube, new Vector3(0, top + .018f, len * .08f), new Vector3(.03f, .016f, .05f), dark);
                Part(pivot, PrimitiveType.Cube, new Vector3(-.016f, top + .042f, len * .08f), new Vector3(.004f, .032f, .012f), dark);
                Part(pivot, PrimitiveType.Cube, new Vector3(.016f, top + .042f, len * .08f), new Vector3(.004f, .032f, .012f), dark);
                Part(pivot, PrimitiveType.Cube, new Vector3(0, top + .059f, len * .08f), new Vector3(.036f, .004f, .012f), dark);
                Part(pivot, PrimitiveType.Sphere, new Vector3(0, top + .042f, len * .08f + .021f), new Vector3(.004f, .004f, .001f), Arena.Glow(new Color(1f, .15f, .15f), 8f));
                sight = new Vector3(0, top + .042f, len * .08f);
            }
            parts.sightLocal = sight;
            // Muzzle device
            if (w.muzzleDevice == "suppressor")
            {
                Part(pivot, PrimitiveType.Cylinder, new Vector3(0, h * .2f, muzzleZ + .07f), new Vector3(.034f, .08f, .034f), dark, new Vector3(90, 0, 0));
                muzzleZ += .16f;
            }
            else if (w.muzzleDevice == "brake")
            {
                Part(pivot, PrimitiveType.Cube, new Vector3(0, h * .2f, muzzleZ + .03f), new Vector3(.035f, .028f, .06f), dark);
                Part(pivot, PrimitiveType.Cube, new Vector3(0, h * .2f, muzzleZ + .03f), new Vector3(.045f, .008f, .012f), metal);
                muzzleZ += .06f;
            }
            else
            {
                Part(pivot, PrimitiveType.Cylinder, new Vector3(0, h * .2f, muzzleZ + .025f), new Vector3(.026f, .025f, .026f), dark, new Vector3(90, 0, 0));
                muzzleZ += .05f;
            }
            parts.muzzle = new GameObject("muzzle").transform; parts.muzzle.SetParent(pivot, false); parts.muzzle.localPosition = new Vector3(0, h * .2f, muzzleZ);
            // Magazine (separate transform so it can drop on reload)
            var magRoot = new GameObject("弹匣").transform; magRoot.SetParent(pivot, false); magRoot.localPosition = new Vector3(0, -h * .32f, len * .1f);
            if (w.pellets > 1) Part(magRoot, PrimitiveType.Cube, Vector3.zero, new Vector3(.03f, .05f, .12f), polymer);
            else if (w.id == "LMG-2") { Part(magRoot, PrimitiveType.Cube, new Vector3(-.03f, -.02f, 0), new Vector3(.08f, .1f, .12f), polymer); }
            else { Part(magRoot, PrimitiveType.Cube, new Vector3(0, -.04f, 0), new Vector3(.026f, .11f, .05f), polymer, new Vector3(-12, 0, 0)); Part(magRoot, PrimitiveType.Cube, new Vector3(0, -.095f, .01f), new Vector3(.03f, .01f, .055f), dark); }
            parts.mag = magRoot;
            // Bolt / charging handle and ejection port
            parts.bolt = Part(pivot, PrimitiveType.Cube, new Vector3(.024f, h * .15f, len * .02f), new Vector3(.012f, .018f, .05f), metal);
            parts.boltRest = parts.bolt.localPosition;
            parts.eject = new GameObject("抛壳口").transform; parts.eject.SetParent(pivot, false); parts.eject.localPosition = new Vector3(.03f, h * .15f, len * .04f);
            parts.foregrip = new Vector3(0, h * .02f, len * .32f);
            // V4 detail pass: handguard vents, vertical grip, trigger guard, stock pad, sling loops, per-class extras.
            for (int i = 0; i < 5; i++)
            {
                Part(pivot, PrimitiveType.Cube, new Vector3(.026f, h * .12f, len * (.24f + i * .055f)), new Vector3(.004f, .012f, .028f), dark);
                Part(pivot, PrimitiveType.Cube, new Vector3(-.026f, h * .12f, len * (.24f + i * .055f)), new Vector3(.004f, .012f, .028f), dark);
            }
            if (w.id != "FS-12" && w.id != "DMR-3")
            {
                Part(pivot, PrimitiveType.Cylinder, new Vector3(0, -h * .2f, len * .34f), new Vector3(.026f, .045f, .026f), polymer);
                Part(pivot, PrimitiveType.Cylinder, new Vector3(0, -h * .2f - .045f, len * .34f), new Vector3(.03f, .004f, .03f), Arena.Glow(accent, 2f));
            }
            Part(pivot, PrimitiveType.Cube, new Vector3(0, -h * .2f, -len * .02f), new Vector3(.006f, .006f, .07f), dark);
            Part(pivot, PrimitiveType.Cube, new Vector3(0, -h * .05f, -len * .38f), new Vector3(.04f, h * .55f, .018f), polymer);
            Part(pivot, PrimitiveType.Cylinder, new Vector3(-.026f, 0, -len * .3f), new Vector3(.018f, .003f, .018f), metal, new Vector3(0, 0, 90));
            Part(pivot, PrimitiveType.Cylinder, new Vector3(-.026f, 0, len * .42f), new Vector3(.018f, .003f, .018f), metal, new Vector3(0, 0, 90));
            if (w.id == "LMG-2")
            {
                for (int i = -1; i <= 1; i += 2)
                    Part(pivot, PrimitiveType.Cube, new Vector3(i * .03f, -h * .3f, len * .5f), new Vector3(.008f, .2f, .008f), dark, new Vector3(-25, 0, i * 18));
                Part(pivot, PrimitiveType.Cube, new Vector3(-.045f, -h * .05f, len * .08f), new Vector3(.05f, .07f, .1f), polymer);
            }
            if (w.id == "FS-12")
                for (int i = 0; i < 4; i++)
                {
                    Part(pivot, PrimitiveType.Cylinder, new Vector3(.032f, h * .02f, len * (.0f + i * .035f)), new Vector3(.016f, .02f, .016f), Arena.Glow(new Color(1f, .3f, .15f), 1.2f), new Vector3(90, 0, 0));
                }
            if (w.id == "DMR-3")
                for (int i = -1; i <= 1; i += 2)
                    Part(pivot, PrimitiveType.Cube, new Vector3(i * .02f, h * .2f, muzzleZ - .03f), new Vector3(.006f, .03f, .05f), dark);
            // Neon accents
            Part(pivot, PrimitiveType.Cube, new Vector3(.027f, h * .05f, len * .25f), new Vector3(.003f, .006f, len * .3f), Arena.Glow(accent, 2f));
            Part(pivot, PrimitiveType.Cube, new Vector3(-.027f, h * .05f, len * .25f), new Vector3(.003f, .006f, len * .3f), Arena.Glow(accent, 2f));
            // Tactical laser
            if (w.laser)
            {
                Part(pivot, PrimitiveType.Cube, new Vector3(.032f, h * .02f, len * .38f), new Vector3(.018f, .022f, .06f), dark);
                parts.laser = new GameObject("激光").transform; parts.laser.SetParent(pivot, false); parts.laser.localPosition = new Vector3(.032f, h * .02f, len * .41f);
                var beam = parts.laser.gameObject.AddComponent<LaserBeam>(); beam.color = new Color(1f, .15f, .2f); beam.firstPerson = firstPerson;
            }
            return pivot;
        }
    }

    public class LaserBeam : MonoBehaviour
    {
        public Color color; public bool firstPerson; LineRenderer lr; Light dot;
        void Start()
        {
            lr = gameObject.AddComponent<LineRenderer>(); lr.material = Fx.Additive; lr.positionCount = 2;
            lr.startWidth = firstPerson ? .004f : .012f; lr.endWidth = .006f;
            lr.startColor = color; lr.endColor = new Color(color.r, color.g, color.b, .1f);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dot = new GameObject("激光点").AddComponent<Light>(); dot.type = LightType.Point; dot.color = color; dot.range = .5f; dot.intensity = 3; dot.shadows = LightShadows.None;
        }
        void LateUpdate()
        {
            if (lr == null) return;
            Vector3 a = transform.position, dir = transform.forward;
            var f = GetComponentInParent<Fighter>();
            Vector3 b = a + dir * 40f;
            var hits = Physics.RaycastAll(a, dir, 40f, ~0, QueryTriggerInteraction.Ignore);
            float best = 40f;
            foreach (var h in hits) { if (f != null && h.collider.transform.IsChildOf(f.transform)) continue; if (h.distance < best) { best = h.distance; b = h.point; } }
            lr.SetPosition(0, a); lr.SetPosition(1, b);
            dot.transform.position = b - dir * .05f;
            bool on = f == null || f.alive;
            lr.enabled = on; dot.enabled = on;
        }
        void OnDestroy() { if (dot != null) Destroy(dot.gameObject); }
    }
}
