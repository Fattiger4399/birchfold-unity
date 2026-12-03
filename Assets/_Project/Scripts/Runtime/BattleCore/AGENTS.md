# 模块归属：`04-combat`（战斗核心逻辑）

- **唯一写责任人**：`04-combat`（完整规范见 `d:\Pipeline\00_studio\agents\04-combat.md`）。
- **硬边界**：
  - 本目录（`Sin.BattleCore.asmdef`）必须保持**纯 C# 确定性核心**，严禁引入 `MonoBehaviour`、场景状态、UI 视图或 VFX Prefab 引用。
  - 与 `06-ui` 对齐契约：`00_studio/contracts/combat_ui_contract.md`。
  - 与 `07-vfx` 对齐契约：`00_studio/contracts/vfx_surface_registry.json`（只发 key/枚举，不硬编码资源）。
- **验收门禁**：任何规则/技能/地表反应改动必须同步补齐 `Assets/_Project/Tests/EditMode/BattleCore/` 测试并全绿通过。
