using System.Collections.Generic;
using UnityEngine;

namespace NeonSiege
{
    // 菜单只记录本地玩家本场完成的事，不跟随死亡或回合重置。
    public sealed class MenuCard
    {
        public readonly HashSet<FoodForm> dishes=new HashSet<FoodForm>();
        public readonly HashSet<FoodForm> firsts=new HashSet<FoodForm>();
        public int points, links, plates;
        public LinkKind latest;
        public FoodForm lastDish;
        public string NewHat { get; private set; }
        readonly HashSet<string> owned=new HashSet<string>();
        public void Begin()
        {
            dishes.Clear(); firsts.Clear(); owned.Clear(); points=links=plates=0;
            lastDish=FoodForm.None; NewHat=null;
            foreach(var item in Collection.SpecialHats)if(Collection.HatUnlocked(item))owned.Add(item);
        }
        public void Finish()
        {
            foreach(var item in Collection.SpecialHats)if(!owned.Contains(item)&&Collection.HatUnlocked(item))NewHat=item;
        }
        public void Record(FoodForm dish)
        {
            if(dish==FoodForm.None)return;
            lastDish=dish; dishes.Add(dish); plates++;
            if(!Collection.Discovered(dish))firsts.Add(dish);
        }
        public void Link(LinkKind k){links++;latest=k;}
        public static int Score(List<string> held,out FoodForm dish)
        {
            dish=FoodForm.None;
            if(held==null||held.Count==0)return 0;
            var form=held.Count==2?Ingredients.Recipe(held[0],held[1]):FoodForm.Dark;
            if(form!=FoodForm.Dark) dish=form;
            return held.Count+(dish==FoodForm.None?0:1);
        }
        public static string BackToPot(List<string> held)
        {
            int n=Score(held,out var dish);
            if(n==0)return "收集食材，送到己方大锅";
            if(n==1)
            {
                var parts=FoodGuide.Partners(held[0]);
                string choice=parts.Count==0?"":Ingredients.Name(parts[0]);
                for(int i=1;i<parts.Count;i++)choice+=" / "+Ingredients.Name(parts[i]);
                return "回锅 +1"+(choice.Length>0?"     再找 "+choice+"   →   +3":"");
            }
            return (dish==FoodForm.None?"两份食材":Ingredients.FormName(dish))+"     回锅 +"+n;
        }
        public static FoodForm Missing(bool cook)
        {
            foreach(var f in Ingredients.Forms)
                if((!cook||f!=FoodForm.Dark)&&!Collection.Discovered(f))return f;
            return FoodForm.None;
        }
        public string Highlight()
        {
            if(lastDish!=FoodForm.None)return "做出了「"+Ingredients.FormName(lastDish)+"」";
            if(links>0)return "触发了「"+Links.Name(latest)+"」";
            if(points>0)return "送回食材，得到 "+points+" 分";
            return "本局战绩";
        }
    }

    public partial class GameUI
    {
        bool openingPick, fullReceipt;
        float boughtAt=-10;
        string shopNotice="";
        public bool PickingFirst => Candy.On && openingPick && overlay==Overlay.HeroSelect &&
            game && game.phase==Phase.Prep && game.round==1 && !game.testMode && !game.autoplay && !Tutorial.Active;
        public static bool NearLink => LinkHud.Aim.any && Match.I != null && Match.I.CanAct;
        public static bool TeachingLink => FoodTips.I && GameSettings.Tips &&
            (FoodTips.I.current=="link_self" || FoodTips.I.current=="link_side") && !Tutorial.Active;
        public static bool SoloGoal(Fighter p) => p!=null&&Match.Mode==GameMode.Bomb&&Match.I!=null&&
            Match.I.BombCarrier==p && Match.I.bomb==BombState.Carried&&!Tutorial.Active;
        void CarryNote(float w)
        {
            var r=new Rect(w/2-184,101,368,42);
            Pill(r,Jam,Candy.Lemon,2);
            Stamp(r.x+26,r.center.y,15);
            Middle(new Rect(r.x+45,r.y,304,42),"携带蛋糕   ·   前往 A 或 B 点",19,Shell,true);
        }
        void FlavorShow(Rect r, HeroSpec hero, Fighter p)
        {
            // 在卡片旁预演一次移动、筑墙、开盾、入锅、破墙或蒸汽扩散。
            var k=Links.For(hero.role);
            float u=GameSettings.LowMotion?.74f:Mathf.Repeat(Time.unscaledTime*.45f,1);
            float v=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.66f,u));
            var c=Color.Lerp(hero.tint,Shell,.3f);
            Candy.Ring(r,Candy.PlumLo,18,0);
            float x=r.x+34,y=r.center.y;
            Vector2 Dot(float dx,float dy)=>new Vector2(x+dx,y+dy);
            void Line(float ax,float ay,float bx,float by,float width,Color color)=>Stroke(Dot(ax,ay),Dot(bx,by),width,color);
            Line(-7,18,169,18,4,Candy.PlumHi);
            if(k==LinkKind.ColaBounce)
            {
                Line(45,10,82,10,11,Soda);
                for(int j=0;j<5;j++)Line(40+26*j,1-11*Mathf.Sin(j*.7f),42+26*j,1-11*Mathf.Sin(j*.7f),4,Shell);
                Icons.Draw(new Rect(x+148*v-15,y-16-16*Mathf.Sin(v*Mathf.PI),32,32),Icons.Skill(hero.role),c);
            }
            else if(k==LinkKind.WaferPatch||k==LinkKind.CakeBreach)
            {
                for(int j=0;j<5;j++)
                {
                    float rise=k==LinkKind.WaferPatch?v:1-v;
                    if(j==0||j==4)rise=1;
                    if(rise>.04f)Line(83+j*18,10,83+j*18,10-27*rise,14,j%2==0?Candy.Peach:Shell);
                }
                Icons.Draw(new Rect(x-12+v*65,y-17,34,34),Icons.Skill(hero.role),c);
            }
            else if(k==LinkKind.MustardPot)
            {
                Candy.Ring(new Rect(x+109,y,55,19),Candy.Berry,9,0);
                Line(109,0,164,0,6,Shell);
                Icons.Draw(new Rect(x+137*v-14,y-15-18*Mathf.Sin(Mathf.PI*v),29,29),Icons.Skill(hero.role),c);
            }
            else
            {
                Icons.Draw(new Rect(x-13,y-18,36,36),Icons.Skill(hero.role),c);
                for(int j=0;j<5;j++){
                    float h=(17+Mathf.Sin(1.7f*j+v*4)*6)*v;
                    if(k==LinkKind.JellyCurtain)Line(80+17*j,-16,80+17*j,-15+33*v,13,j%2==0?Ice:c);
                    else Candy.Ring(new Rect(x+65+19*j-h,y-6-h,2*h,2*h),j%2==0?Blush:Shell,24,0);
                }
            }
            if(v>.9f)Stamp(x+172,y-11,14);
            Print(new Rect(r.x+235,r.y+3,r.width-240,32),"联动预演   /   "+Links.Name(k),19,Soda,true);
            Print(new Rect(r.x+235,r.y+34,r.width-240,31),Links.Bubble(k).Replace("★ ",""),16,Shell);
        }

        void Receipt(float w,float h)
        {
            if (FoodHud.showCollection)return;
            var p=game.player;
            if(!p){MatchEnd(w,h);return;}
            Backdrop(w,h,.84f);
            var book=game.menu;
            bool cook=Match.Mode==GameMode.Cook, tie=cook&&game.roundsWon[0]==game.roundsWon[1];
            bool won=Match.FFA?game.FFALeader()==p:game.roundsWon[p.team]>game.roundsWon[1-p.team];
            float cx=w/2,top=h/2-455;
            var titleRect=new Rect(cx-575,top,1150,90);
            string title=tie?"平分秋色":won?"甜蜜胜利！":"本场结束";
            Middle(titleRect,title,60,won?Candy.Lemon:Shell,true);
            string score=Match.Mode==GameMode.Grow?"体型等级  "+p.Food.growLevel+"    /    击败  "+game.FFAKills(p):Match.FFA?"个人得分   "+game.FFAKills(p):"蓝队  "+game.roundsWon[0]+"     :     "+game.roundsWon[1]+"  红队";
            Middle(new Rect(cx-560,top+87,1120,40),Match.ModeName(Match.Mode)+"      /      "+score,24,Candy.Cream,true);
            if(fullReceipt)
            {
                Scoreboard(w,h,true);
                FoodHud.DrawTitles(w,h);
            }
            else
            {
                var receipt=new Rect(cx-603,top+157,1206,587);
                Candy.Card(receipt,37,Shell);
                Candy.Ring(receipt,Jam,37,6);
                float left=receipt.x+42, y=receipt.y+29;
                Sticker(new Rect(left,y+7,157,46),"今日菜单",Blush,22);
                Print(new Rect(left+183,y,680,63),book.Highlight(),33,Jam,true);
                Stamp(receipt.xMax-77,y+32,44);
                var stat=p.matchStats;
                void Metric(int i,string name,int value)
                {
                    var card=new Rect(left+380*i,y+90,353,118);
                    Pill(card,i==0?Jam:new Color(1,.817f,.72f),Jam,3);
                    Middle(new Rect(card.x+12,card.y+14,card.width-24,37),name,20,i==0?Shell:Jam,true);
                    Middle(new Rect(card.x+12,card.y+46,card.width-24,62),value.ToString(),40,i==0?Soda:Jam,true);
                }
                Metric(0,cook?"交菜得分":Match.Mode==GameMode.Grow?"体型等级":"本局击败",cook?book.points:Match.Mode==GameMode.Grow?p.Food.growLevel:stat.kills);
                Metric(1,"食物联动",book.links);
                Metric(2,cook?"成功配菜":"美食变身",book.plates);
                for(int j=0;j<39;j++)Candy.Ring(new Rect(left+29*j,y+237,16,4),Blush,2,0);
                string prize=book.NewHat!=null?"解锁帽子  ·  "+Collection.HatName(book.NewHat):
                    book.firsts.Count>0?"新菜谱  +"+book.firsts.Count:
                    !Collection.HatUnlocked("Pizza")?"首胜奖励   ·   披萨帽":
                    !Collection.HatUnlocked("Xiaolongbao")?"小笼包帽    "+Collection.Transforms+" / 10 次变身":
                    !Collection.HatUnlocked("Takoyaki")?"章鱼烧帽    "+Collection.Kills+" / 30 次击败":"特别帽子已集齐";
                Print(new Rect(left,y+256,580,56),prize,25,Jam,true);
                string made="";
                foreach(var f in Ingredients.Forms)if(book.dishes.Contains(f))made+=(made.Length>0?"  ·  ":"")+Ingredients.FormName(f)+(book.firsts.Contains(f)?" ★":"");
                if(made.Length==0)made=book.links>0?"拿手联动    "+Links.Name(book.latest):"走近食材，找两份能搭配的原料。";
                Print(new Rect(left,y+317,1120,39),made,21,Jam,true);
                int got=0;foreach(var form in Ingredients.Forms)if(Collection.Discovered(form))got++;
                Print(new Rect(left+595,y+256,510,56),"菜谱收藏    "+got+" / "+Ingredients.Forms.Length,24,Jam,true,TextAnchor.MiddleRight);
                var next=MenuCard.Missing(cook);
                var strip=new Rect(left,y+386,1120,116);
                Candy.Ring(strip,Jam,23,0);
                Print(new Rect(left+25,strip.y+12,1030,43),next==FoodForm.None?(cook?"可交付的菜谱已点亮":"菜单已点亮"):"下次试试    "+Ingredients.FormName(next),24,Soda,true);
                string guide=next==FoodForm.None?"换一位英雄，尝试一次新的食物联动。":Ingredients.FormRecipe(next)+(cook?"     配好后送回大锅 +3 分":"     集齐两份自动变身");
                Print(new Rect(left+25,strip.y+60,1060,42),guide,22,Shell);
            }
            float bottom=top+797;
            if(Keycap(new Rect(cx-625,bottom,265,70),fullReceipt?"返回菜单小票":"完整统计",23,Shell,Blush))fullReceipt=!fullReceipt;
            if(Keycap(new Rect(cx-340,bottom,252,70),"帽子与菜谱",23,Shell,Blush)) FoodHud.showCollection=true;
            if(Keycap(new Rect(cx-68,bottom,374,70),"再来一场    Enter",25,Soda,Candy.MintDark)) {game.StartMatch();overlay=Overlay.HeroSelect;}
            if(Keycap(new Rect(cx+325,bottom,300,70),"返回主菜单",23,Shell,Blush))BackToMenu();
        }
    }
}
