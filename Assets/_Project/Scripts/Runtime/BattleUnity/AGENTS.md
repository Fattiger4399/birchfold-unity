# 模块归属：`04-combat`（战斗 Unity 编排层）

- **唯一写责任人**：`04-combat`（完整规范见 `d:\Pipeline\00_studio\agents\04-combat.md`）。
- **硬边界**：
  - 本目录（`Sin.BattleUnity.asmdef`）负责将 `Sin.BattleCore` 状态桥接到 Unity 表现、空间查询与 `BattleHudState`。
  - 严禁修改 `UI/` 视觉样式、`BattleVFX/` 特效资源、`Lookdev/` 或 `Birchfold_Main.unity` 地形/灯光。
  - 若需要新增 HUD 字段或特效 Key，先发 `[CR]` 更新 `00_studio/contracts/`，不得越权代改下游目录。
- **验收门禁**：同步确保 `Assets/_Project/Tests/EditMode/BattleUnity/` 全部通过。
