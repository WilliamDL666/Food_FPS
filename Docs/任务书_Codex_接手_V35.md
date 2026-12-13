# 任务书：Codex 接手《霓城封锁》（从 V34 往下做）

> 交接时间：2026-12。分支 `v34`（包含 V27–V34，全部基于 `main` 之后的 V24–V26）。
> 先读：本文件 → `AGENTS.md` → `CLAUDE.md`（工作手册）→ `README.md` 顶部 V27–V34 → `VALIDATION.md` 顶部。

---

## 1. 项目一句话
Unity 2022.3.54f1 单机 3v3 美食 FPS（爆破 / 大乱斗 / 抢食 / 变大 / 靶场）。**场景、关卡、角色都由 C# 在运行时生成**，模型由 `Tools/blender_*.py` 程序化建模，音效由 `Tools/synth_*.py` 合成。文档全中文。

## 2. 环境与命令（Windows）
| 东西 | 位置 / 说明 |
| --- | --- |
| Unity | 2022.3.54f1，默认 `D:\DMT\Unity Hub\2022.3.54f1\Editor\Unity.exe`，别的机器用环境变量 `NEON_UNITY` 指定 |
| Blender | 5.x，无界面跑：`blender.exe -b -P Tools/blender_street_kit.py -- Assets/Resources/Toon/FoodScenes` |
| Python | 3.x + numpy（合成音效） |
| 打包前 | **Unity 编辑器必须关掉这个项目**，否则命令行打不开 |

```
python Tools/agent/neon.py build            # 打包（~1 分钟）
python Tools/agent/neon.py build --full     # 重建场景 + 烘焙光照（改了 Arena 层级里的几何 / 光照时用，~3 分钟）
python Tools/agent/neon.py test             # 151 项自动测试（~6 分钟），报告 Build/Playtest/test_report.md
python Tools/agent/neon.py match bomb       # 1 场电脑对局
python Tools/agent/neon.py match bomb --runs 6   # 批量对局 → Build/batch_report.md（攻方胜率 / 超时 / 结束原因）
python Tools/agent/neon.py range            # 靶场 TTK
./Build/NeonSiegeDemo.exe -neonShots -neonUiShots    -screen-fullscreen 0 -screen-width 1600 -screen-height 900   # 界面截图 200–214
./Build/NeonSiegeDemo.exe -neonShots -neonSceneShots -screen-fullscreen 0 -screen-width 1600 -screen-height 900   # 场景 / 室内 / 训练营截图 215–226
```
- 截图在 `Build/Screenshots/`，日志在 `Logs/agent/`（`grep NEON_` 看遥测）。
- 对局日志里的遥测：`NEON_ROUND`（含 `stuck=`）、`NEON_KILL`（含 `zone=室外/室内/室内二楼/桥/B点室内`）、`NEON_STUCK`、`NEON_V30`（监控道具 / 随机位置）、`NEON_V32`（桥被炸）、`NEON_TUT`（训练营每关用时）。

## 3. 硬规则（违反会出事）
1. **数值的唯一来源是 C# 默认值**（`Config.*`、`DataTables.ApplyDefaults`）。`build` 会用 C# 默认值覆盖 `Assets/StreamingAssets/Data/*.csv`。
2. **光照贴图按渲染器顺序匹配**。往 `Arena` 层级里加 / 删渲染器会错位：新东西要么建在 Arena 层级外（参考 `ArenaV32.cs` 末尾"挪到 V32 室内"、`V31.Root`、`V33.Root`），要么改完跑 `build --full`。关掉旧东西用 `renderer.enabled = false`，不要 Destroy。
3. **寻路网格在 `Arena.Build()` 里烘一次**。会移动的东西用 `NavMeshObstacle` 挖洞（参考 `V30.cs` 蒸汽阀 / 曼妥思、`BridgeSegment`）。
4. `Assets/FPSRaw/` 是不可再分发的第三方素材，不要改、不要引用。
5. 新功能必须在测试里加 `Check("Mxx", ...)`，**下一个编号 M146**。会冻结 / 挪走电脑的测试放在最后（参考 `V31Tests.RunTutorial`）。
6. 测试里会爆炸的测试可能炸断头顶的桥；需要桥 / 路线完整的测试开头先 `foreach (var b in Arena.Bridges) b.ResetRound();`。
7. 霓虹模式（`ToonAssets.Available == false`）的行为不能变，新东西都用 `ToonAssets.Available` / `Candy.On` 包起来。
8. 音乐 / 素材只用 CC0 或可商用免署名的，写进 `Assets/Resources/Music/CREDITS.md`。
9. 交付时：`README.md` 顶部加版本说明（V35、V36…），`VALIDATION.md` 顶部加验证记录（表格 + 修过的问题 + 已知问题），战斗相关同步 `Docs/战斗设计文档_角色_枪械_3C.md`。
10. 新玩法方向 / 手感最终值 / 跨系统的数值大改要用户拍板：给 2–3 个方案和取舍。

## 4. V28–V34 新代码地图
| 文件 | 内容 |
| --- | --- |
| `V28.cs` / `V28Fx.cs` | 枪械第一人称构图、可动件、换弹 / 后坐 / 拔枪；枪口 / 命中 / 技能特效（粉彩场景不能用加色混合，见 `Fx.Pastel`） |
| `UiTheme.cs`（`Candy`） | 界面"莓果夜"配色。所有 OnGUI 文件的 Fill / Round / Text 先交给 `Candy`；颜色常量在文件顶部 |
| `V30.cs` | 监控道具（捡 / 按 6 放 / 归放置者队伍）+ 42 个道具每回合在候选点里随机换位 |
| `V31.cs` | 黄昏光照（`DuskLighting`，烘焙也走它）、灯串、地面分区、小吃车；`V31Music` 分段音乐 |
| `ArenaV32.cs`（`Arena` partial） | 3 栋两层室内楼（`Interior(...)` 参数化：门 / 窗 / 楼梯 / 隔墙）、3 座可炸桥（`BridgeSegment`）、B 点半室内、`V32PostBuild` 挡门检查 |
| `V33.cs` | 楼面装饰（Blender 街具挂墙，无碰撞体） |
| `V34.cs` | 新手训练营（`Tutorial` / `TutorialRunner`，11 关，场地在 z = 320） |
| `V28Tests`–`V31Tests.cs` | M132–M145 |
| `Tools/blender_street_kit.py` | 小吃车 / 灯笼 / 空调 / 遮阳棚 / 阳台 / 菜单牌 / 招牌 |
| `Tools/synth_v31_sfx.py` | 安包 / 拆包 / 桥断 / 教学音效 |

## 5. 当前状态（V34 交接时）
| 项 | 值 |
| --- | --- |
| 自动测试 | 151 / 151 |
| 批量爆破（16 场，3 批） | 攻方胜率 48% / 31% / 39%；超时 5–7%；异常 0 |
| 室内击杀占比 | 三栋楼 + 桥 ≈ 3%；含 B 点半室内 ≈ 15%（目标 20–35%） |
| 每场桥被炸 | 3.5 段（目标 1–3） |
| 电脑卡住 | 最近 4 场 34 回合里 1 次（中庭北口 18.8, 10.8，路线"A连廊"） |

---

## 6. 任务清单（按优先级）

每个任务都按"意图 → 规则 → 数值 → 验证"做；做完跑对应检查，写进 VALIDATION。

### P0-1 室内交火太少 ⏸ 需用户拍板
- **现象**：三栋楼都在攻方一侧（x < 0），守方在包点附近守，交火很少发生在楼里。
- **给用户的方案**（先写成 `Docs/设计稿_V35_室内交火.md` 给用户选，不要直接改）：
  - 甲：把 B 点挪进火锅楼一楼（或在楼里加第三个包点 C）。
  - 乙：楼里放强力道具（比如固定刷监控道具 / 加料奶茶机 / 护甲），给双方进楼的理由；守方电脑加"进楼前压"的站位。
  - 丙：在中路新开一栋两层楼（两队到达时间相同），桥连到奶油平台。
- **指标**：10 场批量里室内（含二楼和桥）击杀 20–35%，攻方胜率 45–55%，卡住 0。

### P0-2 攻方胜率偏低
- **现象**：3 批 48 / 31 / 39%，波动大，均值约 41%。
- **先做**：跑 `match bomb --runs 10` 两次确认均值；按回合结束原因看是"拆除"多还是"攻方全灭"多。
- **可调的杆**（数值改动要报给用户）：B 点蛋糕墙两面 → 一面；守方电脑在 B 点室内的站位；攻方新路线（`甜品工坊A / 威化饼桥A / 奶茶店A / 火锅楼B / 饼干桥B`）的权重（`Bot.cs` 里 `options` 数组）。
- **指标**：10 场 × 2 批，攻方胜率都在 45–55%。

### P0-3 电脑卡在中庭北口
- **现象**：`NEON_STUCK r3 幻频 pos=(18.8, 0.1, 10.8) route=A连廊`，只出现过 1 次。
- **怀疑**：`V30.Shuffle()` 把冰柜站 / 蒸汽阀 / 可射爆冰柜挪到了窄口里。
- **做法**：给 `V30.Legal()` 加"不能挡窄通道"的检查：候选点放下物体后，用 `NavMesh.CalculatePath` 检查附近几条固定路线段（`Arena.I.routes`）是否还连通，或者要求候选点离最近的墙 ≤ 1.5 m（贴墙放）；再跑 10 场确认 `stuck=0`。
- **验证**：新测试 M146 —— 连续 `Shuffle()` 50 次，每次所有路线 `PathComplete`。

### P1-1 桥被炸得太多
- **现象**：每场 3.5 段；桥下街上扔的手雷（爆心离桥面 3 m）也会伤到桥。
- **做法**：`BridgeSegment.TakeDamage` 拿不到爆心位置 → 在 `Grenade` 的 OverlapSphere 循环里对 `BridgeSegment` 单独判断：爆心到桥面距离 ≤ 2 m 才算，或伤害按距离衰减。
- **指标**：每场 1–3 段；M143 仍过。

### P1-2 小吃车只放下 4 / 7
- `NEON_V31 cart skip 烤红薯 / 冰淇淋 / 煎饼` —— 位置被占。给 `V31.FoodCart` 加"附近 4 m 内找空位"的重试（参考 `V24.FindWallSpot`）。

### P1-3 训练营打磨（需要真人试玩数据）
- 场地太素：用 `V31.Solid` / 街具模型给每关加主题装饰（射击摊挂灯笼、厨房放灶台等）。
- 每关加一个"演示"（箭头 / 发光引导）；第 11 关毕业赛电脑的命中率可调（`TutorialRunner.DriveFoe`）。
- 每关用时写进 PlayerPrefs，主菜单"新手训练营 ✓"旁边显示总用时。
- **指标**：真人 6–9 分钟走完；M145 仍过。

### P1-4 小地图在快速截图模式下半圈黑
- 只在 `-neonShots` 里出现（底图分帧生成没完），正式游戏正常。截图前等 `MapBase.Built` 且 `!MapBase.Building`。

### P2（等用户决定，不要自己做）
- 趴下造型 甲 / 乙 / 丙（旧议题，见 `Docs/优化方案_V26.md`）。
- 远距离对枪线的地图改动。
- 界面配色（`UiTheme.cs` 顶部）和音乐选曲的最终取舍。

## 7. 每次交付的验证流程
1. `python Tools/agent/neon.py build`（动了 Arena 层级 / 光照：`build --full`）
2. `python Tools/agent/neon.py test` → 必须 100% 通过
3. `python Tools/agent/neon.py match bomb --runs 6` → 异常 0、`stuck=0`、攻方胜率记下来
4. 场景 / 界面有改动：跑对应截图模式，用图片确认
5. `README.md` / `VALIDATION.md` 顶部加 V35 记录；不要提交 `Build/`、`Logs/`、`Library/`
