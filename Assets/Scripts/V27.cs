using UnityEngine;

namespace NeonSiege
{
    // ================================================================ V27：平衡（FS-12 / 炸弹撤离）
    //   FS-12 数值在 GameConfig.cs + CombatModel.cs（DataTables）；电脑撤离在 Bot.FleeBomb
    //   V27Hud —— 炸弹剩 ≤ 10 s 且玩家在爆炸范围里：屏幕中上方红字"快跑！"+ 倒计时 + 离安全还差几米，四边红色脉冲
    public class V27Hud : MonoBehaviour
    {
        public static V27Hud I;
        public const float WarnAt = 10f;
        public static void Ensure() { if (I == null) I = new GameObject("V27 HUD").AddComponent<V27Hud>(); }
        static GUIStyle big, small;
        public static bool ForceShow;   // 截图用

        // 现在该不该警告（测试读）
        public static bool Warn(Fighter p, out float left, out float toSafe)
        {
            left = 0; toSafe = 0; var m = Match.I;
            if (p == null || m == null || !p.alive || Match.Mode != GameMode.Bomb || !m.Planted || m.phase != Phase.Live) return false;
            left = m.bombTimer;
            Vector3 d = p.transform.position - m.bombPos; d.y = 0;
            toSafe = Config.BombBlastRadius - d.magnitude;
            return left <= WarnAt && toSafe > 0;
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var m = Match.I; var p = m != null ? m.player : null;
            if (!Warn(p, out float left, out float toSafe) && !ForceShow) return;
            if (ForceShow && m != null && p != null && !m.Planted) { left = 6.4f; toSafe = 7f; }
            if (big == null)
            {
                var font = Resources.Load<Font>("NotoSansSC");
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }; if (font != null) big.font = font;
                small = new GUIStyle(big) { fontStyle = FontStyle.Normal };
            }
            GUI.depth = 12;
            float W = Screen.width, H = Screen.height;
            float speed = left < 4f ? 9f : 5f, k = .5f + .5f * Mathf.Sin(Time.time * speed);
            // 四边红色脉冲（越近越亮）
            float a = (.25f + .35f * k) * Mathf.Lerp(.6f, 1f, Mathf.Clamp01(toSafe / Config.BombBlastRadius));
            var c0 = GUI.color; GUI.color = new Color(1f, .12f, .1f, a);
            float T = Mathf.Max(10f, H * .018f);
            GUI.DrawTexture(new Rect(0, 0, W, T), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(0, H - T, W, T), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, 0, T, H), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(W - T, 0, T, H), Texture2D.whiteTexture);
            // 中上方大字（比分栏下面）
            big.fontSize = Mathf.RoundToInt(H * .045f * (1f + .06f * k));
            small.fontSize = Mathf.RoundToInt(H * .022f);
            string t1 = "快跑！炸弹 " + left.ToString("0.0") + " 秒后爆炸";
            string t2 = "往外再跑 " + Mathf.CeilToInt(toSafe) + " 米（爆炸范围 " + Config.BombBlastRadius.ToString("0") + " 米）";
            Rect r1 = new Rect(0, H * .17f, W, H * .07f), r2 = new Rect(0, H * .17f + H * .065f, W, H * .04f);
            GUI.color = new Color(.1f, 0, 0, .8f); GUI.Label(new Rect(r1.x + 2, r1.y + 3, r1.width, r1.height), t1, big); GUI.Label(new Rect(r2.x + 1, r2.y + 2, r2.width, r2.height), t2, small);
            GUI.color = new Color(1f, .35f + .3f * k, .25f, 1f); GUI.Label(r1, t1, big);
            GUI.color = new Color(1f, .9f, .85f, 1f); GUI.Label(r2, t2, small);
            GUI.color = c0;
        }
    }
}
