# 《罪孽》V0.4 全技能工程 · M1 验收

Unity 6000.0.84f1 LTS，Windows，URP 17。EditMode 全量 281 项通过，失败 0，跳过 0，原 127 个用例按 NUnit 完整名称逐项核对。两组 BattleGym 用例实际进入 Play Mode。[完整测试 XML](M1_V04_EditMode.xml)。

五表共 126 个唯一英文代码。99 项可施放，其中 7 项兼有常驻规则。另有 27 项纯被动。逐技能用例对每个主动在 SL 1、10、20 各施放至少一次，通过预览、结算及物品调用断言。纯被动另有逐个换装、选系、激活和属性差值检查。

| 工作表 | 技能 | 可施放 | 其中兼有被动 | 纯被动 | 表内列有 10 级条款 |
|---|---:|---:|---:|---:|---:|
| 通用技能表 | 12 | 12 | 2 | 0 | 0 |
| 战士技能表 | 35 | 21 | 5 | 14 | 32 |
| 法师技能表 | 30 | 28 | 0 | 2 | 30 |
| 牧师技能表 | 27 | 21 | 0 | 6 | 27 |
| 射手技能表 | 22 | 17 | 0 | 5 | 22 |

## 数据与裁定

生成器按工作簿关系定位 Sheet，以每张表第 1 行的列名对齐单元格，以中文技能名查英文代码，检查行数及名称集合。资产保留原始表名、Excel 行号、中文描述、调用槽位、动作与主副属性。执行生成器时可将只读工作簿路径作为第一个参数。[独立扩展包](../V04Roster/Resources/V04Roster/Roster.json)。

1. 面板 SL 支持 1、10、20。技能默认 1 级。公式和步骤条件读取有效等级，支持 SL 别名与阈值表达式。专精按对应武器标签与攻击类别计算，可保留小数。已施放的状态与法阵保存施放时的等级或强度。
2. 五表中 111 行明列 10 级效果。通用 12 行和战士的三条攻势声明沿用各自原式。五表没有独立的 20 级条款。SL 20 继续触发已满足的阈值，并按公式成长。另有合成用例验证独立 20 级条件。
3. 复苏卷轴由「使用卷轴」调用，清除濒死并恢复 25% 最大 HP 加 SL。护盾符石由「使用口袋物品」调用，提供 8 + SL 临时 HP。两者属于演武起始物品，126 行技能计数保持原表口径。
4. 「圣光护佑」的目标类型列填写敌人，正文指定盟友，按正文落地。「传送术」按正文选位置。射手表末段缺失的敌我类型按正文补齐。「撼地盾击」未写动作成本，采用一个主要动作。未列具体时长的普通增益采用 3 轮。四个职业的演武面板统一为 250 HP、300 MP。
5. 未给完整数值公式的普通攻击按伤害主副属性 2∶1 加权，叠加武器面板与有效 SL。明确给出固定 SL 伤害的技能使用独立基数。HP、MP 和动作结算取整。四系负面检定由防守方抵抗、来源负面精准和调整项计算。基础通过率 50%，范围 5%–95%。全程使用引擎种子。

## 连续空间与目标合同

1 位或 1 格换算为 1.5 m。场地刻线本身间隔 1 m。核心保存三维坐标，足底投影在 XZ 平面判定覆盖，射线使用场景中的三维障碍和轨迹，走路沿导航路径累计米数。单点攻击按碰撞半径间的边缘距离验射程。

| 形状 | 选择方法 |
|---|---|
| Single / Melee | 指向一个单位，自身、盟友、敌方或濒死资格由技能限定 |
| Circle | 地面锚点或施法者脚下，通常半径为 1.5 × √最大位置数 m，法阵可指定独立半径。圈内按离瞄点距离、稳定 ID 及目标上限截取 |
| Cone | 施法者朝瞄点的 105° 扇形，长度取有效射程 |
| Capsule | 沿瞄准方向的贯穿通道，宽 1.5 m，长度随射程增加，在遮挡处截断 |
| Chain | 首目标使用技能射程，此后在 4.5 m 内按距离选择未命中的候选，弹匣技能再按当前强度限制数量 |

多点法阵先用瞄点，再从圈内候选位置取互异中心，最多取表内位置数。选点与单位上限分别记录。地表仍由原七种 SurfaceKind 和反应链处理，法阵记录另存于 SurfaceGraph。交互环境按空间覆盖和等级裁决，非交互法阵可与地表及其他法阵共存。奥法爆破在创建回合之后第 2 次回合开始阶段触发，强度、伤害、魔法豁免与径向击退分别结算。

## 演出与操作

打开 BattleGym，进入 Play Mode 后点顶部模式切换，选择职业、SL 和页码。每页六槽。点击「逐项试演被动」会以匹配装备重新开局，牧师互斥流派随被动试演切换。补给按钮按当时上限恢复 MP、行动、弹匣与限次物品。倒地盟友可作为复苏卷轴目标。法阵数字为剩余轮数。

| 配方 | 分配技能 | 演出 |
|---|---:|---|
| MeleeSlash | 12 | 斩击弧、多段、旋风横扫与钝击冲击圈 |
| ProjectileBeamSky | 29 | 直射、抛物线、追踪飞弹、贯穿光束与天降光束 |
| SelfAllyAura | 67 | 治疗光柱、复苏金环、护盾球与弹匣蓄能 |
| GroundZoneDecal | 10 | 地面双环、符纹、回合倒计时与到期波纹 |
| SummonSpawn | 1 | 召唤轮廓、立柱与实体障碍 |
| DashStrike | 7 | 路径残影、角色位移、落点挥击与瞬移 |

配色覆盖挥砍、穿刺、钝击、火焰、寒冰、雷电、奥法、神圣和暗影。所有配方复用既有注册表材质及粒子接口。Play Mode 代表用例实播六套模板并等待控制权返回，原四职业用例另播完 16 个技能。截图来自实时相机与 UI Toolkit 合成，已检验 UI Alpha、亮度和采样颜色数。[BattleGym 实机截图 · 1600 × 900](../../../../VerificationRenders/BattleGym/02_BattleGym_V04_M1.png)。

## 逐技能核查

每行对应 XML 中的 Roster_ 加完整英文代码。表内列出的 10 级变化来自该行原文。独立机制测试和 Play Mode 用例见后文。

### 通用技能表

| 行 | 中文名 / 英文代码 | 使用方式 | 形状 / 基础射程 | 3D 模板 | 10 级条款 | 门禁 |
|---:|---|---|---|---|---|---|
| 2 | 近战武器攻击 · `v04.common.melee_attack` | 主动 | Melee / 9 m | MeleeSlash | 沿用原式 | PASS |
| 3 | 远程武器攻击 · `v04.common.ranged_attack` | 主动 | Single / 18 m | ProjectileBeamSky | 沿用原式 | PASS |
| 4 | 徒手打击 · `v04.common.unarmed` | 主动 | Melee / 3 m | MeleeSlash | 沿用原式 | PASS |
| 5 | 移动 · `v04.common.move` | 主动 | Circle / 6 m | DashStrike | 沿用原式 | PASS |
| 6 | 使用药水 · `v04.common.potion` | 主动 | Single / 1.5 m | SelfAllyAura | 沿用原式 | PASS |
| 7 | 使用卷轴 · `v04.common.scroll` | 主动 | Single / 12 m | SelfAllyAura | 沿用原式 | PASS |
| 8 | 使用口袋物品 · `v04.common.pocket` | 主动 | Single / 1.5 m | SelfAllyAura | 沿用原式 | PASS |
| 9 | 结束回合 · `v04.common.end_turn` | 主动 | Single / 1.5 m | SelfAllyAura | 沿用原式 | PASS |
| 10 | 结束快速阶段 · `v04.common.end_fast` | 主动 | Single / 1.5 m | SelfAllyAura | 沿用原式 | PASS |
| 11 | 结束慢速阶段 · `v04.common.end_slow` | 主动 | Single / 1.5 m | SelfAllyAura | 沿用原式 | PASS |
| 12 | 战斗警戒 · `v04.common.vigilance` | 主动＋被动 | Single / 1.5 m | SelfAllyAura | 沿用原式 | PASS |
| 13 | 考量环境 · `v04.common.survey` | 主动＋被动 | Single / 1.5 m | SelfAllyAura | 沿用原式 | PASS |

### 战士技能表

| 行 | 中文名 / 英文代码 | 使用方式 | 形状 / 基础射程 | 3D 模板 | 10 级条款 | 门禁 |
|---:|---|---|---|---|---|---|
| 2 | 多重攻击 · `v04.warrior.multi_attack` | 主动 | Melee / 6 m | MeleeSlash | 每次攻击造成的伤害从原本的65%变为75%。 | PASS |
| 3 | 旋风斩 · `v04.warrior.whirlwind` | 主动 | Circle / 6 m | MeleeSlash | 最大可选目标数+2。 | PASS |
| 4 | 猛力一击 · `v04.warrior.mighty_blow` | 主动 | Melee / 6 m | MeleeSlash | 此动作伤害额外+5%。 | PASS |
| 5 | 勇猛冲锋 · `v04.warrior.charge` | 主动 | Melee / 12 m | DashStrike | 此动作造成的伤害变为原本的110%。 | PASS |
| 6 | 猛力蓄能 · `v04.warrior.power_charge` | 主动 | Single / 1.5 m | SelfAllyAura | 猛力蓄能状态的持续时间延长1轮，但依然仅起效1次。 | PASS |
| 7 | 精准蓄能 · `v04.warrior.precision_charge` | 主动 | Single / 1.5 m | SelfAllyAura | 精准蓄能状态的持续时间延长1轮，但依然仅起效1次。 | PASS |
| 8 | 锋锐蓄能 · `v04.warrior.keen_charge` | 主动 | Single / 1.5 m | SelfAllyAura | 锋锐蓄能使暴击率提高2%而非1%。 | PASS |
| 9 | 剑术专精 · `v04.warrior.sword_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用剑类武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 10 | 重型近战专精 · `v04.warrior.heavy_melee_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用重型近战武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 11 | 斧类专精 · `v04.warrior.axe_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用斧类武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 12 | 锤类专精 · `v04.warrior.hammer_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用锤类武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 13 | 长武器专精 · `v04.warrior.polearm_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用长武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 14 | 战士坚韧 · `v04.warrior.toughness` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 战士的挥砍、钝击、穿刺防御力+5%。 | PASS |
| 15 | 盾牌专精 · `v04.warrior.shield_mastery` | 主动＋被动 | Melee / 9 m | MeleeSlash | 使用盾牌进行盾牌猛击动作造成的伤害+25%。 | PASS |
| 16 | 重型盾牌专精 · `v04.warrior.heavy_shield_mastery` | 主动＋被动 | Melee / 9 m | MeleeSlash | 装备重型盾牌时，获得+5%的火焰、雷电、寒冰伤害抗性。 | PASS |
| 17 | 轻甲专精 · `v04.warrior.light_armor` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 穿戴轻甲时，移动动作可以移动的最大距离+1。 | PASS |
| 18 | 重甲专精 · `v04.warrior.heavy_armor` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 穿戴重甲时，获得+5%的钝击、穿刺、挥砍伤害抗性。 | PASS |
| 19 | 反击预备 · `v04.warrior.riposte_guard` | 主动 | Single / 1.5 m | SelfAllyAura | 反击预备状态持续3轮。 | PASS |
| 20 | 防御姿态 · `v04.warrior.defensive_stance` | 主动 | Single / 1.5 m | SelfAllyAura | 防御姿态还会额外提供对雷电、火焰和寒冰伤害的防御力+2SL。 | PASS |
| 21 | 恐惧打击 · `v04.warrior.fear_strike` | 主动 | Melee / 9 m | MeleeSlash | 目标抵抗失败陷入的恐惧状态将持续0.2SL轮。 | PASS |
| 22 | 破胆怒吼 · `v04.warrior.demoralize` | 主动 | Cone / 12 m | MeleeSlash | 最大目标数+2。 | PASS |
| 23 | 惧怖连击 · `v04.warrior.dread_combo` | 主动 | Melee / 9 m | MeleeSlash | 因恐惧状态附加的额外攻击造成原本伤害的75%而非50%。 | PASS |
| 24 | 恐怖冲撞 · `v04.warrior.terror_rush` | 主动 | Melee / 12 m | DashStrike | 此动作迫使目标进行身体负面抵抗时，你在身体负面精准上获得+2SL。 | PASS |
| 25 | 恐惧之源 · `v04.warrior.fear_source` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 你创造的恐惧状态持续时间延长0.1SL轮。 | PASS |
| 26 | 进攻姿态 · `v04.warrior.offensive_stance` | 主动 | Single / 1.5 m | SelfAllyAura | 攻击姿态还会额外提供心理、魔法、身体负面精准+2SL，也会使火焰、雷电、寒冰、奥法防御力-SL。 | PASS |
| 27 | 撼地盾击 · `v04.warrior.seismic_bash` | 主动 | Circle / 12 m | DashStrike | 豁免失败的目标会被击退2位。 | PASS |
| 28 | 受身抵挡 · `v04.warrior.roll_with_blow` | 主动 | Single / 1.5 m | SelfAllyAura | 受身抵挡姿态现在会在被攻击命中时后退3位，使攻击造成的伤害-20%。 | PASS |
| 29 | 浴血斗士 · `v04.warrior.bloodied_fighter` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 浴血斗士还会使你在因伤害而将HP降低至0时，强制保持HP为1。此效果生效后，浴血战士状态会自动结束。 | PASS |
| 30 | 弓箭专精 · `v04.warrior.bow_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用弓箭武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 31 | 火器专精 · `v04.warrior.firearm_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用火器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 32 | 投掷专精 · `v04.warrior.throwing_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用投掷武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 33 | 近战格挡 · `v04.warrior.melee_parry` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 近战闪避额外+SL。 | PASS |
| 34 | 准备攻势 · `v04.warrior.ready_offense` | 主动＋被动 | Single / 1.5 m | SelfAllyAura | 沿用原式 | PASS |
| 35 | 厚重攻势 · `v04.warrior.heavy_offense` | 主动＋被动 | Single / 1.5 m | SelfAllyAura | 沿用原式 | PASS |
| 36 | 等待攻势 · `v04.warrior.waiting_offense` | 主动＋被动 | Single / 1.5 m | SelfAllyAura | 沿用原式 | PASS |

### 法师技能表

| 行 | 中文名 / 英文代码 | 使用方式 | 形状 / 基础射程 | 3D 模板 | 10 级条款 | 门禁 |
|---:|---|---|---|---|---|---|
| 2 | 法杖专精 · `v04.mage.staff_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用法杖进行魔法攻击时，将此技能SL的25%加到攻击技能的SL上。 | PASS |
| 3 | 法典专精 · `v04.mage.codex_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用法典进行魔法攻击时，将此技能SL的25%加到攻击技能的SL上。 | PASS |
| 4 | 法杖挥击 · `v04.mage.staff_strike` | 主动 | Single / 3 m | MeleeSlash | 此次攻击造成4SL点钝击伤害。 | PASS |
| 5 | 奥法飞弹 · `v04.mage.arcane_missiles` | 主动 | Chain / 18 m | ProjectileBeamSky | 对每个目标造成的奥法伤害+0.5SL。 | PASS |
| 6 | 奥法长枪 · `v04.mage.arcane_lance` | 主动 | Capsule / 15 m | ProjectileBeamSky | 此攻击射程+2。 | PASS |
| 7 | 奥法刻纹 · `v04.mage.arcane_inscription` | 主动 | Circle / 1.5 m | GroundZoneDecal | 奥法刻纹环境持续5轮。 | PASS |
| 8 | 魔弹领域 · `v04.mage.missile_domain` | 主动 | Circle / 1.5 m | GroundZoneDecal | 魔弹领域环境强度变为1.25SL。 | PASS |
| 9 | 奥法爆破 · `v04.mage.arcane_blast` | 主动 | Circle / 9 m | GroundZoneDecal | 抵抗失败者还会额外受到2倍强度值的奥法伤害。 | PASS |
| 10 | 高等加速术 · `v04.mage.greater_haste` | 主动 | Single / 12 m | SelfAllyAura | 赋予的高等迅捷状态值变为2。 | PASS |
| 11 | 群体加速术 · `v04.mage.mass_haste` | 主动 | Circle / 12 m | SelfAllyAura | 最大目标数+2。 | PASS |
| 12 | 冰晶之地 · `v04.mage.frost_ground` | 主动 | Circle / 1.5 m | GroundZoneDecal | 冰晶之地持续5轮。 | PASS |
| 13 | 寒冰箭 · `v04.mage.ice_arrow` | 主动 | Single / 15 m | ProjectileBeamSky | 失败目标获得的冻结状态强度为2。 | PASS |
| 14 | 寒冰长枪 · `v04.mage.ice_lance` | 主动 | Single / 15 m | ProjectileBeamSky | 失败目标获得的冻结状态强度为4。 | PASS |
| 15 | 冰晶墙 · `v04.mage.ice_wall` | 主动 | Circle / 12 m | SummonSpawn | 冰晶墙的强度提升为1.5SL。冰晶墙召唤物持续存在5轮。 | PASS |
| 16 | 冰晶护甲 · `v04.mage.ice_armor` | 主动 | Single / 12 m | SelfAllyAura | 冰晶护甲状态现在还会使目标免疫冻结状态，且持续5轮。 | PASS |
| 17 | 冰晶剑 · `v04.mage.ice_sword` | 主动 | Single / 12 m | SelfAllyAura | 冰晶剑状态还会使目标命中的近战攻击造成强度为1的冻结状态，且持续5轮。 | PASS |
| 18 | 冻雨 · `v04.mage.freezing_rain` | 主动 | Circle / 12 m | ProjectileBeamSky | 造成的寒冰伤害提高为原本伤害的40%，且失败获得强度为2的冻结状态。 | PASS |
| 19 | 暴风雪 · `v04.mage.blizzard` | 主动 | Circle / 15 m | ProjectileBeamSky | 暴风雪还会迫使目标进行魔法负面抵抗，失败则获得禁足状态，持续1轮。 | PASS |
| 20 | 烈焰之地 · `v04.mage.flame_ground` | 主动 | Circle / 1.5 m | GroundZoneDecal | 烈焰之地的范围扩大到自身及邻接2位，而非1位。 | PASS |
| 21 | 火球术 · `v04.mage.fireball` | 主动 | Circle / 18 m | ProjectileBeamSky | 火球术射程增加2，最大可选目标数增加1。 | PASS |
| 22 | 爆发火焰 · `v04.mage.flame_burst` | 主动 | Circle / 6 m | ProjectileBeamSky | 造成的火焰伤害提高10%，对自身造成的燃烧状态强度变为6。 | PASS |
| 23 | 烈焰斗篷 · `v04.mage.flame_cloak` | 主动 | Single / 12 m | SelfAllyAura | 当目标拥有燃烧状态时，烈焰斗篷的强度值会提高等同于自身燃烧状态值的数值。 | PASS |
| 24 | 火焰剑 · `v04.mage.flame_sword` | 主动 | Single / 12 m | SelfAllyAura | 火焰剑在存在的每一轮都会对目标自身造成强度为2的燃烧状态。 | PASS |
| 25 | 地幔岩浆 · `v04.mage.mantle_magma` | 主动 | Circle / 15 m | ProjectileBeamSky | 地幔岩浆的范围扩大2，最大目标数+1。 | PASS |
| 26 | 转运术 · `v04.mage.fortune` | 主动 | Single / 12 m | SelfAllyAura | 赋予的转运术强度提升为2。 | PASS |
| 27 | 传送术 · `v04.mage.teleport` | 主动 | Circle / 12 m | DashStrike | 传送射程+2。 | PASS |
| 28 | 互换位置 · `v04.mage.swap` | 主动 | Single / 12 m | DashStrike | 互换位置射程+2。 | PASS |
| 29 | 镜影术 · `v04.mage.mirror_image` | 主动 | Single / 12 m | SelfAllyAura | 镜影术最大持续5轮。 | PASS |
| 30 | 心智明晰 · `v04.mage.clarity` | 主动 | Single / 12 m | SelfAllyAura | 心智明细持续5轮。 | PASS |
| 31 | 非凡感知 · `v04.mage.perception` | 主动 | Single / 12 m | SelfAllyAura | 非凡感知持续5轮。 | PASS |

### 牧师技能表

| 行 | 中文名 / 英文代码 | 使用方式 | 形状 / 基础射程 | 3D 模板 | 10 级条款 | 门禁 |
|---:|---|---|---|---|---|---|
| 2 | 护符专精 · `v04.cleric.amulet_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用护符进行魔法攻击时，将此技能SL的25%加到攻击技能的SL上。 | PASS |
| 3 | 法杖专精 · `v04.cleric.staff_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用法杖进行魔法攻击时，将此技能SL的25%加到攻击技能的SL上。 | PASS |
| 4 | 治疗术 · `v04.cleric.heal` | 主动 | Single / 12 m | SelfAllyAura | 目标额外恢复2SL点HP。 | PASS |
| 5 | 群体治疗术 · `v04.cleric.mass_heal` | 主动 | Circle / 9 m | SelfAllyAura | 所有目标额外恢复0.5SL点HP。 | PASS |
| 6 | 快速治疗术 · `v04.cleric.quick_heal` | 主动 | Single / 6 m | SelfAllyAura | 目标额外恢复当前HP上限的2%点HP。 | PASS |
| 7 | 生命力涌现 · `v04.cleric.life_surge` | 主动 | Circle / 9 m | SelfAllyAura | 提供的生命力涌现强度值提高为1.5SL。 | PASS |
| 8 | 复原术 · `v04.cleric.restore` | 主动 | Single / 9 m | SelfAllyAura | 试图移除的负面状态等级每比你的等级低1，你移除它的概率就提高1%，最高提升至95%。 | PASS |
| 9 | 圣光审判 · `v04.cleric.holy_judgment` | 主动 | Single / 15 m | ProjectileBeamSky | 额外造成SL点神圣伤害。 | PASS |
| 10 | 圣光护佑 · `v04.cleric.holy_ward` | 主动 | Single / 12 m | SelfAllyAura | 圣光护佑持续5轮。 | PASS |
| 11 | 光亮术 · `v04.cleric.light` | 主动 | Circle / 18 m | GroundZoneDecal | 光亮环境范围扩大2。 | PASS |
| 12 | 烈阳圣光 · `v04.cleric.sunlight` | 主动 | Circle / 18 m | GroundZoneDecal | 提供的烈阳圣光环境强度值提高为1.5SL。 | PASS |
| 13 | 光辉披风 · `v04.cleric.radiant_cloak` | 主动 | Single / 12 m | SelfAllyAura | 光辉披风还会使目标的HP自然恢复提高5点。 | PASS |
| 14 | 闪光尘 · `v04.cleric.glitterdust` | 主动 | Circle / 18 m | ProjectileBeamSky | 闪光尘状态持续5轮。 | PASS |
| 15 | 光辉存在 · `v04.cleric.radiant_presence` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 自身所有光辉系技能SL额外+5。 | PASS |
| 16 | 黑暗缠绕 · `v04.cleric.dark_bind` | 主动 | Single / 15 m | ProjectileBeamSky | 如果目标带有神圣特征，额外造成SL点暗影伤害。 | PASS |
| 17 | 黑暗术 · `v04.cleric.darkness` | 主动 | Circle / 18 m | GroundZoneDecal | 黑暗环境范围扩大2。 | PASS |
| 18 | 冰冷黑暗 · `v04.cleric.cold_darkness` | 主动 | Circle / 18 m | GroundZoneDecal | 提供的冰冷黑暗环境强度值提高为1.5SL。 | PASS |
| 19 | 黑暗意志 · `v04.cleric.dark_will` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | HP低于5%的盟友也会被计入黑暗意志的重伤队友计数。 | PASS |
| 20 | 邪恶扭转 · `v04.cleric.evil_twist` | 主动 | Single / 15 m | ProjectileBeamSky | 射程+4。 | PASS |
| 21 | 诡异治疗 · `v04.cleric.uncanny_heal` | 主动 | Single / 12 m | SelfAllyAura | 最大恢复量提升为HP上限的75%，抵抗失败获得的流血状态强度值变为SL。 | PASS |
| 22 | 暗影披风 · `v04.cleric.shadow_cloak` | 主动 | Single / 12 m | SelfAllyAura | 暗影披风状态提供的潜行状态现在持续3轮。 | PASS |
| 23 | 黯蚀术 · `v04.cleric.erosion` | 主动 | Single / 15 m | ProjectileBeamSky | 暗影伤害提升为原本伤害的75%。 | PASS |
| 24 | 群体黯蚀术 · `v04.cleric.mass_erosion` | 主动 | Circle / 15 m | ProjectileBeamSky | 暗影伤害提升为原本伤害的40%。 | PASS |
| 25 | 恒久黯蚀 · `v04.cleric.lasting_erosion` | 主动 | Single / 15 m | ProjectileBeamSky | 如果目标已有黯蚀状态，则此次抵抗中自身的魔法负面精准+2SL。 | PASS |
| 26 | 诅咒术 · `v04.cleric.curse` | 主动 | Single / 15 m | ProjectileBeamSky | 如果目标已有黯蚀状态，使其随机1个负面状态的持续时间提高5轮而非2轮。 | PASS |
| 27 | 黑暗存在 · `v04.cleric.dark_presence` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 自身所有暗影系技能SL额外+5。 | PASS |
| 28 | 锤类专精 · `v04.cleric.hammer_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用锤类武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |

### 射手技能表

| 行 | 中文名 / 英文代码 | 使用方式 | 形状 / 基础射程 | 3D 模板 | 10 级条款 | 门禁 |
|---:|---|---|---|---|---|---|
| 2 | 火器专精 · `v04.marksman.firearm_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用火枪武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 3 | 手枪专精 · `v04.marksman.pistol_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用手枪类武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 4 | 重火力专精 · `v04.marksman.heavy_fire_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用重火力武器攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 5 | 投掷专精 · `v04.marksman.throwing_mastery` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 使用投掷武器进行攻击时，此技能SL的25%加到攻击所使用的SL上。 | PASS |
| 6 | 改装弹匣 · `v04.marksman.magazine` | 常驻被动 | 随装备或规则生效 | SelfAllyAura | 改装弹匣强度值上限提升为（4+0.1SL）。 | PASS |
| 7 | 弹匣速射 · `v04.marksman.magazine_shot` | 主动 | Single / 15 m | ProjectileBeamSky | 此攻击造成原本80%而非75%的伤害。 | PASS |
| 8 | 快速装弹 · `v04.marksman.quick_reload` | 主动 | Single / 1.5 m | SelfAllyAura | 提高的强度值变为（2+0.1SL）点，最高为4。 | PASS |
| 9 | 超载速装 · `v04.marksman.overload_reload` | 主动 | Single / 1.5 m | SelfAllyAura | 强度值+4变为强度值+5，此战斗中强度值上限-2变为-3。 | PASS |
| 10 | 快手速射 · `v04.marksman.quick_draw` | 主动 | Chain / 12 m | ProjectileBeamSky | 额外攻击的伤害变为原本的60%。 | PASS |
| 11 | 枪柄打击 · `v04.marksman.gun_bash` | 主动 | Single / 3 m | MeleeSlash | 目标抵抗失败时击退2位。 | PASS |
| 12 | 屏息瞄准 · `v04.marksman.steady_aim` | 主动 | Single / 15 m | ProjectileBeamSky | 远程精准额外+1SL。 | PASS |
| 13 | 瞄准 · `v04.marksman.aim` | 主动 | Single / 15 m | ProjectileBeamSky | 远程精准额外+1SL。 | PASS |
| 14 | 弱点狙击 · `v04.marksman.weakpoint_shot` | 主动 | Single / 15 m | ProjectileBeamSky | 此攻击远程精准+SL。 | PASS |
| 15 | 破防狙击 · `v04.marksman.armor_piercer` | 主动 | Single / 15 m | ProjectileBeamSky | 破防状态强度值+SL。 | PASS |
| 16 | 狙击手隐匿 · `v04.marksman.sniper_hide` | 主动 | Single / 1.5 m | SelfAllyAura | 狙击手隐匿的状态值每回合自动+10而非5。 | PASS |
| 17 | 远程狙击 · `v04.marksman.long_shot` | 主动 | Single / 21 m | ProjectileBeamSky | 射程+4。 | PASS |
| 18 | 隐匿狙击 · `v04.marksman.hidden_shot` | 主动 | Single / 12 m | ProjectileBeamSky | 此动作的暴击率提高5%，消耗标记后，此动作暴击倍率提高1倍。 | PASS |
| 19 | 照明弹 · `v04.marksman.flare` | 主动 | Circle / 18 m | ProjectileBeamSky | 照明弹还会在其范围内所有地面上创建持续1轮的光亮环境。 | PASS |
| 20 | 闪光弹 · `v04.marksman.flashbang` | 主动 | Circle / 18 m | ProjectileBeamSky | 最大目标数+2。 | PASS |
| 21 | 烟雾弹 · `v04.marksman.smoke` | 主动 | Circle / 18 m | GroundZoneDecal | 烟雾弹造成的烟雾环境强度变为1.5SL。 | PASS |
| 22 | 近身快射 · `v04.marksman.close_shot` | 主动 | Single / 6 m | ProjectileBeamSky | 造成原本55%而非50%的伤害。 | PASS |
| 23 | 突进射击 · `v04.marksman.advancing_shot` | 主动 | Single / 9 m | DashStrike | 额外造成5%伤害。 | PASS |

## M2–M4 可复用原语

| 模块 | 已验证入口或用例 |
|---|---|
| 扩展表合并、等级、专精 | FiveSheetsAndCoexistence、EveryPurePassiveCanActivateInItsSpecifiedLoadout、LevelTwentyConditionAndAliasesWorkThroughTheActionInterpreter |
| 物品嵌套、使用次数、临时触发 | NestedItemUseProjectsAndConsumesBothSupplies、ATemporaryItemTriggerLivesOnlyInsideItsOwnSkill、EquippedItemResolvesBySlotAndTag |
| 复苏、群疗、临时 HP、装备反应 | InscriptionDiscountAndRevivalResolve、HealRankFormulaAndDashOrder、PotionAndShieldRestoreResourcesAndSeparateTemporaryHitPoints、DefenseReactionConsumesOnePointAndChangesResolution |
| 精度、暴击、多段、四系豁免 | EachMissileHitsAndMultiattackRollsTwice、TypedResistanceUsesItsCorrespondingAttribute |
| 蓄能、弹匣、移动后攻击 | MagazineCostsOneAndRefillRestoresCapacity、ZoneAddsSpellDamageAndChargeBuffExpiresAfterOneRoll、HealRankFormulaAndDashOrder |
| 环境、法阵与召唤 | DelayedBlastFiresExactlyTwoRoundsLater、HigherEnvironmentOverwritesAndIndependentAurasCoexist、冰晶墙逐技能用例及实机召唤 |
| 技能栏、导演条和演出交还 | FourRosterClassesCastAndReturnControl、FourOriginsPresentAllSixteenSkillsAndReturnControl |

## 实现依据与边界

接手时共享分支位于 d4c326f，已有其他模块的待提交文件。执行期间共享分支前移至 ff4f0fe7edef，其中包含 RosterExpansion.cs 的早期版本。本次验收对应 ff4f0fe7edef 上的最终工作树，本轮未执行 Git 提交。以下位置指向实测源码。

- RosterExpansion.Select，[Scripts/Runtime/BattleCore/Content/RosterExpansion.cs](../../Scripts/Runtime/BattleCore/Content/RosterExpansion.cs)，第 12 行。
- UnitState.EffectiveLevel，[Scripts/Runtime/BattleCore/Content/RosterExpansion.cs](../../Scripts/Runtime/BattleCore/Content/RosterExpansion.cs)，第 82 行。
- BattleEngine.Attack，[Scripts/Runtime/BattleCore/Rules/BattleOps.cs](../../Scripts/Runtime/BattleCore/Rules/BattleOps.cs)，第 281 行。
- BattleEngine.TickZones，[Scripts/Runtime/BattleCore/Rules/RosterOps.cs](../../Scripts/Runtime/BattleCore/Rules/RosterOps.cs)，第 46 行。
- PresentationRecipe.Play，[Scripts/Runtime/BattleUnity/PresentationRecipe.cs](../../Scripts/Runtime/BattleUnity/PresentationRecipe.cs)，第 48 行。
- BattleGym.Restart，[Scripts/Runtime/BattleUnity/BattleGym.cs](../../Scripts/Runtime/BattleUnity/BattleGym.cs)，第 97 行。
- BattleGymBuilder.VerifyMenu，[Scripts/Editor/CombatData/BattleGymBuilder.cs](../../Scripts/Editor/CombatData/BattleGymBuilder.cs)，第 126 行。

Mortis 只读参考基线 a9314eb74e16。src/formulas.ts 第 82–85 行给出 withBuckets 的三桶加算式。src/ops.ts 第 915–927 行将 useTriggers 与武器输入绑定到当前技能过程。Unity 原章的命中与原地表验收仍使用已有契约。

源工作簿 SHA-256 为 8d8680a6ac9d8a16a6ffa15ddb0be81fd31bd26a81dabae1b4ea4fb5fd08f524。原章 JSON SHA-256 为 99691804c3bcd3f15752cb8767c2fed8756f220c07e66c2fc968319cc07455f8。

测试使用权限目录内的独立工程副本，避免旧测试覆盖已有 01 号截图。场景由授权菜单更新，重复执行校验序列化结果相同，逐根节点检查 Missing Script。原 UI、BattleVFX、Lookdev、Interior、BattleBridge、主场景与 StreamingAssets 已按文件与副本做字节核对。上游工作簿及两个契约另行核对 SHA-256。

## 本轮变更文件

路径相对于 Assets/_Project，验收图位于工程根。Unity 为新增资产生成的 .meta 与资产一同交付。


### 数据与场景

- CombatData/V04Roster/Resources/V04Roster/Roster.json
- CombatData/Scenes/BattleGym.unity
- CombatData/reports/M1_V04_EditMode.xml
- CombatData/reports/M1_v04_skills_audit.md

### 纯 C# 核心

- Scripts/Runtime/BattleCore/Content/ChapterPack.cs
- Scripts/Runtime/BattleCore/Content/PackValidator.cs
- Scripts/Runtime/BattleCore/Content/RosterExpansion.cs
- Scripts/Runtime/BattleCore/Content/RosterValidator.cs
- Scripts/Runtime/BattleCore/Engine/BattleEngine.cs
- Scripts/Runtime/BattleCore/Model/BattleState.cs
- Scripts/Runtime/BattleCore/Rules/BattleOps.cs
- Scripts/Runtime/BattleCore/Rules/Expr.cs
- Scripts/Runtime/BattleCore/Rules/ExtraOps.cs
- Scripts/Runtime/BattleCore/Rules/OriginRules.cs
- Scripts/Runtime/BattleCore/Rules/RosterOps.cs
- Scripts/Runtime/BattleCore/Spatial/EnvironmentZones.cs
- Scripts/Runtime/BattleCore/Spatial/SurfaceGraph.cs

### Unity 编排

- Scripts/Runtime/BattleUnity/BattleCombatInput.cs
- Scripts/Runtime/BattleUnity/BattleDirector.cs
- Scripts/Runtime/BattleUnity/BattleEventSequencer.cs
- Scripts/Runtime/BattleUnity/BattleGym.cs
- Scripts/Runtime/BattleUnity/BattleHudState.cs
- Scripts/Runtime/BattleUnity/BattleUnitView.cs
- Scripts/Runtime/BattleUnity/PresentationRecipe.cs

### 导入、构建与测试

- Scripts/Editor/CombatData/compile_v04.py
- Scripts/Editor/CombatData/BattleGymBuilder.cs
- Tests/EditMode/BattleCore/RosterMechanismTests.cs
- Tests/EditMode/BattleUnity/BattleGymPlayTests.cs
- Tests/EditMode/BattleUnity/V04GymPlayTests.cs
- VerificationRenders/BattleGym/02_BattleGym_V04_M1.png（工程根）
