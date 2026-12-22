# V35 UI 字体。python -m pip install fonttools，再 python Tools/market_fonts.py
# 原始 Noto Sans SC 与 OFL 许可在 Assets/Resources。Unity 的旧字体渲染器只读取可变字体的默认细字重。
from pathlib import Path
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont
from fontTools import subset

assets = Path(__file__).resolve().parents[1] / 'Assets'
src = assets / 'Resources'
out = src / 'Toon/Market'
text = set(chr(c) for c in range(32, 127))
for d in [assets / 'Scripts', assets / 'StreamingAssets/Data']:
    for f in sorted(d.glob('*')):
        if f.suffix in ('.cs','.csv'):
            text.update(f.read_text(encoding='utf8'))
text.update('莓果夜市美食大作战霓城封锁夜市开张单机切换模式开始对局新手训练营抢食图鉴菜谱操作说明设置退出菜单准备返回更换英雄直接选择全部完成营业中推荐入门已通关已毕业收集装备切换确认玩法累计用时选购清单限时热卖立即尝试招牌甜品专属系列今日特供房间厨房服务员百搭挑战热身已选中还差小费特色夜街道作坊待命出发客人香辣欢迎倒计时全部完成闯关详情可用练习课程训练继续比赛当前客人购买已装配训练关卡限时报到装扮陈列柜联动推荐先玩随机英雄。！、·，。？！：—–…《》「」【】（）×〈〉‹›●★◆←→✓')
for name, weight in [('MarketSans',525), ('MarketBlack',900)]:
    font=TTFont(src/'NotoSansSC.ttf')
    options=subset.Options()
    options.name_IDs=['*']
    sub=subset.Subsetter(options)
    sub.populate(text=''.join(sorted(text)))
    sub.subset(font)
    instantiateVariableFont(font,{'wght':weight},inplace=True)
    for record in font['name'].names:
        if record.nameID in (1,3,4,6,16): record.string=name.encode(record.getEncoding())
        if record.nameID in (2,17): record.string='Regular'.encode(record.getEncoding())
    font.save(out/(name+'.ttf'))
    print(name, weight, len(font.getBestCmap()))

