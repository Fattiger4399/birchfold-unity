# 模块归属：`06-ui`（UI 设计与 UI Toolkit）

- **唯一写责任人**：`06-ui`（完整规范见 `d:\Pipeline\00_studio\agents\06-ui.md`）。
- **硬边界**：
  - 本目录（含 `BattleHUD/` 与 `InvestigationHUD.*`）只消费只读快照（如 `BattleHudSnapshot`）并抛出交互回调，**严禁引用 `Sin.BattleCore` 或直接修改战斗/场景状态**。
  - 统一使用 UI Toolkit（UXML/USS/TSS），保持纯文本可 diff。
  - 与战斗模块对齐契约：`00_studio/contracts/combat_ui_contract.md`。
- **验收门禁**：通过 `BattleHudPreviewWindow` 与 `HudTests` 验收，检查 1080p/2K 布局与极端长中文不溢出。
