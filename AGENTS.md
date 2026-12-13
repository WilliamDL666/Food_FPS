# AGENTS.md（给 Codex 等编程 Agent）

这个仓库的完整工作手册在 **`CLAUDE.md`**（系统地图、数值来源、验证命令、工作约定），当前任务在 **`Docs/任务书_Codex_接手_V35.md`**。两份都要先读。

最重要的几条：
- 文档和回复用中文，句子短、表格多。
- 改完必须跑验证（`python Tools/agent/neon.py build` → `test` → `match bomb --runs 6`），不要只说"应该没问题"。打包前 Unity 编辑器要关掉这个项目。
- 数值以 C# 默认值为准（`Config.*`、`DataTables.ApplyDefaults`），只改 CSV 会被覆盖。
- 光照贴图按渲染器顺序匹配：新几何建在 Arena 层级外，或者改完跑 `build --full`。
- 新功能加 `Check("Mxx", ...)` 测试，下一个编号见任务书。
- `Assets/FPSRaw/` 不要改、不要引用。
- 新玩法方向、手感最终值、跨系统数值大改要用户拍板（给 2–3 个方案）。
- 交付时更新 `README.md` 和 `VALIDATION.md` 顶部。
