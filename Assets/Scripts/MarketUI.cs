using System.Collections.Generic;
using UnityEngine;

namespace NeonSiege
{
    // 桌面版莓果夜市。沿用 GameUI 的 Overlay、选人、购买、快捷键及关卡状态。
    public partial class GameUI
    {
        static readonly GameMode[] Modes = { GameMode.Bomb, GameMode.FFA, GameMode.Cook, GameMode.Grow, GameMode.Range };
        static readonly string[] Rules =
        {
            "5v5 轮流攻守，先赢 " + Config.RoundsToWin + " 回合获胜",
            "六人混战，率先淘汰 " + Match.FFATarget + " 人获胜",
            "三人组队，收集食材下锅，先得 " + Match.CookTarget + " 分",
            "吃零食长大，时间到时体型最大者获胜",
            "自由练习，试试七款美食枪"
        };
        Texture2D dusk;
        bool pickingMode;
        int modeCursor;
        readonly Dictionary<int, GUIStyle> marketStyles = new Dictionary<int, GUIStyle>();
        readonly Dictionary<int, float> release = new Dictionary<int, float>();
        const float MenuWidth = 504;

        GUIStyle MarketStyle(int px, TextAnchor anchor = TextAnchor.MiddleLeft, bool heavy = false)
        {
            int id = (px * 10 + (int)anchor) * 2 + (heavy ? 1 : 0);
            if (marketStyles.TryGetValue(id, out var cached)) return cached;
            return marketStyles[id] = new GUIStyle(GUI.skin.label)
            {
                font = heavy ? Candy.DisplayFont : Candy.BodyFont, fontSize = px,
                alignment = anchor, wordWrap = false, clipping = TextClipping.Clip,
                padding = new RectOffset(), margin = new RectOffset(), richText = false
            };
        }

        void Print(Rect rect, string text, int px, Color color, bool heavy = false, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var style = MarketStyle(px, anchor, heavy);
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
        }

        void Middle(Rect rect, string text, int px, Color color, bool heavy = false)
        {
            Print(rect, text, px, color, heavy, TextAnchor.MiddleCenter);
        }

        void Sticker(Rect rect, string text, Color color, int size = 16)
        {
            Candy.Ring(rect, color, rect.height/2, 0);
            Middle(rect, text, size, Candy.Ink, true);
        }

        void MarketBackground(float w,float h) => PlaysetBackground(w,h);

        void LobbyKeys()
        {
            bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            if (pickingMode)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) pickingMode = false;
                if (Input.GetKeyDown(KeyCode.DownArrow)) modeCursor = (modeCursor+1)%Modes.Length;
                if (Input.GetKeyDown(KeyCode.UpArrow)) modeCursor = (modeCursor+Modes.Length-1)%Modes.Length;
                for (int i = 0; i < Modes.Length; i++)
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) { PickMode(i); return; }
                if (enter) PickMode(modeCursor);
                return;
            }
            if (enter || Input.GetKeyDown(KeyCode.Space)) BeginPlay();
            else if (Input.GetKeyDown(KeyCode.M)) OpenModes();
            else if (Input.GetKeyDown(KeyCode.T)) OpenLane();
            else if (Input.GetKeyDown(KeyCode.Y)) StartNightWalk();
            else if (Input.GetKeyDown(KeyCode.H)) { returnTo = Overlay.Menu; overlay = Overlay.Help; }
        }

        void OpenModes()
        {
            Sfx.Ui("click", .4f);
            pickingMode = true;
            modeCursor = System.Array.IndexOf(Modes, Match.Mode);
        }

        void PickMode(int i)
        {
            pickingMode = false;
            Sfx.Ui("select", .45f);
            QueueLobby(Modes[i], false);
        }

        // 点击区域固定，只有面层下沉，释放后短暂回弹。
        bool Plate(Rect slot, int id, bool primary, out Rect face, bool focus = false)
        {
            bool hover = slot.Contains(Event.current.mousePosition) && GUI.enabled;
            bool down = hover && Input.GetMouseButton(0);
            bool hit = GUI.Button(slot, GUIContent.none, GUIStyle.none);
            if (hit) release[id] = Time.unscaledTime;
            float delta = hover || focus ? -2 : 0;
            if (release.TryGetValue(id, out float when))
            {
                float f = (Time.unscaledTime - when) / .23f;
                if (f >= 1) release.Remove(id);
                else delta += 3 * Mathf.Cos(7*f) * (1-f)*(1-f);
            }
            face = slot; face.y += down ? 3 : delta;
            float rad = Mathf.Min(22, slot.height * .36f);
            var low = primary ? Candy.MintDark : Candy.Cocoa;
            var high = primary ? Candy.Mint : Candy.PlumHi;
            if (hover || focus) high = Color.Lerp(high, primary ? Color.white : Candy.Grape, .24f);
            Candy.Ring(new Rect(slot.x-3,slot.y-3,slot.width+6,slot.height+12), Candy.Cocoa, rad+3, 0);
            Candy.Ring(new Rect(slot.x,slot.y+5,slot.width,slot.height),low,rad,0);
            Candy.Ring(face, high, rad, 0);
            Candy.Ring(face, focus || hover ? (primary ? Candy.Cream : Candy.Mint) : new Color(1,1,1,.16f),rad,2);
            if (primary) Candy.Ring(new Rect(face.x+18,face.y+4,face.width-36,5), new Color(1,1,1,.46f),3,0);
            return hit;
        }

        void Lobby(float w,float h) => PlaysetLobby(w,h);

        void ModeList(float x, float y)
        {
            Print(new Rect(x,y,MenuWidth,78),"选择模式",51,Candy.Cream,true);
            for (int i=0;i<Modes.Length;i++)
            {
                bool chosen = Match.Mode == Modes[i];
                var r = new Rect(x, y+102+122*i, MenuWidth, 102);
                if (Event.current.type == EventType.MouseMove && r.Contains(Event.current.mousePosition)) modeCursor=i;
                bool hit = Plate(r,20+i,false,out var face,modeCursor==i);
                Sticker(new Rect(face.x+19,face.y+30,42,42),(i+1).ToString(),chosen ? Candy.Mint : Candy.Mute,20);
                Print(new Rect(face.x+80,face.y+8,320,46),Match.ModeName(Modes[i]),26,Candy.Cream,true);
                Print(new Rect(face.x+80,face.y+51,414,38),Rules[i],17,Candy.Mute);
                if (chosen) Print(new Rect(face.xMax-99,face.y+15,93,34),"当前",18,Candy.Mint,true);
                if (hit) PickMode(i);
            }
            if (Plate(new Rect(x,y+722,MenuWidth,62),7,false,out var close)) pickingMode=false;
            Middle(close,"返回主菜单    Esc",21,Candy.Cream,true);
        }


        static readonly string[] HatLabels = { "汉堡", "饭团", "布丁", "寿司", "纸杯蛋糕", "甜甜圈" };
        public void MarketCollection(float w, float h)
        {
            Backdrop(w,h,.84f);
            float x = w/2-732, y = h/2-457, right = x+746;
            Print(new Rect(x,y,522,81),"帽子与菜谱",51,Candy.Cream,true);
            Print(new Rect(x+344,y+18,780,54),$"累计击杀  {Collection.Kills}     /     变身  {Collection.Transforms}     /     胜场  {Collection.Wins}",21,Candy.Mute);
            if (Button(new Rect(x+1178,y+13,284,61),game.phase==Phase.MatchEnd?"返回小票    Esc":"返回主菜单    Esc",false)) FoodHud.showCollection=false;
            Print(new Rect(x,y+97,660,54),"英雄招牌帽",26,Candy.Lemon,true);
            for (int i=0; i<Config.Heroes.Length; i++)
            {
                var hero = Config.Heroes[i];
                Rect r = new Rect(x+i%3*233,y+164+i/3*243,218,228);
                Candy.Card(r,21,Color.Lerp(Candy.Plum,hero.tint,.19f));
                if (Portraits.hero.TryGetValue(hero.role,out var face) && face)
                    GUI.DrawTextureWithTexCoords(new Rect(r.x+22,r.y+12,174,163),face,new Rect(0,.25f,1,.75f));
                Candy.Ring(new Rect(r.x+5,r.y+168,208,55),Candy.Plum,17,0);
                Middle(new Rect(r.x,r.y+168,r.width,55),hero.name+"  ·  "+HatLabels[i],19,Candy.Cream,true);
            }
            Print(new Rect(x,y+666,215,53),"特别帽子",26,Candy.Lemon,true);
            Print(new Rect(x+152,y+669,510,50),"解锁后点击佩戴，再点一次取下",17,Candy.Mute);
            for (int i=0; i<Collection.SpecialHats.Length; i++)
            {
                string hat = Collection.SpecialHats[i];
                bool open=Collection.HatUnlocked(hat), on=Collection.EquippedHat==hat;
                Rect r = new Rect(x+i*233,y+736,218,155);
                Candy.Card(r,20);
                if (on || open && r.Contains(Event.current.mousePosition)) Candy.Ring(r,Candy.Mint,19,3);
                Sticker(new Rect(r.x+61,r.y+16,96,29),on?"佩戴中":open?"已解锁":"待解锁",on?Candy.Mint:open?Candy.Lemon:Candy.Mute,15);
                Middle(new Rect(r.x,r.y+52,r.width,49),Collection.HatName(hat),25,Candy.Cream,true);
                Middle(new Rect(r.x,r.y+101,r.width,35),open?(on?"点击取下":"点击佩戴"):Collection.HatCondition(hat),16,open?Candy.Mint:Candy.Mute);
                if (open && GUI.Button(r,GUIContent.none,GUIStyle.none))
                {
                    Collection.EquippedHat = on ? "" : hat;
                    Sfx.Ui("click", .4f);
                }
            }

            int lit=0;
            for (int i=0; i<Ingredients.Forms.Length; i++)
            {
                var form=Ingredients.Forms[i];
                bool done=Collection.Discovered(form);
                if (done) lit++;
                var r = new Rect(right,y+164+i*106,716,92);
                Candy.Card(r,17,null,false);
                var tint = Color.Lerp(Ingredients.FormColor(form),Candy.Cream,.25f);
                Candy.Ring(new Rect(r.x+13,r.y+14,7,64),tint,3.5f,0);
                Print(new Rect(r.x+39,r.y+8,157,42),Ingredients.FormName(form),22,tint,true);
                Print(new Rect(r.x+196,r.y+10,382,40),Ingredients.FormRecipe(form),19,Candy.Cream);
                Print(new Rect(r.x+40,r.y+48,665,34),Ingredients.FormEffect(form),17,Candy.Mute);
                Sticker(new Rect(r.xMax-116,r.y+14,99,30),done?"已做过":"未尝试",done?Candy.Mint:Candy.Mute,15);
            }
            Print(new Rect(right,y+97,360,54),"菜谱收藏",26,Candy.Lemon,true);
            Print(new Rect(right+364,y+97,351,54),$"已做过  {lit}  /  {Ingredients.Forms.Length}",20,Candy.Mint,true,TextAnchor.MiddleRight);
        }

        void ConfirmHero()
        {
            openingPick=false;
            if (game.phase == Phase.Prep) overlay = Overlay.Buy;
            else Close();
            if(!game.testMode && !game.autoplay) game.LogSession("confirm");
        }

        void Heading(Rect area,string titleText,string subtitle)
        {
            Print(new Rect(area.x,area.y,460,80),titleText,52,Candy.Cream,true);
            Print(new Rect(area.x+320,area.y+17,area.width-600,52),subtitle,21,Candy.Mute);
            string phase = Tutorial.Active ? "训练营" : PickingFirst?"选好再计时":game.phase == Phase.Prep
                ? "准备  " + Mathf.CeilToInt(Mathf.Max(0,game.phaseTimer)) + " 秒" : "查看";
            Sticker(new Rect(area.xMax-175,area.y+21,175,44),phase,Candy.Lemon,21);
        }

        void Lineup(float w, float h)
        {
            var p = game.player; if (p == null) return;
            Backdrop(w,h,.83f);
            var a = new Rect(w/2-748, h/2-459,1496,918);
            string team = Match.Mode == GameMode.Bomb ? p.team == game.AttackingTeam ? "进攻方" : "防守方" : Match.ModeName(Match.Mode);
            Heading(a,"选择英雄",team + "    /    悬停看技能演示，点击选中英雄");
            int previewIndex = 0;
            for (int i=0;i<Config.Heroes.Length;i++)
                if (Config.Heroes[i].role == p.role) previewIndex=i;
            for (int i=0;i<Config.Heroes.Length;i++)
            {
                var r = new Rect(a.x+i*252, a.y+108, 236, 441);
                var hero = Config.Heroes[i];
                bool mate = game.fighters.Exists(f => f != p && f.team==p.team && f.role==hero.role);
                if (RosterCard(r,hero,p.role==hero.role,mate)) previewIndex=i;
            }
            var previewHero=Config.Heroes[previewIndex];
            Special(new Rect(a.x,a.y+574,a.width,230), previewHero);
            FlavorShow(new Rect(a.x,a.yMax-78,486,72),previewHero,p);
            var mateHere=game.fighters.Find(f=>f!=p&&f.team==p.team&&f.role==previewHero.role);
            string choice=mateHere!=null?"交换后，队友使用"+p.Hero.name:previewHero.role==p.role?"已选中  "+p.Hero.name:"正在预览  "+previewHero.name;
            Middle(new Rect(a.xMax-482,a.yMax-80,480,36),choice,20,Candy.Mint,true);
            Middle(new Rect(a.xMax-482,a.yMax-43,480,32),PickingFirst?"确认后开始准备倒计时":"按 Esc 返回",17,Candy.Mute);
            var ok = new Rect(a.center.x-236,a.yMax-78,472,68);
            if (Button(ok, game.phase == Phase.Prep ? "确定并选择装备     Enter" : "关闭     Esc")) ConfirmHero();
        }

        bool RosterCard(Rect r, HeroSpec hero, bool mine, bool mate)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Color accent = Color.Lerp(hero.tint,Candy.Cream,.24f);
            Color surface = Color.Lerp(Candy.Plum,hero.tint,hover ? .38f : .21f);
            Candy.Card(r,22,surface);
            Candy.Ring(r,mine ? Candy.Mint : hover ? Candy.Lemon : Color.Lerp(surface,accent,.32f),22,mine ? 5 : 2);
            float lift=GameSettings.LowMotion||!hover?0:7+3*Mathf.Sin(Time.unscaledTime*4);
            var art = new Rect(r.x+10,r.y+12-lift,r.width-20,270);
            if (Portraits.hero.TryGetValue(hero.role, out var tex) && tex != null) GUI.DrawTexture(art,tex,ScaleMode.ScaleToFit);
            var label = new Rect(r.x+6,r.y+265,r.width-12,170);
            Candy.Ring(label,Candy.Plum,17,0);
            Middle(new Rect(r.x,r.y+275,r.width,44),hero.name,32,Candy.Cream,true);
            Middle(new Rect(r.x,r.y+322,r.width,29),hero.duty + "   /   " + hero.skill.Name,16,accent,true);
            Middle(new Rect(r.x,r.y+354,r.width,27),"护甲 " + hero.armorClass + " 级     头盔 " + hero.helmetClass + " 级",16,Candy.Mute);
            Sticker(new Rect(r.x+35,r.yMax-51,r.width-70,36),mine?"当前英雄":mate?"与队友交换":game.phase==Phase.Prep?"选择":"查看",mine?Candy.Mint:mate?Candy.Lemon:accent);
            if (GUI.Button(r,GUIContent.none,GUIStyle.none) && game.phase==Phase.Prep && !mine) game.SelectPlayerHero(hero.role);
            return hover;
        }

        void Paragraph(Rect r, string text, int px)
        {
            var style = MarketStyle(px,TextAnchor.UpperLeft);
            style.normal.textColor = Candy.Mute;
            style.wordWrap = true;
            GUI.Label(r,text,style);
            style.wordWrap = false;
        }

        void Special(Rect r, HeroSpec hero)
        {
            Candy.Card(r,22);
            var item = hero.weapon;
            var art = new Rect(r.x+26,r.y+49,312,118);
            var tex = GunIcon(item,true);
            if (tex!=null) GUI.DrawTexture(art,tex,ScaleMode.ScaleToFit);
            Sticker(new Rect(r.x+22,r.y+15,131,35),"招牌 7 折",Candy.Lemon,17);
            Middle(new Rect(r.x+15,r.y+168,330,40),item.id + "   " + item.name,23,Candy.Cream,true);
            string[] headings={ "F   " + hero.skill.Name, "被动", "X   " + FoodState.UltName(hero.role) };
            string[] detail={ hero.skill.Purpose + " " + hero.skill.HowTo, FoodState.Passive(hero.role), FoodGuide.UltEffect(hero.role) };
            for(int i=0;i<3;i++)
            {
                float x = r.x+365+374*i;
                Candy.Ring(new Rect(x,r.y+26,2,178),Candy.PlumHi,1,0);
                Print(new Rect(x+28,r.y+23,332,46),headings[i],23,i==0?Candy.Mint:i==1?Candy.Lemon:Candy.Berry,true);
                Paragraph(new Rect(x+28,r.y+81,314,132),detail[i],18);
            }
        }

        void Shop(float w,float h) => CaseShop(w,h);

        // 按阅读顺序排布，主数字不和名称、键位共用一行。
        void MarketHud(float width, float height, Fighter p)
        {
            if(p.Inspecting)InspectNote(width,height,p.inspection.Act);
            if(!GameSettings.ClassicStamina)SodaBar(width,height,p);
            const float x = 16;
            float y = height - 158;
            var accent = Color.Lerp(p.Hero.tint, Candy.Cream, .28f);
            Candy.Ring(new Rect(x,y,420,142),Jam,34,0);Candy.Ring(new Rect(x,y,420,142),Shell,34,4);
            var portrait = new Rect(x+9,y+9,100,124);
            Candy.Ring(portrait,Color.Lerp(Candy.Plum,p.Hero.tint,.29f),14,0);
            if (Portraits.hero.TryGetValue(p.role,out var face) && face)
                GUI.DrawTexture(portrait,face,ScaleMode.ScaleToFit);
            Candy.Ring(portrait,accent,14,2);
            Print(new Rect(x+124,y+7,64,32),p.Hero.name,22,Candy.Cream,true);
            Sticker(new Rect(x+185,y+11,52,24),p.Hero.duty,accent,14);
            Print(new Rect(x+249,y+8,153,30),$"甲 {p.armorClass} 级   盔 {p.helmetClass} 级",15,Candy.Mute,false,TextAnchor.MiddleRight);
            var hp = p.hp < 35 ? Candy.Berry : Candy.Mint;
            Print(new Rect(x+122,y+33,103,62),Mathf.CeilToInt(p.alive?p.hp:0).ToString(),46,hp,true);
            Candy.Bar(new Rect(x+223,y+46,178,14),p.hp/100f,hp);
            Candy.Bar(new Rect(x+223,y+67,115,9),p.armor/50f,Candy.Sky);
            Print(new Rect(x+341,y+58,62,26),"甲 "+Mathf.CeilToInt(p.armor),15,Candy.Sky,false,TextAnchor.MiddleRight);
            Candy.Ring(new Rect(x+119,y+94,289,38),Candy.PlumLo,11,0);
            bool ready = p.skillCharges > 0 && game.CanAct && !p.Silenced;
            SkillIcon(new Rect(x+123,y+95,36,36),p,ready);
            string cd = p.Silenced?"锁 "+Mathf.CeilToInt(p.silenceUntil-Time.time)+"s":!game.CanAct ? "准备中" : p.skillCharges < p.Hero.skill.maxCharges && p.skillRechargeAt > Time.time ?
                Mathf.CeilToInt(p.skillRechargeAt - Time.time)+" 秒" : "就绪";
            Print(new Rect(x+164,y+94,150,38),"F   "+p.Hero.skill.Name,16,ready?Candy.Cream:Candy.Mute,true);
            Print(new Rect(x+304,y+94,90,38),cd+"  ×"+p.skillCharges,15,ready?Candy.Mint:Candy.Mute,false,TextAnchor.MiddleRight);
            if (!p.Inspecting && ShowHowTo && !Tutorial.Active && overlay == Overlay.None && !NearLink && !TeachingLink && !p.bombBusy && !Skills.Previewing(p))
            {
                string how = p.Silenced?(p.pocket==MarketKit.Ice?"K   冰汽净化 · 解除技能封锁":"技能封锁 · 可由附近队友的冰汽解除"):"F   "+p.Hero.skill.HowTo;
                float bw = Mathf.Min(width-900, MarketStyle(16).CalcSize(new GUIContent(how)).x+32);
                var hint = new Rect((width-bw)/2,height-54,bw,36);
                Candy.Ring(hint,Candy.Plum,17,0); Middle(hint,how,16,Candy.Cream);
            }

            float right = width-436;
            var item = p.W;
            var amount = p.ammo <= item.magazine/4 ? Candy.Peach : Candy.Cream;
            Pill(new Rect(right,y+52,416,81),Jam,Shell,4);
            Tile(new Rect(right-4,y+42,98,98),ItemTile(item));
            Print(new Rect(right+98,y+52,163,81),item.name,24,Shell,true);
            Print(new Rect(right+245,y+48,100,84),p.IsReloading?"–":p.ammo.ToString(),43,amount,true,TextAnchor.MiddleRight);
            Print(new Rect(right+348,y+55,69,81),"/ "+item.magazine,19,Shell,true);
            var strip=new Rect(right+14,y+4,396,35);
            Pill(strip,Jam,Shell,2);
            Print(new Rect(right+29,y+4,114,35),"$ "+p.credits,17,Candy.Lemon,true);
            string state=p.IsReloading?"换弹中…":p.aiming?"右键退出":"R 换弹";
            if(p.HasCandyLens && p.aiming)
                Middle(new Rect(right+130,y+4,279,35),"滚轮 / J 变倍     右键退出",16,Soda,true);
            else Middle(new Rect(right+134,y+4,276,35),"4 ×"+p.grenades+(V30.Has(p)?"   6 监控   ":"   V 近战   ")+state+"   I 检视",15,Candy.Cream,true);
        }

    }
}
