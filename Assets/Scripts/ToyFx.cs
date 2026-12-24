using System.Collections;
using UnityEngine;

namespace NeonSiege
{
    // V44：旧有互动物的新外观和新反馈。只管看和听，数值和规则在各自的类里
    public static class ToyFx
    {
        static readonly Color soda = new Color(.62f, .95f, 1f), snow = new Color(.86f, .98f, 1f), cream = new Color(1f, .97f, .9f);
        public static Transform Look(string id, Transform parent, float scale)
        {
            var t = ToyStreet.Add("Toy44" + id, parent, Vector3.zero); if (t == null) return null;
            t.localScale = Vector3.one * scale; foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; return t;
        }
        // 长按完成：一圈光环 + 星星
        public static void Done(Vector3 at)
        {
            if (!ToonAssets.Available) return;
            V28Fx.RingAt(at, Camera.main ? Camera.main.transform.position - at : Vector3.up, HitFeel.Gold, .8f, .32f); SugarBits.Fly(Bit.Star, at, Vector3.up, 4, 3f, .1f, .7f, HitFeel.Gold, .8f, 7f); Sfx.Play("food_treat_chime", at, .45f, 1.1f, 0f);
        }
        // 街区补给：拿走时按种类蹦碎块
        public static void Take(Vector3 at, int kind, bool cake)
        {
            if (cake) { SugarBits.Crown(at, Vector3.up, .6f, .3f, cream); SugarBits.Fly(Bit.Cream, at, Vector3.up, 4, 3.2f, .11f, .8f, Color.white); SugarBits.Fly(Bit.Haw, at, Vector3.up, 2, 3.4f, .1f, .8f, Color.white); }
            else if (kind == MarketKit.Tea) SugarBits.Fly(Bit.Boba, at, Vector3.up, 8, 3.6f, .1f, .9f, Color.white);
            else if (kind == MarketKit.Toast) { SugarBits.Fly(Bit.Cream, at, Vector3.up, 4, 3.2f, .12f, .8f, Color.white); SugarBits.Fly(Bit.Shard, at, Vector3.up, 4, 3.6f, .1f, .8f, new Color(1f, .75f, .35f)); }
            else SugarBits.Cloud(at, Vector3.up, 6, .45f, .2f, .5f, kind == MarketKit.Cloud ? cream : soda);
            for (int i = 0; i < 3; i++) SugarBits.Fly(Bit.Sprinkle, at, Vector3.up, 2, 3.6f, .09f, .9f, FoodFx.Confetti[i], .7f, 9f);
        }
        public static void Leak(Vector3 at, int n) { SugarBits.Fly(Bit.Puff, at, Vector3.up, n, 4.2f, .11f, .6f, soda, .55f, 11f); }
        public static void KegPop(Vector3 at)
        {
            SugarBits.Crown(at - Vector3.up * .45f, Vector3.up, 1.3f, .4f, soda); SugarBits.Fly(Bit.Puff, at, Vector3.up, 18, 8f, .2f, 1f, soda, .8f, 13f);
            SugarBits.Fly(Bit.Shard, at, Vector3.up, 10, 8f, .2f, 1.1f, new Color(.97f, .3f, .45f), .9f); Sfx.Play("food_fizz", at, .9f, .8f, 1f, 40f);
        }
        public static void Bounce(Vector3 at, Vector3 v)
        {
            Vector3 c = at + Vector3.up * .3f; SugarBits.Crown(c, Vector3.up, 1.1f, .28f, new Color(1f, .5f, .68f)); SugarBits.Fly(Bit.Puff, c, v.normalized + Vector3.up, 6, 5f, .14f, .7f, new Color(1f, .62f, .76f), .5f);
            SugarBits.Fly(Bit.Star, c, Vector3.up, 4, 5f, .13f, .8f, HitFeel.Gold, .7f, 9f); V28Fx.RingAt(c, Vector3.up, new Color(1f, .45f, .66f), 2.2f, .35f);
        }
        public static void PropHit(Vector3 at, bool freezer)
        {
            if (freezer) { SugarBits.Fly(Bit.Shard, at + Vector3.up * .5f, Vector3.up, 3, 3.6f, .11f, .7f, snow); SugarBits.Fly(Bit.Cream, at + Vector3.up * .5f, Vector3.up, 2, 3.4f, .12f, .8f, Color.white); }
            else SugarBits.Fly(Bit.Popcorn, at + Vector3.up * .5f, Vector3.up, 5, 4.4f, .13f, .9f, Color.white, .6f, 11f);
        }
        public static void PropBreak(Vector3 at, bool freezer)
        {
            Vector3 cam = Camera.main ? (Camera.main.transform.position - at).normalized : Vector3.up;
            SugarBits.Rays(at, cam, 13, 1.05f, .24f, freezer ? soda : HitFeel.Gold); SugarBits.Cloud(at, Vector3.up, 12, 1.3f, .7f, .8f, freezer ? snow : cream);
            if (freezer) { SugarBits.Fly(Bit.Shard, at, Vector3.up, 26, 8f, .24f, 1.2f, snow, .9f); SugarBits.Fly(Bit.Cream, at, Vector3.up, 8, 6f, .22f, 1.1f, Color.white, .8f); SugarBits.Crown(at - Vector3.up * .8f, Vector3.up, 1.2f, .4f, snow); }
            else SugarBits.Fly(Bit.Popcorn, at, Vector3.up, 44, 8.5f, .19f, 1.5f, Color.white, .8f, 12f);
        }
        public static IEnumerator Grow(Transform t)   // 冰晶从地里长出来
        {
            for (float k = 0; k < 1 && t; k += Time.deltaTime / .28f) { float q = k - 1; t.localScale = new Vector3(1, 1 + 2.7f * q * q * q + 1.7f * q * q, 1) * 1f; yield return null; }
            if (t) t.localScale = Vector3.one;
        }
    }
}
