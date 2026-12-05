# M3 六个 T2 职业逐技审计

基线 `32b4b8b`。V0.4 已编译 378 / 523 技（72.3%），本次新增 156 技。三维距离统一为 1 格 = 1.5 m。

工作簿 SHA-256 为 `8d8680a6ac9d8a16a6ffa15ddb0be81fd31bd26a81dabae1b4ea4fb5fd08f524`。编译器按首行列名读取，按中文名匹配英文标识，源行号和原字段保存在每个技能的 `source`。

M1/M2 的 222 个技能及原有单位、物品、状态、公式和本地化条目已经与基线 JSON 逐值比对。

## 测试与实机验收

Unity EditMode 共通过 571、失败 0、跳过 0。原 399 项按用例全名匹配，本次取得 399 项通过记录。

三档逐技用例涉及主动 115 技、反应 9 技、纯被动 32 技，共 468 组技能与等级组合。逐技列记录施放或装备条件下激活的结果。下列专项断言另行校验条件、数值和副作用。

表现数据含 6 个模板、9 系配色。本期新增 18 个召唤模板。SelfAllyAura × 75、ProjectileBeamSky × 31、SummonSpawn × 15、DashStrike × 8、GroundZoneDecal × 6、MeleeSlash × 21。

正式 XML 为 `M3_V04_EditMode.xml`。原有 399/399 项通过，M3 新增 172 项通过。2026-12-05 13:22:40Z 至 2026-12-05 13:22:51Z。

Unity 6000.0.84f1 通过 VerifyMenu 连续执行两次 Build Standalone BattleGym Scene。重复执行前后逐字节一致，包含非活动对象在内的 Missing Script 数为 0。场景 SHA-256 为 `1c882617a470086b078e80a0671440e140e3198fb8d946db6599a0d9767fd9e2`。

六职业 Play Mode 用例结果为 Passed。截图 `VerificationRenders/BattleGym/04_BattleGym_V04_M3.png`，1600 × 900，237637 字节，9175 种 RGB 颜色，灰度熵 3.976 bit。截图 SHA-256 为 `b10c2bae7fcfccb93c56dffa528d9800327dbff243b36e66a674379dc017b2eb`。

## 原表缺省与演武规则

- 表中明确写出的 124 条 20 级、26 条 10 级条款采用各自阈值。另有 6 行未给出固定等级质变。
- 缺少消耗时，主动使用 1 主要动作，明示触发的使用 1 反应动作。法术缺省 4 × SL MP，武技缺省 0 MP。纯被动不消费资源。表内明确写出动作但未给 MP 时按 0 MP。
- 缺少距离时，自身 1 格、法术或援护 8 格、常规近战 2 格。明示冲锋或方向移动依移动条款。无指定目标数时单体 1，范围 4；群体位置换算为米制圆形足迹，路径突击使用胶囊。
- 依原文决定主手、副手、盾和法器调用。献祭、无需道具的状态与移动只执行其自身步骤。继承的 T1 同名技能沿用原校验通过的指令。
- 演武为每职业配备可用装备并附带通用技能。未规定基础数值的召唤模板采用独立演武面板。死骑和骨蛇的缺省持续时间为 3 轮。风与土分别沿用挥砍和钝击伤害通道。直接对自己施法的召唤放置在施法者坐标，模型重叠时仅错开外观。
- 低等级亡者之手按整组校验。SL 1 需要 3.3 等级容量，同级亡灵之主仅有 2。合法施放用例提升独立被动，另有用例检查同级失败时 MP、行动和召唤数量。演武场允许在拥有反应资源时试演反应技能，战斗钩子亦能真实触发。
- 星图加速和缓慢在原表恢复行动数之外按需求联动顺位、先攻和移动。它们精确驱散对应的相反状态。只有在门禁取得相应测试记录时，该列才标为通过。

## 专项断言

- `RandomChainRetainsFirstTargetAndPreviewIsRepeatable`　Passed × 1
- `DungeonCarriesOnlyPersistentHeroCounters`　Passed × 1
- `DeathLordRejectsOverBudgetBatchBeforeAnyCostOrSpawn`　Passed × 1
- `FourTotemsCreateColossusAndWrathConsumesAll`　Passed × 1
- `FreezingTotemWardInheritsDefenseAndDurationAtTwenty`　Passed × 1
- `FusionChoosesHighestLevelsAndEliteCapRejectsBeforeSacrifice`　Passed × 1
- `StellarHasteChangesOrderMovementAndDispelsOnlyGreaterSlow`　Passed × 1
- `KnightWardSharesOnceWithinRangeAndGuardianCounters`　Passed × 2
- `DualAndSingleDisciplinesExcludeEachOtherAndOffhandIsInvoked`　Passed × 1
- `RageRankSelectsBonusesAndChangesDefense`　Passed × 2
- `FuryCryUsesStrictHealthThresholdAndEnhancesExactlyTwoBonuses`　Passed × 1
- `MassSlowUsesSeparateSavesAndMovesFailedTargetsDownTheOrder`　Passed × 1
- `SixT2ClassesPresentAndReturnControl`　Passed × 1

## 萨满 · 30 技

演武装备为法杖、轻甲、手套、靴子、治疗药水、护盾符石、复苏卷轴、榴弹。

| 源行 · 技能 | skill_code | 等级条款原文 | 调用、基础射程、费用 | 缺省字段 | 3D 模板 / 元素 | 三档引擎用例 |
|---|---|---|---|---|---|---|
| 2 元素图腾 | `v04.shaman.elemental_totem` | 20级：赋予自身元素图腾的强度变为1.2SL。 | 无 · 1.5 m · 1 主 / 4SL MP | 物品、射程、消耗 | SelfAllyAura / arcane | Passed |
| 3 图腾之诅咒 | `v04.shaman.totem_curse` | 20级：抵抗失败赋予的图腾之诅咒强度值提升为1.5SL。 | 无 · 12 m · 1 主 / 4SL MP | 物品、射程、消耗 | ProjectileBeamSky / arcane | Passed |
| 4 图腾之烈火 | `v04.shaman.totem_flame` | 20级：最大射程+4。 | focus · 12 m · 1 主 / 4SL MP | 物品、射程、消耗 | ProjectileBeamSky / fire | Passed |
| 5 图腾之庇佑 | `v04.shaman.totem_ward` | 20级：图腾之庇佑持续5轮。 | 无 · 12 m · 1 主 / 4SL MP | 物品、射程、消耗 | SelfAllyAura / arcane | Passed |
| 6 图腾之替身 | `v04.shaman.totem_substitute` | 20级：使盟友受到伤害额外降低SL点。 | 无 · 12 m · 1 反应 / 0SL MP | 物品、射程 | SelfAllyAura / arcane | Passed |
| 7 图腾之牺牲 | `v04.shaman.totem_sacrifice` | 20级：目标盟友额外恢复相当于MP上限（0.25SL）%的MP。 | 无 · 12 m · 1 反应 / 4SL MP | 物品、射程、消耗 | SelfAllyAura / arcane | Passed |
| 8 图腾巨像 | `v04.shaman.totem_colossus` | 20级：图腾巨像现在额外获得1个次要动作以进行移动。 | 无 · 1.5 m · 1 主 / 4SL MP | 物品、射程、消耗 | SummonSpawn / arcane | Passed |
| 9 巨像之怒 | `v04.shaman.colossus_wrath` | 20级：召唤出的图腾巨像召唤物存活回合数提高1。 | 无 · 1.5 m · 1 主 / 4SL MP | 物品、射程、消耗 | SummonSpawn / arcane | Passed |
| 10 寒冰箭 | `v04.shaman.ice_arrow` | 10级：失败目标获得的冻结状态强度为2。 | focus · 15 m · 1 主 / 4SL MP | — | ProjectileBeamSky / cold | Passed |
| 11 寒冰长枪 | `v04.shaman.ice_lance` | 10级：失败目标获得的冻结状态强度为4。 | focus · 15 m · 1 主 / 4SL MP | — | ProjectileBeamSky / cold | Passed |
| 12 冰晶墙 | `v04.shaman.ice_wall` | 10级：冰晶墙的强度提升为1.5SL。冰晶墙召唤物持续存在5轮。 | focus · 12 m · 1 主 / 4SL MP | — | SummonSpawn / cold | Passed |
| 13 冰晶护甲 | `v04.shaman.ice_armor` | 10级：冰晶护甲状态现在还会使目标免疫冻结状态，且持续5轮。 | focus · 12 m · 1 主 / 4SL MP | — | SelfAllyAura / cold | Passed |
| 14 冰晶剑 | `v04.shaman.ice_sword` | 10级：冰晶剑状态还会使目标命中的近战攻击造成强度为1的冻结状态，且持续5轮。 | focus · 12 m · 1 主 / 4SL MP | — | SelfAllyAura / cold | Passed |
| 15 冻雨 | `v04.shaman.freezing_rain` | 10级：造成的寒冰伤害提高为原本伤害的40%，且失败获得强度为2的冻结状态。 | focus · 12 m · 1 主 / 4SL MP | — | ProjectileBeamSky / cold | Passed |
| 16 暴风雪 | `v04.shaman.blizzard` | 10级：暴风雪还会迫使目标进行魔法负面抵抗，失败则获得禁足状态，持续1轮。 | focus · 15 m · 1 主 / 4SL MP | — | ProjectileBeamSky / cold | Passed |
| 17 火球术 | `v04.shaman.fireball` | 10级：火球术射程增加2，最大可选目标数增加1。 | focus · 18 m · 1 主 / 4SL MP | — | ProjectileBeamSky / fire | Passed |
| 18 爆发火焰 | `v04.shaman.flame_burst` | 10级：造成的火焰伤害提高10%，对自身造成的燃烧状态强度变为6。 | focus · 6 m · 1 主 / 4SL MP | — | ProjectileBeamSky / fire | Passed |
| 19 烈焰斗篷 | `v04.shaman.flame_cloak` | 10级：当目标拥有燃烧状态时，烈焰斗篷的强度值会提高等同于自身燃烧状态值的数值。 | focus · 12 m · 1 主 / 4SL MP | — | SelfAllyAura / fire | Passed |
| 20 火焰剑 | `v04.shaman.flame_sword` | 10级：火焰剑在存在的每一轮都会对目标自身造成强度为2的燃烧状态。 | focus · 12 m · 1 主 / 4SL MP | — | SelfAllyAura / fire | Passed |
| 21 地幔岩浆 | `v04.shaman.mantle_magma` | 10级：地幔岩浆的范围扩大2，最大目标数+1。 | focus · 15 m · 1 主 / 4SL MP | — | ProjectileBeamSky / fire | Passed |
| 22 雷击术 | `v04.shaman.lightning_strike` | 10级：对带有构装、机械特征的敌人额外造成2SL点雷电伤害。 | focus · 12 m · 1 主 / 4SL MP | 物品、射程、消耗 | ProjectileBeamSky / lightning | Passed |
| 23 闪电链 | `v04.shaman.chain_lightning` | 10级：闪电链跳跃第三次，对第二个目标最近4位内随机1个敌人进行同样的魔法攻击，造成原本20%的雷电伤害。 | focus · 12 m · 1 主 / 4SL MP | 物品、射程、消耗 | ProjectileBeamSky / lightning | Passed |
| 24 雷电束 | `v04.shaman.lightning_beam` | 10级：造成的伤害提高10%。 | focus · 12 m · 1 主 / 4SL MP | 物品、射程、消耗 | ProjectileBeamSky / lightning | Passed |
| 25 雷鸣震击 | `v04.shaman.thunder_shock` | 10级：最大可选目标数+1。 | focus · 12 m · 1 主 / 4SL MP | 物品、射程、消耗 | ProjectileBeamSky / lightning | Passed |
| 26 风刃切割 | `v04.shaman.wind_blades` | 10级：最大可选目标数+1。 | focus · 12 m · 1 主 / 4SL MP | 物品、射程、消耗 | ProjectileBeamSky / slash | Passed |
| 27 狂风吹拂 | `v04.shaman.gust` | 10级：最大射程+2。 | focus · 12 m · 1 主 / 4SL MP | 物品、射程、消耗 | ProjectileBeamSky / slash | Passed |
| 28 扰乱之风 | `v04.shaman.erratic_wind` | 10级：最大可选目标数+2。 | focus · 12 m · 1 主 / 4SL MP | 物品、射程、消耗 | ProjectileBeamSky / slash | Passed |
| 29 大地震颤 | `v04.shaman.earth_tremor` | 10级：最大射程+2。 | focus · 12 m · 1 主 / 4SL MP | 物品、射程、消耗 | ProjectileBeamSky / blunt | Passed |
| 30 陨石落 | `v04.shaman.meteor` | 10级：额外造成10%伤害。 | focus · 12 m · 1 主 / 4SL MP | 物品、射程、消耗 | ProjectileBeamSky / blunt | Passed |
| 31 岩石墙 | `v04.shaman.stone_wall` | 10级：岩石墙召唤物的最大HP上限提高10%。 | focus · 12 m · 1 主 / 4SL MP | 物品、射程、消耗 | SummonSpawn / blunt | Passed |

## 占星师 · 27 技

演武装备为法杖、轻甲、手套、靴子、治疗药水、护盾符石、复苏卷轴、榴弹。

| 源行 · 技能 | skill_code | 等级条款原文 | 调用、基础射程、费用 | 缺省字段 | 3D 模板 / 元素 | 三档引擎用例 |
|---|---|---|---|---|---|---|
| 2 星辉飞弹 | `v04.astrologer.star_missiles` | 20级：最大可选目标数+2。 | focus · 18 m · 1 主 / 4SL MP | — | ProjectileBeamSky / arcane | Passed |
| 3 星空加速术 | `v04.astrologer.stellar_haste` | 20级：赋予的高等迅捷状态强度值+1。 | focus · 12 m · 1 主 / 8SL MP | — | SelfAllyAura / arcane | Passed |
| 4 高等群体加速术 | `v04.astrologer.greater_mass_haste` | 20级：赋予的高等迅捷状态强度值+1。 | focus · 12 m · 1 主 / 8SL MP | — | SelfAllyAura / arcane | Passed |
| 5 星辉枪 | `v04.astrologer.stellar_lance` | 20级：额外造成2SL点奥法伤害。 | focus · 18 m · 1 主 / 6SL MP | — | ProjectileBeamSky / arcane | Passed |
| 6 缓慢术 | `v04.astrologer.slow` | 20级：失败获得的缓慢状态强度值提升为（1+0.1SL）。 | focus · 15 m · 1 主 / 4SL MP | — | ProjectileBeamSky / arcane | Passed |
| 7 高等缓慢术 | `v04.astrologer.greater_slow` | 20级：失败获得的高等缓慢状态强度值提升为（1+0.1SL）。 | focus · 15 m · 1 主 / 8SL MP | — | ProjectileBeamSky / arcane | Passed |
| 8 群体缓慢术 | `v04.astrologer.mass_slow` | 20级：最大目标数+2，赋予的缓慢状态强度值+1。 | focus · 18 m · 1 主 / 8SL MP | — | ProjectileBeamSky / arcane | Passed |
| 9 星辉落雨 | `v04.astrologer.star_rain` | 20级：抵抗失败额外受到2SL点魔法伤害。 | focus · 18 m · 1 主 / 6SL MP | — | ProjectileBeamSky / arcane | Passed |
| 10 星空护盾 | `v04.astrologer.star_shield` | 20级：星空护盾持续5轮。 | focus · 12 m · 1 主 / 6SL MP | — | SelfAllyAura / arcane | Passed |
| 11 群体星空护盾 | `v04.astrologer.mass_star_shield` | 20级：星空护盾持续4轮。 | focus · 12 m · 1 主 / 8SL MP | — | SelfAllyAura / arcane | Passed |
| 12 群体转运术 | `v04.astrologer.mass_fortune` | 20级：最大可选目标数+2。 | focus · 12 m · 1 主 / 8SL MP | — | SelfAllyAura / arcane | Passed |
| 13 离奇换位 | `v04.astrologer.strange_swap` | 20级：自身在此抵抗中魔法精准+SL。 | focus · 15 m · 1 主 / 6SL MP | — | DashStrike / arcane | Passed |
| 14 闪烁传送术 | `v04.astrologer.blink_step` | 20级：赋予的闪烁传送状态强度值+1。 | focus · 12 m · 1 主 / 6SL MP | — | SelfAllyAura / arcane | Passed |
| 15 乱流传送术 | `v04.astrologer.turbulent_blink` | 20级：最大射程+2。 | focus · 15 m · 1 主 / 6SL MP | — | DashStrike / arcane | Passed |
| 16 空间锚 | `v04.astrologer.spatial_anchor` | 20级：最大可选位置数+2。 | focus · 12 m · 1 主 / 6SL MP | — | GroundZoneDecal / arcane | Passed |
| 17 群体心智明晰 | `v04.astrologer.clarity` | 20级：最大可选目标数+1。 | focus · 18 m · 1 主 / 8SL MP | — | SelfAllyAura / arcane | Passed |
| 18 群体非凡感知 | `v04.astrologer.perception` | 20级：最大可选目标数+1。 | focus · 18 m · 1 主 / 8SL MP | — | SelfAllyAura / arcane | Passed |
| 19 心灵觉醒 | `v04.astrologer.mind_awake` | 20级：心灵觉醒状态持续3轮。 | focus · 18 m · 1 主 / 8SL MP | — | SelfAllyAura / arcane | Passed |
| 20 奥法武器 | `v04.astrologer.arcane_weapon` | 20级：奥法武器持续5轮。 | focus · 18 m · 1 次 / 6SL MP | — | SelfAllyAura / arcane | Passed |
| 21 奥法护甲 | `v04.astrologer.arcane_armor` | 20级：提供的奥法护甲强度值变为1.5SL。 | focus · 18 m · 1 次 / 6SL MP | — | SelfAllyAura / arcane | Passed |
| 22 群体奥法武器 | `v04.astrologer.mass_arcane_weapon` | 20级：最大可选目标数+2。 | focus · 18 m · 1 主 / 8SL MP | — | SelfAllyAura / arcane | Passed |
| 23 群体奥法护甲 | `v04.astrologer.mass_arcane_armor` | 20级：提供的奥法护甲强度值变为0.75SL。 | focus · 18 m · 1 主 / 8SL MP | — | SelfAllyAura / arcane | Passed |
| 24 星空刻痕 | `v04.astrologer.star_inscription` | 20级：星空刻痕环境持续5轮。 | focus · 1.5 m · 1 主 / 6SL MP | — | GroundZoneDecal / arcane | Passed |
| 25 占卜术 | `v04.astrologer.divination` | 20级：在此次心理负面抵抗中，自身心理负面精准+2SL。 | focus · 18 m · 1 主 / 6SL MP | — | ProjectileBeamSky / arcane | Passed |
| 26 群体占卜术 | `v04.astrologer.mass_divination` | 20级：最大可选目标数+2。 | focus · 18 m · 1 主 / 8SL MP | — | ProjectileBeamSky / arcane | Passed |
| 27 法杖研究家 | `v04.astrologer.staff_scholar` | 20级：将此技能SL的10%加到任何SL大于1且带有星空/星辉/奥法特征的技能上去。 | 无 · 12 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / arcane | Passed |
| 28 法典研究家 | `v04.astrologer.codex_scholar` | 20级：将此技能SL的10%加到任何SL大于1且带有星空/星辉/奥法特征的技能上去。 | 无 · 12 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / arcane | Passed |

## 剑圣 · 27 技

演武装备为长剑、剑圣副剑、轻甲、手套、靴子、治疗药水、护盾符石、复苏卷轴、榴弹。

| 源行 · 技能 | skill_code | 等级条款原文 | 调用、基础射程、费用 | 缺省字段 | 3D 模板 / 元素 | 三档引擎用例 |
|---|---|---|---|---|---|---|
| 2 专一擅长 | `v04.blademaster.weapon_focus` | 20级：专一类型武器的专精、行家技能SL额外+5。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 3 武道心流 | `v04.blademaster.martial_flow` | 原表无固定等级条款 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 4 双持训习 | `v04.blademaster.dual_discipline` | 20级：双持训习使你恢复动作时额外获得1个次要动作。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 5 单持专注 | `v04.blademaster.single_focus` | 20级：单持专注使你对挥砍、穿刺、钝击防御力提高2SL点。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 6 副手强袭 | `v04.blademaster.offhand_assault` | 20级：副手强袭射程+1。 | side_weapon · 3 m · 1 主 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 7 双武器乱舞 | `v04.blademaster.dual_flurry` | 10级：第二次近战攻击现在会造成原本伤害的90%。 | weapon、side_weapon · 3 m · 1 主 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 8 高等剑刃风暴 | `v04.blademaster.blade_tempest` | 20级：第二、三、四次近战攻击造成的伤害各自+5%。 | weapon、side_weapon、weapon、side_weapon · 3 m · 1 主 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 9 双武器撕裂 | `v04.blademaster.twin_rend` | 20级：第一次和第二次攻击造成的伤害各自+5%。 | weapon、side_weapon · 3 m · 1 主 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 10 专注一击 | `v04.blademaster.focused_strike` | 20级：如果你具有至少10点武道心流强度值，此次攻击的精准变为原本的175%，伤害则是120%。 | weapon · 3 m · 1 主 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 11 剑圣格挡 | `v04.blademaster.blade_parry` | 20级：如果你具有至少10点武道心流强度，伤害的减少值再额外提高10点。 | weapon · 1.5 m · 1 反应 / 0SL MP | 物品、射程、消耗 | SelfAllyAura / slash | Passed |
| 12 抓住破绽 | `v04.blademaster.seize_opening` | 20级：触发距离和最大射程提高为4位。 | weapon · 3 m · 1 反应 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 13 流水步法 | `v04.blademaster.flow_step` | 20级：即使触发阻挡检定，你也会在检定之中具有优势。 | 无 · 6 m · 1 主 / 0SL MP | 物品、射程、消耗 | DashStrike / slash | Passed |
| 14 心流猛击 | `v04.blademaster.flow_strike` | 20级：此次攻击造成原本125%的伤害。 | weapon · 3 m · 1 主 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 15 流光突袭 | `v04.blademaster.flow_rush` | 20级：额外攻击一次需要的额外武道心流强度从2降低为1，即强度每比10高1就可以额外攻击一次。 | weapon · 6 m · 1 主 / 0SL MP | 物品、射程、消耗 | DashStrike / slash | Passed |
| 16 同态复仇 | `v04.blademaster.equal_revenge` | 20级：最大射程+2。 | weapon · 3 m · 1 反应 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 17 最终处决 | `v04.blademaster.execution` | 20级：此次攻击的暴击倍率提高25%。 | weapon · 3 m · 1 主 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 18 激进姿态 | `v04.blademaster.aggressive_stance` | 20级：激进姿态提供的近战精准变为2SL点。 | 无 · 1.5 m · 1 主 / 0SL MP | 物品、射程、消耗 | SelfAllyAura / slash | Passed |
| 19 闪躲姿态 | `v04.blademaster.evasive_stance` | 20级：闪躲姿态提供的近战闪避变为2SL点。 | 无 · 1.5 m · 1 主 / 0SL MP | 物品、射程、消耗 | SelfAllyAura / slash | Passed |
| 20 沉心静气 | `v04.blademaster.center_mind` | 原表无固定等级条款 | 无 · 1.5 m · 1 主 / 0SL MP | 物品、射程、消耗 | SelfAllyAura / slash | Passed |
| 21 剑术行家 | `v04.blademaster.sword_expert` | 20级：将此技能SL的5%加到所有带有攻击、剑类特征的技能SL上去。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 22 重型近战行家 | `v04.blademaster.heavy_weapon_expert` | 20级：将此技能SL的5%加到所有带有攻击、重型近战特征的技能SL上去。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 23 轻甲行家 | `v04.blademaster.light_armor_expert` | 20级：将此技能SL的10%加到所有带有轻甲、闪避特征的技能SL上去。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 24 刀类行家 | `v04.blademaster.saber_expert` | 20级：将此技能SL的5%加到所有带有攻击、刀类特征的技能SL上去。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 25 斧类行家 | `v04.blademaster.axe_expert` | 20级：将此技能SL的5%加到所有带有攻击、斧类特征的技能SL上去。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 26 锤类行家 | `v04.blademaster.hammer_expert` | 20级：将此技能SL的5%加到所有带有攻击、锤类特征的技能SL上去。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / blunt | Passed |
| 27 匕首行家 | `v04.blademaster.dagger_expert` | 20级：将此技能SL的5%加到所有带有攻击、匕首类特征的技能SL上去。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / pierce | Passed |
| 28 长武器行家 | `v04.blademaster.polearm_expert` | 20级：将此技能SL的5%加到所有带有攻击、长武器类特征的技能SL上去。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / pierce | Passed |

## 守护骑士 · 25 技

演武装备为长剑、重盾、重甲、手套、靴子、治疗药水、护盾符石、复苏卷轴、榴弹。

| 源行 · 技能 | skill_code | 等级条款原文 | 调用、基础射程、费用 | 缺省字段 | 3D 模板 / 元素 | 三档引擎用例 |
|---|---|---|---|---|---|---|
| 2 骑士守护 | `v04.guardian.knight_guard` | 20级：赋予他人骑士守护时，还会自动赋予你强度为0.5SL的守护誓言状态。 | 无 · 12 m · 1 主 / 2SL MP | 物品 | SelfAllyAura / holy | Passed |
| 3 守护者坚韧 | `v04.guardian.guardian_resolve` | 原表无固定等级条款 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / holy | Passed |
| 4 守护者冲锋 | `v04.guardian.guardian_charge` | 20级：命中后延长守护者状态2轮，未命中时延长1轮。 | weapon · 12 m · 1 主 / 2SL MP | — | DashStrike / slash | Passed |
| 5 防御反击 | `v04.guardian.defensive_riposte` | 20级：无法攻击到目标时，可以向攻击目标方向移动最多4位。 | weapon · 6 m · 1 反应 / 0SL MP | — | MeleeSlash / slash | Passed |
| 6 坚定不移 | `v04.guardian.steadfast` | 20级：获得的坚定不移状态强度值提升为1.2SL。 | 无 · 1.5 m · 1 主 / 2SL MP | 物品 | SelfAllyAura / holy | Passed |
| 7 守护者打击 | `v04.guardian.guardian_strike` | 20级：守护者弱化状态额外使目标攻击带有骑士守护的盟友时，伤害降低5%。 | weapon · 12 m · 1 主 / 2SL MP | — | MeleeSlash / slash | Passed |
| 8 守护誓言 | `v04.guardian.guardian_oath` | 20级：守护誓言状态持续5轮。 | 无 · 1.5 m · 1 主 / 2SL MP | 物品 | SelfAllyAura / holy | Passed |
| 9 盾牌行家 | `v04.guardian.shield_expert` | 20级：将此技能SL的10%加到任何带有盾牌特征的技能SL上去。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / blunt | Passed |
| 10 重型盾牌行家 | `v04.guardian.heavy_shield_expert` | 20级：将此技能SL的10%加到任何带有盾牌特征的技能SL上去。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / blunt | Passed |
| 11 掩护行动 | `v04.guardian.cover_action` | 20级：提供的掩护行动强度值提升为2SL。 | 无 · 12 m · 1 主 / 2SL MP | 物品 | SelfAllyAura / holy | Passed |
| 12 盾牌突击 | `v04.guardian.shield_charge` | 20级：造成原本120%而非110%的伤害。 | shield · 9 m · 1 主 / 2SL MP | — | DashStrike / blunt | Passed |
| 13 盾牌撼地 | `v04.guardian.shield_quake` | 20级：抵抗失败击退2位。 | shield · 6 m · 1 主 / 2SL MP | — | MeleeSlash / blunt | Passed |
| 14 骑士武艺训练 | `v04.guardian.knight_training` | 原表无固定等级条款 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / holy | Passed |
| 15 决斗指定 | `v04.guardian.designate_duel` | 原表无固定等级条款 | 无 · 18 m · 1 次 / 0SL MP | 物品 | MeleeSlash / holy | Passed |
| 16 决斗突袭 | `v04.guardian.duel_charge` | 20级：造成原本115%而非110%的伤害。 | weapon · 12 m · 1 主 / 2SL MP | — | DashStrike / slash | Passed |
| 17 决斗打击 | `v04.guardian.duel_strike` | 20级：造成原本125%而非120%的伤害。 | weapon · 9 m · 1 主 / 2SL MP | — | MeleeSlash / slash | Passed |
| 18 决斗反击 | `v04.guardian.duel_counter` | 20级：造成原本80%而非75%的伤害。 | weapon · 9 m · 1 反应 / 0SL MP | — | MeleeSlash / slash | Passed |
| 19 决斗者姿态 | `v04.guardian.duelist_stance` | 20级：提供的决斗者姿态强度提升为1.5SL。 | 无 · 1.5 m · 1 主 / 2SL MP | 物品 | SelfAllyAura / holy | Passed |
| 20 防御者姿态 | `v04.guardian.defender_stance` | 20级：被标记时，防御者姿态提供10%而非5%的特殊保护。 | 无 · 1.5 m · 1 主 / 0SL MP | 物品、射程、消耗 | SelfAllyAura / holy | Passed |
| 21 骑士风范 | `v04.guardian.knightly_bearing` | 20级：大于5的每1点魅力值同时使身体和环境负面抵抗提高2点。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / holy | Passed |
| 22 振奋呐喊 | `v04.guardian.rally_cry` | 20级：提供的振奋呐喊强度值提高为1.5SL。 | 无 · 12 m · 1 主 / 0SL MP | 物品、射程、消耗 | SelfAllyAura / holy | Passed |
| 23 坚守阵地 | `v04.guardian.hold_ground` | 20级：提供的坚守阵地强度值提高为1.5SL。 | 无 · 12 m · 1 主 / 0SL MP | 物品、射程、消耗 | SelfAllyAura / holy | Passed |
| 24 重甲行家 | `v04.guardian.heavy_armor_expert` | 20级：将此技能SL的10%加到所有带有重甲、防御特征的技能SL上去。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 25 剑术行家 | `v04.guardian.sword_expert` | 20级：将此技能SL的5%加到所有带有攻击、剑类特征的技能SL上去。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 26 重型近战行家 | `v04.guardian.heavy_weapon_expert` | 20级：将此技能SL的5%加到所有带有攻击、重型近战特征的技能SL上去。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |

## 黑魔法师 · 24 技

演武装备为法典、轻甲、手套、靴子、治疗药水、护盾符石、复苏卷轴、榴弹。

| 源行 · 技能 | skill_code | 等级条款原文 | 调用、基础射程、费用 | 缺省字段 | 3D 模板 / 元素 | 三档引擎用例 |
|---|---|---|---|---|---|---|
| 2 亡灵之主 | `v04.necromancer.undead_lord` | 原表无固定等级条款 | 无 · 12 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / shadow | Passed |
| 3 唤起死尸 | `v04.necromancer.raise_corpse` | 20级：额外召唤一个等级为0.25SL的死尸。 | focus · 1.5 m · 1 主 / 4SL MP | — | SummonSpawn / shadow | Passed |
| 4 唤起骷髅 | `v04.necromancer.raise_skeleton` | 20级：额外召唤一个等级为0.25SL的骷髅。 | focus · 1.5 m · 1 主 / 4SL MP | — | SummonSpawn / shadow | Passed |
| 5 唤起亡者之手 | `v04.necromancer.raise_dead_hand` | 20级：额外召唤2个等级为（1+0.1SL）的亡者之手。 | focus · 1.5 m · 1 主 / 4SL MP | — | SummonSpawn / shadow | Passed |
| 6 唤起新鲜死尸 | `v04.necromancer.raise_fresh_corpse` | 20级：新鲜死尸可以在召唤的当回合即进行动作。 | focus · 1.5 m · 1 主 / 4SL MP | — | SummonSpawn / shadow | Passed |
| 7 唤起肿胀死尸 | `v04.necromancer.raise_bloated_corpse` | 20级：肿胀死尸的最大HP提高10%。 | focus · 1.5 m · 1 主 / 4SL MP | — | SummonSpawn / shadow | Passed |
| 8 唤起骷髅剑士 | `v04.necromancer.raise_bone_swordsman` | 20级：骷髅剑士的近战精准+SL，造成的挥砍伤害提高5%。 | focus · 1.5 m · 1 主 / 6SL MP | — | SummonSpawn / shadow | Passed |
| 9 唤起骷髅弓箭手 | `v04.necromancer.raise_bone_archer` | 20级：骷髅弓箭手的远程精准+SL，造成的穿刺伤害提高5%。 | focus · 1.5 m · 1 主 / 6SL MP | — | SummonSpawn / shadow | Passed |
| 10 呼唤死亡骑士 | `v04.necromancer.death_knight` | 20级：死亡骑士的存在时间延长3轮。 | focus · 1.5 m · 1 主 / 8SL MP | — | SummonSpawn / shadow | Passed |
| 11 呼唤骸骨巨蛇 | `v04.necromancer.bone_serpent` | 20级：骸骨巨蛇的存在时间延长3轮。 | focus · 1.5 m · 1 主 / 8SL MP | — | SummonSpawn / shadow | Passed |
| 12 显现君陵禁卫 | `v04.necromancer.tomb_guard` | 20级：君陵禁卫获得额外10%特殊保护。 | focus · 1.5 m · 1 主 / 10SL MP | — | SummonSpawn / shadow | Passed |
| 13 显现骸骨飞龙 | `v04.necromancer.bone_dragon` | 20级：骸骨飞龙将处于永久飞行状态。 | focus · 1.5 m · 1 主 / 10SL MP | — | SummonSpawn / shadow | Passed |
| 14 黑暗缠绕 | `v04.necromancer.dark_bind` | 10级：如果目标带有神圣特征，额外造成SL点暗影伤害。 | focus · 15 m · 1 主 / 4SL MP | — | ProjectileBeamSky / shadow | Passed |
| 15 黑暗术 | `v04.necromancer.darkness` | 10级：黑暗环境范围扩大2。 | focus · 18 m · 1 主 / 2SL MP | — | GroundZoneDecal / shadow | Passed |
| 16 冰冷黑暗 | `v04.necromancer.cold_darkness` | 10级：提供的冰冷黑暗环境强度值提高为1.5SL。 | focus · 18 m · 1 主 / 4SL MP | — | GroundZoneDecal / shadow | Passed |
| 17 亵渎缝合 | `v04.necromancer.profane_stitch` | 20级：你所选的亡灵召唤物额外恢复2SL点HP。 | 无 · 18 m · 1 主 / 4SL MP | 物品 | SelfAllyAura / shadow | Passed |
| 18 吸血魔爪 | `v04.necromancer.vampiric_claw` | 20级：造成原本60%而非50%伤害。 | focus · 9 m · 1 主 / 4SL MP | — | ProjectileBeamSky / shadow | Passed |
| 19 掠夺活力 | `v04.necromancer.steal_vigor` | 20级：抵抗失败的目标额外获得强度为1的缓慢状态。 | focus · 12 m · 1 主 / 4SL MP | — | ProjectileBeamSky / shadow | Passed |
| 20 死亡殉爆 | `v04.necromancer.death_burst` | 20级：召唤物自爆影响范围扩大1位。 | focus · 12 m · 1 主 / 4SL MP | — | GroundZoneDecal / shadow | Passed |
| 21 荒芜之地 | `v04.necromancer.wasteland` | 20级：位于荒芜之地上的带有亡灵特征的单位还会获得5点HP自然恢复。 | focus · 12 m · 1 主 / 4SL MP | — | GroundZoneDecal / shadow | Passed |
| 22 死者凝视 | `v04.necromancer.dead_gaze` | 20级：抵抗失败获得的高等缓慢状态强度提升为2。 | focus · 18 m · 1 主 / 4SL MP | — | ProjectileBeamSky / shadow | Passed |
| 23 死气缠身 | `v04.necromancer.death_shroud` | 20级：死气缠身持续5轮。 | focus · 18 m · 1 主 / 4SL MP | — | SelfAllyAura / shadow | Passed |
| 24 黑暗锐片 | `v04.necromancer.dark_shard` | 20级：造成70%而非60%的暗影伤害。 | focus · 18 m · 1 次 / 4SL MP | — | ProjectileBeamSky / shadow | Passed |
| 25 死亡换位 | `v04.necromancer.death_exchange` | 20级：亡灵受到的额外伤害降低为10%。 | 无 · 3 m · 1 反应 / 2SL MP | 物品 | SelfAllyAura / shadow | Passed |

## 狂战士 · 23 技

演武装备为重型长剑、轻甲、手套、靴子、治疗药水、护盾符石、复苏卷轴、榴弹。

| 源行 · 技能 | skill_code | 等级条款原文 | 调用、基础射程、费用 | 缺省字段 | 3D 模板 / 元素 | 三档引擎用例 |
|---|---|---|---|---|---|---|
| 2 狂暴 | `v04.berserker.rage` | 20级：进入狂暴时可以激活两项狂暴加成。 | 无 · 1.5 m · 1 主 / 0SL MP | 物品、射程、消耗 | SelfAllyAura / slash | Passed |
| 3 暴怒连击 | `v04.berserker.raging_flurry` | 20级：额外对目标再进行一次造成50%伤害的攻击。 | weapon · 3 m · 1 主 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 4 野性冲撞 | `v04.berserker.wild_charge` | 20级：最大可选目标数+2。 | 无 · 6 m · 1 主 / 0SL MP | 物品、射程、消耗 | DashStrike / slash | Passed |
| 5 鲁莽打击 | `v04.berserker.reckless_blow` | 20级：伤害变为原本的135%而非125%。 | weapon · 3 m · 1 主 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 6 横扫千军 | `v04.berserker.sweep` | 20级：造成原本伤害的60%而非50%。 | weapon · 3 m · 1 主 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 7 野兽猛踢 | `v04.berserker.beast_kick` | 20级：抵抗失败的目标现在被随机击退4~8位。 | 无 · 3 m · 1 主 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 8 蛮力抓取 | `v04.berserker.brute_grasp` | 20级：如果目标此次强制移动进入了你所在的位置，你使用武器对其进行一次近战攻击，造成原本50%的伤害。 | weapon · 3 m · 1 主 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 9 迷信狂暴 | `v04.berserker.rage_superstitious` | 20级：迷信狂暴还会使得自身被治疗时，恢复的HP量提高10%。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 10 亵渎狂暴 | `v04.berserker.rage_profane` | 20级：亵渎狂暴还会使自身的奥法防御力提高2倍强度值点。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 11 强袭狂暴 | `v04.berserker.rage_assault` | 20级：强袭狂暴还会使自身在进行阻挡检定时具有优势。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 12 豪躯狂暴 | `v04.berserker.rage_hulking` | 20级：豪躯狂暴还会使自身在对抗击退的负面抵抗之中具有优势。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 13 暗影狂暴 | `v04.berserker.rage_shadow` | 20级：暗影狂暴还会使自身可以选择潜行状态的敌人作为目标。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 14 浴血狂暴 | `v04.berserker.rage_bloody` | 20级：浴血狂暴还会使自身在攻击带有流血状态的目标时，暴击率+5%。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 15 肾上腺素激增 | `v04.berserker.rage_adrenaline` | 20级：肾上腺素激增使得每轮恢复动作时额外获得1个主要而非次要动作。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 16 复仇还击 | `v04.berserker.vengeful_riposte` | 20级：命中的复仇还击还会标记目标。 | weapon · 6 m · 1 反应 / 0SL MP | 物品、射程、消耗 | MeleeSlash / slash | Passed |
| 17 粗粝表皮 | `v04.berserker.rough_hide` | 20级：如果自身也没有装备任何带有盾牌特征的物品，挥砍、穿刺、钝击防御力额外提高SL点。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |
| 18 狂怒战吼 | `v04.berserker.fury_cry` | 20级：如果自身HP低于上限的50%，SL提高额外增加10点。 | 无 · 1.5 m · 1 主 / 0SL MP | 物品、射程、消耗 | SelfAllyAura / slash | Passed |
| 19 撼地蓄能 | `v04.berserker.seismic_charge` | 20级：获得的撼地蓄能强度提升为1.5SL。 | 无 · 1.5 m · 1 主 / 0SL MP | 物品、射程、消耗 | SelfAllyAura / slash | Passed |
| 20 撕裂蓄能 | `v04.berserker.rending_charge` | 20级：获得的撕裂蓄能强度提升为1.5SL。 | 无 · 1.5 m · 1 主 / 0SL MP | 物品、射程、消耗 | SelfAllyAura / slash | Passed |
| 21 断法蓄能 | `v04.berserker.spellbreak_charge` | 20级：获得的断法蓄能强度提升为1.5SL。 | 无 · 1.5 m · 1 主 / 0SL MP | 物品、射程、消耗 | SelfAllyAura / slash | Passed |
| 22 亵渎蓄能 | `v04.berserker.profane_charge` | 20级：获得的亵渎蓄能强度提升为1.5SL。 | 无 · 1.5 m · 1 主 / 0SL MP | 物品、射程、消耗 | SelfAllyAura / slash | Passed |
| 23 斩足蓄能 | `v04.berserker.hamstring_charge` | 20级：获得的斩足蓄能强度提升为1.5SL。 | 无 · 1.5 m · 1 主 / 0SL MP | 物品、射程、消耗 | SelfAllyAura / slash | Passed |
| 24 重型近战行家 | `v04.berserker.heavy_weapon_expert` | 20级：将此技能SL的5%加到所有带有攻击、重型近战特征的技能SL上去。 | 无 · 3 m · 纯被动 | 被动无需主动字段 | SelfAllyAura / slash | Passed |

## 文件变更

- `Assets/_Project/CombatData.meta`
- `Assets/_Project/CombatData/Scenes/BattleGym.unity`
- `Assets/_Project/CombatData/V04Roster/Resources/V04Roster/Roster.json`
- `Assets/_Project/CombatData/reports/M3_V04_BattleCore_Mono.xml`
- `Assets/_Project/CombatData/reports/M3_V04_BattleCore_Mono.xml.meta`
- `Assets/_Project/CombatData/reports/M3_V04_EditMode.xml`
- `Assets/_Project/CombatData/reports/M3_V04_EditMode.xml.meta`
- `Assets/_Project/CombatData/reports/M3_v04_skills_audit.md`
- `Assets/_Project/CombatData/reports/M3_v04_skills_audit.md.meta`
- `Assets/_Project/Scripts/Editor/CombatData.meta`
- `Assets/_Project/Scripts/Editor/CombatData/audit_v04_m3.py`
- `Assets/_Project/Scripts/Editor/CombatData/audit_v04_m3.py.meta`
- `Assets/_Project/Scripts/Editor/CombatData/compile_v04.py`
- `Assets/_Project/Scripts/Editor/CombatData/compile_v04_m3.py`
- `Assets/_Project/Scripts/Editor/CombatData/compile_v04_m3.py.meta`
- `Assets/_Project/Scripts/Editor/CombatData/v04_dsl.py`
- `Assets/_Project/Scripts/Editor/CombatData/v04_m3_casters.py`
- `Assets/_Project/Scripts/Editor/CombatData/v04_m3_casters.py.meta`
- `Assets/_Project/Scripts/Editor/CombatData/v04_m3_martial.py`
- `Assets/_Project/Scripts/Editor/CombatData/v04_m3_martial.py.meta`
- `Assets/_Project/Scripts/Runtime/BattleCore/Content/PackValidator.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Content/RosterExpansion.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Content/RosterValidator.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Engine/BattleEngine.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Model/BattleState.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/BattleOps.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/ExtraOps.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/RosterOps.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/SummonRules.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/SummonRules.cs.meta`
- `Assets/_Project/Scripts/Runtime/BattleCore/Spatial/EnvironmentZones.cs`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleDirector.cs`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleEventSequencer.cs`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleGym.cs`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleHudState.cs`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleUnitView.cs`
- `Assets/_Project/Scripts/Runtime/BattleUnity/PresentationRecipe.cs`
- `Assets/_Project/Tests/EditMode/BattleCore/M2RosterTests.cs`
- `Assets/_Project/Tests/EditMode/BattleCore/M3RosterTests.cs`
- `Assets/_Project/Tests/EditMode/BattleCore/M3RosterTests.cs.meta`
- `Assets/_Project/Tests/EditMode/BattleCore/RosterMechanismTests.cs`
- `Assets/_Project/Tests/EditMode/BattleUnity/V04GymPlayTests.cs`
- `VerificationRenders/BattleGym/04_BattleGym_V04_M3.png`

## 写入范围核对

以下两个 Unity 目录元文件在本轮实机复核前已经存在。契约验证器按所属目录检查其写权限。
- Assets/_Project/CombatData.meta
- Assets/_Project/Scripts/Editor/CombatData.meta

已实跑 `validate_contracts.py --check-agent 04-combat --repo unity`。契约校验及 04-combat 写权限校验均通过。

受保护路径与基线差异为 0 个文件。工作簿及外部契约按只读输入使用。
