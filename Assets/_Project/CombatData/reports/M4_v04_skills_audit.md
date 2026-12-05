# M4 逐技能验收

V0.4 的 20 个完整职业与通用表共 523/523 技。M1 为 126 技，M2 为 96 技，M3 为 156 技，M4 为 145 技。本期含纯被动 26、主动 111、反应 8。原《罪孽》四职业另计。

只读工作簿 SHA-256 为 `8d8680a6ac9d8a16a6ffa15ddb0be81fd31bd26a81dabae1b4ea4fb5fd08f524`。已按首行列名回读六张表，逐行核对行号、原字段、被动和主动文本。狙击手、禁制学家、火炮工匠均未新增技能。

Git 基线 `001152d` 的 378 条技能和全部既有状态、物品、单位、公式、本地化条目均逐值相等。原演武预置单位列表相等，原标签集完整保留。第一章发布包 SHA-256 为 `99691804c3bcd3f15752cb8767c2fed8756f220c07e66c2fc968319cc07455f8`。

## Unity 验收

- EditMode XML 记录 733 项通过，失败 0、跳过 0。按完整测试名匹配 M3 XML 的 571/571 项。本次新增 162 项。正式文件为 `M4_V04_EditMode.xml`。
- 145 个逐技用例各跑 SL 1、10、20，共 435 个组合。纯被动用真实装备激活，主动与反应用公共预览和提交入口执行。形态、观察、乐理等级与蓄能等前置条件在合法施放用例中独立准备。专项断言另验资源拒绝、真实成长和状态清除。
- 六套演出模板的技能数为SelfAllyAura 81、ProjectileBeamSky 19、DashStrike 11、MeleeSlash 20、GroundZoneDecal 12、SummonSpawn 2。九种配色的技能数为slash 53、holy 33、lightning 1、shadow 12、fire 1、pierce 3、arcane 40、blunt 1、cold 1。
- 通过菜单连续生成两次，逐字节相同，非活动节点在内的 Missing Script 为 0。场景 SHA-256 为 `24d192f7fff43b2853805143d85f536290bf9cb59afe0c534e3b0536583fb954`。
- 六个新职业在 Play Mode 启动、切 SL 20、六槽翻页、补给和播放演出后交还控制权。实机截图为吟游诗人施放希望组曲，1600 × 900，229504 字节，7266 种 RGB，灰度熵 4.006 bit。SHA-256 为 `2ce5dc3a6b311ce1fccb9b10a11c58e05d44309b0754c3d5b1c3d65555236ae4`。

## 编译与战斗约定

- 米制 XZ 平面按 1 格 = 1.5 m 计算。缺省自身 1 格、近战 2 格、法术或友方辅助 8 格。文本明确说明位移的行动按相应格数换算。默认单体 1、群体 4，逐技表列基础射程与原文里的等级增量。
- 以行内目标、资源和调用物品为先。缺失消耗时使用 1 个主要动作或 1 个反应动作，法术按 4 × SL MP，武技为 0。显式写出动作但未写 MP 时计 0。纯被动无施放成本。物品按主手、法器或指定标签调用。
- 131 行明示 20 级，2 行继承 10 级条款，12 行没有固定等级质变，保留其常驻、成长或姿态机制。费用均为装备、被动、地表修正前的数值。
- 自然化身按原表永久被动及强度门槛建模，依次解锁高等、完满形态技能。四种假面互斥。树人采用独立的演武基础面板。自然领域按原表的环境优先级解析，未提供环境特征的位置使用原文兜底。干麦在演武场中视为草地，水与电水视为水域。空间扩展使用相邻的 1.5 m 足迹。
- 组曲等状态跟随受益者并按轮生效。相互矛盾的原文以具体效果为准，例如勇气组曲使用闪避和抵抗，星空护盾在鬼武者表中作用于自身。伊甸护盾按原文在 SL 20 使用 10 轮与额外容量，低等级持续到战斗结束。
- 刺杀连段保留原文的攻击次数，以潜匿观察、指名、位移突刺和终结衔接。手枪狙杀按手枪标签调用。魔剑解放依次结算武器命中和独立魔法抵抗。激昂交响曲的雷电色仅为演出配色。

## 专项用例

- `Sin.BattleCore.Tests.RosterMechanismTests.AdvancedFormsGrantTreantsAndUltimatesExcludeOneAnother`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.AlliedBardRetriesAFailedAttackThroughTheReactionWindow`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.ArmsBlessingStrengthensAnEquippedLegacyMasteryOnlyAboveRankOne`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.BardMovesAndCleansesAlliesIndividually`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.FinalRosterHas523UniqueExecutableWorkbookRows`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.GhostMaskConvertsDamageIntoManaAndCollapsesWithPositiveHealth`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.GroupRegenerationAndResurrection(19,3)`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.GroupRegenerationAndResurrection(20,5)`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.GroveUnlocksAtFiveAndRestoresWhenStrengthFalls`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.MaskGrantsAndRevokesFinishersWithoutChangingLearnedRanks`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.MaskSwitchRollbackReturnsTheOriginalStatusHandleAndSkillList`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.ObservationDesignationAndExecutionHaveOwnerAndConsumeMark`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.SpellChargeStacksExtendsAndConsumesOnMagicWeaponAttack(19,1)`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.SpellChargeStacksExtendsAndConsumesOnMagicWeaponAttack(20,2)`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.SymphonicMasteryBuildsAndRemainsLockedAfterAndante`　通过
- `Sin.BattleCore.Tests.RosterMechanismTests.UnpreparedFinisherDoesNotSpendAndReleaseSealsFurtherCharges`　通过
- `Sin.BattleUnity.Tests.V04GymPlayTests.FinalSixClassesPlayAtTwentyAndReturnControl`　通过

## 实现依据

以下符号位于基线 `001152d` 后的未提交工作树。行号由当前源码定位。

- `Assets/_Project/Scripts/Editor/CombatData/v04_dsl.py:6`　`read_sheets`
- `Assets/_Project/Scripts/Editor/CombatData/compile_v04_m4.py:58`　`add_m4`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/FormRules.cs:10`　`StatusEnabled`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/FormRules.cs:126`　`GrowTerritory`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/BattleOps.cs:643`　`RoundTick`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/BattleOps.cs:368`　`Attack`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/FormRules.cs:60`　`AddCharge`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/FormRules.cs:69`　`FormOp`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleGym.cs:121`　`Restart`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleUnitView.cs:131`　`SyncAppearance`

回合开始与结束由 `RoundTick` 对各单位分派 `on:roundStart`、`on:roundEnd`。形态按钮、属性及外观读取同一状态。固定米制地表保留原有七种枚举，技能区域记录创建者、覆盖范围与剩余轮次。

## 吟游诗人 · 28 技

演武装备为长剑、行旅鲁特琴、轻甲、手套、靴子、治疗药水、护盾符石、复苏卷轴、榴弹。

| 原表行与技能 | skill_code | 等级条款原文 | 动作、基础消耗与射程 | 物品调用与缺省字段 | 3D 模板与色系 | SL 1/10/20 |
|---|---|---|---|---|---|---|
| 2 乐理精通 | `v04.bard.music_theory` | 原表无固定等级条款 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 3 振奋组曲 | `v04.bard.rousing_suite` | 20级：振奋组曲持续5轮。 | 主 × 1，4SL MP，12 m | focus，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 4 勇气组曲 | `v04.bard.courage_suite` | 20级：勇气组曲持续5轮。 | 主 × 1，4SL MP，12 m | focus，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 5 坚定组曲 | `v04.bard.steadfast_suite` | 20级：坚定组曲持续5轮。 | 主 × 1，4SL MP，12 m | focus，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 6 希望组曲 | `v04.bard.hope_suite` | 20级：希望组曲持续5轮。 | 主 × 1，4SL MP，12 m | focus，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 7 激昂交响曲 | `v04.bard.symphony` | 20级：最大射程+4，最大可选目标数+1。 | 主 × 1，4SL MP，12 m | focus，原表缺消耗、射程、物品 | SelfAllyAura / lightning | 通过 |
| 8 静心协奏曲 | `v04.bard.serene_concerto` | 20级：最大射程+4，最大可选目标数+1。 | 主 × 1，4SL MP，12 m | focus，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 9 沉眠小夜曲 | `v04.bard.nocturne` | 20级：最大射程+4，最大可选目标数+1。 | 主 × 1，4SL MP，12 m | focus，原表缺消耗、射程、物品 | ProjectileBeamSky / shadow | 通过 |
| 10 如歌的行板 | `v04.bard.andante` | 20级：最大可选目标数+2。 | 主 × 1，4SL MP，12 m | focus，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 11 剑舞精通 | `v04.bard.sword_dance` | 原表无固定等级条款 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 12 前行剑舞 | `v04.bard.advancing_dance` | 20级：向所选方向前行至多6位。 | 主 × 1，0SL MP，9 m | weapon，原表缺消耗、射程、物品 | DashStrike / slash | 通过 |
| 13 换位剑舞 | `v04.bard.exchange_dance` | 20级：最大射程+4。 | 主 × 1，0SL MP，12 m | 无，原表缺消耗、射程、物品 | DashStrike / slash | 通过 |
| 14 屏退剑舞 | `v04.bard.retreat_dance` | 20级：所选盟友后退6位。 | 主 × 1，0SL MP，12 m | 无，原表缺消耗、射程、物品 | DashStrike / slash | 通过 |
| 15 冲锋剑舞 | `v04.bard.charge_dance` | 20级：所选盟友全部前进6位。 | 主 × 1，0SL MP，12 m | 无，原表缺消耗、射程、物品 | DashStrike / slash | 通过 |
| 16 扰乱剑舞 | `v04.bard.disrupting_dance` | 20级：最大射程+4。 | 主 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | MeleeSlash / slash | 通过 |
| 17 复起剑舞 | `v04.bard.revival_dance` | 20级：起始成功率从25%提升至40%。 | 主 × 1，0SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / slash | 通过 |
| 18 毁灭之业舞 | `v04.bard.ruin_dance` | 20级：最大可选目标数+2。 | 主 × 1，0SL MP，3 m | 无，原表缺消耗、射程、物品 | GroundZoneDecal / fire | 通过 |
| 19 修辞精通 | `v04.bard.rhetoric` | 原表无固定等级条款 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 20 恶毒诅咒 | `v04.bard.vicious_curse` | 20级：恶毒诅咒持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | ProjectileBeamSky / shadow | 通过 |
| 21 易伤预言 | `v04.bard.frailty_prophecy` | 20级：抵抗失败的目标还会被标记。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | ProjectileBeamSky / shadow | 通过 |
| 22 威严叱骂 | `v04.bard.stern_rebuke` | 20级：抵抗失败的目标还会被标记。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | ProjectileBeamSky / shadow | 通过 |
| 23 及时断言 | `v04.bard.timely_assertion` | 20级：最大射程+2。 | 反应 × 1，0SL MP，12 m | 无，原表缺射程、物品 | SelfAllyAura / shadow | 通过 |
| 24 清醒建议 | `v04.bard.clear_advice` | 20级：清醒建议状态持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / shadow | 通过 |
| 25 末日之预言 | `v04.bard.doom_prophecy` | 20级：最大可选目标数+2。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | ProjectileBeamSky / shadow | 通过 |
| 26 近战闪避行家 | `v04.bard.melee_evasion` | 20级：自身近战闪避额外提高2SL点。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 27 轻甲行家 | `v04.bard.light_armor_expert` | 20级：将此技能SL的10%加到所有带有轻甲、闪避特征的技能SL上去。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 28 远程闪避行家 | `v04.bard.ranged_evasion` | 20级：自身远程闪避额外提高2SL点。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 29 魔法闪避行家 | `v04.bard.magic_evasion` | 20级：自身魔法闪避额外提高2SL点。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |

## 刺客 · 26 技

演武装备为匕首、手枪、护符、轻甲、手套、靴子、治疗药水、护盾符石、复苏卷轴、榴弹。

| 原表行与技能 | skill_code | 等级条款原文 | 动作、基础消耗与射程 | 物品调用与缺省字段 | 3D 模板与色系 | SL 1/10/20 |
|---|---|---|---|---|---|---|
| 2 敌对观察 | `v04.assassin.observe_enemy` | 20级：赋予的观察行动状态强度值+2。 | 次 × 1，1SL MP，12 m | 无，原表缺物品 | MeleeSlash / slash | 通过 |
| 3 刺杀指名 | `v04.assassin.designate` | 20级：刺杀指名状态持续5轮。 | 主 × 1，0SL MP，3 m | 无，原表缺消耗、射程、物品 | MeleeSlash / slash | 通过 |
| 4 刺客潜匿 | `v04.assassin.assassin_stealth` | 20级：刺客潜匿状态持续5轮。 | 主 × 1，0SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / shadow | 通过 |
| 5 潜匿观察 | `v04.assassin.hidden_observation` | 20级：赋予的观察行动状态强度值+1。 | 主 × 1，0SL MP，12 m | 无，原表缺消耗、射程、物品 | MeleeSlash / slash | 通过 |
| 6 刺杀准备 | `v04.assassin.prepare` | 20级：赋予自身的刺杀准备状态强度提高为1.2SL。 | 主 × 1，0SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / slash | 通过 |
| 7 淬毒武器 | `v04.assassin.venom_weapon` | 20级：赋予自身的淬毒武器状态强度值提高为1.2SL，且持续3轮。 | 主 × 1，0SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / slash | 通过 |
| 8 溃烂武器 | `v04.assassin.festering_weapon` | 20级：赋予自身的溃烂武器状态强度值提高为1.2SL，且持续3轮。 | 主 × 1，0SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / slash | 通过 |
| 9 致命武器 | `v04.assassin.deadly_weapon` | 20级：赋予自身的致命武器状态强度值提高为1.2SL，且持续3轮。 | 主 × 1，0SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / slash | 通过 |
| 10 暗夜武器 | `v04.assassin.night_weapon` | 20级：赋予自身的暗夜武器状态强度值提高为1.2SL，且持续3轮。 | 主 × 1，0SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / slash | 通过 |
| 11 潜匿步伐 | `v04.assassin.hidden_step` | 20级：可以向所选方向移动最多6位，但无法超过己方1号位。 | 主 × 1，0SL MP，9 m | 无，原表缺消耗、射程、物品 | DashStrike / slash | 通过 |
| 12 骤然刺杀 | `v04.assassin.sudden_kill` | 20级：目标身上每有1点观察行动状态，此攻击额外造成1%伤害；命中后消除其观察行动状态。 | 主 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | MeleeSlash / slash | 通过 |
| 13 夺命刺杀 | `v04.assassin.lethal_kill` | 20级：目标身上每有1点观察行动状态，此攻击额外造成1%伤害；命中后消除其观察行动状态。 | 主 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | MeleeSlash / slash | 通过 |
| 14 舍身刺杀 | `v04.assassin.sacrificial_kill` | 20级：目标身上每有1点观察行动状态，此攻击额外造成1%伤害；命中后消除其观察行动状态。 | 主 × 1，0SL MP，另付最大 HP/MP 各 25%，3 m | weapon，原表缺射程、物品 | MeleeSlash / slash | 通过 |
| 15 手枪狙杀 | `v04.assassin.pistol_execution` | 20级：目标身上每有1点观察行动状态，此攻击额外造成1%伤害；命中后消除其观察行动状态。 | 主 × 1，0SL MP，12 m | pistol，原表缺消耗、射程、物品 | ProjectileBeamSky / slash | 通过 |
| 16 瞄准 | `v04.assassin.aim` | 10级：远程精准额外+1SL。 | 次 × 1，1SL MP，15 m | 无，原表缺物品 | ProjectileBeamSky / pierce | 通过 |
| 17 刺杀者之诅咒 | `v04.assassin.killers_curse` | 20级：不论目标抵抗失败与否，标记目标。 | 主 × 1，4SL MP，15 m | focus，原表已填 | ProjectileBeamSky / shadow | 通过 |
| 18 反应后撤 | `v04.assassin.reactive_retreat` | 20级：你可以后退至多4位。 | 反应 × 1，0SL MP，1.5 m | 无，原表缺消耗、射程、物品 | DashStrike / slash | 通过 |
| 19 血腥突刺 | `v04.assassin.bloody_lunge` | 20级：最大射程+2。 | 主 × 1，0SL MP，9 m | weapon，原表缺消耗、射程、物品 | DashStrike / slash | 通过 |
| 20 反应撕扯 | `v04.assassin.reactive_rend` | 20级：抵抗失败将流血状态强度值提高0.75SL点而非0.5SL点。 | 反应 × 1，0SL MP，3 m | 无，原表缺消耗、射程、物品 | MeleeSlash / slash | 通过 |
| 21 抓住机会 | `v04.assassin.seize_opening` | 20级：触发距离和最大射程提高为4位。 | 反应 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | MeleeSlash / slash | 通过 |
| 22 临终微笑 | `v04.assassin.last_smile` | 20级：最大射程+2。 | 反应 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | MeleeSlash / slash | 通过 |
| 23 匕首行家 | `v04.assassin.dagger_expert` | 20级：将此技能SL的5%加到所有带有攻击、匕首类特征的技能SL上去。 | 纯被动 | 见装备激活条件 | SelfAllyAura / pierce | 通过 |
| 24 轻甲行家 | `v04.assassin.light_armor_expert` | 20级：将此技能SL的10%加到所有带有轻甲、闪避特征的技能SL上去。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 25 近战闪避行家 | `v04.assassin.melee_evasion` | 20级：自身近战闪避额外提高2SL点。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 26 手枪行家 | `v04.assassin.pistol_expert` | 20级：将此技能SL的5%加到所有带有攻击、火枪特征的技能SL上去。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 27 剑术行家 | `v04.assassin.sword_expert` | 20级：将此技能SL的5%加到所有带有攻击、剑类特征的技能SL上去。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |

## 德鲁伊 · 24 技

演武装备为法杖、轻甲、手套、靴子、治疗药水、护盾符石、复苏卷轴、榴弹。

| 原表行与技能 | skill_code | 等级条款原文 | 动作、基础消耗与射程 | 物品调用与缺省字段 | 3D 模板与色系 | SL 1/10/20 |
|---|---|---|---|---|---|---|
| 2 自然化身 | `v04.druid.nature_avatar` | 原表无固定等级条款 | 纯被动 | 见装备激活条件 | SelfAllyAura / arcane | 通过 |
| 3 高等自然化身 | `v04.druid.greater_avatar` | 原表无固定等级条款 | 纯被动 | 见装备激活条件 | SelfAllyAura / arcane | 通过 |
| 4 完满自然化身 | `v04.druid.perfect_avatar` | 原表无固定等级条款 | 纯被动 | 见装备激活条件 | SelfAllyAura / arcane | 通过 |
| 5 自然生长 | `v04.druid.natural_growth` | 20级：可以使最多3个随机敌人进行身体负面抵抗，失败则击退1位。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | GroundZoneDecal / arcane | 通过 |
| 6 光合休眠 | `v04.druid.photosynthesis` | 20级：光合休眠状态结束时，如果自身所处的位置具有至少1个带有光亮特征的环境，则额外恢复自身2SL点HP、4SL点MP。 | 主 × 1，4SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 7 狂野生长 | `v04.druid.wild_growth` | 20级：使归属于你的自然之境环境向所选方向扩展3位。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | GroundZoneDecal / arcane | 通过 |
| 8 自然之进军 | `v04.druid.nature_march` | 20级：自然之境额外扩展1位。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | GroundZoneDecal / arcane | 通过 |
| 9 生养疗息 | `v04.druid.nurturing_rest` | 20级：位于属于你的自然之境环境上的盟友会额外获得2SL点自然护盾，自然护盾对除了暗影伤害之外的伤害都是每1点抵消1点伤害，对暗影伤害是每2点抵消1点伤害。自然护盾持续3轮。 | 主 × 1，4SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 10 自然束缚 | `v04.druid.nature_bind` | 20级：抵抗失败的目标获得持续2轮的禁足状态。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | ProjectileBeamSky / arcane | 通过 |
| 11 荆棘缠身 | `v04.druid.thorn_snare` | 20级：最大射程+2。 | 主 × 1，4SL MP，12 m | focus，原表缺消耗、射程、物品 | ProjectileBeamSky / pierce | 通过 |
| 12 根须猛击 | `v04.druid.root_slam` | 20级：最大射程+2。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | ProjectileBeamSky / blunt | 通过 |
| 13 生命力爆发 | `v04.druid.vitality_burst` | 20级：生命力爆发还会以50%成功率，每轮尝试解除目标身上一个可解除的、等级低于它的负面状态，从等级最低的那个开始。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 14 自然之怒 | `v04.druid.natures_wrath` | 20级：抵抗失败目标受到的伤害和MP损失+2SL。 | 主 × 1，4SL MP，1.5 m | 无，原表缺消耗、射程、物品 | GroundZoneDecal / arcane | 通过 |
| 15 召唤自然存在 | `v04.druid.summon_treant` | 20级：树人召唤物的最大HP提升10%。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SummonSpawn / arcane | 通过 |
| 16 自然狂潮 | `v04.druid.wild_tide` | 20级：每侧最多可扩大6位。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | GroundZoneDecal / arcane | 通过 |
| 17 自然净化 | `v04.druid.nature_purification` | 20级：此效果持续5轮。 | 主 × 1，4SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 18 自然之使徒 | `v04.druid.nature_apostles` | 20级：树人召唤物的最大HP提高10%，造成的伤害提高10%。 | 主 × 1，4SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SummonSpawn / arcane | 通过 |
| 19 生命之呼唤 | `v04.druid.call_of_life` | 20级：自然护盾持续10轮，且上限提升2SL。 | 主 × 1，4SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 20 伊甸之果实 | `v04.druid.fruit_of_eden` | 20级：自然护盾持续10轮，且上限提升2SL。 | 主 × 1，4SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 21 群体非凡感知 | `v04.druid.mass_perception` | 20级：最大可选目标数+1。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 22 群体坚定话语 | `v04.druid.mass_steadfast_words` | 20级：最大可选目标数+1。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 23 群体犀牛之力 | `v04.druid.mass_rhino_strength` | 20级：最大可选目标数+1。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 24 群体豪猪之体 | `v04.druid.mass_porcupine_vigor` | 20级：最大可选目标数+1。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 25 群体豹猫之敏 | `v04.druid.mass_ocelot_agility` | 20级：最大可选目标数+1。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |

## 鬼武者 · 23 技

演武装备为单刀、护符、轻甲、手套、靴子、治疗药水、护盾符石、复苏卷轴、榴弹。

| 原表行与技能 | skill_code | 等级条款原文 | 动作、基础消耗与射程 | 物品调用与缺省字段 | 3D 模板与色系 | SL 1/10/20 |
|---|---|---|---|---|---|---|
| 2 豪鬼假面 | `v04.onimusha.oni_mask` | 原表无固定等级条款 | 主 × 1，4SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / shadow | 通过 |
| 3 豪鬼猛击 | `v04.onimusha.oni_slam` | 20级：此次攻击伤害变为原本的120%而非110%。 | 主 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | MeleeSlash / slash | 通过 |
| 4 豪鬼冲锋 | `v04.onimusha.oni_charge` | 20级：此次攻击伤害变为原本的60%而非50%。 | 主 × 1，0SL MP，6 m | weapon，原表缺消耗、射程、物品 | DashStrike / slash | 通过 |
| 5 豪鬼缠身 | `v04.onimusha.oni_possession` | 原表无固定等级条款 | 主 × 1，0SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / slash | 通过 |
| 6 豪鬼终结 | `v04.onimusha.oni_finisher` | 20级：此攻击伤害变为原本的160%。 | 主 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | MeleeSlash / slash | 通过 |
| 7 灵狐假面 | `v04.onimusha.fox_mask` | 原表无固定等级条款 | 主 × 1，4SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 8 灵狐步伐 | `v04.onimusha.fox_step` | 20级：加值提升为1.5SL。 | 主 × 1，0SL MP，9 m | 无，原表缺消耗、射程、物品 | DashStrike / slash | 通过 |
| 9 狡黠虚招 | `v04.onimusha.fox_feint` | 20级：失败获得的狡黠虚招强度值提高为1.5SL。 | 主 × 1，0SL MP，3 m | 无，原表缺消耗、射程、物品 | MeleeSlash / slash | 通过 |
| 10 狐之灵道 | `v04.onimusha.fox_path` | 20级：狐之灵道持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | GroundZoneDecal / arcane | 通过 |
| 11 狐之啮咬 | `v04.onimusha.fox_bite` | 20级：造成的寒冷伤害提高到8SL。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | ProjectileBeamSky / cold | 通过 |
| 12 幽灵假面 | `v04.onimusha.ghost_mask` | 20级：幽灵假面还会使MP最大值提高10%。 | 主 × 1，4SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / shadow | 通过 |
| 13 幽灵之触 | `v04.onimusha.ghost_touch` | 20级：抵抗失败时目标失去和你获得MP的量都提升为6SL点。 | 主 × 1，4SL MP，12 m | weapon，原表缺消耗、射程、物品 | ProjectileBeamSky / shadow | 通过 |
| 14 化形为虚 | `v04.onimusha.incorporeal_escape` | 20级：如果你损失的MP数量大于4SL，你可以恢复2SL点HP。 | 反应 × 1，0SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / slash | 通过 |
| 15 幽灵之视 | `v04.onimusha.ghost_sight` | 20级：最大射程+2。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | ProjectileBeamSky / arcane | 通过 |
| 16 星空假面 | `v04.onimusha.stellar_mask` | 原表无固定等级条款 | 主 × 1，4SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 17 星空碎片 | `v04.onimusha.star_shard` | 20级：额外造成2SL点奥法伤害。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | ProjectileBeamSky / arcane | 通过 |
| 18 晨星挥击 | `v04.onimusha.morningstar_swing` | 20级：命中后迫使目标进行魔法负面抵抗，失败则被标记。 | 主 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | MeleeSlash / slash | 通过 |
| 19 星空护盾 | `v04.onimusha.star_shield` | 20级：星空护盾持续5轮。 | 主 × 1，4SL MP，1.5 m | 无，原表缺射程、物品 | SelfAllyAura / arcane | 通过 |
| 20 闪烁传送术 | `v04.onimusha.blink_step` | 20级：赋予的闪烁传送状态强度值+1。 | 主 × 1，2SL MP，1.5 m | 无，原表缺射程、物品 | SelfAllyAura / arcane | 通过 |
| 21 刀类行家 | `v04.onimusha.saber_expert` | 20级：将此技能SL的5%加到所有带有攻击、刀类特征的技能SL上去。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 22 剑术行家 | `v04.onimusha.sword_expert` | 20级：将此技能SL的5%加到所有带有攻击、剑类特征的技能SL上去。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 23 轻甲行家 | `v04.onimusha.light_armor_expert` | 20级：将此技能SL的10%加到所有带有轻甲、闪避特征的技能SL上去。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 24 近战闪避行家 | `v04.onimusha.melee_evasion` | 20级：自身近战闪避额外提高2SL点。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |

## 疗愈祝福师 · 22 技

演武装备为护符、战锤、轻甲、手套、靴子、治疗药水、护盾符石、复苏卷轴、榴弹。

| 原表行与技能 | skill_code | 等级条款原文 | 动作、基础消耗与射程 | 物品调用与缺省字段 | 3D 模板与色系 | SL 1/10/20 |
|---|---|---|---|---|---|---|
| 2 高等治疗术 | `v04.benediction.greater_heal` | 20级：目标盟友额外恢复3SL点HP。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 3 群体高等治疗术 | `v04.benediction.mass_greater_heal` | 20级：所有目标盟友额外恢复SL点HP。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 4 充沛生命力 | `v04.benediction.abundant_life` | 20级：提供的充沛生命力状态现在持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 5 回春之风 | `v04.benediction.reviving_wind` | 20级：使目标盟友的HP恢复为最大HP上限的1%而非1点。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 6 高等复原术 | `v04.benediction.greater_restore` | 20级：如果该状态等级低于此技能SL5级或更多，移除几率提高为100%。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 7 群体复原术 | `v04.benediction.mass_restore` | 10级：试图移除的负面状态等级每比你的等级低1，你移除它的概率就提高1%，最高提升至95%。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 8 反邪恶结界 | `v04.benediction.evil_ward` | 20级：反邪恶结界持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 9 反亡灵结界 | `v04.benediction.undead_ward` | 20级：反亡灵结界持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 10 强健祝福 | `v04.benediction.stout_blessing` | 20级：强健祝福持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 11 迅猛祝福 | `v04.benediction.swift_blessing` | 20级：迅猛祝福持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 12 明智祝福 | `v04.benediction.wise_blessing` | 20级：明智祝福持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 13 武装祝福 | `v04.benediction.arms_blessing` | 20级：武装祝福持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 14 抵抗祝福 | `v04.benediction.resist_blessing` | 20级：抵抗祝福持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 15 疗愈研究家 | `v04.benediction.healing_studies` | 20级：将此技能SL的10%加到任何SL大于1且带有治疗特征的技能上去。 | 纯被动 | 见装备激活条件 | SelfAllyAura / holy | 通过 |
| 16 祝福研究家 | `v04.benediction.blessing_studies` | 20级：将此技能SL的10%加到任何SL大于1且带有祝福特征的技能上去。 | 纯被动 | 见装备激活条件 | SelfAllyAura / holy | 通过 |
| 17 闪光结界 | `v04.benediction.flash_ward` | 20级：闪光结界持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | GroundZoneDecal / holy | 通过 |
| 18 恒久光辉 | `v04.benediction.endless_light` | 20级：恒久光辉现在会持续到战斗结束。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | GroundZoneDecal / holy | 通过 |
| 19 灼热光辉 | `v04.benediction.searing_light` | 20级：灼热光辉持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | GroundZoneDecal / holy | 通过 |
| 20 荆棘光辉 | `v04.benediction.thorn_light` | 20级：荆棘光辉持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | GroundZoneDecal / holy | 通过 |
| 21 利剑光辉 | `v04.benediction.sword_light` | 20级：利剑光辉持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | GroundZoneDecal / holy | 通过 |
| 22 高等圣光审判 | `v04.benediction.greater_judgment` | 20级：最大射程+2。 | 主 × 1，4SL MP，12 m | focus，原表缺消耗、射程、物品 | ProjectileBeamSky / holy | 通过 |
| 23 高等正义烙印 | `v04.benediction.greater_brand` | 20级：高等正义烙印持续5轮。 | 主 × 1，4SL MP，12 m | 无，原表缺消耗、射程、物品 | ProjectileBeamSky / holy | 通过 |

## 魔能骑士 · 22 技

演武装备为重型长剑、护符、重甲、手套、靴子、治疗药水、护盾符石、复苏卷轴、榴弹。

| 原表行与技能 | skill_code | 等级条款原文 | 动作、基础消耗与射程 | 物品调用与缺省字段 | 3D 模板与色系 | SL 1/10/20 |
|---|---|---|---|---|---|---|
| 2 魔剑蓄能 | `v04.spellknight.spell_charge` | 20级：获得/提高的魔剑蓄能强度值从1提高为2。 | 主 × 1，0SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 3 魔剑怒斩 | `v04.spellknight.arcane_cleave` | 20级：此次攻击的精准变为原本的120%。 | 主 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | MeleeSlash / arcane | 通过 |
| 4 魔剑横扫 | `v04.spellknight.arcane_sweep` | 20级：最大射程+2。 | 主 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | MeleeSlash / arcane | 通过 |
| 5 魔剑投枪 | `v04.spellknight.arcane_javelin` | 20级：最大射程+4。 | 主 × 1，4SL MP，12 m | weapon，原表缺消耗、射程、物品 | ProjectileBeamSky / arcane | 通过 |
| 6 魔剑护身 | `v04.spellknight.spell_guard` | 20级：魔剑护身持续5轮。 | 主 × 1，0SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 7 魔剑解放 | `v04.spellknight.spell_release` | 20级：最大可选目标数+2。 | 主 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | MeleeSlash / arcane | 通过 |
| 8 魔能抵挡 | `v04.spellknight.mana_parry` | 20级：动作的MP消耗和伤害降低都提高2SL。 | 反应 × 1，4SL MP，SL20 另付 2SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 9 魔能爆发 | `v04.spellknight.mana_burst` | 20级：获得的魔剑蓄能强度提高为6，或是已有的强度提高变为5。 | 主 × 1，0SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / arcane | 通过 |
| 10 魔能闪烁 | `v04.spellknight.blink_strike` | 20级：最大射程+2。 | 主 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | DashStrike / arcane | 通过 |
| 11 重甲行家 | `v04.spellknight.heavy_armor_expert` | 20级：将此技能SL的10%加到所有带有重甲、防御特征的技能SL上去。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 12 剑术行家 | `v04.spellknight.sword_expert` | 20级：将此技能SL的5%加到所有带有攻击、剑类特征的技能SL上去。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 13 重型近战行家 | `v04.spellknight.heavy_weapon_expert` | 20级：将此技能SL的5%加到所有带有攻击、重型近战特征的技能SL上去。 | 纯被动 | 见装备激活条件 | SelfAllyAura / slash | 通过 |
| 14 骑士武艺训练 | `v04.spellknight.knight_training` | 原表无固定等级条款 | 纯被动 | 见装备激活条件 | SelfAllyAura / holy | 通过 |
| 15 决斗指定 | `v04.spellknight.designate_duel` | 原表无固定等级条款 | 次 × 1，0SL MP，3 m | 无，原表缺消耗、射程、物品 | MeleeSlash / holy | 通过 |
| 16 决斗突袭 | `v04.spellknight.duel_charge` | 20级：造成原本115%而非110%的伤害。 | 主 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | DashStrike / slash | 通过 |
| 17 决斗打击 | `v04.spellknight.duel_strike` | 20级：造成原本125%而非120%的伤害。 | 主 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | MeleeSlash / slash | 通过 |
| 18 决斗反击 | `v04.spellknight.duel_counter` | 20级：造成原本80%而非75%的伤害。 | 反应 × 1，0SL MP，3 m | weapon，原表缺消耗、射程、物品 | MeleeSlash / slash | 通过 |
| 19 决斗者姿态 | `v04.spellknight.duelist_stance` | 20级：提供的决斗者姿态强度提升为1.5SL。 | 主 × 1，0SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 20 防御者姿态 | `v04.spellknight.defender_stance` | 20级：被标记时，防御者姿态提供10%而非5%的特殊保护。 | 主 × 1，0SL MP，1.5 m | 无，原表缺消耗、射程、物品 | SelfAllyAura / holy | 通过 |
| 21 骑士风范 | `v04.spellknight.knightly_bearing` | 20级：大于5的每1点魅力值同时使身体和环境负面抵抗提高2点。 | 纯被动 | 见装备激活条件 | SelfAllyAura / holy | 通过 |
| 22 星空护盾 | `v04.spellknight.star_shield` | 20级：星空护盾持续5轮。 | 主 × 1，6SL MP，12 m | 无，原表缺射程、物品 | SelfAllyAura / arcane | 通过 |
| 23 星辉飞弹 | `v04.spellknight.star_missiles` | 20级：最大可选目标数+2。 | 主 × 1，4SL MP，12 m | focus，原表缺射程、物品 | ProjectileBeamSky / arcane | 通过 |

## 写入范围与文件清单

契约和 04-combat 归属检查通过。截图由仓库现有忽略规则管理，另行核对授权路径。以下源文件为基线后的未提交改动。

- `Assets/_Project/CombatData/Scenes/BattleGym.unity`
- `Assets/_Project/CombatData/V04Roster/Resources/V04Roster/Roster.json`
- `Assets/_Project/CombatData/reports/M4_V04_EditMode.xml`
- `Assets/_Project/CombatData/reports/M4_V04_EditMode.xml.meta`
- `Assets/_Project/CombatData/reports/M4_v04_skills_audit.md`
- `Assets/_Project/CombatData/reports/M4_v04_skills_audit.md.meta`
- `Assets/_Project/Scripts/Editor/CombatData/audit_v04_m4.py`
- `Assets/_Project/Scripts/Editor/CombatData/audit_v04_m4.py.meta`
- `Assets/_Project/Scripts/Editor/CombatData/compile_v04.py`
- `Assets/_Project/Scripts/Editor/CombatData/compile_v04_m3.py`
- `Assets/_Project/Scripts/Editor/CombatData/compile_v04_m4.py`
- `Assets/_Project/Scripts/Editor/CombatData/compile_v04_m4.py.meta`
- `Assets/_Project/Scripts/Editor/CombatData/v04_dsl.py`
- `Assets/_Project/Scripts/Editor/CombatData/v04_m4_martial.py`
- `Assets/_Project/Scripts/Editor/CombatData/v04_m4_martial.py.meta`
- `Assets/_Project/Scripts/Editor/CombatData/v04_m4_nature.py`
- `Assets/_Project/Scripts/Editor/CombatData/v04_m4_nature.py.meta`
- `Assets/_Project/Scripts/Editor/CombatData/v04_m4_support.py`
- `Assets/_Project/Scripts/Editor/CombatData/v04_m4_support.py.meta`
- `Assets/_Project/Scripts/Runtime/BattleCore/Content/FormValidator.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Content/FormValidator.cs.meta`
- `Assets/_Project/Scripts/Runtime/BattleCore/Content/PackValidator.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Content/RosterExpansion.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Content/RosterValidator.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Model/BattleState.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/BattleOps.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/Expr.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/ExtraOps.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/FormRules.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/FormRules.cs.meta`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/RosterOps.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Spatial/EnvironmentZones.cs`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleGym.cs`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleHudState.cs`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleUnitView.cs`
- `Assets/_Project/Tests/EditMode/BattleCore/M3RosterTests.cs`
- `Assets/_Project/Tests/EditMode/BattleCore/M4RosterTests.cs`
- `Assets/_Project/Tests/EditMode/BattleCore/M4RosterTests.cs.meta`
- `Assets/_Project/Tests/EditMode/BattleCore/RosterMechanismTests.cs`
- `Assets/_Project/Tests/EditMode/BattleUnity/V04GymPlayTests.cs`
- `VerificationRenders/BattleGym/05_BattleGym_V04_M4.png`
