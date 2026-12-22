# V36 游戏界面美术

主菜单底图与透明食物贴纸通过内置 imagegen 生成。参考了本轮已选定的玩具小队主菜单与甜品商店方案。实际游戏按键、模式、价格、货币和说明由 IMGUI 使用中文字体绘制。

| 文件 | 接入 |
| --- | --- |
| `Assets/Resources/Toon/Playset/Parade.png` | `PlaysetUI.PlaysetBackground`，主菜单与模式选择底图，保留 16∶9 安全区 |
| `Assets/Resources/Toon/Playset/SnackStickers.png` | `PlaysetUI.Tile`，四列两行透明图集。菜单、商店、HUD 按格取样 |
| `Assets/Resources/Toon/Playset/LaneLayout.json` | `CandyLane` 加载 Blender 导出的坐标、朝向、缩放。参考街道用实时网格绘制，与菜单底图分开 |

字体由 `Tools/market_fonts.py` 从项目所用的 Noto Sans SC 生成，授权说明见 `Assets/Resources/OFL-NotoSansSC.txt`。有新文字时重新收集字形再构建。

## 主菜单底图生成记录

```text
Use case: precise-object-edit. Make a PRODUCTION-READY Unity game menu background painting, exact horizontal full-bleed 16:9 aspect, using my attached original game concept image as the target. Retain the SAME adorable three vinyl figures, poses and happy faces on the RIGHT, burger hat, rice triangle hat, donut hat, puffy silhouette, star cartoon sparkles, soft pink candy shop street, strawberry building, mint boba cup architecture, wafer bridge and sunset bulb garland and the prominent existing bubble-lettered Chinese game LOGO in the UPPER LEFT. Keep the logo saying exactly “霓城封锁” in cream with berry extrusion and small golden tag “美食大作战” as in the reference. Keep this whole logo in x=4-37%, y=12-42%, leave padding.
ERASE ALL THE OTHER INTERFACE in this image: remove both corner gear and exit icons, completely remove every button, play triangle, Enter key, mode banner, cake icon, chevrons, subtitle, all other words and signs, training and hat icons and buttons. Inpaint underneath where these controls used to be with a soft, LOW CONTRAST pastel pink-lavender out-of-focus continuation of the floor and street. The ENTIRE LEFT LOWER quadrant below the logo (x 0-39%, y 44-100%) must stay smooth, calm and open so Unity can later place real controls there. Do not fill that space with a panel, buttons, shapes or other objects. Keep all three figures fully on the RIGHT and their feet visible, no character overlap into the reserved empty left space. No other changes. Single image, no borders, no added letters, no watermarks.
```

## 透明贴纸生成记录

```text
Use case: game sprite asset. Deliver a transparent PNG atlas of EIGHT beautifully sculpted round chunky CARTOON FOOD STICKER ICONS, strict 4-column by 2-row equally spaced grid, landscape exactly 2:1 aspect. Reference image is my UI design, use ONLY the food icons in left menu as a guide to style. Each cell is a square, the art within each cell is fully visible, centered precisely, occupying 70% of its cell, all icons exactly equal visual weight and scale, plenty of clear transparent padding between them. Each is an individual molded soft vinyl toy, glossy controlled highlights, very clean silhouette, dark aubergine outline plus creamy white sticker rim hugging the entire silhouette. Bold vibrant colors. Transparent background everywhere around the individual isolated sticker silhouettes. No shadows outside the rim, no frames, no buttons, no typography, no words, no numbers, no human characters, no sheet marks, no action lines.
TOP ROW centers from left to right: 1 bright red ketchup squeeze bottle with a tomato motif and white cap, 2 smiling bubble tea cup with black tapioca pearls and pink straw, 3 red and cream striped popcorn tub filled with buttery puffs, 4 salmon sushi on a small lilac plate. BOTTOM ROW centers from left to right: 5 three red sugar coated hawthorn balls on a stick at an angle (tanghulu), 6 small bamboo steamer basket with two fat cream dumplings with pleats, 7 an aqua cupcake with a big white frosting swirl and confetti, 8 a chubby happy face hamburger with lettuce cheese and sesame bun. Keep items in exactly this order. A single landscape transparent 4 by 2 atlas for use as sprites in game.
```
