# 《罪孽》M2 技能验收记录

Unity 6000.0.84f1，Git 基线 `c34bf57`。全量 EditMode 通过 399/399，失败 0，跳过 0。逐个匹配 M1 XML 的完整测试名，原 281 项全部通过。运行结果见同目录 [M2_V04_EditMode.xml](M2_V04_EditMode.xml)。

## 数据与演武约定

- 只读输入为 V0.4 职业设计表、战斗 UI 契约和 VFX 地表登记表。工作簿 SHA-256 为 `8d8680a6ac9d8a16a6ffa15ddb0be81fd31bd26a81dabae1b4ea4fb5fd08f524`。各表按表头和技能中文名绑定，逐行对照了名称、被动、主动、消耗、目标和其余有值的列。编译分表位于 `Scripts/Editor/CombatData/compile_v04_m2.py`，完整原文与行号保存在每条技能的 `source`。
- 1 格为 XZ 平面上 1.5 m。单体使用单位边缘距离。队列位置按施法者朝最近敌人的方向，将己方前沿投影到该轴换算为米。第 5 位要求落后至少 6 m，第 2 位允许落后至多 1.5 m。
- 猎人表后半段未填的选点参数采用 8 格默认射程，弓身猛击取 4 格。极速连射和鹰之眼取 4 个基础目标。荆棘和灌木半径取 2.25 m。剑刃风暴按正文区分普通级的前两名与十级的前四名。守护光环原表缺消耗栏，采用一个主要动作、0 MP。圣骑士两条系别加成按原表技能分组编排。
- 猎人通过荆棘进出与回合检定、灌木闪避与火焰销毁，以及六种自然增益表现职业机制。速生灌木使用 SummonSpawn 的生长表现，持续影响由环境区域结算。
- 学者的两项理论从 SL 1、强度 0 开始，记录本场小数 SL。演武等级切换遵循原表“不能手动学习 SL”的条款。天堂坚韧与两项理论的原文没有独立十级条款。
- 演武装备可切换主手、攻击卷轴、典籍与实验消耗品。飞弹卷轴采用物品等级 12，寒冰卷轴采用等级 10，基础耗蓝均为 24。试演物品数值属于靶场配置。原通用复苏卷轴绑定复苏物品特征，原牧师的暗影披风允许本次施法保留刚获得的潜行。
- 第一章发布包保持基线 Git blob `56bb24f5e65e9ab7b998b05fdf24a1713c6e60fe`。原四职业与七种地表继续使用原有资产与契约。

## 逐技能结果

新增 69 项可施放技能、27 项纯被动。圣骑士重型盾牌专精同时提供常驻效果与主动盾击，统计在可施放项。每行对应 XML 中的 `Roster_<skill_code>`，同一个用例依次覆盖 SL 1、10、20。装备专精另在匹配装备的装配用例中逐级验证。

### 圣骑士（26 项）

| 表行 | 中文名 / skill_code | 执行路径 | 3D 模板 / 配色 | 十级条款（原表） | 三级回归 |
|---:|---|---|---|---|---|
| 2 | 剑术专精<br>`v04.paladin.sword_mastery` | 被动 equipmentTag / stats / levels | SelfAllyAura / holy | 使用剑类武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 3 | 重型近战专精<br>`v04.paladin.heavy_melee_mastery` | 被动 equipmentTag / stats / levels | SelfAllyAura / holy | 使用重型近战武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 4 | 斧类专精<br>`v04.paladin.axe_mastery` | 被动 equipmentTag / stats / levels | SelfAllyAura / holy | 使用斧类武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 5 | 锤类专精<br>`v04.paladin.hammer_mastery` | 被动 equipmentTag / stats / levels | SelfAllyAura / holy | 使用锤类武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 6 | 重型盾牌专精<br>`v04.paladin.heavy_shield_mastery` | invokeItem · shield → attack → save → 被动 equipmentTag / stats | MeleeSlash / blunt | 装备重型盾牌时，获得+5%的火焰、雷电、寒冰伤害抗性。；身体负面抵抗失败会击退2位而非1位。 | PASS |
| 7 | 重甲专精<br>`v04.paladin.heavy_armor` | 被动 equipmentTag / stats | SelfAllyAura / holy | 穿戴重甲时，获得+5%的钝击、穿刺、挥砍伤害抗性。 | PASS |
| 8 | 神圣斩击<br>`v04.paladin.sacred_slash` | invokeItem · weapon → attack → damage | MeleeSlash / holy | 如果目标是邪恶或亡灵生物，额外的神圣伤害提升为4SL。 | PASS |
| 9 | 正义烙印<br>`v04.paladin.righteous_brand` | invokeItem · focus → save | ProjectileBeamSky / holy | 正义烙印状态还会额外减少目标10%的神圣防御力。 | PASS |
| 10 | 审判冲锋<br>`v04.paladin.judgment_charge` | invokeItem · weapon → move → attack → damage → save | DashStrike / holy | 如果目标是邪恶或亡灵生物，还会迫使目标进行身体负面抵抗。如果失败，则将目标击退2位。 | PASS |
| 11 | 裁决祷言<br>`v04.paladin.verdict_prayer` | invokeItem · focus → applyStatus → applyStatus | ProjectileBeamSky / holy | 裁决祷言持续3轮。 | PASS |
| 12 | 圣光之眷<br>`v04.paladin.light_favor` | invokeItem · focus → applyStatus → statusEdit | SelfAllyAura / holy | 获得圣光之眷状态的同时，还会随机解除自身具有的1个等级不大于你当前等级的可解除负面状态。 | PASS |
| 13 | 神裁之道<br>`v04.paladin.judgment_path` | 被动 levels / stats | SelfAllyAura / holy | 自身的神圣伤害倍率+10%。 | PASS |
| 14 | 至圣光环<br>`v04.paladin.sacred_aura` | invokeItem · focus → zone | GroundZoneDecal / holy | 至圣光环的范围扩大至8位范围内。 | PASS |
| 15 | 天赐疗愈<br>`v04.paladin.divine_healing` | invokeItem · focus → gainResource → applyStatus | SelfAllyAura / holy | 使目标立刻回复的HP提升至4SL。 | PASS |
| 16 | 驱逐邪恶<br>`v04.paladin.banish_evil` | invokeItem · focus → save | ProjectileBeamSky / holy | 击退提升至4位，神圣伤害提升至6SL。 | PASS |
| 17 | 斥退死灵<br>`v04.paladin.repel_undead` | invokeItem · focus → save | ProjectileBeamSky / holy | 穿刺伤害和神圣伤害提升至4SL。 | PASS |
| 18 | 虔诚祷言<br>`v04.paladin.devotion` | invokeItem · focus → applyStatus | SelfAllyAura / holy | 虔诚祷言还会将自身SL的50%加到斥退邪恶和驱逐死灵的SL上去。 | PASS |
| 19 | 高贵精神<br>`v04.paladin.noble_spirit` | 被动 stats | SelfAllyAura / holy | 提升从2SL变为3SL。 | PASS |
| 20 | 神圣之道<br>`v04.paladin.dominion_path` | 被动 levels | SelfAllyAura / holy | SL系数从25%变为40%。 | PASS |
| 21 | 天堂坚韧<br>`v04.paladin.heavenly_resilience` | 被动 initialStatus | SelfAllyAura / holy | 原表无独立条款 | PASS |
| 22 | 守护光环<br>`v04.paladin.guardian_aura` | zone | GroundZoneDecal / holy | 守护光环还会为圣骑士自身额外提高SL的挥砍、穿刺和钝击防御力。 | PASS |
| 23 | 圣光投枪<br>`v04.paladin.holy_javelin` | invokeItem · focus → attack → consumeStatus | ProjectileBeamSky / holy | 圣光投枪会响应标记，消耗1标记并使伤害变为原本的120%。 | PASS |
| 24 | 纯净之视<br>`v04.paladin.pure_sight` | applyStatus → save | ProjectileBeamSky / holy | 纯净之视范围扩大2位。 | PASS |
| 25 | 不屈之魂<br>`v04.paladin.indomitable_soul` | 被动 initialStatus | SelfAllyAura / holy | 额外恢复相当于(0.5SL)%的HP。 | PASS |
| 26 | 激励前行<br>`v04.paladin.rally_advance` | move → teleport → applyStatus → applyStatus | DashStrike / holy | 激励前行会让自身立刻传送到己方1号位，同时提高的全伤害减伤率从20%变为30%。 | PASS |
| 27 | 近战格挡<br>`v04.paladin.melee_parry` | 被动 stats | SelfAllyAura / holy | 近战闪避额外+SL。 | PASS |

### 盗贼（22 项）

| 表行 | 中文名 / skill_code | 执行路径 | 3D 模板 / 配色 | 十级条款（原表） | 三级回归 |
|---:|---|---|---|---|---|
| 2 | 潜行<br>`v04.rogue.stealth` | move → applyStatus | SelfAllyAura / shadow | 潜行状态持续5轮。 | PASS |
| 3 | 偷袭<br>`v04.rogue.ambush` | invokeItem · weapon → move → attack → consumeStatus → applyStatus | DashStrike / slash | 目标被标记时，消耗目标1标记还会额外使此次攻击的暴击倍率提高50%。 | PASS |
| 4 | 潜影步<br>`v04.rogue.shadow_step` | move | DashStrike / slash | 自身可以向指定方向移动最多3位而非2位。 | PASS |
| 5 | 暗中标记<br>`v04.rogue.covert_mark` | applyStatus | SelfAllyAura / shadow | 标记目标2次。 | PASS |
| 6 | 淬影剑刃<br>`v04.rogue.shadow_blade` | applyStatus | SelfAllyAura / shadow | 淬影剑刃现在会对1轮内之后3次偷袭攻击生效，而不仅限于下一次。 | PASS |
| 7 | 看穿阴影<br>`v04.rogue.pierce_shadows` | save | MeleeSlash / slash | 使用看穿阴影时，你的心理负面精准+2SL。 | PASS |
| 8 | 暗中一击<br>`v04.rogue.covert_strike` | invokeItem · weapon → attack → consumeStatus → applyStatus | MeleeSlash / slash | 此动作命中后会标记目标。 | PASS |
| 9 | 潜行专精<br>`v04.rogue.stealth_mastery` | 被动 levels / stats | SelfAllyAura / slash | 潜行状态额外提供精准+2SL。 | PASS |
| 10 | 撕开血管<br>`v04.rogue.open_vein` | invokeItem · weapon → attack → save | MeleeSlash / slash | 目标如果已经具有流血状态，则使用挥砍或穿刺武器攻击会正常造成100%伤害。 | PASS |
| 11 | 残忍突刺<br>`v04.rogue.cruel_thrust` | invokeItem · weapon → move → attack → consumeStatus | DashStrike / slash | 如果使用的武器是挥砍或穿刺，此攻击造成的伤害变为原本的120%。 | PASS |
| 12 | 抵近射击<br>`v04.rogue.retreating_strike` | invokeItem · weapon → attack → consumeStatus → move | MeleeSlash / slash | 此攻击的目标如果被标记，则消耗目标1标记，使此攻击的暴击率提高20%。 | PASS |
| 13 | 撕裂标记<br>`v04.rogue.tearing_mark` | invokeItem · weapon → attack → applyStatus → save | MeleeSlash / slash | 撕裂标记给予的流血强度提升为2SL。 | PASS |
| 14 | 流血追击<br>`v04.rogue.bleed_pursuit` | invokeItem · weapon → attack → attack → save | MeleeSlash / slash | 额外攻击命中时，迫使目标进行身体负面抵抗，失败则再获得强度为0.5SL的流血状态，持续3轮。 | PASS |
| 15 | 大出血<br>`v04.rogue.hemorrhage` | invokeItem · weapon → attack → damage → removeStatus → removeStatus | MeleeSlash / slash | 每1点流血状态强度值会额外造成5点而非3点挥砍伤害。 | PASS |
| 16 | 快速瞄准<br>`v04.rogue.quick_aim` | applyStatus → applyStatus | MeleeSlash / slash | 远程精准额外+1SL。 | PASS |
| 17 | 手枪射击<br>`v04.rogue.pistol_shot` | invokeItem · pistol → attack | ProjectileBeamSky / pierce | 此攻击造成原本伤害的55%。 | PASS |
| 18 | 闪避专精<br>`v04.rogue.evasion` | 被动 stats | SelfAllyAura / slash | 自身闪避额外提高SL。 | PASS |
| 19 | 轻甲专精<br>`v04.rogue.light_armor` | 被动 equipmentTag / stats | SelfAllyAura / slash | 穿戴轻甲时，移动动作可以移动的最大距离+1。 | PASS |
| 20 | 暗中包扎<br>`v04.rogue.field_dressing` | gainResource → modifyStatusValue → modifyStatusValue → removeStatus → removeStatus | SelfAllyAura / slash | 自身恢复的HP提高SL点。 | PASS |
| 21 | 剑术专精<br>`v04.rogue.sword_mastery` | 被动 equipmentTag / stats / levels | SelfAllyAura / slash | 使用剑类武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 22 | 匕首专精<br>`v04.rogue.dagger_mastery` | 被动 equipmentTag / stats / levels | SelfAllyAura / slash | 使用匕首类武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 23 | 手枪专精<br>`v04.rogue.pistol_mastery` | 被动 equipmentTag / stats / levels | SelfAllyAura / slash | 使用手枪类武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |

### 猎人（24 项）

| 表行 | 中文名 / skill_code | 执行路径 | 3D 模板 / 配色 | 十级条款（原表） | 三级回归 |
|---:|---|---|---|---|---|
| 2 | 剑术专精<br>`v04.hunter.sword_mastery` | 被动 equipmentTag / stats / levels | SelfAllyAura / slash | 使用剑类武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 3 | 刀类专精<br>`v04.hunter.saber_mastery` | 被动 equipmentTag / stats / levels | SelfAllyAura / slash | 使用刀类武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 4 | 轻甲专精<br>`v04.hunter.light_armor` | 被动 equipmentTag / stats | SelfAllyAura / slash | 穿戴轻甲时，移动动作可以移动的最大距离+1。 | PASS |
| 5 | 闪避专精<br>`v04.hunter.evasion` | 被动 stats | SelfAllyAura / slash | 自身闪避额外提高SL。 | PASS |
| 6 | 近战格挡<br>`v04.hunter.melee_parry` | 被动 stats | SelfAllyAura / slash | 近战闪避额外+SL。 | PASS |
| 7 | 副手快攻<br>`v04.hunter.offhand_strike` | invokeItem · off_blade → attack | MeleeSlash / slash | 此攻击现在会造成原本伤害的80%。 | PASS |
| 8 | 双武器攻击<br>`v04.hunter.dual_attack` | invokeItem · main_blade → attack → invokeItem · off_blade → attack | MeleeSlash / slash | 第二次近战攻击现在会造成原本伤害的60%。 | PASS |
| 9 | 剑刃风暴<br>`v04.hunter.blade_storm` | invokeItem · main_blade → attack → invokeItem · off_blade → attack | MeleeSlash / slash | 最大目标数+2，并额外对第三近的目标使用主手武器进行一次造成原本40%伤害的近战攻击，并对第四近的目标使用副手武器进行一次造成原本20%伤害的近战攻击。 | PASS |
| 10 | 猎豹猛扑<br>`v04.hunter.cheetah_pounce` | move → invokeItem · main_blade → attack → invokeItem · off_blade → attack | DashStrike / slash | 副手武器攻击造成的伤害提升至35%。 | PASS |
| 11 | 双武器专精<br>`v04.hunter.dual_mastery` | 被动 equipmentTags / stats | SelfAllyAura / slash | 使用副手武器进行近战攻击时，该次攻击的近战精准+2SL。 | PASS |
| 12 | 弓箭专精<br>`v04.hunter.bow_mastery` | 被动 equipmentTag / stats / levels | SelfAllyAura / slash | 使用弓箭武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 13 | 猎手弓术<br>`v04.hunter.hunter_archery` | invokeItem · bow → attack → consumeStatus | ProjectileBeamSky / pierce | 如果目标距离你为4位置或更远，此次攻击的远程精准变为原本的120%。 | PASS |
| 14 | 猛力射击<br>`v04.hunter.power_shot` | invokeItem · bow → attack → consumeStatus → move | ProjectileBeamSky / pierce | 如果目标距离你为3位置或更近，此次攻击的伤害+2SL。 | PASS |
| 15 | 极速连射<br>`v04.hunter.rapid_volley` | invokeItem · bow → attack | ProjectileBeamSky / pierce | 可选最大目标数+2，但每次攻击现在仅造成原本40%的伤害。 | PASS |
| 16 | 鹰之眼<br>`v04.hunter.eagle_eye` | save | GroundZoneDecal / slash | 可选最大目标数+2。 | PASS |
| 17 | 弓身猛击<br>`v04.hunter.bow_bash` | invokeItem · bow → attack → save → move | MeleeSlash / blunt | 如果目标没有被击退，则你将自动后退1位。 | PASS |
| 18 | 荆棘大地<br>`v04.hunter.thorn_field` | zone | GroundZoneDecal / pierce | 产生的荆棘大地环境强度提升为1.5SL。 | PASS |
| 19 | 自然疗愈<br>`v04.hunter.natural_healing` | applyStatus | SelfAllyAura / slash | 自然疗愈持续5轮。 | PASS |
| 20 | 坚韧树肤<br>`v04.hunter.barkskin` | applyStatus | SelfAllyAura / slash | 坚韧树肤持续5轮。 | PASS |
| 21 | 穿林步<br>`v04.hunter.forest_stride` | applyStatus → removeStatus | SelfAllyAura / slash | 穿林步持续4轮。 | PASS |
| 22 | 犀牛之力<br>`v04.hunter.rhino_strength` | applyStatus | SelfAllyAura / slash | 犀牛之力状态持续5轮。 | PASS |
| 23 | 豪猪之体<br>`v04.hunter.porcupine_vigor` | applyStatus | SelfAllyAura / slash | 豪猪之体持续5轮。 | PASS |
| 24 | 豹猫之敏<br>`v04.hunter.ocelot_agility` | applyStatus | SelfAllyAura / slash | 豹猫之体持续5轮。 | PASS |
| 25 | 速生灌木<br>`v04.hunter.quick_thicket` | zone | SummonSpawn / pierce | 速生灌木丛持续5轮。 | PASS |

### 学者（24 项）

| 表行 | 中文名 / skill_code | 执行路径 | 3D 模板 / 配色 | 十级条款（原表） | 三级回归 |
|---:|---|---|---|---|---|
| 2 | 卷轴施法专精<br>`v04.scholar.scroll_mastery` | 被动 initialStatus | SelfAllyAura / arcane | 卷轴施法专精状态的强度值提升为1.5SL。 | PASS |
| 3 | 长程卷轴施法<br>`v04.scholar.long_scroll` | invokeItem · attack_scroll | ProjectileBeamSky / arcane | 卷轴的最大射程额外提高（1+0.1SL）。 | PASS |
| 4 | 广谱卷轴施法<br>`v04.scholar.broad_scroll` | invokeItem · attack_scroll | ProjectileBeamSky / arcane | 可选目标数额外增加1，卷轴的有效等级或SL变为原本的65%。 | PASS |
| 5 | 强效卷轴施法<br>`v04.scholar.potent_scroll` | invokeItem · attack_scroll | ProjectileBeamSky / arcane | 消耗的MP现在仅提高（30+2SL）%。 | PASS |
| 6 | 魔法理论实践<br>`v04.scholar.magic_theory` | 被动 initialStatus / levelStatus / fixedLevel | SelfAllyAura / arcane | 原表无独立条款 | PASS |
| 7 | 战斗理论实践<br>`v04.scholar.combat_theory` | 被动 initialStatus / levelStatus / fixedLevel | SelfAllyAura / arcane | 原表无独立条款 | PASS |
| 8 | 诵读经典<br>`v04.scholar.recite_classic` | invokeItem · book | ProjectileBeamSky / arcane | 最大射程提高（1+0.1SL）。 | PASS |
| 9 | 战斗建议<br>`v04.scholar.combat_advice` | applyStatus → adjustPractice | SelfAllyAura / arcane | 赋予的战斗建议状态值提升为0.6SL，自身战斗理论实践技能的SL降低也提高到0.6SL。 | PASS |
| 10 | 即时指点<br>`v04.scholar.instant_guidance` | applyStatus → adjustPractice | SelfAllyAura / arcane | 赋予的战斗建议状态值提升为0.6SL，自身战斗理论实践技能的SL降低也提高到0.6SL。 | PASS |
| 11 | 协助施法<br>`v04.scholar.spell_assist` | applyStatus → adjustPractice | SelfAllyAura / arcane | 协助施法的持续时间提高1轮，自身魔法理论实践技能的SL降低也提高到0.6SL。 | PASS |
| 12 | 引导魔力<br>`v04.scholar.channel_mana` | applyStatus → adjustPractice | SelfAllyAura / arcane | 引导魔力的持续时间提高1轮，自身魔法理论实践技能的SL降低也提高到0.6SL。 | PASS |
| 13 | 速阅书籍<br>`v04.scholar.speed_read` | invokeItem · book | SelfAllyAura / arcane | 如果物品效果需要抵抗，你不会自动失败，而是可以正常进行抵抗。 | PASS |
| 14 | 试探性打击<br>`v04.scholar.probing_strike` | invokeItem · weapon → attack → adjustPractice | MeleeSlash / slash | 增加的SL变为此技能SL的40%。 | PASS |
| 15 | 加速术<br>`v04.scholar.haste` | invokeItem · focus → applyStatus | SelfAllyAura / arcane | 提供的迅捷状态值提高为（1+0.1SL）点。 | PASS |
| 16 | 奥法飞弹<br>`v04.scholar.arcane_missiles` | invokeItem · focus → attack | ProjectileBeamSky / arcane | 对每个目标造成的奥法伤害+0.5SL。 | PASS |
| 17 | 坚定话语<br>`v04.scholar.steadfast_words` | invokeItem · focus → applyStatus | SelfAllyAura / arcane | 坚定话语持续5轮。 | PASS |
| 18 | 表里焕新<br>`v04.scholar.renewal` | invokeItem · focus → applyStatus | SelfAllyAura / arcane | 表里焕新持续5轮。 | PASS |
| 19 | 观察行动<br>`v04.scholar.observe` | applyStatus | ProjectileBeamSky / arcane | 赋予观察行动状态的强度值变为（2+0.1SL）。 | PASS |
| 20 | 解析战术<br>`v04.scholar.analyze_tactics` | save | ProjectileBeamSky / arcane | 解析战术状态持续5轮。 | PASS |
| 21 | 弱点发觉<br>`v04.scholar.expose_weakness` | save | ProjectileBeamSky / arcane | 弱点发觉状态额外使目标的特殊保护百分比降低5点。 | PASS |
| 22 | 破除抵抗<br>`v04.scholar.break_resistance` | save | ProjectileBeamSky / arcane | 破除抵抗状态持续5轮。 | PASS |
| 23 | 协助给药<br>`v04.scholar.administer` | invokeItem · potion → modifyStatusValue | SelfAllyAura / arcane | 可用距离扩大为不超过6位。 | PASS |
| 24 | 实验性使用<br>`v04.scholar.experimental_use` | invokeItem · consumable → modifyStatusValue | SelfAllyAura / arcane | 可用距离扩大为不超过6位。 | PASS |
| 25 | 量身定做<br>`v04.scholar.tailor` | applyStatus → consumeStatus | SelfAllyAura / arcane | 量身定做状态持续5轮。 | PASS |

## 机制与实机证据

六种模板的 M2 映射为 DashStrike 6、GroundZoneDecal 4、MeleeSlash 15、ProjectileBeamSky 19、SelfAllyAura 51、SummonSpawn 1。颜色使用 M1 的九系调色表。

| 验收对象 | 直接断言的测试 |
|---|---|
| 222 个规范 code、四张表全部行及合包校验 | `NineSheetsContain222ValidatedSkillsAndAllWorkbookRows` |
| 所有纯被动实际装备、启动及属性差值 | `EveryPurePassiveCanActivateInItsSpecifiedLoadout` |
| 不可单选与范围受伤显形 | `HiddenEnemyRejectsSingleTargetAndAreaDamageReveals` |
| 积累暗中标记、偷袭消耗一层与显形 | `CovertMarkPreservesConcealmentAndAmbushConsumesOneMark` |
| 远程偷袭的武器选择和自身标记 | `RangedAmbushUsesSelectedPistolAndMarksTheAttacker` |
| 纯净之视抵抗与显形标记 | `PureSightRevealsAndMarksOnlyConcealedTargets` |
| 盾击调用装备、防御反应消耗 | `PaladinShieldBashActuallyRollsTheEquippedBlockReaction` |
| 神圣斩击的分段伤害、邪恶/亡灵限制 | `HolyStrikeSplitsDamageAndBanishmentRequiresCorrectTags` |
| 十级净化与一次性复起 | `LightFavorCleansesAtTenAndUndyingSoulWorksOnlyOnce` |
| 光环跟随、离开、重伤失效 | `GuardianAuraFollowsCasterStopsAtEdgeAndFallsWithOwner` |
| 双持与响应猎人标记 | `OffhandUsesSeparateWeaponAndArcherySpendsMark` |
| 陷阱进入和离开都触发环境抵抗 | `CrossingThornsInEitherDirectionSavesAgainstTheCaster` |
| 灌木闪避与火焰破坏 | `FireInsideThicketDestroysItsEvasionAura` |
| 卷轴距离、范围内实际命中数量、内层威力和 MP | `ScrollModifiersReachTargetsInnerPowerAndMp` |
| 选卷轴与药水重定向 | `ScholarCanChooseSecondScrollAndRedirectSelfPotionToAlly` |
| 实验物品伤害与负面状态期限 | `ExperimentalItemHalvesDamageAndCapsOnlyItsDebuff` |
| 速阅随机典籍与十级抵抗恢复 | `SpeedReadingUsesBattleRngAndRestoresNormalSavesAtTen` |
| 典籍理论增长、支援消耗与战斗重置 | `BooksGrowFractionalTheoryAndAdviceSpendsItForThisBattle` |
| 四职业进入演武、等级、分页、实际模板和交还控制权 | `FourM2ClassesPlayAndReturnControl` |

BattleGym 通过 Editor 菜单 API 验证，重复执行后场景内容一致，并对全部场景节点检查 Missing Script。Play Mode 在猎人 SL 10 施放荆棘大地时保存截图，包含八职业演武条、技能分页和场地法阵。图片为 1600 × 900，像素检查覆盖 HUD 可见度、场地亮度与颜色差异。实测 8,061 种 RGB 像素值，81.25% 的像素 RGB 分量和超过 70。截图路径为 `VerificationRenders/BattleGym/03_BattleGym_V04_M2.png`，该目录受项目 Git 忽略规则管理。

## 工作区变更文件

以下列出实际交付文件，包含新资源的 Unity 导入元数据。

- `Assets/_Project/CombatData/Scenes/BattleGym.unity`
- `Assets/_Project/CombatData/V04Roster/Resources/V04Roster/Roster.json`
- `Assets/_Project/CombatData/reports/M2_V04_EditMode.xml`
- `Assets/_Project/CombatData/reports/M2_V04_EditMode.xml.meta`
- `Assets/_Project/CombatData/reports/M2_v04_skills_audit.md`
- `Assets/_Project/CombatData/reports/M2_v04_skills_audit.md.meta`
- `Assets/_Project/Scripts/Editor/CombatData/BattleGymBuilder.cs`
- `Assets/_Project/Scripts/Editor/CombatData/compile_v04.py`
- `Assets/_Project/Scripts/Editor/CombatData/compile_v04_m2.py`
- `Assets/_Project/Scripts/Editor/CombatData/compile_v04_m2.py.meta`
- `Assets/_Project/Scripts/Editor/CombatData/v04_dsl.py`
- `Assets/_Project/Scripts/Editor/CombatData/v04_dsl.py.meta`
- `Assets/_Project/Scripts/Runtime/BattleCore/Content/PackValidator.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Content/RosterExpansion.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Content/RosterValidator.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Model/BattleState.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/BattleOps.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/Expr.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/ExtraOps.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/RosterOps.cs`
- `Assets/_Project/Scripts/Runtime/BattleCore/Spatial/EnvironmentZones.cs`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleEventSequencer.cs`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleGym.cs`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleUnitView.cs`
- `Assets/_Project/Tests/EditMode/BattleCore/M2RosterTests.cs`
- `Assets/_Project/Tests/EditMode/BattleCore/M2RosterTests.cs.meta`
- `Assets/_Project/Tests/EditMode/BattleCore/RosterMechanismTests.cs`
- `Assets/_Project/Tests/EditMode/BattleUnity/BattleGymPlayTests.cs`
- `Assets/_Project/Tests/EditMode/BattleUnity/V04GymPlayTests.cs`
- `VerificationRenders/BattleGym/03_BattleGym_V04_M2.png`

## 实现定位

实现基于 `c34bf57`，下列行号指向本次未提交的工作区版本。

- `Assets/_Project/Scripts/Editor/CombatData/compile_v04.py:5` · `def read_sheets`
- `Assets/_Project/Scripts/Editor/CombatData/compile_v04_m2.py:97` · `def build`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/BattleOps.cs:39` · `PreviewResult Plan`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/ExtraOps.cs:63` · `void ExtraOp`
- `Assets/_Project/Scripts/Runtime/BattleCore/Rules/RosterOps.cs:114` · `void RosterOp`
- `Assets/_Project/Scripts/Runtime/BattleCore/Content/RosterExpansion.cs:118` · `internal double EffectiveLevel`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleGym.cs:111` · `public void Restart`
- `Assets/_Project/Scripts/Runtime/BattleUnity/BattleUnitView.cs:92` · `void LateUpdate`
- `Assets/_Project/Scripts/Editor/CombatData/BattleGymBuilder.cs:129` · `public static void VerifyMenu`

引擎入口为 `BattleEngine.Plan`、`Steps`、`ExtraOp`、`RosterOp` 与 `UnitState.EffectiveLevel`。表现层入口为 `BattleGym.Restart`、`BattleEventSequencer.SyncZones` 和 `BattleUnitView.LateUpdate`。以上新增实现均为工作区未提交修改。
