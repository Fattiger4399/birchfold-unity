# 东溪浅滩 · URP 样板验收

**结论：**已在 `feat/urp-lookdev-slice` 的 [主场景](../../../Assets/_Project/Scenes/Birchfold_Main.unity) 安装一个可关闭的 40×40 m 样板。最明显的改善是溪岸低视角的河床可见度、岸草剪影，以及冷暗部与受光坡面的分离。原工程的地被卡片、部分低分辨率岸材和战斗原型角色未替换；这是可换装的样板，不是全村写实资产重制。

## 同一机位，左关、右开

![A：45°战术实拍](A-comparison.jpg)

![B：溪岸贴地实拍](B-comparison.jpg)

源图均为 Unity 游戏画面，非离线合成渲染。拼图仅缩放、排版和加标签。可分别放大：[A 原场景](A-Before.png) / [A 样板](A-After.png)；[B 原场景](B-Before.png) / [B 样板](B-After.png)。A 中紫红色角色在两张图均存在。B 的近岸读得到底层颗粒，掠射角越低倒影越强；裸坡和原有大石仍在，未靠覆盖场景掩饰旧资产。

## 实测成本

Windows 11，RTX 5080，D3D11，Unity 6000.0.84f1 / URP 17.0.4，主场景 Editor Play Mode，1280×720。每个书签先运行两种状态，切换后再预热 45 帧，取 90 帧；关闭 VSync 和帧率上限。FPS 是帧数除以墙钟秒数；Draw Calls 为渲染 Profiler 计数器逐帧中位数，不是网格个数。[原始 CSV](playmode.csv) / [测试实现](../../../Assets/_Project/Lookdev/Editor/EastStreamAcceptance.cs)。

|机位|平均 FPS，关 → 开|平均帧时，关 → 开|Draw Calls，关 → 开|开关至首帧，关 / 开|
|---|---:|---:|---:|---:|
|A · 45° 战术|369.27 → 286.94|2.71 → 3.49 ms|2,063 → 1,926|6.72 / 5.47 ms|
|B · 溪岸木屋|76.30 → 65.51|13.11 → 15.26 ms|7,793 → 7,401|13.36 / 15.14 ms|

私有 Renderer 将 SSAO 移到不透明物之后，散布按块实例化且远处小物不投影；**提交数减少不等于渲染更快**。此轮 A/B 分别增加约 0.78 / 2.15 ms。早先并行跑离线编译门禁时，B 曾测得 46.76 → 43.94 FPS；以上是最终无并发离线编译的一轮，不是稳定 60 FPS 的最低配置保证。预热后的开关动作本身为 0.114–2.513 ms。首次导入/编译不计入一秒切换；初版冷开曾耗时 2.74–5.94 s，现将首次开销移到书签打开时，未声称冷启动也在一秒内。

## 改了什么

|部分|实际内容|
|---|---|
|光照、空气、调色|[独立 Profile](<../../../Assets/_Project/Lookdev/Autumn Creek.asset>) 内 26° 暖阳、冷 Trilight、ACES、曝光 +0.12、对比 +7、饱和 −5、Bloom 0.19 / 阈值 1.25、冷阴影暖高光。距离雾 64–460 m，谷底空气从 18 m 起叠加。独立 [Renderer](<../../../Assets/_Project/Lookdev/EastStream Renderer.asset>) 的 SSAO 半径 0.32、强度 0.72；85 m 四级阴影不改。512² 每面 [HDR 溪岸反射](<../../../Assets/_Project/Lookdev/EastStream Reflection.exr>) 离线一次捕获，不逐帧更新。|
|浅水与湿岸|[水面](../../../Assets/_Project/Lookdev/Shaders/Sin_RealisticStreamWater.shader) 从不透明色与深度重建水深，0–0.35 m 逐渐增加散射，两层顺流法线、Fresnel、局部倒影、克制接触泡沫。局部 924 三角形，外围保留原材质并有 2 m 过渡。[湿膜](../../../Assets/_Project/Lookdev/Shaders/Sin_WaterWetBank.shader) 随 278 个水线断面贴地，宽 0.6–1.5 m，最高 smoothness 0.86；不修改 Terrain。|
|生态、接地|[生态 Prefab](<../../../Assets/_Project/Lookdev/Generated/Scatter/EastStream Ecology.prefab>) 中 545 个确定性实例：碎石 90、湿岸岩 14、岸苇 144、蕨 92、簇草 190、枯枝 14、英雄白桦 1。9 个栏柱脚贡献 89 个接地实例、英雄树根 12 个；另有落叶/湿泥各 9 个 Decal。七类用 20 m 分块，草苇有根部 AO、世界坐标色变、逆光透射、根部固定风动。细苇/穗和枯枝是本地生成模型，不冒充扫描资产。|
|掩码实测|全体锚点的道路/农田和相应禁刷通道均为 0；与原高度图相比，根部埋深约 1.2–8.3 cm。0.25 m 网格上的 1,723 个河床核心格无一允许散布；木屋墙脚缓冲也禁止密植。因此新增碎石集中于合法露滩，水下沿用原泥石床，木屋墙脚没有硬刷。|
|换装、隔离|[七槽 Palette](../../../Assets/_Project/Lookdev/Generated/Scatter/Palette.asset) 支持更换网格 Prefab 再重建；不实例化外部脚本、Collider 或 NavMeshObstacle。主场景仅新增 1,151 行、0 删除；[共享 URP](../../../Assets/_Project/Settings/Birchfold_URP.asset) 只追加一个可选 Renderer 引用，默认仍是 0。其余既有跟踪改动的二进制补丁 SHA-256 与开始时完全相同（`3B498715F79BB5DBCB7DE64845A05B335FB8A9C65EB9B9949BCE7DAFA1298309`）。|

[逐文件清单，含 Unity 元数据](files.txt) · [详细参数、换装和 APV 试烘说明](../../../Assets/_Project/Lookdev/README.md)。当前管线仍用 Light Probe Groups；样板只放置 40×18×40 m Local APV 范围，**没有烘 APV/GI 或改变全项目光照体系**。

## 门禁和复验

|门禁|基线|最终|
|---|---:|---:|
|Unity Test Runner（含实际 Play Mode）|[87/87](baseline.xml)|[88/88](unity-results.xml)，零失败、零跳过|
|BattleCore / BattleUnity|64 / 20|64/64、20/20|
|独立室内输入 / 材质戳|30 / 161|[30/30、161/161](offline-checks.txt)|
|额外 8 套原工程检查|—|[全部通过](offline-checks.txt)，含地被、树冠、透明叶、室内资产、远山相机及着色器|
|重建 / 清理|—|两次构建的 545 个锚点一致，没有重复 Root/Renderer；在内存清理后检查原水面、日光与雾均恢复。|

[原有 Play 集成](../../../Assets/_Project/Tests/EditMode/BattleUnity/HarvestCreekPlayTests.cs) 实际加载主场景：调查、已烘焙导航部署 2v3、战斗 HUD 与输入独占、战斗胜利后恢复探索；另一次交战确实演出了 `ignite / explode / steam`。未改 BattleCore / BattleUnity / BattleBridge / BattleHUD、门或剖视逻辑，未重新烘焙导航。批处理未发现项目脚本/Shader 编译错误或用例内意外错误。日志仍有基线也出现的本机许可证 token 提示、临时分配寿命诊断及 2048 阴影图集缩减信息，不等同声称整份 Editor 日志没有警示。

**手动复验（约一分钟，不含首次导入）：**打开 [主场景](../../../Assets/_Project/Scenes/Birchfold_Main.unity) → `Sin > Lookdev > View A - Tactical 45` / `View B - Creek Eye` → 窗内“对比”或切换 `Lookdev_EastStream_Slice`。开关不重建。换装后执行 `Sin > Lookdev > Rebuild EastStream Slice`；要保存生成结果再保存场景。预览窗和实际探索都保留原相机控制权，书签不抢 AudioListener。进一步换高模前，在目标机实测低机位并核对材质槽、LOD 和遮罩轮廓；未做独立 Player 包和其他显卡认证。
