# Mortis 伤害体系源码拆解与《罪孽》3D 战斗适配分析

> **源码核对基准**：`mortis-engine`（`ENGINE_VERSION = "195"`）
> - 攻击与伤害结算：`C:/Users/Administrator/Desktop/mortis-engine/src/ops.ts`（`attack`、`damage`、`rollCheck`）
> - 曲线与三桶递减：`C:/Users/Administrator/Desktop/mortis-engine/src/formulas.ts`（`defaultFormulas`、`foldBucket`）
> - 属性目录与缺省：`C:/Users/Administrator/Desktop/mortis-engine/src/attributes.ts`（`REQUIRED_ATTR_CODES`、`DAMAGE_TYPE_ATTR`）
> - 整型取整出口：`C:/Users/Administrator/Desktop/mortis-engine/src/int.ts`（`damageFinal`、`Math.trunc`）
> - 乘区收集与派生血蓝：`C:/Users/Administrator/Desktop/mortis-engine/src/state.ts`（`pctEntries`、`remainingOf`）

---

## 一、全链路结算总览

```mermaid
flowchart TD
    A["入口 1：完整攻击 attack"] --> B["on:attack 确定最终伤害类型"]
    B --> C["算精准 precision vs 选防御技并算闪避 evade"]
    C --> D["hitChance = 精准² / (精准² + 闪避²) + hitAdjust"]
    D --> E{"hitRoll 命中检定<br/>（含优势 / 劣势）"}
    E -- "未命中" --> E1["跳过暴击与伤害 → post:attack"]
    E -- "命中" --> F["critRoll 暴击检定 + 算 critMult"]
    F --> G["攻击端伤害主体 body × 浮动 φ × 暴击 c = 原始伤害 D"]
    G --> H["入口 2：伤害应用 damage"]
    H0["直接伤害指令 damage<br/>（灼烧 / 爆炸 / 反伤）"] --> H
    H --> I{"D > 0 ?"}
    I -- "否" --> I1["终伤 = 0（记 damage.zero）"]
    I -- "是" --> J["算有效类型防御 Def + 总减伤率 M = Def²/(D+Def)² + ρ"]
    J --> K["final = max(1, trunc(D × (1 - M) - 固定减免 Fr))"]
    K --> L["临时生命护盾 tempHp 吸收<br/>（剩余回合最少者优先）"]
    L --> M["余量计入 target.damage（扣当前生命）"]
    N["入口 3：直接失血 loseResource(hp)<br/>（绕过防御、抗性与护盾）"] --> M
    M --> O{"当前 HP == 0 ?"}
    O -- "是" --> P["触发 defeat 过程<br/>（按职业进入濒死 dying 或移出）"]
    O -- "否" --> Q["post:damage 结束"]
```

---

## 二、三条扣血路径边界对照

Mortis 将「扣减目标生命」严格划分为三条独立通道，避免真伤、持续伤害与普通攻击互相污染：

| 扣血路径 | 对应过程 / 指令 | 是否检定命中与暴击 | 是否吃浮动倍率 $\varphi$ | 是否走防御 / 抗性 / 固定减免 | 是否先扣临时生命护盾 | 典型用途 |
| :--- | :--- | :---: | :---: | :---: | :---: | :--- |
| **完整攻击** | `attack` → `damage` | 是 | 是 | 是 | 是 | 近战挥砍、远程射击、指向/范围攻击法术 |
| **直接伤害** | `damage` | 否 | 否 | 是 | 是 | 灼烧持续伤害、暗紫污液爆燃、反伤、固定元素伤害 |
| **直接失血** | `loseResource(hp)` | 否 | 否 | **否** | **否** | 卖血献祭、技能生命代价、穿透护盾的绝对生命流失 |

> **补充约束**：若因「生命上限降低」导致派生当前生命读数归零，不触发 `defeat`；仅由 `damage` 或 `loseResource(hp)` 造成归零时才进入 `defeat`。

---

## 三、五步数学流水线详解

### 第 1 步：命中对抗（精准 vs 防御/闪避 + 平方曲线）

1. **确定伤害类型**：在 `on:attack` 窗口允许触发器改写 `ctx.damageType`（如武器附魔将挥砍转为火焰）；后续增伤、防御、抗性全部按**改写后的最终伤害类型**取值。
2. **攻击方精准 `precision`**：按攻击类别（`melee` / `ranged` / `magic`）读取对应 `*_ACCURACY_PCT`（进三桶）与 `*_ACCURACY`（固定加值），输入环境包含单位属性、`skillLevel` 与 `weaponDamage`。
3. **防御方选防御技能 + 闪避 `evade`**：
   - 被攻击方从防御预设中选取首个可用防御技能，将其专属闪避公式和仅限**本层 `attack` 帧**生效的 `tempTriggers` 临时挂载（嵌套反击/复读不重复吃外层防御加成）；
   - 按同一攻击类别读取 `*_DODGE_PCT` 与 `*_DODGE`。
4. **平方比率命中曲线**：

$$\text{hitChance} = \frac{\max(0,\ \text{precision})^2}{\max(0,\ \text{precision})^2 + \max(0,\ \text{evade})^2} + \text{hitAdjust}$$

- **奇点规则**：当 $\text{precision} \le 0$ 且 $\text{evade} \le 0$ 时，`div0` 兜底返回 `0.5`（延续 `a = b` 恒为 50% 的不变量）。
- **典型比值参考**：

| 精准 : 闪避 | 基础命中率 | 体感定位 |
| :---: | :---: | :--- |
| `0.5 : 1` | `20.0%` | 极难命中（重度致盲 / 高闪避闪现） |
| `1 : 1` | `50.0%` | 势均力敌（Mortis 自动战基线） |
| `1.5 : 1` | `69.2%` | 略占优势 |
| `2 : 1` | `80.0%` | **3D 手操 CRPG 推荐常规下限** |
| `2.5 : 1` | `86.2%` | **3D 手操 CRPG 推荐常态命中** |
| `3 : 1` | `90.0%` | 高精准压制 |

5. **优劣势掷骰（`hitRoll`）**：
   - 触发器在 `pre:hitRoll` 写入 `advantage` / `disadvantage` 计数；净值只取符号（同向不叠加、异向抵消）。
   - 优势掷两次取较小随机值（更易通过 `roll < chance`），劣势掷两次取较大随机值；两次随机数均消耗 RNG 并记录战报。

---

### 第 2 步：暴击判定（`critRoll` + `critMult`）

- 命中后进入独立的 `critRoll` 过程（同样接入优势/劣势掷骰），基础暴击率取 `CRITICAL_CHANCE / 100`。
- 暴击后经 `calc.critMult` 计算暴击倍率：

$$c = 1 \cdot \big(1 + \text{panel} + \text{item} + \text{status}\big) + \text{flats}$$

> **源码易踩细节**：`CRITICAL_DAMAGE_PCT` 的量纲缺省为 `100`（相对缺省的增量 = `0`），即单位如果不额外配置 `CRITICAL_DAMAGE_PCT`（如写 `150` 表示 1.5 倍），暴击倍率默认只有 `1.0×`！配置角色基础面板时必须显式给出默认暴击倍率（如 `150`）。

---

### 第 3 步：攻击端原始伤害 $D$（三桶递减 + 浮动）

$$D = \underbrace{\Big( P \cdot \big(1 + Z_{\text{panel}} + Z_{\text{item}} + Z_{\text{status}}\big) + F_a \Big)}_{\text{伤害主体 body}} \cdot \varphi \cdot c$$

- **$P$（公式主项）**：由技能 `damageFormula` 求值，可读取核心属性、`skillLevel`、`weaponDamage`。
- **$Z$（百分比增伤三桶）**：按最终伤害类型取 `<T>_DAMAGE_PCT`，由引擎自动归入三桶：
  - `panel` 桶：单位自身覆盖值（减去量纲缺省 100）+ 职业 / 装备 / 被动技能的静态属性条目（**逐来源保留，不预先合并**）；
  - `item` 桶：触发器通过 `ctx.addPercent` 投放的动态增伤；
  - `status` 桶：在体状态实例的静态/动态百分比条目。
- **三桶统一递减算子 `foldBucket`**（正负分离、互不稀释、按绝对值降序折算）：

$$C(S) = \sum_{k=0}^{|S^+|-1} v^+_k \cdot \max(\text{decay}^k,\ \text{floor}) + \sum_{k=0}^{|S^-|-1} v^-_k \cdot \max(\text{decay}^k,\ \text{floor})$$

| 同桶输入来源（种子 `decay = 0.5`） | 简单相加（无递减） | Mortis 桶折算结果 | 效果说明 |
| :--- | :---: | :---: | :--- |
| `+20%`、`+20%`、`+20%` | `+60%` | `20 + 10 + 5 = +35%` | 防止多件装备/多 Buff 线性膨胀 |
| `+30%`、`+20%`、`-20%` | `+30%` | `(30 + 10) + (-20) = +20%` | 正负分开算，增伤与减伤互不稀释 |

- **$F_a$（固定伤害加值）**：`<T>_DAMAGE_FLAT` + `flats`（直接相加，**不吃递减、不乘百分比**）。
- **$\varphi$（伤害浮动）**：在 `[damageFloatMin, damageFloatMax]`（种子 `[0.8, 1.2]`）内掷取，使用独立 `rng.damage` 子流。

---

### 第 4 步：防御端减伤、固定减免与取整保底

1. **有效类型防御力 $\mathrm{Def}$**：

$$\mathrm{Def} = \max\!\Big(0,\ \text{T\_DEFENSE} \cdot \big(1 + \text{panel} + \text{item} + \text{status}\big) + F_d\Big)$$

2. **总减伤率 $M$**（防御平方比 + 百分比抗性加算）：

$$M = \frac{\mathrm{Def}^2}{(D + \mathrm{Def})^2} + \rho$$

- 其中 $\rho$ 来自 `<T>_RESIST_PCT`（缺省为 `0`）的三桶递减折算，**允许为负（易伤增伤），且 $M$ 在公式内不截断**。
- **防御平方比的核心手感特性（天然克制刮痧、不压死重击）**：

| 防御 $\mathrm{Def}$ 与来袭伤害 $D$ 的关系 | 防御自身减伤率 $\frac{\mathrm{Def}^2}{(D+\mathrm{Def})^2}$ | 战术意义 |
| :---: | :---: | :--- |
| $\mathrm{Def} = 0.25\,D$（高爆发打轻甲） | `4.0%` | 重击近乎全额穿透 |
| $\mathrm{Def} = 0.5\,D$（重击打中甲） | `11.1%` | 略微缓冲 |
| $\mathrm{Def} = 1.0\,D$（防御等于伤害） | `25.0%` | 稳定减伤四分之一 |
| $\mathrm{Def} = 2.0\,D$（轻击打重甲） | `44.4%` | 刮痧被显著削弱 |
| $\mathrm{Def} = 3.0\,D$（极小伤害打重甲） | `56.3%` | 极难靠多段低伤磨死重甲 |

3. **最终扣血量（唯一取整出口 + 1 点保底）**：

$$\text{final} = \begin{cases} 0 & D \le 0 \\ \max\!\Big(1,\ \operatorname{trunc}\big(D \cdot (1 - M) - F_r\big)\Big) & D > 0 \end{cases}$$

- $F_r = \text{T\_RESIST\_FLAT} + \text{resistFlatAdjust}$；
- `trunc` 为向零截断（`Math.trunc`），整个伤害管线中间值全部保留浮点精度，**仅在最终落地出口截断一次**；
- 只要正原始伤害未被 `pre:damage` 取消，结果最低保底为 **`1` 点**。

---

### 第 5 步：临时生命护盾与生命扣减

1. 收集目标身上所有带 `tempHp` 标记且剩余 `hp > 0` 的状态实例；
2. 排序优先级：**剩余回合数最少（最早到期）优先**，永久护盾（`null`）排最后，同到期按获得先后；
3. 依次扣除 `remain`，某护盾归零时立即以 `reason = "depleted"` 触发 `removeStatus`（允许护盾自身的临终触发器生效，例如“护盾破碎时爆炸”）；
4. 护盾扣完后的余量累加至 `target.damage`（当前生命为 `max(0, maxHp - damage)`），若归零则触发 `defeat`。

---

## 四、伤害链路上的过程触发点速查

| 过程 | `pre` 窗口可做什么 | `on` 窗口可做什么 | `post` 窗口可做什么 |
| :--- | :--- | :--- | :--- |
| `attack` | 取消整次攻击、修改 `hitAdjust` / `damageType` | 伤害类型最终转换点 | 读取 `hit` / `crit`、执行 `echoAttack` 复读、触发未命中反击 |
| `hitRoll` / `critRoll` | 注入 `advantage` / `disadvantage` 计数 | 强制改写命中/暴击结果（如必中/必暴） | 响应检定结果 |
| `calc.precision` / `evade` / `damage` / `defense` / `reduction` | 修改计算输入（`ctx.addInput` / `ctx.setInput`） | 投放 `item`/`status` 桶百分比（`ctx.addPercent`）与固定加值（`ctx.addFlat`） | 只读计算结果 |
| `damage` | 取消伤害（免疫）、改写 `rawDamage` / `damageType` / `resistFlatAdjust`、执行伤害转移/分担 | 最终落地前改写原始伤与伤害类型 | 读取 `ctx.final`（触发吸血、反伤、受伤回蓝） |
| `defeat` | 免死/锁血拦截 | 临死前处理 | 击杀奖励（如裁债审计「不赊旧账」回血+加移速） |

---

## 五、移植到《罪孽》3D CRPG 的评估与 3 项关键改造建议

### 1. 必须直接继承的 4 项精华
1. **三条扣血路径分离**（`attack` / `damage` / `loseResource(hp)`）与 **护盾按最早到期优先吸收**；
2. **三桶正负分离递减（`foldBucket`）**：从底层杜绝后期 Buff 堆叠崩盘；
3. **防御平方比 $\frac{\mathrm{Def}^2}{(D+\mathrm{Def})^2}$**：天然拉开重甲抗刮痧、重击破甲的战术差异；
4. **伤害过程树 + 单一取整出口**：所有被动、附魔、破防、吸血、伤害分担都能零特判挂载。

### 2. 必须针对 3D 手操单机 CRPG 改造的 3 个坑

| Mortis 原版设计 | 在《罪孽》手操 3D 里的痛点 | 推荐改造方案 |
| :--- | :--- | :--- |
| **减伤率 $M = \frac{\mathrm{Def}^2}{(D+\mathrm{Def})^2} + \rho$ 直接相加** | 堆到 45% 防御减伤 + 60% 抗性即可直接达到 105%，任何大招全变 1 点刮痧 | 改为**独立乘算**：$D \cdot \big(1 - \frac{\mathrm{Def}^2}{(D+\mathrm{Def})^2}\big) \cdot (1 - \rho)$，并给抗性 $\rho$ 设硬上限（如 `[-100%, +75%]`），防御与抗性互不吞噬 |
| **精准 = 闪避时命中率 50%** | 适合挂机大数定律，但手操回合制每回合只有 1 主行动，50% 常态命中极度折磨 | 保留平方曲线，但在数值基线上令**常态精准 ≈ 2~3 倍闪避**（常规命中落在 **80%–90%**），进蒸汽云或打高闪避目标时降到 **60%–65%** |
| **单系 6 件套（54~60 个防抗属性）** | 单机小数值（单发 15–50 伤）下同时算防御、抗性%、固定减免三层减伤，玩家根本算不清账 | **建议精简为每系 3 件套**（`伤害%`、`防御`、`抗性%`），砍掉 `_DAMAGE_FLAT`、`_DEFENSE_PCT`、`_RESIST_FLAT`，公式缩成直观的两层减伤 |

---

## 六、由伤害公式反推的《罪孽》角色属性表决策项

结合上述伤害公式，确认角色属性表只需拍板以下 **5 个选项** 即可定稿落盘：

- [ ] **决策 1 · 抗性与防御合成方式**：`乘算（推荐，防凑 100% 免疫）` vs `相加（Mortis 原版）`
- [ ] **决策 2 · 伤害类型全集**：`10 系（Mortis 9 系 + 水系 WATER，推荐）` vs `精简 6–7 系`
- [ ] **决策 3 · 单系防抗套件粒度**：`3 件套（伤害% / 防御 / 抗性%，推荐）` vs `完整 6 件套`
- [ ] **决策 4 · 核心基础属性**：`7 维（力/敏/体/智/感/意/魅 + 等级，对齐 V0.4）` vs `保留第一章独立魔力强度 MAG`
- [ ] **决策 5 · 伤害浮动与保底**：是否保留随机浮动（如 `0.85–1.15`）以及正原始伤保底 `1` 点

> 拍板上述 5 项后，即可立即产出《罪孽》正式定稿的 **`角色属性总表.csv`** 与 **`伤害公式规范.md`**，作为后续统一清理 `BattleCore` 散装属性键的唯一权威依据。
