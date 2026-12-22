# Unity 游戏内地图与规划稿共用图形和坐标。开发者工具，需要 Shapely、Playwright。
from twin42_layout import *
import os
def fmt(z):return f'{z:.2f}'.rstrip('0').rstrip('.') or '0'
def points(a):return ' '.join(fmt(x)+','+fmt(-y) for x,y in a)
def svgpath(g):
 if g.is_empty:return ''
 if g.geom_type!='Polygon':return ''.join(svgpath(z) for z in g.geoms)
 return ''.join('M'+points(r.coords[:-1])+'Z' for r in [g.exterior]+list(g.interiors))
from html import escape
font="'Noto Sans SC','Microsoft YaHei','PingFang SC',sans-serif"
ink='#372849'; dim='#68597A'; plum='#44305B'; chalk='#FFF9F1'; mint='#95F3D9'; teal='#076858'; gold='#FFD688'; clay='#8E421F'; pink='#D63261'; blue='#3557C4'; lav='#C9BEFF'; red='#BE264C'
def text(x,y,value,size=32,c=ink,weight=650,a='middle',space=0,ff=font):
 return f'<text x="{x}" y="{y}" font-size="{size}" font-weight="{weight}" fill="{c}" text-anchor="{a}" letter-spacing="{space}" font-family="{ff}">{escape(str(value))}</text>'
def rc(x,y,wd,ht,color,r=0,s='none',sw=0,attrs=''):
 return f'<rect x="{x}" y="{y}" width="{wd}" height="{ht}" rx="{r}" fill="{color}" stroke="{s}" stroke-width="{sw}" {attrs}/>'
def cc(x,y,r,c,s='none',sw=0,attrs=''):
 return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{c}" stroke="{s}" stroke-width="{sw}" {attrs}/>'
def dpath(d,c='none',s='none',sw=0,attrs=''):
 return f'<path d="{d}" fill="{c}" stroke="{s}" stroke-width="{sw}" stroke-linejoin="round" stroke-linecap="round" {attrs}/>'
def gp(s,x=0,y=0,sc=1,rt=0,attr=''):
 return f'<g transform="translate({x} {y}) rotate({rt}) scale({sc})" {attr}>'+s+'</g>'
def stroke(d,s=ink,sw=4):return dpath(d,'none',s,sw)
def svg(s,X,Y,view=None,extra=''):
 view=view or (0,0,X,Y)
 return f'<svg width="{X}" height="{Y}" viewBox="{" ".join(map(str,view))}" xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" {extra} role="img">'+s+'</svg>'
def icon(t,x=0,y=0,q=1,rot=0):
 a=''
 if t=='berry':
  a+=dpath('M-33 -5C-36 -30 27 -38 34 -10C40 10 15 39 0 39C-13 39 -31 13 -33 -5Z','#FF5B7D',ink,4)
  a+=dpath('M-24 -16Q-30 -35 -13 -30L-6 -25Q-5 -48 9 -40Q16 -37 11 -27Q35 -40 29 -19Q19 -11 7 -15Q-3 -1 -10 -16Q-20 -12 -24 -16','#57DEAF',ink,3.8)
  for u,v in [(-19,0),(-2,5),(17,-4),(8,20),(-8,18)]:a+=gp(rc(-2,-4,5,8,'#FFF8AD',2),u,v,1,-15)
 elif t=='soda':
  a+=stroke('M3 -14L12 -35H27',ink,11)+stroke('M3 -14L12 -35H27','#F87198',5.7)
  a+=dpath('M-25 -12L-18 29Q-17 35 -10 35H11Q18 35 19 29L25 -12Z','#5EE0C6',ink,4)
  a+=dpath('M-26 -9C-34 -8 -33 -21 -26 -21H25C33 -21 34 -9 26 -9Z','#FFFFE5',ink,4)
  a+=cc(-3,10,11,'#FFF5BB',ink,3)+stroke('M-7 10L-3 14L3 6',teal,3)
  a+=cc(13,20,2.4,teal)+cc(14,1,2.1,teal)+cc(-13,23,2.1,teal)
  a+=cc(-23,-31,5,mint,ink,2.5)+cc(-11,-39,2.5,mint,ink,2)
 elif t=='choc':
  a+=rc(-27,-34,54,70,'#A95D43',8,ink,4.5)
  for i in [-21,3]:
   for j in [-28,-6,16]:
    a+=rc(i,j,18,17,'#6B3844',3)+rc(i,j,16,14,'#CF8655',3)+stroke(f'M{i+3} {j+8}v-5h7','#FFD49B',2.4)
  a+=dpath('M-29 -1L-14 4L0 0L10 9L30 8V30Q30 39 21 39H-22Q-29 39 -29 30Z','#F97C81',ink,3.6)+cc(-1,21,11,'#FFEAA2',ink,2.4)+dpath('M-7 20Q-5 14 -1 18Q5 14 6 19Q7 23 -1 28Q-8 24 -7 20',pink)
 elif t=='box':
  # 外带盒的提手和绿色草莓叶在小尺寸口袋图标中保留轮廓。
  a+=stroke('M-13 -18V-27Q-13 -36 -4 -36H4Q13 -36 13 -27V-18',ink,10)
  a+=stroke('M-13 -18V-27Q-13 -36 -4 -36H4Q13 -36 13 -27V-18','#FFF1CA',4.6)
  a+=dpath('M-34 -4H34L30 26Q29 33 21 33H-21Q-29 33 -30 26Z','#FF829E',ink,4.5)
  a+=rc(-24,17,48,10,'#FFB3CA',4)
  a+=dpath('M-25 -22H25L36 -10V-3Q36 4 27 4Q19 4 17 0Q10 8 0 2Q-10 8 -17 0Q-19 4 -27 4Q-36 4 -36 -3V-10Z','#FFF1C7',ink,4)
  a+=stroke('M-29 -10H29','#EBA255',3)
  a+=cc(0,11,16,'#FFF9DD',ink,3)
  a+=dpath('M-10 9Q-10 2 -1 4Q10 1 10 9Q9 18 0 22Q-9 19 -10 9Z','#F64E72',ink,2.8)
  a+=dpath('M-10 4L-3 2L0 -3L3 2L10 4L5 7L0 5L-5 8Z','#56E0AB',ink,2)
  a+=cc(-4,11,1.72,'#FFF9C2')+cc(3,14,1.74,'#FFF9C2')
 elif t=='cake':
  a+=dpath('M-37 14C-38 31 36 34 37 14C40 -1 -37 -3 -37 14Z','#A3E4E2',ink,3.5)
  a+=dpath('M-28 -5L25 -12V13L-25 20Z','#FFC653',ink,3.5)
  a+=stroke('M-24 8L21 2','#E44770',5)+stroke('M-24 13L21 7','#FFF0BB',3)
  a+=dpath('M-30 -4L1 -22Q15 -23 26 -14V-5L9 -3Q-1 8 -4 -2L-24 1Q-30 2 -30 -4Z','#FFFCF5',ink,3)
  a+=cc(3,-22,9,'#FF4D66',ink,3.2)+cc(0,-25,2,'#FFF8EB')+stroke('M4 -31Q2 -38 13 -37','#217756',4)
  a+=cc(22,19,16,'#0B9C76',ink,3)+stroke('M22 11V27M14 19H30','white',5)
 elif t=='tea':
  a+=stroke('M-4 -16L6 -38',ink,12)+stroke('M-4 -16L6 -38','#F5649E',6)
  a+=dpath('M-27 -9L-20 31Q-18 36 -10 36H11Q18 36 20 31L27 -9Z','#F3A769',ink,4)
  a+=dpath('M-25 -10Q-22 -28 0 -28Q22 -28 25 -10','#FFF0C2',ink,4)
  a+=rc(-31,-13,62,9,'#FFA7C3',4,ink,3.5)
  for i,j in [(-10,26),(1,22),(12,26),(-12,13),(12,11)]:a+=cc(i,j,4.6,'#64333F')
  a+=dpath('M0 -1H12L4 7H10L-5 19L-2 10H-10Z','#FFFFBB',ink,1.8)
 elif t=='shield':
  a+=dpath('M-27 2Q-44 -13 -29 -26Q-16 -39 0 -31Q23 -41 33 -21Q40 -9 28 1V23Q28 33 17 33H-16Q-27 33 -27 22Z','#FAA74E',ink,4)
  a+=dpath('M-19 1Q-35 -8 -23 -19Q-12 -29 0 -22Q17 -30 24 -17Q30 -8 19 1V21Q19 25 14 25H-14Q-19 25 -19 21Z','#FFEDAE','#CE7125',2)
  a+=dpath('M0 -14L16 -8Q18 13 0 19Q-18 13 -16 -8Z','#3EB5BF',ink,3.6)+stroke('M-6 1L-1 6L8 -5','#FFFCE3',4.2)
 elif t=='locker':
  a+=rc(-34,-31,68,63,'#9B8DE7',9,ink,4)+rc(-28,-24,56,47,'#E9E5FF',5,ink,3)
  a+=stroke('M0 -23V21',ink,3)+stroke('M-25 26v7M25 26v7',ink,5)
  a+=gp(icon('fog'),-14,0,.31)+gp(icon('ice'),14,0,.31)
 elif t=='fog':
  a+=rc(-18,-30,36,61,'#CCB4FB',9,ink,4)+rc(-14,-37,28,10,'#FA93C5',4,ink,3)
  a+=dpath('M-17 16C-37 17 -35 -5 -22 -5Q-14 -25 2 -12Q12 -15 19 -3C37 1 33 18 19 18Z','#FFFEF3',ink,3.5)
 elif t=='ice':
  a+=dpath('M0 -38L30 -17L25 19L0 36L-25 19L-30 -17Z','#70E0F8',ink,4)
  for r in [0,60,120]:
   a+=gp(stroke('M0 -24V24M-6 -18L0 -13L6 -18M-6 18L0 13L6 18','#185184',3.6),rt=r)
 elif t=='flag':
  a+=stroke('M-20 34V-30',ink,6)+cc(-20,-31,5,ink)
  a+=dpath('M-20 -28C-3 -39 6 -17 27 -27V6C7 18 -4 -5 -20 6Z','#FFFDF3',ink,4)+stroke('M-32 34H-7',ink,5)
 elif t=='birthday':
  a+=rc(-32,0,64,30,'#FD7F95',7,ink,3.6)+rc(-34,-4,68,13,'#FFF7CF',6,ink,3.6)
  a+=stroke('M-21 18H20',chalk,4)+stroke('M-34 33H34',ink,5)+rc(-5,-21,10,17,'#63EADD',3,ink,3)
  a+=dpath('M0 -41Q16 -23 0 -22Q-15 -23 0 -41Z','#FFBB32',ink,3)
 return gp(a,x,y,q,rot)
from shapely.affinity import scale
def gpath(g):
 return svgpath(scale(g,xfact=10,yfact=10,origin=(0,0)))
def seg(a):return 'M'+' '.join('%g,%g'%(10*u,-10*v) for u,v in a)
def zone(s):
 return [box(-60,15,-32,41),box(-34,17,45,53)] if s==1 else [box(-60,-43,-30,-17),box(-33,-55,41,-23.6)]
def ident(key,kind='tact'):
 return 'p'+str(key)+str(kind)
def stroke_text(x,y,s,n=34,c=chalk):return text(10*x,-10*y+n*.36,s,n,c,830)
def blob(x,y,title,c,back,sz=31,wd=0,h=0):
 wd=wd or len(title)*sz+sz*.91;h=h or sz*1.52
 return gp(rc(-wd/2,-h/2,wd,h,back,h*.45)+text(0,sz*.359,title,sz,c,780),10*x,-10*y)
def ground_art(uid,style):
 mode=style
 base=uid+'p'
 cut=uid+'c'
 hero=mode=='map'
 loot=mode=='loot'
 soft=not hero and not loot
 bg=uid+'bg'
 g=gpath(ground); inner=gpath(ground.buffer(-.87,quad_segs=2).simplify(.15))
 wire='#68527D' if hero else '#5D496F'
 a='<defs>'
 a+=f'<linearGradient id="{bg}" x1="0" y1="0" x2="0.95" y2="1"><stop offset="0%" stop-color="#48345F"/><stop offset="48%" stop-color="#392B50"/><stop offset="100%" stop-color="#4F3460"/></linearGradient>'
 a+=f'<pattern id="{uid}d" width="35" height="35" patternUnits="userSpaceOnUse">'+cc(12,12,1.95,'#A99BC6',attrs='opacity=".22"')+'</pattern>'
 a+=f'<pattern id="{uid}g" width="40" height="40" patternUnits="userSpaceOnUse">'+dpath('M40 0H0V40','none','#895377',1.3,'opacity=".127"')+'</pattern>'
 a+=f'<pattern id="{uid}a" width="16" height="16" patternUnits="userSpaceOnUse" patternTransform="rotate(35)">'+rc(0,0,8,16,'#fff',attrs='opacity=".115"')+'</pattern>'
 a+=f'<path id="{base}" d="{g}" fill-rule="evenodd" clip-rule="evenodd"/>'
 a+=f'<clipPath id="{cut}"><path d="{g}" fill-rule="evenodd" clip-rule="evenodd"/></clipPath>'
 a+='</defs>'
 a+=rc(-840,-600,1680,1200,'url(#'+bg+')')+rc(-840,-600,1680,1200,'url(#'+uid+'d)')
 # Low-contrast architectural setbacks on blocked parcels
 if not soft:
  for j in (2.4,3.4):
   a+=dpath(gpath(ground.buffer(j,quad_segs=2).simplify(.24)),'none','#9D82AF',1.75,'opacity=".21"')
 a+=dpath(g,'none','#281F40',24)+dpath(g,'none',wire,17)
 a+=gp(dpath(g,'#281F40','none',0,'fill-rule="evenodd"'),0,9)
 a+=dpath(g,'#FFF5DF','none',0,'fill-rule="evenodd"')
 surfaces=''
 if not soft:
  # Deliberately tint the two short connectors and only the final approaches.
  for g2,c in [(U([box(-14,30,29,55),box(19,17,52,51),path(cutA[3:],8.4)]),'#BDF3DE'),
             (U([box(-17,-52,47,-24.6),path(cutB[3:],8.6)]),'#FFDCAC'),
             (box(-59,-42,-43,41),'#FFF5DF'),
             (box(-79,-13,-52.6,13),'#FFC8D4'),(box(55,-11.2,78,11.2),'#C1DCFF'),
             (box(-20,-13,20,13),'#E7DFFF'),
             (path(rotateA[1:],8.2),'#E7DFFF'),(path(rotateB[1:],8.2),'#E7DFFF'),
             (box(-28.15,13,-19.9,24.5),'#E7DFFF'),(box(-28.15,-27,-19.9,-13),'#E7DFFF')]:
   surfaces+=dpath(gpath(g2),c,'none',0,'fill-rule="evenodd"')
 elif style in ['A','B','turn']:
  if style=='A':surfaces+=dpath(gpath(box(-17,25,52,54)),'#C2F1E1')
  elif style=='B':surfaces+=dpath(gpath(box(-17,-54,47,-24.6)),'#FFDAAD')
  else:surfaces+=dpath(gpath(box(-28,-25,20,25)),'#E4DEFF')
 surfaces+=rc(-840,-600,1680,1200,'url(#'+uid+'g)')
 a+='<g clip-path="url(#'+cut+')">'+surfaces
 # Wall trim on the floor side
 a+=dpath(g,'none','#995379',11,'opacity=".23"')+dpath(g,'none','#FFFDF4',5.7)
 if hero:
  for x,y,ang,cl in [(11,42,0,teal),(15,15,-90,teal),(21,-41,0,clay),(15,-15,90,clay),(-13,16,90,'#7053AB'),(-13,-15,-90,'#7053AB')]:
   a+=gp(stroke('M-13 -11L-2 0L-13 11M1 -11L12 0L1 11',cl,5),x*10,-y*10,.88,ang,'opacity=".78"')
 # 顶视图只表现实体轮廓，避免与可取补给的小图标混淆。
 from twin42_display import footprint
 for item in json.loads(dest.read_text('utf8')).get('stalls',[]):
    q=footprint(item)
    a+=dpath(gpath(q.buffer(.16,quad_segs=2)),'#977EA4','#6F507B',2,'opacity=".70"')
    a+=dpath(gpath(q.buffer(-.17,quad_segs=2)),'#C9ABBC','none',0,'opacity=".64"')
 a+='</g>'
 # Architectural icons and supports are outside the floor
 if hero:
  for x,y,wd,ht,c in [(0,45.25,60,37,'#58BEA9'),(35,43.75,38,17,'#64BDA4'),(57.5,0,31,37,'#9176BE')]:
   a+=gp(rc(-wd/2,-ht/2,wd,ht,c,min(8,ht*.3))+rc(-wd/2,-ht/2,wd,ht,'url(#'+uid+'a)',min(8,ht*.3)),10*x,-10*y)
 return a

def export_map():
    from playwright.sync_api import sync_playwright
    with sync_playwright() as p:
        exe=Path(os.environ.get('ProgramFiles(x86)','C:/Program Files (x86)'))/'Microsoft/Edge/Application/msedge.exe'
        b=p.chromium.launch(executable_path=exe if exe.exists() else None,headless=True)
        def draw(name,content,w,h,viewbox):
            page=b.new_page(viewport={'width':w,'height':h},device_scale_factor=1)
            page.set_content('<style>body{margin:0}svg{display:block}</style>'+svg(content,w,h,viewbox))
            page.evaluate("document.fonts.ready")
            page.screenshot(path=dest.parent/('Twin42'+name+'.png'),omit_background=True)
            page.close()
        # 立体世界中的补给标记独立于 HUD，不会穿墙。
        for key,fc in [('cake','#FF7397'),('box','#FFB570'),('tea','#59ECCB'),('shield','#FFD469'),('locker','#CCABFF'),('lock','#AC94BE')]:
            frame=dpath('M-39 -5A39 39 0 1 1 39 -5Q39 24 13 31L0 44L-13 31Q-39 24 -39 -5Z',fc,ink,4)
            frame+=cc(0,-6,31,'#FFF8E4',ink,2)
            if key!='lock':frame+=icon(key,0,-6,.651)
            else:
                frame+=stroke('M-12 -6V-15Q-12 -29 0 -29Q12 -29 12 -15V-6',ink,6)
                frame+=rc(-19,-9,38,26,'#AB8DCA',7,ink,4)
                frame+=cc(0,3,4,ink)
            draw("Pin_"+key,frame,160,160,(-48,-48,96,96))
        draw("Map",ground_art("map","map"),1680,1200,(-840,-600,1680,1200))
        for name in ['berry','soda','choc','cake','tea','shield','locker','fog','ice','birthday','box']:
            draw("Badge_"+name,icon(name),128,128,(-46,-46,92,92))
        b.close()
if __name__=='__main__': export_map()
