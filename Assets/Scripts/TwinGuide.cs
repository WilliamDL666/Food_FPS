using UnityEngine;

namespace NeonSiege
{
    public partial class GameUI
    {
        void Sightseeing(float width,float height,Fighter p)
        {
            var walk=game.stroll;
            float x=34,y=30;
            Candy.Card(new Rect(x,y,446,87),26,Candy.Plum);
            string key=p.pocket==MarketKit.Slice?"box":walk.Stop==9?"locker":walk.Stop==7?"cake":walk.Stop==8?"tea":walk.Stop==3||walk.Stop==4?"shield":"berry";
            GUI.DrawTexture(new Rect(x+14,y+9,69,69),MapUI.Badge(key));
            Print(new Rect(x+100,y+10,232,28),"自由逛街  /  "+p.Hero.name,18,Candy.Mint,true);
            Print(new Rect(x+99,y+34,247,44),walk.Place,30,Candy.Cream,true);
            Sticker(new Rect(x+318,y+23,106,41),walk.Ordinal,Candy.Lemon,21);
            float last=width-32;
            var pad=new Rect(last-286,y,286,54);
            Candy.Card(pad,17,Candy.Plum);
            bool packed=p.pocket==MarketKit.Slice;
            string stat=packed?(p.hp>=Config.MaxHp?"切片已打包":"K  吃切片"):p.pocket!=0?"K  使用"+MarketKit.Names[p.pocket]:"G  领取补给";
            Print(new Rect(pad.x+18,y+1,101,52),"生命 "+Mathf.CeilToInt(p.hp),19,Candy.Mint,true);
            Print(new Rect(pad.x+115,y+1,158,52),stat,19,Candy.Cream,true);
            TwinHint(width,height,p);
            if(Time.unscaledTime<toastUntil)
            {
                float tw=Mathf.Max(302,MarketStyle(20,TextAnchor.MiddleCenter,true).CalcSize(new GUIContent(toast)).x+54);
                Sticker(new Rect((width-tw)*.5f,109,tw,51),toast,Candy.Mint,20);
            }
            bool sample=walk.Stop==7 || packed;
            float span=sample?1024f:830f,left=(width-span)*.5f,foot=height-90;
            Candy.Card(new Rect(left,foot,span,62),20,Candy.Plum);
            void Key(float dx,string keyboard,string label,bool mint=false)
            {
                Sticker(new Rect(left+dx,foot+13,56,36),keyboard,mint?Candy.Mint:Candy.Cream,19);
                Print(new Rect(left+dx+66,foot+4,100,54),label,20,Candy.Cream,true);
            }
            Key(18,"F5","下一站",true);Key(177,"F6","换角色");Key(343,"F7","重置补给");
            Key(531,"F8","拍照",true);Key(681,"M","地图");
            if(sample)Key(828,"F9",p.hp>=Config.MaxHp?"模拟受伤":"恢复满血",true);
        }
        void TwinGuide(float W,float H,Fighter p)
        {
            // 16:9、16:10 与 4:3 均使用同一地图比例，保留侧栏阅读宽度。
            float mapWidth=Mathf.Min(W-458,Mathf.Min((H-216)*1.4f,1360));
            float h=mapWidth/1.4f;
            float x=(W-mapWidth-416)*.5f;
            float y=(H-h)*.5f+9;
            bool att=p.team==game.AttackingTeam;
            int site=game.Planted?game.plantedSite:TwinOrders.site;
            bool allow=p.alive && att && !ScenicWalk && TwinOrders.CanChoose(game);
            Candy.Ring(new Rect(0,0,W,H),new Color(.079f,.038f,.132f,.96f),0,0);
            GUI.DrawTexture(new Rect(x,y-83,62,62),MapUI.Badge("berry"));
            Print(new Rect(x+74,y-84,420,57),"莓果夜市 · 双环街区",36,Candy.Cream,true);
            Sticker(new Rect(x+478,y-72,141,38),ScenicWalk?"自由逛街":att?"本队进攻":"本队防守",att?Candy.Berry:Candy.Sky,20);
            Print(new Rect(x+mapWidth-376,y-79,371,51),"上北下南   /   5 对 5   /   蛋糕爆破",20,Candy.Mute,false,TextAnchor.MiddleRight);
            if(Button(new Rect(x+mapWidth+243,y-81,171,53),"返回   M",false))Close();
            Candy.Ring(new Rect(x-4,y-4,mapWidth+8,h+8),Candy.Cream,24,0);
            MapUI.DrawBigMap(new Rect(x,y,mapWidth,h),p);
            var r=new Rect(x+mapWidth+27,y-4,388,h+8);
            Candy.Card(r,24,Candy.Plum);
            float a=r.x+24,b=r.y+24,w=r.width-48;
            void Row(float top,string badge,string line,string sub,Color c)
            {
                GUI.DrawTexture(new Rect(a,top+2,54,54),MapUI.Badge(badge),ScaleMode.ScaleToFit);
                Print(new Rect(a+66,top-4,w-61,34),line,21,c,true);
                Print(new Rect(a+66,top+27,w-61,31),sub,17,Candy.Mute);
            }
            string title=ScenicWalk?"漫游站点   "+game.stroll.Ordinal:game.Planted?"任务蛋糕已放置":att?"本轮集合":"本轮分工";
            Print(new Rect(a,b,w,30),title,20,Candy.Mute,true);
            if(ScenicWalk)
            {
                Print(new Rect(a,b+33,w,46),game.stroll.Place,31,Candy.Mint,true);
                Print(new Rect(a,b+95,w,37),"F5  下一站      F7  重置补给",21,Candy.Cream,true);
                Print(new Rect(a,b+145,w,34),"漫游时两处中庭补给已开放",18,Candy.Mute);
            }
            else if(att || game.Planted)
            {
                Print(new Rect(a,b+33,w,46),TwinOrders.Name(site),31,site==0?Candy.Mint:Candy.Lemon,true);
                float left=b+92;
                if(allow)
                {
                    for(int i=0;i<2;i++)
                    {
                        var t=new Rect(a+i*(w+12)/2,left,(w-12)/2,50);
                        if(i==site)
                        {
                            Candy.Chip(t,i==0?Candy.Mint:Candy.Lemon,15);
                            Middle(t,"当前 "+(i==0?"A":"B"),21,Candy.Ink,true);
                        }
                        else if(Button(t,"改去 "+(i==0?"A":"B"),false))
                        {
                            if(TwinOrders.Choose(game,i))Sfx.Ui("confirmation",.55f);
                        }
                    }
                    Print(new Rect(a,b+153,w,28),game.phase==Phase.Prep?"准备期可改 · 开场后可转点一次":"开场 28 秒内可转点一次",18,Candy.Cream);
                }
                else
                {
                    Print(new Rect(a,left,w,37),game.Planted?(att?"守住生日蛋糕":"靠近蛋糕按住 G 吹灭蜡烛"):"全队已出发",22,Candy.Cream,true);
                    Print(new Rect(a,b+143,w,36),game.Planted?"倒计时   "+Mathf.CeilToInt(game.bombTimer)+" 秒":"转点窗口已关闭",20,Candy.Mute);
                }
            }
            else
            {
                Print(new Rect(a,b+33,w,46),TwinOrders.Task(p),29,Candy.Sky,true);
                Print(new Rect(a,b+95,w,37),TwinOrders.relief<0?"汽水港 2  /  中庭 1  /  工厂 2":"接应   "+TwinOrders.Name(TwinOrders.relief),21,Candy.Cream,true);
                Print(new Rect(a,b+145,w,34),TwinOrders.Paired?"中庭与侧街已派人接应":"中庭队友会接应两侧",18,Candy.Mute);
            }
            float row=b+263;
            float step=(r.yMax-row-106)/5;
            Candy.Ring(new Rect(a,b+201,w,2),Candy.PlumHi,0,0);
            Print(new Rect(a,b+213,w,39),"固定补给",23,Candy.Cream,true);
            Print(new Rect(a,b+215,w,37),"每回合补货",17,Candy.Mute,false,TextAnchor.MiddleRight);
            var stock=TwinWard.I.supplies;
            int j=att?0:2;
            Row(row,"fog","奶雾罐",stock[j].empty?"本队已领完":"本队柜 1 份 · 白雾 6.8 秒",Candy.Cream);
            Row(row+step,"ice","冰汽净化",stock[j+1].empty?"本队已领完":"本队柜 1 份 · 驱雾解封锁",Candy.Sky);
            bool box=p.pocket==MarketKit.Slice;
            Row(row+step*2,box?"box":"cake","草莓切片  × 4",box?"已打包 · 受伤后按 K 吃":
                TwinSupply.TookSlice(p)?"本回合已领过":"满血打包 · 受伤现吃 +25",Candy.Berry);
            Row(row+step*3,"tea","珍珠接力","8 米内队友提速 15%",Candy.Mint);
            Row(row+step*4,"shield","脆皮奶盖","8 米内队友获得 20 护盾",Candy.Lemon);
            string center=TwinSupply.Claim(p.team)!=0?"本队已领"+MarketKit.Names[TwinSupply.Claim(p.team)]:
                (TwinSupply.Seconds==0?"中庭已开放":"中庭 "+TwinSupply.Seconds+" 秒后开放")+"  ·  二选一";
            Sticker(new Rect(a,r.yMax-69,w,44),center,Candy.Lemon,19);
            float foot=y+h+22;
            if(Button(new Rect(x,foot,179,46),MapUI.showTwinRoute?"隐藏路线":"显示路线",false))
                MapUI.showTwinRoute=!MapUI.showTwinRoute;
            if(Button(new Rect(x+194,foot,179,46),MapUI.showTwinSupplies?"隐藏补给":"显示补给",false))
                MapUI.showTwinSupplies=!MapUI.showTwinSupplies;
            if(MapUI.showTwinRoute && !game.Planted)
            {
                Sticker(new Rect(x+404,foot+5,136,37),att?(TwinOrders.transfer?"主组转点":"主路  3 人"):"两侧回廊",att?Candy.Berry:Candy.Sky,18);
                Sticker(new Rect(x+553,foot+5,136,37),att?(TwinOrders.transfer?"中庭转点":"中庭  2 人"):"钟塔中庭",new Color(.76f,.66f,1),18);
            }
            Print(new Rect(x+710,foot,mapWidth+406-710,46),"按住 G 领取     /     K 使用     /     斜线表示已确认取空",20,Candy.Cream,false,TextAnchor.MiddleRight);
        }

        void TwinBrief(Fighter p)
        {
            if(game.phase!=Phase.Prep && (game.phase!=Phase.Live || TwinSupply.Elapsed>26 || game.Planted))return;
            bool att=p.team==game.AttackingTeam;
            var line=att?(TwinOrders.changed?"转点   ":"集合   ")+TwinOrders.Name(TwinOrders.site):
                "本队   "+TwinOrders.Task(p);
            float width=Mathf.Max(MiniSize,MarketStyle(17,TextAnchor.MiddleCenter,true).CalcSize(new GUIContent(line)).x+22);
            var r=new Rect(16,MiniSize+55,width,36);
            Candy.Ring(r,Candy.Plum,13,0);
            Middle(r,line,17,att?Candy.Mint:Candy.Sky,true);
        }

        void TwinHelp(float x,float y,float width,bool routing)
        {
            float col=width*.5f-43;
            void Tip(int row,int side,string key,string title,string line,string more)
            {
                float left=x+38+side*width*.5f,top=y+row*123;
                GUI.DrawTexture(new Rect(left,top+13,51,51),MapUI.Badge(key));
                Print(new Rect(left+64,top,col-71,32),title,20,side==0?Candy.Mint:Candy.Lemon,true);
                Print(new Rect(left+64,top+34,col-70,30),line,16,Candy.Cream);
                Print(new Rect(left+64,top+65,col-70,30),more,16,Candy.Mute);
            }
            if(routing)
            {
                Tip(0,0,"soda","A  汽水港","主街经汽水亭进入北栈桥。","从钟塔北侧也能走检票口。");
                Tip(1,0,"choc","B  巧克力工厂","分拣线绕过巧克力糖砖。","钟塔南侧的装箱口也通往工厂。");
                Tip(2,0,"berry","东侧回廊","东站两边各有一条弧形廊道。","两条廊道都能绕回钟塔中庭。");
                Tip(0,1,"birthday","跟着任务蛋糕走","按 M 看队友与两条路线。","进攻方分成主路三人和中庭两人。");
                Tip(1,1,"berry","进攻方在 M 地图上改目标","准备期可选，开场后仅能改一次。","28 秒后或蛋糕已送进前厅时锁定。");
                Tip(2,1,"locker","沿途补给","队柜在身后。奶雾与净化各有一份。","切片在四处侧巷。斜线表示已确认空盘。");
            }
            else
            {
                Tip(0,0,"fog","奶雾罐  /  每队 1 份","K 使用，白雾持续 6.8 秒。","范围内的双方角色都会受到影响。");
                Tip(1,0,"ice","冰汽净化  /  每队 1 份","驱散附近白雾，解除队友的封锁。","范围内 3.5 秒不能再次起雾。");
                Tip(2,0,"cake","草莓切片  /  全场 4 份","满血用空口袋打包，受伤可现吃。","每回合限 1 份，最多回 25 点生命。");
                Tip(0,1,"tea","珍珠接力  /  中庭北","8 米内的队友提速 15%。","持续 3.25 秒，不叠加其他加速。");
                Tip(1,1,"shield","脆皮奶盖  /  中庭南","8 米内的队友各得 20 护盾。","持续 5 秒，不叠加同类护盾。");
                Tip(2,1,"locker","按住 G 取，按 K 用","开场 20 秒后开放中庭两处补给。","同队合计限一份，下回合统一补货。");
            }
        }

        bool TwinHint(float w,float h,Fighter p)
        {
            if(!p.alive || game.Planted && Vector3.Distance(p.transform.position,game.bombPos)<=Config.DefuseRange ||
               game.BombCarrier==p && Arena.SiteAt(p.transform.position)>=0 || Tutorial.Active)return false;
            TwinSupply s=Interactable.Nearest(p) as TwinSupply;
            if(!s)
            {
                float near=3.6f;
                foreach(var candidate in TwinWard.I.supplies)
                {
                    float d=Vector3.Distance(candidate.Anchor,p.transform.position+Vector3.up);
                    if(d<near){s=candidate;near=d;}
                }
                if(!s)return false;
                if(Physics.Linecast(p.Eye,s.Anchor,~0,QueryTriggerInteraction.Ignore))return false;
            }
            if(s.Packing && p.pocket==MarketKit.Slice)return true;
            bool available=s.Usable(p);
            bool close=(s.Anchor-p.transform.position-Vector3.up*.9f).magnitude<=s.range;
            string note=available?(close?"按住 G  ":"靠近后按住 G  ")+s.Prompt(p):s.Prompt(p);
            var style=MarketStyle(20,TextAnchor.MiddleLeft,true);
            float width=Mathf.Max(242,style.CalcSize(new GUIContent(note)).x+82);
            var t=new Rect((w-width)*.5f,h*.5f+125,width,59);
            Candy.Card(t,20,Candy.Plum);
            string icon=s.Cake && (p.pocket==MarketKit.Slice || available && p.hp>=Config.MaxHp)?"box":s.Cake?"cake":s.kind==MarketKit.Cloud?"fog":s.kind==MarketKit.Ice?"ice":s.kind==MarketKit.Tea?"tea":"shield";
            GUI.DrawTexture(new Rect(t.x+10,t.y+6,46,46),MapUI.Badge(icon));
            Print(new Rect(t.x+64,t.y,t.width-69,56),note,20,available?Candy.Cream:Candy.Mute,true);
            if(s.user==p)Candy.Bar(new Rect(t.x+24,t.yMax-7,t.width-48,7),s.progress/s.holdTime,Candy.Mint);
            return true;
        }
    }
}
