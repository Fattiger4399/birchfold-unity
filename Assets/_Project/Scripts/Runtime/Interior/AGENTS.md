# 模块归属：`05-interact`（可进入建筑与室内交互）

- **唯一写责任人**：`05-interact`（完整规范见 `d:\Pipeline\00_studio\agents\05-interact.md`）。
- **硬边界**：
  - 本目录负责门锁、门廊交互与室内掀顶/进出逻辑；建筑本体模型与 `church_01`/`house_01` 锚点归 `03-world` 维护。
  - 进出门路径必须满足 NavMesh 代理半径 `0.31 m` 无卡死、不穿模。
