using UnityEngine;

namespace NeonSiege
{
    // V43：受击后仰 + 打飞。只动外观节点 body，碰撞体和受击判定留在 Fighter 上，位置不变。
    public partial class FighterAvatar
    {
        Quaternion leanRot = Quaternion.identity; Vector3 leanPos;
        Vector3 tilt, tiltV, slide, slideV;   // 世界方向的弹簧：tilt.xz = 往哪边倒（度），slide = 往哪边滑（米）
        bool launched; Vector3 fly, flyV, flyAxis; float flySpin, flyAngle, landedAt; int hops;
        public float KnockAngle => new Vector2(tilt.x, tilt.z).magnitude;   // 测试读
        public Vector3 KnockDir => new Vector3(tilt.x, 0, tilt.z);
        public Vector3 FlyOffset => fly; public int Hops => hops; public bool Launched => launched;

        void ResetKnock() { tilt = tiltV = slide = slideV = Vector3.zero; leanRot = Quaternion.identity; leanPos = Vector3.zero; launched = false; }

        public void Knock(Vector3 push, float strength, bool head)
        {
            if (!toon || deathT >= 0 || push.sqrMagnitude < 1e-4f) return;
            push.Normalize(); float k = strength * Mathf.Lerp(.6f, 1.2f, Mathf.InverseLerp(.4f, 1.4f, HitFeel.Power)) * (head ? 1.45f : 1f);
            tiltV += push * 640f * k; slideV += push * 3.2f * k;
            tiltV = Vector3.ClampMagnitude(tiltV, 1050f); slideV = Vector3.ClampMagnitude(slideV, 4.2f);   // 连续命中有上限：偏移始终小于半个身位
        }
        void StepKnock(float dt)
        {
            for (int n = 0; dt > 0 && n < 4; n++)
            {
                float h = Mathf.Min(dt, 1f / 60f); dt -= h;
                tiltV += (-240f * tilt - 15f * tiltV) * h; tilt += tiltV * h; slideV += (-240f * slide - 19f * slideV) * h; slide += slideV * h;
            }
        }
        Quaternion KnockRot
        {
            get
            {
                float a = KnockAngle; if (a < .05f) return Quaternion.identity;
                var parent = body.parent; Vector3 axis = Vector3.Cross(Vector3.up, KnockDir);
                return Quaternion.AngleAxis(a, parent != null ? parent.InverseTransformDirection(axis) : axis);
            }
        }
        Vector3 KnockPos => body.parent != null ? body.parent.InverseTransformVector(slide) : slide;

        public void Launch(Vector3 away, float speed, float up)
        {
            if (!toon || body == null) return;
            launched = true; hops = 0; landedAt = -1; fly = Vector3.zero; flyAngle = 0; flyV = away * speed + Vector3.up * up;
            flyAxis = Vector3.Cross(Vector3.up, away).normalized; flySpin = Mathf.Clamp(speed * 62f, 190f, 540f);
            deathStart = body.localRotation; HitFeel.Launches++;
        }
        // 返回 true = 可以消失了
        bool StepLaunch(float dt)
        {
            const float Half = .8f; float scale = body.localScale.y;
            Vector3 home = owner.transform.position, from = home + fly + Vector3.up * Half;
            dt = Mathf.Min(dt, 1f / 30f);
            flyV.y -= 17f * dt; Vector3 step = flyV * dt;
            // 撞墙：沿法线弹回一点（自己的碰撞体已经关了，别的角色不算墙）
            if (step.sqrMagnitude > 1e-8f && Physics.SphereCast(from, .25f, step.normalized, out RaycastHit h, step.magnitude + .1f, ~0, QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<Fighter>() == null)
            {
                if (h.normal.y < .5f)
                {
                    Vector3 n = h.normal; n.y = 0; n.Normalize(); float into = Vector3.Dot(flyV, n);
                    if (into < 0) { flyV -= n * into * 1.45f; flySpin *= .6f; Sfx.Play("food_toy_bounce", h.point, Mathf.Clamp01(-into / 8f) * .7f, 1.1f, 1f, 24f); SugarBits.Rays(h.point, h.normal, 6, .5f, .18f, Color.white); }
                    step = flyV * dt;
                }
            }
            fly += step;
            float ground = -40f;
            if (Physics.Raycast(home + fly + Vector3.up * (Half + .3f), Vector3.down, out RaycastHit g, 12f, ~0, QueryTriggerInteraction.Ignore) && g.collider.GetComponentInParent<Fighter>() == null) ground = g.point.y - home.y;
            if (flyV.y < 0 && fly.y <= ground)
            {
                fly.y = ground; hops++; landedAt = Time.time;
                Sfx.Play("food_toy_bounce", home + fly, hops == 1 ? .7f : .4f, hops == 1 ? 1f : 1.2f, 1f, 26f);
                SugarBits.Cloud(home + fly, Vector3.up, 4, .3f, .2f, .35f, Color.white);
                flyV = new Vector3(flyV.x * .5f, -flyV.y * .45f, flyV.z * .5f); flySpin *= .5f;
            }
            flyAngle += flySpin * dt;
            var parent = body.parent; Quaternion rot = Quaternion.AngleAxis(flyAngle, parent != null ? parent.InverseTransformDirection(flyAxis) : flyAxis) * deathStart;
            Vector3 mid = Vector3.up * Half * scale, local = parent != null ? parent.InverseTransformVector(fly) : fly;
            body.localRotation = rot; body.localPosition = local + mid - rot * mid;   // 绕身体中心翻滚，不是绕脚
            if (toonScale > 0)
            {
                float sq = landedAt > 0 ? Mathf.Exp(-(Time.time - landedAt) * 13f) * .3f : 0, st = Mathf.Clamp(flyV.magnitude * .012f, 0, .12f);
                transform.localScale = new Vector3(1 + sq - st * .5f, 1 - sq + st, 1 + sq - st * .5f) * toonScale;
            }
            return hops >= 2 || deathT > 1.15f;
        }
    }
}
