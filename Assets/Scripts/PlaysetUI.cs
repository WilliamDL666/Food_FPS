using UnityEngine;

namespace NeonSiege
{
    // V36 玩具小队。标题原画只负责背景，所有可操作区域与文本由运行时绘制。
    public partial class GameUI
    {
        static readonly Color Jam=new Color(.29f,.073f,.213f), Shell=new Color(1,.938f,.775f),
            Soda=new Color(.48f,1,.77f),Blush=new Color(1,.567f,.71f);
        static Texture2D snackSheet;
        static int ItemTile(WeaponSpec item)=>item.id switch
        {
            "P-9"=>0, "SMG-7"=>1,"AR-9"=>2,"LMG-2"=>3,"DMR-3"=>4,"FS-12"=>5,"BR-5"=>6,_=>7
        };
        static void Tile(Rect r,int i)
        {
            if(!snackSheet)snackSheet=Resources.Load<Texture2D>(ToyStreet.Path+"SnackStickers");
            if(!snackSheet)return;
            GUI.DrawTextureWithTexCoords(r,snackSheet,new Rect(i%4*.25f+.002f,(1-i/4)*.5f+.003f,.246f,.494f),true);
        }
        static Rect Inset(Rect r,float inset)
        {
            return new Rect(r.x+inset,r.y+inset,r.width-inset*2,r.height-inset*2);
        }
        static void Pill(Rect r,Color c,Color rim,float edge=4)
        {
            Candy.Ring(Inset(r,-edge),rim,r.height*.5f+edge,0);
            Candy.Ring(r,c,r.height*.5f,0);
        }
        bool Keycap(Rect rect,string label,int px,Color c,Color lower,int icon=-1,bool enabled=true,string hint=null)
        {
            bool focus=enabled && rect.Contains(Event.current.mousePosition);
            var cache=GUI.enabled;
            GUI.enabled=cache && enabled;
            bool click=GUI.Button(rect,GUIContent.none,GUIStyle.none);
            GUI.enabled=cache;
            var face=rect;
            float lip=rect.height*.11f;
            if(focus)face.y+=Input.GetMouseButton(0)?3:-2;
            var baseRect=rect;baseRect.height+=lip;
            Pill(baseRect,lower,Jam,Mathf.Max(3,rect.height*.046f));
            Candy.Ring(face,focus?Color.Lerp(c,Color.white,.26f):c,rect.height*.5f,0);
            Candy.Ring(Inset(face,4),new Color(1,1,1,.48f),rect.height*.49f-4,2.5f);
            var labelArea=face;
            if(icon>=0)
            {
                float wh=face.height*.82f;
                Tile(new Rect(face.x+face.height*.16f,face.center.y-wh*.5f,wh,wh),icon);
                labelArea.xMin+=wh;
            }
            if(!string.IsNullOrEmpty(hint))
            {
                var area=new Rect(face.xMax-119,face.center.y-21,90,42);
                Candy.Ring(area,Jam,12,3);
                Middle(area,hint,20,Jam,true);
                labelArea.xMax-=98;
            }
            Middle(labelArea,label,px,Jam,true);
            return click;
        }
        static Rect PlateArea(float w,float h)
        {
            float k=Mathf.Min(w/1920f,h/1080f);
            return new Rect((w-1920*k)*.5f,(h-1080*k)*.5f,1920*k,1080*k);
        }
        void PlaysetBackground(float w,float h)
        {
            if(!dusk)dusk=Resources.Load<Texture2D>(ToyStreet.Path+"Parade");
            Candy.Ring(new Rect(0,0,w,h),Jam,0,0);
            if(!dusk)return;
            var rect=PlateArea(w,h);
            GUI.DrawTexture(rect,dusk,ScaleMode.StretchToFill);
            if(pickingMode||preview==4)
            {
                var panel=new Rect(Mathf.Max(72,(w-h*16/9)+h*.099f)-37,h*.5f-432,580,864);
                Candy.Ring(panel,Jam,46,0);
                Candy.Ring(panel,Shell,46,4);
            }
        }
        void PlaysetLobby(float w,float h)
        {
            PlaysetBackground(w,h);
            if(FoodHud.showCollection)return;
            if(pickingMode){ ModeList(Mathf.Max(72,(w-h*16/9)+h*.099f),h*.5f-398);return; }
            var plate=PlateArea(w,h);
            var original=GUI.matrix;
            GUI.matrix=original*Matrix4x4.TRS(plate.position,Quaternion.identity,Vector3.one*(plate.width/1920));
            var ribbon=new Rect(68,552,583,64);
            Pill(ribbon,Jam,Shell,3);
            Tile(new Rect(95,543,75,75),6);
            Middle(new Rect(172,551,363,64),Match.ModeName(LobbyMode),30,Shell,true);
            Middle(new Rect(511,551,122,64),"M   〉",23,Candy.Lemon,true);
            if(GUI.Button(ribbon,GUIContent.none,GUIStyle.none))OpenModes();
            if(Keycap(new Rect(63,653,598,125),"▶   开始游戏",49,Soda,Candy.MintDark,-1,true,"Enter"))BeginPlay();
            if(Keycap(new Rect(67,826,270,72),Tutorial.Done?"训练营  ✓":"训练营",27,Shell,new Color(.91f,.61f,.38f),7))StartTutorial();
            if(Keycap(new Rect(360,826,298,72),"帽子与菜谱",26,Shell,new Color(.91f,.61f,.38f),3))FoodHud.showCollection=true;
            if(Keycap(new Rect(65,948,166,52),"操作说明   H",20,new Color(1,.84f,.89f),Blush))
                {returnTo=Overlay.Menu;overlay=Overlay.Help;}
            if(Keycap(new Rect(249,948,171,52),"甜品老街   T",20,Shell,new Color(.91f,.61f,.38f)))OpenLane();
            if(Keycap(new Rect(438,948,220,52),"双环夜市   Y",22,Soda,Candy.MintDark))StartNightWalk();
            if(Keycap(new Rect(1620,37,115,54),"设置",22,Shell,Blush)){returnTo=Overlay.Menu;overlay=Overlay.Settings;}
            if(Keycap(new Rect(1758,37,115,54),"退出",22,Shell,Blush))Application.Quit();
            GUI.matrix=original;
        }

        int toyPick=-1;
        static readonly string[] ToyOrder={"P-9","SMG-7","AR-9","LMG-2","DMR-3","FS-12","BR-5"};
        WeaponSpec[] shopItems;
        void CaseShop(float w,float h)
        {
            var p=game.player;if(p==null)return;
            if(shopItems==null)
            {
                var items=Config.Arsenal;
                shopItems=System.Array.ConvertAll(ToyOrder,id=>System.Array.Find(items,a=>a.id==id));
            }
            if(toyPick<0 || toyPick>=shopItems.Length)toyPick=Mathf.Clamp(ItemTile(p.W),0,6);
            Candy.Ring(new Rect(0,0,w,h),new Color(.51f,.921f,.935f),0,0);
            var old=GUI.matrix;
            GUIUtility.RotateAroundPivot(27,new Vector2(w/2,h/2));
            for(float x=-h;x<w+h;x+=98)Candy.Ring(new Rect(x,-w*.65f,47,h+w*1.3f),new Color(1,1,1,.16f),0,0);
            GUI.matrix=old;
            float left=(w-1480)/2, top=(h-960)/2;
            Rect R(float x,float y,float a,float b)=>new Rect(left+x,top+y,a,b);
            var type=MarketStyle(74,TextAnchor.MiddleLeft,true);
            Candy.Outline(R(7,6,470,113),"玩具商店",type,Jam,7);
            Print(R(7,2,470,113),"玩具商店",74,Shell,true);
            string time=Tutorial.Active?"训练营":game.phase==Phase.Prep?Mathf.CeilToInt(game.phaseTimer)+" 秒":"回合中";
            Pill(R(906,23,220,62),Jam,Shell);
            Middle(R(906,23,220,62),"$  "+p.credits,32,Candy.Lemon,true);
            Pill(R(1142,23,174,62),Jam,Shell);
            Middle(R(1142,23,174,62),time,26,Candy.Cream,true);
            if(Time.unscaledTime-boughtAt<1.6f)Sticker(R(455,32,425,50),shopNotice,Soda,22);
            for(int j=0;j<shopItems.Length;j++)
            {
                var item=shopItems[j];
                if(item==null)continue;
                var row=R(10,143+j*102,458,83);
                bool chosen=j==toyPick;
                bool over=row.Contains(Event.current.mousePosition);
                int cost=Config.Price(p.Hero,item);
                Pill(row,chosen?Candy.Lemon:over?Color.white:Shell,chosen?Jam:Candy.Cream,chosen?5:3);
                Tile(R(24,138+j*102,92,92),j);
                Print(R(127,143+j*102,212,83),item.name,29,Jam,true);
                bool own=item.id==p.W.id;
                Middle(R(326,143+j*102,131,83),own?"已装备":cost==0?"免费":"$"+cost,20,own?Jam:cost>p.credits?Candy.BerryDark:Jam,true);
                if(GUI.Button(row,GUIContent.none,GUIStyle.none)){toyPick=j;Sfx.Ui("select",.32f);}
            }
            var back=R(516,130,948,730);
            Candy.Ring(Inset(back,-7),Jam,57,0);
            Candy.Ring(back,new Color(.93f,.29f,.56f),53,0);
            Candy.Ring(Inset(back,12),Blush,46,0);
            Candy.Ring(Inset(back,28),new Color(1,.746f,.808f),34,0);
            Candy.Ring(Inset(back,26),Shell,35,4);
            var pick=shopItems[toyPick]; if(pick==null)return;
            Middle(R(566,178,840,79),pick.name,51,Jam,true);
            string tag=Config.Signature(p.Hero,pick)?"招牌 7 折   ·   ":"";
            Middle(R(568,252,840,49),Counter!=null&&Counter.Spinning?Counter.Toy.Name:tag+FoodFx.For(pick).label,22,Jam,true);
            float bob=GameSettings.LowMotion?0:6*Mathf.Sin(Time.unscaledTime*2.7f);
            Candy.Ring(R(805,608,365,16),new Color(.48f,.1f,.32f,.16f),12,0);
            CounterPreview(pick,left,top,bob);
            Middle(R(560,629,860,44),pick.strengths.Replace('；','，'),21,Jam,true);
            Middle(R(565,668,856,39),pick.category+"     /     "+pick.magazine+" 发",18,Jam);
            int price=Config.Price(p.Hero,pick);
            bool owned=p.W.id==pick.id, afford=p.credits>=price||price==0;
            bool enabled=!owned&&afford&&(game.phase==Phase.Prep||Tutorial.Active);
            string cta=owned?"已装备":!afford?"还差 $"+(price-p.credits):!enabled?"准备阶段可购买":price==0?"免费装备":"购买    $"+price;
            if(owned)
            {
                Pill(R(787,727,405,77),Jam,Shell,3);
                Stamp(left+863,top+765,22);
                Middle(R(849,727,315,77),"当前已装备",27,Shell,true);
            }
            else if(Keycap(R(787,727,405,77),cta,30,enabled?Soda:Shell,enabled?Candy.MintDark:Blush,-1,enabled))
            {
                if(price==0)p.Equip(pick);else p.Buy(pick);
                if(p.W.id==pick.id)
                {
                    boughtAt=Time.unscaledTime;shopNotice=pick.name+"  已装备"+(price>0?"    -$"+price:"");
                    Sfx.Ui("food_sugar_ready",.42f);
                }
            }
            if(!Tutorial.Active && Keycap(R(13,880,302,59),"更换英雄",24,Shell,Blush))overlay=Overlay.HeroSelect;
            Middle(R(447,883,589,60),Tutorial.Active?"训练营里可试购装备":p.Hero.name+" 的招牌装备享 7 折",21,Jam,true);
            if(Keycap(R(1114,883,349,56),"完成选择   Enter",23,Soda,Candy.MintDark))Close();
        }
    }
}
