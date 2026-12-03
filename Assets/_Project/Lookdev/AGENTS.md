# 模块归属：`03-world`（Unity 场景总装与 Lookdev）

- **唯一写责任人**：`03-world`（完整规范见 `d:\Pipeline\00_studio\agents\03-world.md` 及同目录 `README.md`）。
- **硬边界**：
  - 本目录负责东溪浅滩 Lookdev 标杆、光照/雾效/后处理与可替换植被/生态调色板；严禁修改上游 Blender 资产或侵入 `BattleCore/`、`BattleVFX/`、`UI/`。
  - 任何重建必须幂等，保留手工子节点保护，不覆盖共享 URP 全局管线默认槽位。
- **验收门禁**：通过 `Sin > Lookdev` 导出前后对比 PNG，并确保 EditMode `EastStreamAcceptance` 与 `EastStreamRebuildCheck` 通过。
