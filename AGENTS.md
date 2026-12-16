# 桦坡村 · Unity 工程红线

- 只使用 Unity **6000.0.84f1 LTS** 和对应 URP 17；本目录是 Unity 工程根。不要改上级 Blender 管线或其原始资产。
- C# 按职责拆分：运行时在 `Assets/_Project/Scripts/Runtime/`，所有编辑器菜单及生成工具在 `Assets/_Project/Scripts/Editor/`（Unity 的特殊 Editor 目录）。Shader 在 `Assets/_Project/Shaders/`；移交包按类型同步至 `Assets/_Project/Art/`；生成的 Prefab 在 `Assets/_Project/Prefabs/` 的对应类型目录，场景专属数据位于各自的 `worlds/<world>/`，场景在 `Assets/_Project/Scenes/`。
- **禁止手写、拼接或文本编辑 `.unity`、`.prefab`、`.mat` 的 YAML**。批量材质、场景、Prefab、Terrain、灯光必须由幂等 Editor 菜单通过 AssetDatabase、PrefabUtility、EditorSceneManager 等公开 API 生成。仅重建本工具拥有的资源/节点，保留用户节点、其它场景和资源引用；不要丢弃未保存的工作。
- 材质使用 URP/Lit、对应 URP Terrain/Lit，或项目内 URP Shader/Shader Graph；禁止 Built-in Standard。生成材质开启 `enableInstancing`。Roughness 反相打包为线性 MetallicGloss 的 A；法线用 NormalMap，叶片剪裁阈值 0.45 并双面。FBX 以材质名重映射，不依赖子网格顺序。
- 唯一坐标转换：Blender 米制东/北/上 → Unity 东/上/北，`BlenderToUnityPos(x,y,z)=(x,z,y)`。旋转先组成 Blender XYZ 弧度矩阵，再按换基 `H·R·H` 变换；缩放同样换轴。相机用 Blender 局部 −Z 为前、+Y 为上。ModelImporter 开启 Bake Axis Conversion、Convert Units，Global Scale=1。不要重复应用根变换。
- 地形 RAW 513²、小端 uint16、第 0 行南，TerrainData 对应 `[z,x]`；PNG 纹理 v=0 南。500×325 米；保留导出高程原点及自然接地偏移，只报告射线误差，不擅自吸附叙事道具。
- 全量散布按原型重建；草蕨等密集实例按空间分块、视锥裁剪、GPU 实例绘制，不按株建 GameObject。高密资产序列化为紧凑数据，不把数十万矩阵写进场景。
- 已通过迁移验收的场景，在 Edit Mode 用 `Birchfold/3. Apply Visual Polish` → `Birchfold/4. Setup Exploration MVP`。精修必须从原始五遮罩重算，不累乘亮度或累积位移；探索用官方 AI Navigation 2.0.14 按物理碰撞体烘焙，保存前检查从农院到五个调查点都有完整路径。探索镜头、角色、提灯和 UI 仅在 Play Mode 激活，不抢验收相机。
- 实机近景升级用 `Birchfold/5. Upgrade Village Density & PBR Quality`，不要求先重新跑菜单 1。`Assets/_Project/Art/materials_pbr/` 放 grass、dirt、farmland 的整套 Color（sRGB）、NormalGL、Roughness（线性）；出处在同目录 SOURCES.md。保持原始 PNG/JPG，不覆写原图。七层地表从原遮罩重新生成，院坪和 GPU 簇状密度不得叠乘。只替换已登记的 `03_Dioramas/Auto_SetDressing`，保留手工后代；探索已安装时重新烘焙、检查五条路径。SSAO、85m 四级阴影修改的是当前共享 URP Asset 和实际使用的 Renderer Data，不是全局替换渲染管线。
- `Birchfold/6. Upgrade Tree Foliage & Normals` 的乔木资产修改只涉及九个 Prefab 的网格与叶片槽。以 FBX 实际材质映射找针叶/落叶，不用槽号，不改树干、树枝或场景实例。派生网格/材质保存在 `Assets/_Project/Art/foliage/<树木类型>/SmoothedMeshes/` 并保留 GUID。白桦剪裁 0.45、云杉 0.60；程序化侵蚀只用于实际叶卡内部缺少透明孔隙的云杉。
- 外部乔木菜单 `Birchfold/7. Replace Trees From External Folder` 可独立执行。输入 `Assets/_Project/Art/foliage/` 的 `conifer_trees/`、`broadleaf_trees/` 下以 `Spruce_`、`Birch_` 或 `Blighted_` 开头的 FBX、OBJ 或 Prefab；建议每种放独立目录，含有命名的树皮与叶片槽、树皮法线、叶片 Alpha 和模型内的 LOD0/1/2。没有 Blighted_ 时对云杉使用病染材质。只替换 `04_Foliage/Trees_Rocks` 中已登记树的可见模型，原根变换、碰撞体、手工节点和湿石不变。新模型底部在其归一化局部坐标中为 −0.12 m，原实例缩放继续生效。内置模型来源与 CC0 授权在 `Assets/_Project/Art/foliage/README.md`。
- 菜单 6/7 将旧树冠法线混合改为 45%，叶片 Wrap 为 0.18；在主场景使用 55–260 m 线性雾，并为全部五种 GPU 地被应用独立平滑网格及 平滑度固定为 0.02 的材质。新旧菜单不可将主场景重置为指数雾。已安装的外部树由菜单 1 重建恢复。
- 可进入建筑与远山用 `Birchfold/8. Setup Seamless Interiors & Vista`，直接在已生成主场景运行。导出源为工程旁 `05_unity_export/enterable_vista`，无外部目录时校验项目内移交副本。保留原 `church_01`/`house_01` 锚点；仅在两栋地板下压低穿出的地形采样。专用代理半径 0.31 m；保存前验证两条进门路线和五条调查路线。安装后菜单 3/6/7 应保留 75–680 m 天雾同色；菜单 2 追加教堂剖视与后坡远山，共六张验收图。
- 全量同步用 `Birchfold/1. Sync Export & Build World`；已安装的补丁由它在重建后恢复。截图用 `Birchfold/2. Capture Verification Views`，在 Edit Mode 执行。四张 1280×720 图（含北朝上正交视图）及报告写入工程根 `VerificationRenders/`；缺材质/粉红材质、数量不符或坐标颠倒须报错。已打开 Unity 时**不得另启 batchmode**；不要同时打开同一工程或重写 Unity 的序列化文件。
- **多 Agent 写权限路由**：本工程按模块划分为五个独立 Agent，分工总表见上级 `../00_studio/ROSTER.md` 与 `../00_studio/contracts/`：`03-world`（场景/地形/Lookdev/Shaders/Art）、`04-combat`（`BattleCore`/`BattleUnity`/对应 Tests）、`05-interact`（`Interior`/`BattleBridge`/探索交互）、`06-ui`（`UI/` 与 `InvestigationHUD.cs`）、`07-vfx`（`BattleVFX/`）。各子目录已有局部 `AGENTS.md`，严禁越界修改非己方模块；跨模块需求一律发 `[CR]`。

