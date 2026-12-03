# 模块归属：`07-vfx`（战斗与环境特效）

- **唯一写责任人**：`07-vfx`（完整规范见 `d:\Pipeline\00_studio\agents\07-vfx.md`）。
- **硬边界**：
  - 本目录（`Sin.BattleVfx.asmdef` / `Sin.BattleVfx.Editor.asmdef`）全权负责法术特效、元素地表贴花、`PresentationRegistry.asset` 与暗房沙盒（`BattleVfxSandboxMenu`）。
  - 所有法术 Key 与地表 ID 必须与 `00_studio/contracts/vfx_surface_registry.json` 严格一致；严禁修改 `BattleCore/`、`UI/` 或主场景地形/光照。
- **验收门禁**：在暗房沙盒输出双视角关键帧/循环动图，并确保 `BattlePresentationTests` 通过。
