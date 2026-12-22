# 资源来源

## V42.1 草莓外带盒

使用项目内几何函数在 Blender 5.3 建模。分件的轴心与游戏中合盖动作一致。可编辑文件在 production/Twin42/草莓外带盒.blend，制作脚本为 Tools/blender_takeout.py。

## V42 双环街区

- 根据玩家提供的玩具甜品街参考图，在 Blender 里重建蛋糕铺、奶茶铺、夹心桥、钟塔、汽水港和巧克力工厂。可编辑场景位于 `production/Twin42/双环街区.blend`。本次使用项目内几何函数、顶点色、手写材质和程序布景，参考图没有贴进游戏。
- `Tools/blender_twins.py` 和 `Tools/twin42_sweets.py` 生成街景，`Tools/twin42_layout.py` 与 `Tools/twin42_display.py` 定义布局，`Tools/twin42_map.py` 绘制地图和补给徽章。新场景沿用项目已有的玩具模型、角色、字体和声音，来源见下文。

## V40 莓果夜市

- 场景、载具、技能与机关采用本项目新建的 Blender 网格。按玩家确认的甜品玩具风格制作。可编辑布景在 `production/Harbour40/SodaHarbour.blend`。生成脚本 `Tools/blender_harbour.py` 复用本项目的基础几何生成函数。48 份 H40 网格使用顶点色和局部遮蔽，在 Unity 中组合。
- `Tools/synth_harbour.py` 在本地生成 9 个音效，涵盖铃声、滑行、折叠、节拍、发条、果冻、锅具和糖雾。原角色、原有音乐和字体的来源见下文。

## V39 七味巡游

Blender 5.3 和 Blender MCP 制作七组壳体、七组侧饰、独立三色转筒以及六个角色徽记。生成脚本为 `Tools/blender_parade.py`。原有甜品和吊牌、卡通手套、UI 贴纸、音频与基础素材沿用下列来源。角色彩带和星光由 Unity 运行时生成。

## V38 珍珠摇滚

七套甜品玩具沿用项目里的软胶外壳。30 个独立的近景配件由 Blender 5.3 和 Blender MCP 制作。用 `Tools/blender_treats.py` 可以重建网格与顶点颜色。杯壁与茶面、景深效果、配料运动均在 Unity 运行时完成。

`Tools/synth_treats_v38.py` 直接合成八段原创音效，包含拿起玩具的轻响及七种甜品声。没有新增外部录音采样。其余素材沿用以下来源。

## V37 薄荷汽水季

新增九件原创糖果街外观由 Blender 5.3 生成，造型脚本为 `Tools/blender_confections.py`。四个提示音由 `Tools/synth_sugar_v37.py` 直接合成，未使用外部录音采样。角色立绘、基础音效、字体和背景音乐继续使用下列资源。

## V36 草莓奶茶街

| 内容 | 来源与用途 |
| --- | --- |
| 草莓奶茶街模型、场景布局与灯光 | 以用户提供的街景图为美术参考。使用 Blender 5.3 和 Blender MCP 独立建模，生成脚本为 `Tools/blender_candy_lane.py`。21 个 GLB 和 1 份布局文件 |
| 对局场景组件与软胶玩具 | `Tools/blender_playset.py` 生成的 45 个 GLB，复用本项目的几何构建脚本 |
| 主菜单底图、8 枚食物贴纸 | 使用内置 imagegen 生成，Unity 从 `Resources/Toon/Playset` 加载。说明和提示词见 `Docs/V36_UI素材.md` |
| 角色、音乐与音效 | 延续原项目资源及以下来源。未引入第三方模型下载包 |

## V35 莓果夜市

| 用途 | 来源 | 授权与说明 |
| --- | --- | --- |
| 夜市陈设、角色肖像、帽饰、公仔与食物装饰 | `Tools/blender_berry_market.py` 导出的 43 个 GLB | 本项目原创，沿用项目内原有造型设计 |
| 黄昏夜市主视觉 | 同一脚本在 Blender Cycles 中布景与渲染 | 本项目原创，含已有珍珠奶茶模型 |
| MarketSans、MarketBlack | 基于项目内 Noto Sans SC 的字重 525 与 900，通过 `Tools/market_fonts.py` 生成、改名并取子集 | SIL Open Font License 1.1，许可文本见 `Assets/Resources/OFL-NotoSansSC.txt`，随发行包附带 |
| 音乐与游戏音效 | 继续使用原有资源 | 分段音乐出处见 `Assets/Resources/Music/CREDITS.md` |

## 早期版本

| 资源 | 作者 / 来源 | 用途 |
| --- | --- | --- |
| Ultimate Modular Men / Ultimate Modular Women（Humanoid Rig 版） | Quaternius · quaternius.com | 六名角色模型 |
| Ultimate Gun Pack | Quaternius | 六把专属武器 |
| Toon Shooter Game Kit（Environment） | Quaternius | 集装箱、沙袋、路障、路灯、木箱等场景道具 |
| Animated Characters Protagonists（idle / run / jump） | Kenney · kenney.nl | 角色动画（Mecanim Humanoid 重定向） |
| Sci-Fi Sounds / Impact Sounds / Interface Sounds | Kenney | 枪声、技能、脚步、UI 音效 |
| asphalt_02、concrete_wall_008、concrete_floor_worn_001、corrugated_iron_02、metal_plate、rusty_metal_02 | Poly Haven · polyhaven.com | PBR 贴图（1K） |
| modern_buildings_night（2K HDRI） | Poly Haven | 夜景天空盒与环境光 |
| Noto Sans SC | Google（SIL OFL 1.1，见 Assets/Resources/OFL-NotoSansSC.txt） | 中文界面与霓虹招牌字体 |

## V3 新增（均为 CC0）

| 资源 | 来源 | 用途 |
| --- | --- | --- |
| modular_urban_apartments_facade、modular_factory_facade、modular_fire_escape、rollershutter_door、rollershutter_window_01、street_lamp_01、security_light、security_camera_01、utility_box_01/02、metal_trash_can、water_manhole_cover、modular_street_seating、Barrel_01、barrel_03、propane_tank、portable_generator、wooden_crate_01、plastic_crate_01、old_military_crate、steel_frame_shelves_01、mounted_fluorescent_lights、medical_box、power_box_01、korean_fire_extinguisher_01、WetFloorSign_01、old_tyre、cardboard_box_01 等 | Poly Haven（polyhaven.com，照片扫描模型） | 写实街区、包点道具、互动物件 |
| brick_wall_10、concrete_panels、asphalt_04、concrete_pavement、box_profile_metal_sheet 等 | Poly Haven | 砖墙、混凝土板、湿沥青路、人行道、集装箱波纹钢 |
| glTFast（com.unity.cloud.gltfast） | Unity 官方包 | 导入 Poly Haven glTF 模型与 PBR 材质 |


## V5 新增（poly.pizza，免登录下载）

| 用途 | 模型 | 作者 | 授权 |
| --- | --- | --- | --- |
| SMG-7 枪模 | poly.pizza/m/goyOzONDIr | Dark | CC-BY 3.0 |
| AR-9 枪模（M4） | poly.pizza/m/9c_2lPvKB8u | Kristian M | CC-BY 3.0 |
| LMG-2 枪模（MK14 护木款） | poly.pizza/m/lNGPW2NGPZ | austincford | CC-BY 3.0 |
| DMR-3 枪模（MK14 倍镜款） | poly.pizza/m/iZPuYSKNrm | austincford | CC-BY 3.0 |
| FS-12 枪模（霰弹枪） | poly.pizza/m/pITsoUmZqg | PIOWAG | CC-BY 3.0 |
| BR-5 枪模（科幻无托） | poly.pizza/m/j40c8VDdAQ | Quaternius | CC0 |
| 特警人物（含 24 段持枪动画） | poly.pizza/m/Btfn3G5Xv4 | Quaternius | CC0 |
| 科幻女战士（含 24 段持枪动画） | poly.pizza/m/3hC2i0CTuO | Quaternius | CC0 |

CC-BY 3.0 要求署名：以上作者已在此列出；如果发布作品，请保留本文件或在游戏的致谢页中注明。


## V6 新增（均为 CC0）

| 用途 | 资源 | 来源 |
| --- | --- | --- |
| 6 把枪的枪声 | The Free Firearm Sound Library（PPSh、AR-15、AK-47、Savage .300 Blackout、Mossberg、SKS） | opengameart.org，CC0 |
| 换弹音效 | assaultriflereload1、gunreload1、shotguncock | opengameart.org，CC0 |
| 天空 HDRI | industrial_sunset_puresky | polyhaven.com，CC0 |
| 写实道具 | concrete_road_barrier、concrete_road_barrier_02、wooden_military_crate、wooden_crate_02、metal_jerrycan、covered_car | polyhaven.com，CC0 |


## V8 新增（均为 CC0）

| 用途 | 资源 | 来源 |
| --- | --- | --- |
| 远景楼照片立面 | Facade018A、Facade019A、Facade020A、Facade020B | ambientCG |
| 墙面灰泥 | PaintedPlaster006 | ambientCG |
| 路面贴花 | RoadLines029C、RoadLines031C、RoadLines034C、RoadLines035B、AsphaltDamage001、ManholeCover011 | ambientCG |
| 道具 | ammo_box、barrel_stove、fire_hydrant、metal_jerrycan_green、old_military_compressor、portable_searchlight、plastic_crate_03、industrial_pastic_container、hand_truck、tool_cart、portable_welding_cart、hanging_industrial_lamp、industrial_wall_lamp、wooden_ladder 等 | Poly Haven |
| 雨痕、污渍、油渍、路面虚线、人行横道贴图 | 程序生成（本项目脚本） | — |


## V11 设计参考（只借鉴玩法设计，未使用代码或素材）
- AssaultCube（https://github.com/assaultcube/AC）：连射后坐递增、狙击开镜稳定时间、手雷、友军准星提示
- Xonotic（https://xonotic.org）：命中音调随伤害变化
- 来源列表：bobeff/open-source-games（https://github.com/bobeff/open-source-games）


## V12 新增
| 用途 | 资源 | 来源 / 授权 |
| --- | --- | --- |
| 人物（Terraformer）、第一人称手臂、步枪、狙击枪、动画 | Unity FPSSample | https://github.com/Unity-Technologies/FPSSample · Copyright (c) 2018 Unity Technologies ApS · Unity Companion License（仅限基于 Unity 的项目） |


## V13 新增
| 用途 | 资源 | 来源 / 授权 |
| --- | --- | --- |
| 枪声、换弹、弹壳、命中、子弹掠过、爆炸 | Sonniss GDC Game Audio Bundle 2016/2017/2018/2024 样本（Watson Wu、Pole Position Production、Gamemaster Audio、Dramatic Cat、TS Sound、Fascinated Sound、Stuart Duffield） | archive.org 镜像 · Sonniss 免版税授权，可商用，无需署名 |


## V14 / V15 新增
| 用途 | 资源 | 来源 / 授权 |
| --- | --- | --- |
| 卡通人物、手持武器、动画、部分场景道具 | Quaternius Toon Shooter Game Kit | https://quaternius.com · CC0 |
| 远景卡通楼、长椅、消防栓等 | KayKit City Builder Bits（Kay Lousberg） | https://kaylousberg.com · CC0 |
| 7 把甜品枪、15 个美食道具 | 本项目用 Blender 5.2 脚本自建模（`Tools/blender_dessert_guns.py`、`Tools/blender_food_props.py`） | 原创 |


## V17 新增
| 用途 | 资源 | 来源 / 授权 |
| --- | --- | --- |
| 7 把美食枪、平底锅、汽水罐、卡通手套、7 种食物子弹 | Blender 脚本自建模（`Tools/blender_food_guns.py`） | 原创 |
| 豆子角色身体、6 顶美食帽子 | Blender 脚本自建模（`Tools/blender_bean_character.py`），骨骼和动作沿用 Quaternius Toon Shooter（CC0） | 原创 + CC0 |
| 4 种美食方块、松饼塔 | Blender 脚本自建模（`Tools/blender_food_props.py`） | 原创 |
| 13 种卡通音效（food_*.wav） | Python 程序合成（`Tools/synth_food_sfx.py`） | 原创 |


## V18 新增
| 用途 | 资源 | 来源 / 授权 |
| --- | --- | --- |
| 13 种食材、奶茶机 / 烤箱 / 冰柜 / 火锅回血炉 / 外卖箱 / 传菜转盘 / 曼妥思可乐 / 盘子、3 顶特别帽子 | Blender 脚本自建模（`Tools/blender_kitchen.py`） | 原创 |
| 背景音乐、火锅咕嘟声 | Python 程序合成（`Tools/synth_food_music.py`） | 原创 |
