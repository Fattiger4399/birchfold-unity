# 东溪浅滩 · Lookdev 样板

Unity 6000.0.84f1 / URP 17.0.4。世界 X/Z 中心 `(330,37)`，边界 `[310,350] × [17,57]` 米。此处同时包括麦田边缘、13 号木屋、栏柱和战斗浅滩。上游资产不改；当前边界内没有原生树干，所以用可替换的白桦补出林缘。

## 验收和换装

1. 单独打开 [Birchfold_Main](../Scenes/Birchfold_Main.unity)，退出 Play Mode。已生成，无需重新烘焙。`Sin > Lookdev > View A - Tactical 45` 或 `View B - Creek Eye` 打开 1280×720 的 URP 真机位预览。A：透视、俯角 45°、垂直 FOV 45°；B：向上游看木屋与栏门的贴岸视角。相机不启用、不接管玩法相机、不增加 AudioListener。
2. 在预览窗点“对比”，或切换 Hierarchy 的 `Lookdev_EastStream_Slice`。首次打开机位会预热两种状态；之后开关不重建、不重新拍探针。`Capture Both Comparisons` 导出四张原比例 PNG。Scene View 默认使用 Unity 的默认 Renderer；请用书签窗或 Game 视图核对完整 SSAO 和高度雾。
3. 在 [Palette](Generated/Scatter/Palette.asset) 的七个数组拖入**工程里的静态网格模型或 Prefab**，运行 `Sin > Lookdev > Rebuild EastStream Slice`，确认后保存场景。每个槽至少一个有效资产；工具从现有 MeshRenderer/子材质提取外观，不实例化外来脚本、碰撞体或 NavMeshObstacle。优先提供带底部 pivot、LOD 和正确 PBR 贴图的资产。`Clear EastStream Slice` 只清本工具的场景根，保留可复用派生资产和编辑过的 Palette。把手工摆设放在根外；发现根内额外子节点时工具拒绝覆盖。
4. 调光照和调色用同一个 [Autumn Creek](<Autumn Creek.asset>) Profile。关根时恢复旧 Volume、水面与场景日光。日照与 Global Volume 有意作用于整幅画面；只有散布、湿岸和新水面被裁在 40 米窗口内。活动 Renderer 副本保留正式战斗 DBuffer；原 Renderer 没有被样板改写。共享 URP 仅追加可选槽位，默认仍为 0。

## 主要调校

| 项目 | 默认值与用途 |
|---|---|
| 日光 / 环境 | 26° 低斜阳，方位 50°，强度 2.35，软阴影 0.79。Trilight 天顶 / 天际 / 地面分别为 `#99B4C8 / #889BA3 / #4E5552`。 |
| 色调 | ACES；曝光 +0.12 EV、对比 +7、饱和 −5。Split Toning balance −5，微调 SMH 与 Lift/Gamma/Gain。Bloom threshold 1.25、intensity 0.19、scatter 0.47；按亮度触发而非按物体类型。 |
| 雾 / 接地 | `#9BB1BD` 线性距离雾 64–460 m；透明物之前按实际深度叠加谷底高度雾（20 m 高度参照、18 m 起效）。独立 Renderer 上 SSAO After Opaque、半径 0.32、强度 0.72；在不透明物之后复制深度。 |
| 水 / 岸 | 浅水深度过渡 0–0.35 m，双层顺流法线、Fresnel 天空/树影、折射 0.012；外扩约 0.6–1.5 m 湿膜，最大 smoothness 0.86。探针用 512²/面 HDR 实拍 cubemap，不做逐帧六面渲染。 |
| 生态 | 固定种子的分簇采样，地形碰撞体专用向下射线。草木局部高度 Root AO、世界 XZ 色变、逆光与风动，实例化绘制，不建立逐株 GameObject。原始遮罩禁止河床中央和建筑缓冲，不能用“更密”绕过。 |

### APV

当前村庄 URP 的 Light Probe System 是 **Light Probe Groups**，不是 APV。样板预置 40×18×40 m 的 Local Adaptive Probe Volume 标界，**未切全局管线、未开始漫长的 GI 烘焙**。此配置靠实时日光、Trilight、SSAO 和局部 HDR 反射立即生效。若要正式试 APV，在单独场景/质量配置上选择 Adaptive Probe Volumes，设置 Baking Set 与 Contribute GI 的几何后，在 Lighting 窗口 Generate Lighting；该操作会产生新的照明资产，不属于 A/B 切换。

### 验证入口

Unity Test Runner → EditMode → Run All，包括进入真实 Play Mode 的 `EastStreamAcceptance`、原有的战斗胜利/退战/探索断言。单独的 30 项室内输入和 161 项材质指纹门禁是工程原有的 Python + Roslyn/Mono 测试，不是另外 191 个 NUnit 用例。批处理入口 `EastStreamRebuildCheck.Run` 在内存中重建、校核确定性和实例、导出前后图、清理并检查恢复；不保存其清理状态。
