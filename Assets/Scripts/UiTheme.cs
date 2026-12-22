using System.Collections.Generic;
using UnityEngine;

namespace NeonSiege
{
    // ================================================================ V29.2：界面"莓果夜"风格
    //   V29（奶油卡片）和 V29.1（白卡 + 彩虹条）用户都觉得色调怪、太素、不精致 → 换一套统一配色：
    //   深莓紫半透明面板（上亮下暗的渐变 + 深色外描边 + 一圈细亮边）+ 奶油色字 + 三个强调色（珊瑚粉 / 柠檬黄 / 薄荷绿）。
    //   深色面板压在粉彩场景上对比强，原来为深色面板设计的浅色字也天然清楚。
    //   只在美食模式（ToonAssets.Available）生效，霓虹模式不变。
    //   各个 OnGUI 文件的 Fill / Round / Text 小工具统一交给这里：深色面板 → 莓果卡片，深色细条 → 槽，卡片里的亮色块 → 带色相的紫色块。
    public static class Candy
    {
        public static bool On { get { return ToonAssets.Available; } }

        static Font bodyFont, displayFont;
        public static Font BodyFont => !On ? Resources.Load<Font>("NotoSansSC") :
            bodyFont != null ? bodyFont : bodyFont = Resources.Load<Font>(BerryMarket.Path+"MarketSans") ?? Resources.Load<Font>("NotoSansSC");
        public static Font DisplayFont => displayFont != null ? displayFont : displayFont = Resources.Load<Font>(BerryMarket.Path+"MarketBlack") ?? BodyFont;
        public static float Scale(float w, float h) => Mathf.Min(h / 1080f, w / 1590f);
        // ---------------------------------------------------------------- 配色（唯一来源）
        public static readonly Color
            Plum = new Color(.175f, .104f, .27f),       // 面板
            PlumHi = new Color(.295f, .193f, .43f),    // 卡片里的卡片 / 次按钮
            PlumLo = new Color(.11f, .05f, .17f),    // 槽
            Cocoa = new Color(.08f, .03f, .12f),     // 外描边 / 字描边
            Cream = new Color(1f, .96f, .9f),        // 主文字
            Mute = new Color(.865f, .807f, .941f),       // 次要文字（原来的冷灰蓝 → 暖淡紫）
            Ink = new Color(.16f, .07f, .22f),       // 浅色贴纸上的深色字
            Berry = new Color(1f, .36f, .56f), BerryDark = new Color(.72f, .14f, .38f),
            Lemon = new Color(1f, .82f, .3f), Mint = new Color(.37f, .974f, .779f), MintDark = new Color(.104f, .59f, .52f), Sky = new Color(.42f, .74f, 1f), Peach = new Color(1f, .6f, .42f);
        public static readonly Color Blue = Sky, Grape = new Color(.62f, .45f, 1f), Orange = Peach, CreamDeep = PlumHi;

        public static int Cards, Buttons, Inked;   // 测试读

        // ---------------------------------------------------------------- 卡片登记（屏幕坐标），用来判断东西是不是画在卡片里
        static readonly List<Rect> cards = new List<Rect>(); static int frame = -1; static EventType evt; static Rect lastCard;
        static void Sync()
        {
            var t = Event.current != null ? Event.current.type : EventType.Repaint;
            if (Time.frameCount != frame || t != evt) { cards.Clear(); frame = Time.frameCount; evt = t; lastCard = default; }
        }
        static Rect ToScreen(Rect r)
        {
            var m = GUI.matrix; Vector3 a = m.MultiplyPoint(new Vector3(r.xMin, r.yMin, 0)), b = m.MultiplyPoint(new Vector3(r.xMax, r.yMax, 0));
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }
        public static bool InCard(Rect r)
        {
            Sync(); var c = ToScreen(r).center;
            for (int i = cards.Count - 1; i >= 0; i--) if (cards[i].Contains(c)) return true;
            return false;
        }
        static bool Same(Rect s, Rect k) { return Mathf.Abs(s.x - k.x) < 2 && Mathf.Abs(s.y - k.y) < 2 && Mathf.Abs(s.width - k.width) < 3 && Mathf.Abs(s.height - k.height) < 3; }

        public static float Lum(Color c) { return .3f * c.r + .59f * c.g + .11f * c.b; }
        static bool FullScreen(Rect r) { var s = ToScreen(r); return s.width >= Screen.width * .85f && s.height >= Screen.height * .6f; }
        public static bool PanelLike(Rect r, Color c) { return On && c.a >= .45f && Lum(c) < .25f && r.width >= 36 && r.height >= 22 && !FullScreen(r); }
        public static bool TrackLike(Rect r, Color c) { return On && c.a >= .45f && Lum(c) < .2f && r.height < 22 && r.height >= 3 && r.width >= 24; }

        // ---------------------------------------------------------------- 底层绘制
        static Texture2D grad;   // 竖向渐变：上亮下暗（乘在颜色上，面板有体积感）
        static Texture2D Grad { get { if (grad == null) { grad = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 64; y++) { float k = Mathf.Lerp(.78f, 1.06f, y / 63f); grad.SetPixel(0, y, new Color(k, k, k, 1)); } grad.Apply(); } return grad; } }
        static float Rad(Rect r, float radius) { return Mathf.Max(0, Mathf.Min(radius, Mathf.Min(r.width, r.height) * .5f)); }
        static Color A(Color c) { return new Color(c.r, c.g, c.b, c.a * GUI.color.a); }
        static void R(Rect r, Color c, float radius, float border = 0) { GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, A(c), border, Rad(r, radius)); }
        static void G(Rect r, Color c, float radius) { GUI.DrawTexture(r, Grad, ScaleMode.StretchToFill, true, 0, A(c), 0, Rad(r, radius)); }
        static Rect In(Rect r, float d) { return new Rect(r.x + d, r.y + d, r.width - d * 2, r.height - d * 2); }
        static void Shadow(Rect r, float radius)
        {
            R(new Rect(r.x - 1, r.y + 3, r.width + 2, r.height + 2), new Color(0, 0, 0, .16f), radius + 1);
            R(new Rect(r.x, r.y + 7, r.width, r.height), new Color(0, 0, 0, .14f), radius);
        }

        // ---------------------------------------------------------------- 卡片
        public static void Card(Rect r, float radius = 14, Color? fill = null, bool shadow = true)
        {
            Sync(); bool nested = InCard(r);
            Color f = fill ?? (nested ? PlumHi : Plum); f.a = fill.HasValue ? Mathf.Max(fill.Value.a, .9f) : nested ? .9f : .93f;
            if (shadow && !nested) Shadow(r, radius);
            if (!nested) R(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(Cocoa.r, Cocoa.g, Cocoa.b, .9f), radius + 2);   // 外描边
            G(r, f, radius);
            R(In(r, 1), new Color(1, 1, 1, nested ? .07f : .12f), radius - 1, 1.2f);   // 一圈细亮边
            var s = ToScreen(r); cards.Add(s); lastCard = s; Cards++;
        }
        // 原来的面板颜色如果带明显色相（比如敌方的暗红），卡片往那个色相偏一点
        static Color Tinted(Color orig)
        {
            Color.RGBToHSV(orig, out float h, out float s, out float v);
            if (s < .35f || v < .08f) return Plum;
            return Color.Lerp(Plum, Color.HSVToRGB(h, .75f, .9f), .16f);
        }
        // 彩色标签块：渐变 + 深描边，上面的字由调用方画
        public static void Chip(Rect r, Color c, float radius = 10, float border = 2f)
        {
            R(new Rect(r.x, r.y + 2, r.width, r.height), new Color(0, 0, 0, .25f), radius);
            R(new Rect(r.x - border, r.y - border, r.width + border * 2, r.height + border * 2), Cocoa, radius + border);
            G(r, c, radius);
            R(new Rect(r.x + 4, r.y + 2, r.width - 8, Mathf.Max(2, r.height * .28f)), new Color(1, 1, 1, .22f), radius * .6f);
        }
        // 卡片顶部一条强调色短条（横幅 / 弹窗用）
        public static void TopBar(Rect r, Color c, float w = -1) { float bw = w > 0 ? w : r.width - 40; R(new Rect(r.x + (r.width - bw) / 2, r.y - 1, bw, 5), c, 2.5f); }
        // 横向淡出（主菜单左侧面板）
        static Texture2D fade;
        public static void FadeRight(Rect r, Color c)
        {
            if (fade == null) { fade = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int i = 0; i < 256; i++) { float k = i / 255f; fade.SetPixel(i, 0, new Color(1, 1, 1, k < .55f ? 1f : Mathf.Pow(1f - (k - .55f) / .45f, 1.8f))); } fade.Apply(); }
            var o = GUI.color; GUI.color = A(c); GUI.DrawTexture(r, fade); GUI.color = o;
        }
        public static void Ring(Rect r, Color c, float radius, float w) { R(r, c, radius, w); }
        public static void Track(Rect r) { float rad = r.height * .5f; R(r, PlumLo, rad); R(r, new Color(0, 0, 0, .35f), rad, 1f); }
        // 圆角进度条（槽 + 渐变填充 + 高光）
        public static void Bar(Rect r, float k, Color c)
        {
            float rad = r.height * .5f; R(r, PlumLo, rad);
            if (k > .001f)
            {
                var f = new Rect(r.x, r.y, Mathf.Max(r.height, r.width * Mathf.Clamp01(k)), r.height);
                G(f, c, rad); R(new Rect(f.x + 2, f.y + 1, f.width - 4, Mathf.Max(1, r.height * .3f)), new Color(1, 1, 1, .3f), rad * .5f);
            }
            R(r, new Color(0, 0, 0, .4f), rad, 1f);
        }

        // ---------------------------------------------------------------- 字
        // 统一字色：深字提亮；冷灰白 → 奶油 / 暖淡紫；彩色字保留色相、保证够亮
        public static Color Tone(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            Color o;
            if (Lum(c) < .38f) o = s < .15f ? Mute : Color.HSVToRGB(h, Mathf.Min(s, .6f), .95f);
            else if (s < .22f) o = v > .9f ? Cream : Color.Lerp(Mute, Cream, Mathf.InverseLerp(.55f, .9f, v));
            else o = Color.HSVToRGB(h, Mathf.Clamp(s, .45f, .85f), Mathf.Max(v, .9f));
            o.a = c.a >= .12f ? Mathf.Max(c.a, .78f) : c.a; return o;
        }
        public static Color ToInk(Color c) { return Tone(c); }   // 旧名字
        public static Color Ink4(Rect r, Color c) { if (!On) return c; Inked++; return Tone(c); }
        public static Color Readable(Color c) { return Tone(c); }

        // 只给 16 号以上的字加粗；小字动态加粗会糊
        public static FontStyle Bold(GUIStyle s) { var f = s.fontStyle; if (On && s.font != DisplayFont && s.font != BodyFont && s.fontSize >= 16) s.fontStyle = FontStyle.Bold; return f; }

        static void Label(Rect r, string t, GUIStyle s, Color c) { var o = s.normal.textColor; s.normal.textColor = c; GUI.Label(r, t, s); s.normal.textColor = o; }
        // 字 + 深色描边 + 下投影（浮在画面上 / 大标题）
        public static void Outline(Rect r, string t, GUIStyle s, Color c, float px = 1.5f)
        {
            var fs = Bold(s); var dark = new Color(Cocoa.r, Cocoa.g, Cocoa.b, c.a * .92f);
            Label(new Rect(r.x, r.y + px + 1.5f, r.width, r.height), t, s, new Color(0, 0, 0, c.a * .45f));
            int n = px >= 2f ? 8 : 4;
            for (int i = 0; i < n; i++) { float ang = i * Mathf.PI * 2f / n + (n == 4 ? Mathf.PI / 4f : 0); Label(new Rect(r.x + Mathf.Cos(ang) * px, r.y + Mathf.Sin(ang) * px, r.width, r.height), t, s, dark); }
            Label(r, t, s, c); s.fontStyle = fs;
        }
        public static float OutlinePx(int size) { return size >= 36 ? 2.6f : size >= 22 ? 2f : size >= 16 ? 1.3f : 1f; }
        // 卡片里的字：只要一个 1 px 的柔和下投影
        static void Soft(Rect r, string t, GUIStyle s, Color c)
        {
            var fs = Bold(s);
            Label(new Rect(r.x, r.y + 1, r.width, r.height), t, s, new Color(0, 0, 0, c.a * .5f));
            Label(r, t, s, c); s.fontStyle = fs;
        }

        // 各文件 Txt / Text / Shadowed 的统一入口，返回 true = 已经画了
        public static bool Txt(Rect r, string t, GUIStyle s, Color c)
        {
            if (!On) return false;
            var tc = Tone(c); Inked++;
            if (InCard(r)) Soft(r, t, s, tc); else Outline(r, t, s, tc, OutlinePx(s.fontSize));
            return true;
        }

        // ---------------------------------------------------------------- 按钮
        //   主按钮：珊瑚粉渐变 + 底部厚度；次按钮：浅一档的紫 + 细亮边；悬停：抬起 2 px，次按钮出现珊瑚粉描边
        public static void Button(Rect r, string label, GUIStyle s, bool primary, bool enabled, bool hover)
        {
            Buttons++;
            bool down = hover && Input.GetMouseButton(0);
            float lift = down ? 3f : hover ? -2f : 0f, rad = Mathf.Min(15f, r.height * .5f);
            Color face = !enabled ? new Color(.24f, .16f, .31f) : primary ? (hover ? Color.Lerp(Mint, Color.white, .19f) : Mint) : (hover ? Color.Lerp(PlumHi, Grape, .27f) : PlumHi);
            Color lip = primary && enabled ? MintDark : PlumLo;
            R(new Rect(r.x - 2, r.y - 2 + lift, r.width + 4, r.height + 8 - lift), Cocoa, rad + 2);
            R(new Rect(r.x, r.y + (down ? 5 : 4), r.width, r.height), lip, rad);
            var fr = new Rect(r.x, r.y + lift, r.width, r.height);
            G(fr, face, rad);
            R(new Rect(fr.x + 6, fr.y + 2, fr.width - 12, Mathf.Min(7, fr.height * .22f)), new Color(1, 1, 1, primary ? .25f : .1f), rad * .6f);
            if (hover && !primary) R(fr, Mint, rad, 2f); else R(In(fr, 1), new Color(1, 1, 1, .12f), rad - 1, 1f);
            if (!enabled) { var fs = Bold(s); Label(fr, label, s, new Color(.6f, .52f, .68f)); s.fontStyle = fs; }
            else if (primary) Label(fr, label, s, Ink);
            else Soft(fr, label, s, Cream);
        }

        // ---------------------------------------------------------------- 各文件小工具的统一入口
        public static bool Fill(Rect r, Color c)
        {
            if (!On) return false;
            if (PanelLike(r, c)) { Card(r, Mathf.Min(10, r.height * .35f), InCard(r) ? (Color?)null : Tinted(c)); return true; }
            if (TrackLike(r, c)) { Track(r); return true; }
            if (PastelInCard(r, c)) { var o = GUI.color; GUI.color = A(Juicy(c)); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; return true; }
            return false;
        }
        public static bool Round(Rect r, Color c, float radius, float border)
        {
            if (!On) return false;
            if (border > 0) { Sync(); var s = ToScreen(r); foreach (var k in cards) if (Same(s, k)) return true; return false; }   // 卡片自带描边
            if (PanelLike(r, c)) { Card(r, Mathf.Max(radius, 10), InCard(r) ? (Color?)null : Tinted(c)); return true; }
            if (TrackLike(r, c)) { Track(r); return true; }
            if (PastelInCard(r, c)) { G(r, Juicy(c), radius); return true; }
            return false;
        }
        // 卡片里原来的亮色块（菜品卡头、计分板队伍行、英雄卡底）在深紫上太刺眼 → 混成带色相的紫
        static bool PastelInCard(Rect r, Color c)
        {
            if (c.a < .15f || r.width < 30 || r.height < 18) return false;
            Color.RGBToHSV(c, out _, out float sat, out _); if (sat > .6f && c.a >= .6f) return false;   // 本来就是饱和实色块（队伍色）→ 照画
            var e = Color.Lerp(Plum, c, c.a); return Lum(e) > .45f && InCard(r);
        }
        public static Color Juicy(Color c)
        {
            Color.RGBToHSV(new Color(c.r, c.g, c.b), out float h, out float s, out float v);
            if (s < .1f) return new Color(PlumHi.r, PlumHi.g, PlumHi.b, .95f);
            var o = Color.Lerp(PlumHi, Color.HSVToRGB(h, .7f, .95f), .42f); o.a = .97f; return o;
        }
        public static Color Vivid(Color c) { Color.RGBToHSV(c, out float h, out float s, out float v); return Color.HSVToRGB(h, Mathf.Max(s, .7f), Mathf.Max(v, .95f)); }
    }
}
