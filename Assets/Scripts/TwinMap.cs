using UnityEngine;
using System.Collections.Generic;

namespace NeonSiege
{
    public partial class MapUI
    {
        static Texture2D twinTexture;
        static readonly Dictionary<string,Texture2D> twinBadges=new Dictionary<string,Texture2D>();
        internal static bool showTwinSupplies=true,showTwinRoute=true;
        internal static Texture2D TwinBase
        {
            get
            {
                if(!twinTexture)
                {
                    twinTexture=Resources.Load<Texture2D>(ToyStreet.Path+"Twin42Map");
                    twinTexture.wrapMode=TextureWrapMode.Clamp;
                }
                return twinTexture;
            }
        }
        internal static Texture2D Badge(string key)
        {
            if(!twinBadges.TryGetValue(key,out var tex)||!tex)
                twinBadges[key]=tex=Resources.Load<Texture2D>(ToyStreet.Path+"Twin42Badge_"+key);
            return tex;
        }
        internal static Vector2 TwinUV(Vector3 pos)=>new Vector2(.5f+pos.x/168f,.5f+pos.z/120f);
        static void TwinPlaceLabel(MapView v,float x,float z,string note,Color ink,int size=20)
        {
            var a=v.Map(new Vector3(x,0,z));
            var style=new GUIStyle(lblBig){font=Candy.DisplayFont,fontSize=size,fontStyle=FontStyle.Normal,alignment=TextAnchor.MiddleCenter};
            float w=style.CalcSize(new GUIContent(note)).x+14;
            var r=new Rect(a.x-w*.5f,a.y-16,w,32);
            LastLabelRects.Add(r);LastLabelTexts.Add(note);
            Candy.Ring(r,new Color(.179f,.108f,.253f,.88f),10,0);
            var prev=style.normal.textColor;style.normal.textColor=ink;
            GUI.Label(r,note,style);style.normal.textColor=prev;
        }
        static void TwinBadge(Vector2 p,string key,float w,bool muted,bool big)
        {
            MapGL.Disc(p,.57f*w,Candy.Ink,22);
            MapGL.Disc(p,.5f*w,muted?Candy.PlumHi:Candy.Cream,22);
            var before=GUI.color;
            if(muted)GUI.color=new Color(.83f,.81f,.88f,.5f);
            GUI.DrawTexture(new Rect(p.x-w*.455f,p.y-w*.455f,w*.91f,w*.91f),Badge(key),ScaleMode.ScaleToFit,true);
            GUI.color=before;
            if(muted)MapGL.Line(p+new Vector2(-w*.36f,w*.36f),p+new Vector2(w*.36f,-w*.36f),big?3:1.4f,Candy.Cream);
        }
        static void TwinPlaces(MapView v,Fighter p,bool big)
        {
            var m=Match.I;
            bool att=p.team==m.AttackingTeam;
            for(int s=0;s<2;s++)
            {
                var target=v.Map(Arena.SiteCenter(s));
                bool lit=m.Planted && m.plantedSite==s;
                var tint=s==0?Candy.Mint:Candy.Lemon;
                var ic=v.Clamp(target,big?22:15);
                if(v.Inside(target,4))
                {
                    float rad=Config.SiteRadius*v.pxPerM;
                    if(v.Inside(target,rad-2) || big)
                    {
                        MapGL.Disc(target,rad,new Color(tint.r,tint.g,tint.b,.26f));
                        MapGL.Ring(target,rad,big?3:1.6f,lit?Candy.Berry:Candy.PlumHi);
                    }
                }
                float r=big?23:12.4f;
                MapGL.Disc(ic,r+2.8f,Candy.Ink);MapGL.Disc(ic,r,lit?Candy.Berry:tint);
                if(lit)MapGL.Ring(ic,r+Mathf.Repeat(Time.time*10,9),2.1f,Candy.Berry);
                var label=new GUIStyle(lblBig){font=Candy.DisplayFont,alignment=TextAnchor.MiddleCenter,fontSize=big?31:17};
                Txt(new Rect(ic.x-19,ic.y-21,38,42),s==0?"A":"B",label,Candy.Ink,false);
                if(big)LastIconPos["site"+s]=target;
            }
            if(showTwinSupplies || !big)
            {
                for(int k=0;k<8;k++)
                {
                    var w=TwinWard.I;
                    Vector2 dot=v.Map(TwinWard.Point(w.plan.pickup[k]));
                    if(!v.Inside(dot,big?20:12))continue;
                    bool dim=k<2?(w.supplies[k*2].KnownEmpty(p.team)&&w.supplies[k*2+1].KnownEmpty(p.team)):w.supplies[k+2].KnownEmpty(p.team);
                    string key=k<2?"locker":k<6?"cake":k==6?"tea":"shield";
                    TwinBadge(dot,key,big?36:18,dim,big);
                    if(big)LastIconPos["supply"+k]=dot;
                }
            }
            if(m.Planted || (att && m.bomb==BombState.Dropped))
            {
                var at=v.Clamp(v.Map(m.bombPos),14);
                TwinBadge(at,"birthday",big?34:19,false,big);
            }
        }
        static void Trace(MapView view,int id,Color color)
        {
            var points=TwinWard.I.routes[id];
            var start=view.Map(new Vector3(id>=8?64:-64,0,0));
            for(int i=0;i<points.Length;i++)
            {
                Vector2 end=view.Map(points[i]);
                if(i==points.Length-1)end=Vector2.MoveTowards(end,start,24);
                MapGL.Line(start,end,6.3f,color);
                MapGL.Disc(end,3.1f,color,10);
                if(i>0 && (end-start).magnitude>52)
                {
                    Vector2 dir=(end-start).normalized,side=new Vector2(-dir.y,dir.x);
                    Vector2 q=Vector2.Lerp(start,end,.59f);
                    MapGL.Line(q-dir*9-side*7,q,4,color);
                    MapGL.Line(q-dir*9+side*7,q,4,color);
                }
                start=end;
            }
        }
        static void TwinMap(Rect bounds,Fighter p)
        {
            var m=Match.I;
            float px=Mathf.Min(bounds.width/168,bounds.height/120);
            var v=new MapView{center=bounds.center,pxPerM=px};
            LastBig=v;LastLabelRects.Clear();LastLabelTexts.Clear();LastIconPos.Clear();BigFrames++;
            var r=new Rect(v.center.x-84*px,v.center.y-60*px,168*px,120*px);
            GUI.DrawTexture(r,TwinBase,ScaleMode.StretchToFill,true,0,Color.white,0,21);
            if(showTwinRoute && !m.Planted)
            {
                if(p.team==m.AttackingTeam)
                {
                    if(!TwinOrders.transfer)
                    {
                        Trace(v,TwinOrders.site,new Color(.91f,.184f,.347f,.90f));
                        Trace(v,2+TwinOrders.site,new Color(.285f,.242f,.802f,.88f));
                    }
                    else
                    {
                        Transfer(v,TwinOrders.site==1?4:5,new Color(.91f,.184f,.347f,.90f));
                        Transfer(v,TwinOrders.site==1?6:7,new Color(.285f,.242f,.802f,.88f));
                    }
                }
                else for(int id=8;id<=10;id++)Trace(v,id,id==10?Candy.Grape:new Color(.133f,.424f,.79f,.88f));
            }
            DynamicAreas(v,p,true);
            TwinPlaces(v,p,true);
            TwinPlaceLabel(v,37,53,"A   汽水港",Candy.Mint,24);
            TwinPlaceLabel(v,37,-52.5f,"B   巧克力工厂",Candy.Lemon,24);
            TwinPlaceLabel(v,0,0,"钟塔",Candy.Cream,21);
            TwinPlaceLabel(v,-44,16,"柠檬街",Candy.Cream);
            TwinPlaceLabel(v,-44,-16,"太妃街",Candy.Cream);
            TwinPlaceLabel(v,-71,14.9f,"西站",Candy.Cream,18);
            TwinPlaceLabel(v,76,16.5f,"东站",Candy.Cream,18);
            TwinPlaceLabel(v,2,25f,"珍珠亭",Candy.Mint,18);
            TwinPlaceLabel(v,.5f,-23.0f,"奶盖亭",Candy.Lemon,18);
            TwinPlaceLabel(v,31,12,"检票口",Candy.Mint,18);
            TwinPlaceLabel(v,32,-13.75f,"装箱口",Candy.Lemon,18);
            TwinPlaceLabel(v,0,55.8f,"北栈桥",Candy.Cream);
            TwinPlaceLabel(v,1,-49,"分拣线",Candy.Cream);
            TwinPlaceLabel(v,-76,53,"北",Candy.Cream,19);
            var up=v.Map(new Vector3(-76,0,48));
            MapIcons.Draw(up,15,MapIcons.Arrow,Candy.Lemon,0);
            Fighters(v,p,true);
            V25.MapOverlay(v,p,true);
            LinkHud.MapDraw(pt=>v.Map(pt),true);
            var me=v.Map(p.transform.position);
            MapGL.Disc(me,15,Candy.Ink,24);
            MapIcons.Draw(me,18,MapIcons.Arrow,Color.white,p.yaw);
        }
        static void Transfer(MapView v,int id,Color color)
        {
            bool fromStreet=id<6;
            var start=v.Map(fromStreet?new Vector3(-24,0,id==4?33:-37):new Vector3(-13,0,id==6?9:-9));
            foreach(var a in TwinWard.I.routes[id])
            {
                var end=v.Map(a);
                MapGL.Line(start,end,6,color);
                MapGL.Disc(end,3,color,10);start=end;
            }
        }
    }
}
