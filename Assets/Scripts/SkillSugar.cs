using UnityEngine;

namespace NeonSiege
{
    // V43：技能 / 大招的立体碎块。只加表现，规则、时长、范围、音效都不变。
    public static class SkillSugar
    {
        public static int Pops, Ults, Scatters;   // 测试读
        static readonly Color Cream = new Color(1f, .96f, .88f), Pink = new Color(1f, .62f, .82f), Mint = new Color(.45f, .93f, .8f), Cola = new Color(.5f, .24f, .13f), Toast = new Color(1f, .76f, .38f), Nori = new Color(.12f, .36f, .24f), Wasabi = new Color(.66f, .92f, .22f);
        static Vector3 ToCam(Vector3 p) { var c = Camera.main; return c != null ? (c.transform.position - p).normalized : Vector3.up; }

        // Fx.Burst 的大把圆点 → 立体糖粒：往上飘的当气泡，往下掉的当糖针 / 脆片
        public static void Scatter(Vector3 at, Vector3 dir, Color c, int count, float speed, float size, float life, float gravity)
        {
            Scatters++; int n = Mathf.Clamp(count / 4, 3, 12); float s = Mathf.Clamp(size * 1.5f, .09f, .26f), t = Mathf.Clamp(life * 1.1f, .35f, 1.2f);
            if (gravity <= .1f) SugarBits.Fly(Bit.Puff, at, dir, n, speed * .8f, s * .8f, t, c, .55f, gravity * 9.8f);
            else SugarBits.Fly(count % 3 == 0 ? Bit.Shard : Bit.Sprinkle, at, dir, n, speed, s, t, c, .55f, Mathf.Max(5f, gravity * 9.8f));
        }

        public static void Pop(string tag, Vector3 at, Vector3 n, Color c, float size)
        {
            Pops++; Vector3 cam = ToCam(at), up = at + n * .25f;
            switch (tag)
            {
                case "汽水冲刺":   // 开罐：泡沫往后喷。自己是第一人称，不放大片
                    SugarBits.Fly(Bit.Puff, at, n, 8, 5f, .13f, .5f, Cream, .5f, -1f); SugarBits.Fly(Bit.Puff, at, n, 6, 6f, .1f, .45f, Cola, .5f, 3f); break;
                case "冲刺落地":
                    SugarBits.Crown(at, n, .7f, .3f, Cream); for (int i = 0; i < 8; i++) { Vector3 d = Quaternion.Euler(0, i * 45, 0) * Vector3.forward; SugarBits.Fly(Bit.Puff, at + d * .5f + Vector3.up * .1f, d + Vector3.up * .3f, 1, 3.6f, .2f, .55f, i % 2 == 0 ? Cream : Cola, .1f, 0f); } break;
                case "威化墙":
                    SugarBits.Fly(Bit.Shard, up, Vector3.up, 12, 5f, .17f, .8f, Toast, .9f); SugarBits.Cloud(up, Vector3.up, 7, 1f, .24f, .45f, Cream); SugarBits.Rays(up + Vector3.up * .5f, cam, 9, .8f, .2f, Toast); break;
                case "布丁盾":
                    SugarBits.Crown(at, n, .7f, .3f, new Color(1f, .62f, .2f)); SugarBits.Fly(Bit.Cream, up, Vector3.up, 6, 5f, .13f, .85f, Color.white, .7f); SugarBits.Fly(Bit.Puff, up, Vector3.up, 8, 4.4f, .08f, .7f, new Color(1f, .7f, .3f), .8f, 9f); break;
                case "芥末签":
                    SugarBits.Crown(at, n, .55f, .28f, Wasabi); SugarBits.Rays(at + n * .06f, cam, 9, .6f, .2f, Wasabi); SugarBits.Fly(Bit.Shard, at, n, 6, 4f, .09f, .6f, new Color(.85f, .7f, .4f), .7f); break;
                case "啊嚏":
                    SugarBits.Cloud(up, Vector3.up, 14, 1.3f, .42f, .8f, Wasabi); SugarBits.Rays(up, cam, 12, 1.5f, .26f, Wasabi); SugarBits.Rays(up + cam * .1f, cam, 7, .8f, .2f, Cream); break;
                case "蛋糕爆破":
                    SugarBits.Fly(Bit.Cream, up, n + Vector3.up, 8, 8f, .24f, 1.1f, Color.white, .9f); SugarBits.Fly(Bit.Haw, up, n + Vector3.up, 5, 8.5f, .2f, 1.2f, Color.white, .9f); SugarBits.Fly(Bit.Star, up, n + Vector3.up, 6, 7.5f, .22f, 1.1f, HitFeel.Gold, .9f); SugarBits.Cloud(up, Vector3.up, 6, 1.4f, .4f, .7f, Pink); break;
                case "棉花糖迷雾":
                    SugarBits.Cloud(up, Vector3.up, 12, 1.8f, .55f, 1f, Pink); SugarBits.Cloud(up, Vector3.up, 8, 1.3f, .45f, .9f, new Color(.8f, .72f, 1f)); SugarBits.Fly(Bit.Star, up, Vector3.up, 7, 5.5f, .17f, 1.1f, Cream, .9f, 7f); break;
                default:
                    SugarBits.Rays(at + n * .1f, cam, 9, Mathf.Clamp(size, .4f, 1.4f), .2f, c); SugarBits.Fly(Bit.Star, up, n, 4, 4f, .14f, .8f, c); break;
            }
        }

        // 爆破模式的团队大招（TeamPower）：圆环边上一圈食物往上蹦 = 看得见的作用范围；beat 0 = 放出，1 以上 = 每一拍
        public static int Teams;
        public static void Team(Role role, Vector3 at, float radius, Color tint, int beat, bool self)
        {
            if (!Fx.Pastel || !SugarBits.Ready) return;
            Teams++; Vector3 cam = ToCam(at + Vector3.up), c = at + Vector3.up * .5f; int n = Mathf.Clamp(Mathf.RoundToInt(radius * 1.8f), 12, 36); if (CandyFeedback.Calm) n /= 2;
            Bit kind = role == Role.Falcon ? Bit.Boba : role == Role.Rivet ? Bit.Haw : role == Role.Ironwall ? Bit.Cream : role == Role.Raven ? Bit.Sushi : role == Role.Ember ? Bit.Star : Bit.Puff;
            Color food = kind == Bit.Star || kind == Bit.Puff ? tint : Color.white; float off = Random.value * 360f;
            for (int i = 0; i < n; i++)
            {
                Vector3 d = Quaternion.Euler(0, off + 360f * i / n, 0) * Vector3.forward, rim = at + d * radius;
                SugarBits.Fly(i % 2 == 0 ? Bit.Sprinkle : kind, rim + Vector3.up * .15f, Vector3.up + d * .12f, 1, 5.2f, i % 2 == 0 ? .2f : .26f, .85f, i % 2 == 0 ? tint : food, .06f, 12f);   // 边界
                if (i % 2 == 0) SugarBits.Fly(kind, at + d * .9f + Vector3.up * .3f, d + Vector3.up * .35f, 1, Mathf.Clamp(radius * 1.3f, 6f, 13f), .22f, .9f, food, .05f, 9f);          // 从中心往外冲
            }
            if (!self || role == Role.Ember)
            {
                SugarBits.Rays(c + Vector3.up * .6f, cam, beat == 0 ? 12 : 9, beat == 0 ? 1.7f : 1.3f, .28f, tint); SugarBits.Rays(c + Vector3.up * .6f + cam * .1f, cam, 7, .9f, .22f, Cream);
                SugarBits.Cloud(c, Vector3.up, 8, 1.1f, .34f, .6f, Color.Lerp(tint, Color.white, .55f));
            }
            SugarBits.Fly(Bit.Star, at + Vector3.up * .3f, Vector3.up, 6, 7f, .2f, 1.1f, HitFeel.Gold, .8f);
        }

        public static void Ult(Role role, Fighter f, Vector3 at, Vector3 ground)
        {
            if (!SugarBits.Ready || f == null) return;
            Ults++; Vector3 chest = f.Chest, fw = f.transform.forward, cam = ToCam(chest); bool self = f.human && Match.I != null && Match.I.player == f;   // 自己放的往身前送，不糊镜头
            Vector3 c = self ? chest + fw * 1.8f : chest;
            switch (role)
            {
                case Role.Falcon:
                    SugarBits.Rays(c, cam, 14, 1.8f, .32f, Toast); SugarBits.Fly(Bit.Shard, c, fw + Vector3.up, 14, 8f, .22f, 1.1f, Toast, .8f); SugarBits.Fly(Bit.Sprinkle, c, fw + Vector3.up, 12, 7f, .12f, 1.1f, Cream, .8f); SugarBits.Fly(Bit.Puff, c, Vector3.up, 6, 6f, .2f, .9f, new Color(.4f, .82f, .3f), .8f, 10f); break;
                case Role.Rivet:
                    for (int i = -1; i <= 1; i++) { Vector3 q = Skills.GroundAt(at + fw * 3f) + f.transform.right * i * 2.5f; SugarBits.Crown(q, Vector3.up, 2f, .45f, Cream); SugarBits.Cloud(q + Vector3.up * .2f, Vector3.up, 6, 1.2f, .36f, .7f, Cream); SugarBits.Fly(Bit.Shard, q, Vector3.up, 5, 6f, .2f, 1f, Nori, .8f); } break;
                case Role.Ironwall:
                    SugarBits.Crown(at + Vector3.up * .05f, Vector3.up, 4.6f, .6f, new Color(1f, .4f, .62f)); for (int i = 0; i < 16; i++) { Vector3 d = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward; SugarBits.Fly(Bit.Puff, at + d * 4.2f + Vector3.up * .2f, Vector3.up + d * .3f, 1, 5f, .32f, 1f, i % 2 == 0 ? new Color(1f, .45f, .66f) : Cream, .1f, 7f); } break;
                case Role.Raven:
                    SugarBits.Rays(c, cam, 12, 1.5f, .3f, Wasabi); for (int i = 0; i < 12; i++) { Vector3 d = Quaternion.Euler(0, i * 30f, 0) * Vector3.forward; SugarBits.Fly(Bit.Sushi, chest + d * .8f, d + Vector3.up * .5f, 1, 6.5f, .24f, 1.1f, Color.white, .05f); } break;
                case Role.Ember:
                    SugarBits.Rays(ground + Vector3.up * .4f, ToCam(ground), 14, 2.4f, .36f, new Color(1f, .6f, .2f)); SugarBits.Fly(Bit.Star, ground + Vector3.up * .3f, Vector3.up, 12, 9f, .28f, 1.3f, HitFeel.Gold, .8f); for (int i = 0; i < 4; i++) SugarBits.Fly(Bit.Sprinkle, ground + Vector3.up * .3f, Vector3.up, 5, 8f, .18f, 1.2f, FoodFx.Confetti[i], .9f); break;
                default:
                    SugarBits.Cloud(ground + Vector3.up * .6f, Vector3.up, 16, 2.6f, .75f, 1.2f, Cream); SugarBits.Cloud(ground + Vector3.up * .6f, Vector3.up, 10, 2f, .6f, 1.1f, Pink); for (int i = 0; i < 4; i++) SugarBits.Fly(Bit.Sprinkle, ground + Vector3.up, Vector3.up, 6, 8f, .16f, 1.4f, i % 2 == 0 ? Mint : Pink, .9f, 7f); SugarBits.Fly(Bit.Star, ground + Vector3.up, Vector3.up, 8, 7f, .24f, 1.3f, Cream, .9f, 7f); break;
            }
        }
    }
}
