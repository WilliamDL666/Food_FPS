using UnityEngine;

namespace NeonSiege
{
    // ================================================================ V43：打击感
    //   只改表现，不改判定：伤害、弹道、散布、后坐规则、移动、受击盒都不动。
    //   镜头只用"侧滚"和"视野"表达力度 —— 子弹沿镜头正前方飞，侧滚不改变正前方，所以不会让枪变不准。
    //   设置里的"打击力度"：0 轻 / 1 标准 / 2 重；低动态再减弱。
    public static class HitFeel
    {
        public static bool On => ToonAssets.Available;
        public static float Power => (GameSettings.HitPower == 0 ? .6f : GameSettings.HitPower == 2 ? 1.4f : 1f) * (CandyFeedback.Calm ? .4f : 1f);

        // 每把枪的"分量"：force = 打飞速度 m/s，roll = 开火侧滚（度），thump = 低频开火声音量，heavy = 单发重枪（命中也给顿帧）
        public struct Gun { public float force, roll, thump, fov; public bool heavy; public Bit bit; public string hit; public int bits; public float bitSize; }
        public static Gun Of(WeaponSpec w)
        {
            switch (w != null ? w.id : "")
            {
                case "SMG-7": return new Gun { force = 3.2f, roll = .22f, thump = .2f, fov = 0, bit = Bit.Boba, hit = "food_hit_smg7", bits = 4, bitSize = .085f };
                case "AR-9": return new Gun { force = 4.2f, roll = .34f, thump = .28f, fov = .1f, bit = Bit.Popcorn, hit = "food_hit_ar9", bits = 4, bitSize = .13f };
                case "LMG-2": return new Gun { force = 4.4f, roll = .3f, thump = .32f, fov = .1f, bit = Bit.Sushi, hit = "food_hit_lmg2", bits = 3, bitSize = .13f };
                case "DMR-3": return new Gun { force = 7.2f, roll = 1.3f, thump = .6f, fov = 1f, heavy = true, bit = Bit.Haw, hit = "food_hit_dmr3", bits = 5, bitSize = .12f };
                case "FS-12": return new Gun { force = 8.4f, roll = 1.8f, thump = .7f, fov = 1.4f, heavy = true, bit = Bit.Dumpling, hit = "food_hit_fs12", bits = 2, bitSize = .14f };
                case "BR-5": return new Gun { force = 4.8f, roll = .34f, thump = .28f, fov = .1f, bit = Bit.Cream, hit = "food_hit_br5", bits = 4, bitSize = .12f };
                default: return new Gun { force = 3.8f, roll = .5f, thump = .3f, fov = .15f, bit = Bit.Ketchup, hit = "food_hit_p9", bits = 5, bitSize = .1f };
            }
        }

        // ---------------------------------------------------------------- 顿帧分档（秒，真实时间）
        public enum Beat { None, Heavy, Head, Break, Kill, HeadKill, Melee, MeleeKill, Blast }
        public static float StopFor(Beat b)
        {
            float s;
            switch (b)
            {
                case Beat.Heavy: s = .022f; break;
                case Beat.Head: s = .03f; break;
                case Beat.Break: s = .034f; break;
                case Beat.Kill: s = .062f; break;
                case Beat.HeadKill: s = .09f; break;
                case Beat.Melee: s = .05f; break;
                case Beat.MeleeKill: s = .1f; break;
                case Beat.Blast: s = .075f; break;
                default: return 0;
            }
            return Mathf.Min(.13f, s * Power);
        }
        static float lastSmall = -9;
        public static void Stop(Beat b)
        {
            float s = StopFor(b); if (s < .012f || Match.I == null) return;
            bool small = b == Beat.Heavy || b == Beat.Head || b == Beat.Break;
            if (small) { if (Time.unscaledTime - lastSmall < .28f) return; lastSmall = Time.unscaledTime; }   // 连发武器不会一卡一卡
            Match.I.RequestHitstop(s);
        }
        // 命中该用哪一档：普通小口径不顿，免得影响跟枪
        public static Beat Judge(WeaponSpec w, bool head, bool broke, bool killed)
        {
            if (killed) return head ? Beat.HeadKill : Beat.Kill;
            bool heavy = Of(w).heavy;
            return broke ? Beat.Break : head && (heavy || w != null && w.pellets == 1 && w.ShotInterval > .16f) ? Beat.Head : heavy ? Beat.Heavy : Beat.None;
        }

        // ---------------------------------------------------------------- 开火（仅玩家）
        static float side = 1;
        public static void Fire(Fighter f, WeaponSpec w)
        {
            if (!On || f == null) return;
            var g = Of(w); side = w.automatic ? -side : 1f;
            f.punchRoll += side * g.roll * Power * Mathf.Lerp(1f, .45f, f.adsK);
            f.KickFov(g.fov * Power);
            Sfx.Play(g.heavy ? "food_fire_heavy" : "food_fire_low", f.transform.position, g.thump, Random.Range(.96f, 1.05f), 0f);
        }
        // 枪口：两小团跟着枪线往前顶的云 + 这把枪的一粒食物
        public static void Muzzle(WeaponSpec w, Vector3 p, Vector3 fw, Vector3 eject, Vector3 right, Vector3 up)
        {
            var g = Of(w); var c = Color.Lerp(FoodFx.For(w).splat, Color.white, .55f);
            SugarBits.Cloud(p + fw * .05f, fw, g.heavy ? 5 : 2, g.heavy ? .16f : .06f, g.heavy ? .095f : .045f, g.heavy ? .3f : .16f, c);
            if (g.heavy || Random.value < .5f) SugarBits.Fly(g.bit, eject, right + up * .8f + fw * .1f, 1, 2.6f, .032f, .5f, Color.white, .25f);
        }

        // ---------------------------------------------------------------- 打中人
        static int pelletFrame = -1, pelletHits; static Fighter pelletWho;
        public static readonly Color Gold = new Color(1f, .8f, .16f), Ice = new Color(.36f, .84f, 1f), Berry = new Color(1f, .3f, .5f);
        static Vector3 ToCam(Vector3 p) { var c = Camera.main; return c != null ? (c.transform.position - p).normalized : Vector3.up; }
        public static void Body(Vector3 point, Vector3 back, WeaponSpec w, bool head, bool armor, bool broke, Fighter victim)
        {
            // 霰弹：同一帧同一个人，前两颗全效果，后面只补一粒，画面不会糊成一团
            if (pelletFrame != Time.frameCount || pelletWho != victim) { pelletFrame = Time.frameCount; pelletWho = victim; pelletHits = 0; }
            bool lead = pelletHits++ < 2; var g = Of(w); var c = V28Fx.FoodColor(w);
            Vector3 spray = back + Vector3.up * .55f;
            SugarBits.Fly(g.bit, point, spray, lead ? g.bits : 1, 4.2f, g.bitSize, .7f, Color.white);
            if (lead) SugarBits.Crown(point + back * .03f, back, head ? .34f : .26f, .2f, c);
            if (armor && lead) SugarBits.Fly(Bit.Shard, point, spray, 3, 5f, .085f, .5f, Ice);
            if (head && lead)
            {
                SugarBits.Rays(point, ToCam(point), 7, .42f, .17f, Gold);
                SugarBits.Fly(Bit.Star, point + Vector3.up * .1f, Vector3.up * 1.2f + back * .5f, 4, 4.4f, .15f, .75f, Gold);
            }
            if (broke)
            {
                Vector3 m = victim != null ? victim.Chest : point;
                SugarBits.Fly(Bit.Shard, m, Vector3.up * .5f, 14, 6.2f, .16f, .85f, Ice, 1.1f); SugarBits.Rays(m, ToCam(m), 8, .6f, .2f, new Color(.8f, .97f, 1f));
            }
        }

        // ---------------------------------------------------------------- 收尾：按最后一下的武器给力度和碎块
        public static float Force(Fighter victim, out Bit bit, out bool explosive, out bool pan)
        {
            bit = Bit.Sprinkle; explosive = pan = false; float f = 4.2f;
            if (victim == null || victim.damageLog.Count == 0) return f;
            var r = victim.damageLog[victim.damageLog.Count - 1];
            if (r.kind == DamageKind.Gun && r.gun != null) { var g = Of(r.gun); bit = g.bit; f = g.force * Mathf.Lerp(1f, .7f, Mathf.InverseLerp(8f, 45f, r.distance)); }
            else if (r.kind == DamageKind.Melee) { pan = true; f = 7.6f; }
            else if (r.kind == DamageKind.Grenade || r.kind == DamageKind.Bomb || r.kind == DamageKind.Ult || r.kind == DamageKind.Skill) { explosive = true; f = 8.2f; }
            return f;
        }
        public static void Finisher(Fighter victim, bool head)
        {
            Force(victim, out Bit bit, out bool blast, out _); Vector3 at = victim.Chest, cam = ToCam(at);
            var team = Fx.Pop(Config.TeamColor(victim.team));
            SugarBits.Rays(at, cam, head ? 14 : 10, head ? 1.25f : .95f, .26f, head ? Gold : new Color(1f, .93f, .62f));
            SugarBits.Rays(at + cam * .06f, cam, 6, .6f, .2f, Color.white);
            SugarBits.Cloud(at, Vector3.up, 8, .55f, .4f, .5f, new Color(1f, .97f, .93f));
            SugarBits.Fly(bit, at, Vector3.up, 7, 6.2f, bit == Bit.Sprinkle ? .15f : .17f, 1f, bit == Bit.Sprinkle ? team : Color.white, .95f);
            for (int i = 0; i < 4; i++) SugarBits.Fly(Bit.Sprinkle, at, Vector3.up, 4, 6.8f, .13f, 1.1f, i == 0 ? team : FoodFx.Confetti[(i + Time.frameCount) % FoodFx.Confetti.Length], .95f, 10f);
            if (head) SugarBits.Fly(Bit.Star, at + Vector3.up * .4f, Vector3.up, 7, 6.4f, .2f, 1.05f, Gold, .8f);
            Kills++;
        }
        public static int Kills, Launches;   // 测试读

        // 变成一团彩带（角色落地消失 / 变身 / 道具打碎）
        public static void PartyPop(Vector3 at)
        {
            SugarBits.Cloud(at, Vector3.up, 7, .5f, .34f, .45f, Color.white);
            for (int i = 0; i < FoodFx.Confetti.Length; i++) SugarBits.Fly(Bit.Sprinkle, at, Vector3.up, 4, 6f, .125f, 1.1f, FoodFx.Confetti[i], .85f, 10f);
            SugarBits.Fly(Bit.Star, at, Vector3.up, 3, 5f, .14f, .9f, Gold, .8f);
        }

        // 打在墙面 / 地面
        public static void Surface(Vector3 point, Vector3 normal, WeaponSpec w)
        {
            var g = Of(w); bool pellet = w != null && w.pellets > 1;
            SugarBits.Crown(point, normal, FoodFx.For(w).splatSize * (pellet ? .5f : .75f), .2f, V28Fx.FoodColor(w));
            SugarBits.Fly(g.bit, point, normal + Vector3.up * .25f, pellet ? 1 : 3, 3.2f, g.bitSize * .62f, .55f, Color.white);
        }

        // 爆炸：尖刺 + 大云团 + 碎块。原来是一把橙色圆点加深灰色方块
        public static void Blast(Vector3 p, float radius)
        {
            StreetToy.Blast(p, Mathf.Clamp(radius, 1.5f, 7f));   // V44
            float r = Mathf.Clamp(radius, 1.5f, 7f); Vector3 cam = ToCam(p), c = p + Vector3.up * .35f;
            SugarBits.Rays(c, cam, 16, r * .8f, .26f, new Color(1f, .7f, .18f)); SugarBits.Rays(c + cam * .15f, cam, 11, r * .52f, .22f, new Color(1f, .96f, .75f));
            SugarBits.Cloud(c, Vector3.up, 16, r * .42f, r * .34f, .8f, new Color(1f, .95f, .88f)); SugarBits.Cloud(c, Vector3.up, 9, r * .28f, r * .26f, .6f, new Color(1f, .72f, .5f));
            SugarBits.Fly(Bit.Shard, c, Vector3.up * 1.3f, 14, 8.5f, .2f, 1.1f, new Color(1f, .78f, .42f), 1f);
            for (int i = 0; i < 4; i++) SugarBits.Fly(Bit.Sprinkle, c, Vector3.up * 1.4f, 5, 9f, .17f, 1.2f, FoodFx.Confetti[i], 1f);
        }
    }

    public partial class Fighter
    {
        internal float punchRoll;   // 只影响镜头侧滚，不改变镜头正前方
        internal void KickFov(float v) { fovKick += v; }
    }
}
