# 模块归属：`05-interact`（探索、交互与战斗桥接）

- **唯一写责任人**：`05-interact`（完整规范见 `d:\Pipeline\00_studio\agents\05-interact.md`）。
- **硬边界**：
  - `BattleBridge/` 负责连接探索会话（`BirchfoldExplorationSession`）与 `BattleDirector`，确保探索输入锁定、相机切换与战后还原干净无残留。
  - 严禁侵入 `BattleCore/` 内部规则，严禁在编辑态向主场景写入会抢占验收相机的临时对象。
- **契约来源**：`00_studio/contracts/poi_registry.json`。
