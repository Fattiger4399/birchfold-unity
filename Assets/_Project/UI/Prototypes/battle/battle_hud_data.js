// ================= 多层次厚涂/金属雕刻风格单图标 SVG 资产库 =================
const SVG_ICONS = {
  gemPrimary: `<svg viewBox="0 0 16 16"><circle cx="8" cy="8" r="5.5" fill="#e6b85c" stroke="#fff3cf" stroke-width="1.2"/></svg>`,
  gemSecondary: `<svg viewBox="0 0 16 16"><polygon points="8,1.5 14.5,13.5 1.5,13.5" fill="#59b388" stroke="#d9fae8" stroke-width="1.1"/></svg>`,
  gemReaction: `<svg viewBox="0 0 16 16"><polygon points="8,1.5 14.5,8 8,14.5 1.5,8" fill="#a288d4" stroke="#f0e8ff" stroke-width="1.1"/></svg>`,
  emptyDiamond: `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.4"><polygon points="12,3 21,12 12,21 3,12"/><circle cx="12" cy="12" r="2"/></svg>`,
  emptyScion: `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.4"><circle cx="12" cy="12" r="8"/><path d="M12 4v16M6 8l12 8M18 8L6 16"/></svg>`,

  // 技能厚重实体多层矢量图（专门为 60x60 纯单图标展示设计，一眼辨识）
  strike: `<svg viewBox="0 0 40 40"><path d="M31 6L14 23l3 3L34 9l-3-3z" fill="#e5d5b3" stroke="#7a623c" stroke-width="1.2"/><path d="M9 21l10 10-2.5 2.5-10-10L9 21z" fill="#b8914f"/><path d="M6 34l6-6 2 2-6 6H6v-2z" fill="#785a2f"/><path d="M10 11c5-4 13-5 20-2" fill="none" stroke="#f5dfad" stroke-width="1.6" stroke-dasharray="3 2" opacity="0.75"/></svg>`,

  waterDragon: `<svg viewBox="0 0 40 40"><path d="M6 26c4-9 10-12 16-7 4 3 7 1 11-5-1 8-6 14-14 13-5-.5-8 2-11 6l-2-7z" fill="#5eb2e6" stroke="#c8ecff" stroke-width="1.2"/><path d="M9 17c4-7 12-9 19-6 2 1 4 0 6-2-2 5-6 7-11 6-6-1-10 1-14 2z" fill="#8fd4ff" opacity="0.85"/><circle cx="27" cy="14" r="1.8" fill="#fff"/></svg>`,

  fireball: `<svg viewBox="0 0 40 40"><path d="M21 5c3 6 11 9 11 18a12 12 0 1 1-24 0c0-4.5 2.4-8.4 5.5-11.2-.2 3.5 1.4 5.5 3.6 6C15.5 13 18.2 8.2 21 5z" fill="#e86425" stroke="#ffd28a" stroke-width="1.3"/><path d="M20 13c2 4 6 6 6 11a6.5 6.5 0 1 1-13 0c0-2.5 1.2-4.6 3-6.2 0 1.8.9 2.8 2 3.1-.5-2.6.6-5.6 2-7.9z" fill="#ffb84d"/><circle cx="20" cy="25" r="3.2" fill="#fff3c4"/></svg>`,

  lightning: `<svg viewBox="0 0 40 40"><polygon points="23,4 9,21 18,21 15,36 31,17 22,17" fill="#c7dcff" stroke="#ffffff" stroke-width="1.3" stroke-linejoin="round"/><path d="M7 12l5 2M32 25l-5 2M29 9l-3 3" stroke="#8eb3ff" stroke-width="1.8" stroke-linecap="round"/></svg>`,

  cleave: `<svg viewBox="0 0 40 40"><path d="M8 32L24 16" stroke="#9e7b47" stroke-width="4" stroke-linecap="round"/><path d="M20 8c6-1 11 2 13 8-4 4-9 4-13 0l0-8z" fill="#dcd0b8" stroke="#f7ebd2" stroke-width="1.2"/><path d="M21 18l8 8" stroke="#d9aa52" stroke-width="2" stroke-linecap="round"/><path d="M7 15c3-5 10-9 18-9" fill="none" stroke="#f0c878" stroke-width="1.5" opacity="0.7"/></svg>`,

  chalkLine: `<svg viewBox="0 0 40 40"><path d="M6 31h28" stroke="#f0d79e" stroke-width="3" stroke-linecap="round"/><polygon points="20,8 30,26 10,26" fill="none" stroke="#d4b26f" stroke-width="2.2"/><path d="M20 15v8M16 19h8" stroke="#fff0c9" stroke-width="2"/></svg>`,

  ironSeal: `<svg viewBox="0 0 40 40"><circle cx="20" cy="20" r="12" fill="#5e2973" stroke="#e0b5f7" stroke-width="1.6"/><polygon points="20,10 26,20 20,30 14,20" fill="#c48be3" stroke="#fff" stroke-width="1"/><path d="M20 4v4M20 32v4M4 20h4M32 20h4" stroke="#d4b26f" stroke-width="2" stroke-linecap="round"/></svg>`,

  pitchFlask: `<svg viewBox="0 0 40 40"><path d="M16 7h8M17 7v6l-8 12a5 5 0 0 0 4.2 7.5h13.6A5 5 0 0 0 31 25L23 13V7" fill="#3a2318" stroke="#e0b875" stroke-width="1.6"/><path d="M11 24h18l2 2a4 4 0 0 1-3.5 5.5h-15A4 4 0 0 1 9 26l2-2z" fill="#e66c28"/><path d="M20 15c2 2 4 4 3 7h-6c-1-3 1-5 3-7z" fill="#ffd27a"/></svg>`,

  bowShot: `<svg viewBox="0 0 40 40"><path d="M10 31C22 29 29 22 31 10" fill="none" stroke="#d6ad67" stroke-width="3" stroke-linecap="round"/><line x1="10" y1="31" x2="31" y2="10" stroke="#9e937d" stroke-width="1.2"/><path d="M8 32L32 8M25 8h7v7" fill="none" stroke="#f5ead4" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"/></svg>`,

  pitchArrow: `<svg viewBox="0 0 40 40"><path d="M8 32L27 13" stroke="#e8d4a9" stroke-width="2.6" stroke-linecap="round"/><path d="M24 7c5 0 9 3 9 9-4 2-7 0-9-3-1-2-1-4 0-6z" fill="#f06824" stroke="#ffe09e" stroke-width="1.2"/><circle cx="29" cy="11" r="2.2" fill="#fff4c4"/><path d="M7 27l6 6" stroke="#b8914f" stroke-width="2"/></svg>`,

  quicklime: `<svg viewBox="0 0 40 40"><path d="M15 8h10l-2 4h-6z" fill="#b89d6b"/><path d="M11 21c0-5 3.5-9 9-9s9 4 9 9-2.5 11-9 11-9-6-9-11z" fill="#82a6b8" stroke="#d9f0fa" stroke-width="1.5"/><circle cx="16" cy="20" r="1.8" fill="#fff"/><circle cx="24" cy="21" r="1.8" fill="#fff"/><circle cx="20" cy="26" r="2.2" fill="#fff"/><circle cx="20" cy="16" r="1.4" fill="#fff"/></svg>`,

  bolas: `<svg viewBox="0 0 40 40"><path d="M11 28L20 12l9 16" fill="none" stroke="#c9a870" stroke-width="2.2"/><circle cx="10" cy="29" r="5" fill="#7d7262" stroke="#e8dec8" stroke-width="1.4"/><circle cx="30" cy="29" r="5" fill="#7d7262" stroke="#e8dec8" stroke-width="1.4"/><circle cx="20" cy="10" r="4" fill="#9c8a6c" stroke="#f0d79e" stroke-width="1.4"/></svg>`,

  saltStaff: `<svg viewBox="0 0 40 40"><path d="M9 32L31 10" stroke="#9e7a48" stroke-width="4" stroke-linecap="round"/><path d="M22 11l7 7M18 15l7 7M26 7l7 7" stroke="#f2ece1" stroke-width="2.4" stroke-linecap="round"/><circle cx="30" cy="10" r="3" fill="#fff6e0"/></svg>`,

  lustralWash: `<svg viewBox="0 0 40 40"><path d="M20 6c5.5 8 11 13.5 11 19a11 11 0 1 1-22 0c0-5.5 5.5-11 11-19z" fill="#469ad4" stroke="#d1eeff" stroke-width="1.5"/><path d="M16 25a4.5 4.5 0 0 0 5 4.5" fill="none" stroke="#fff" stroke-width="2" stroke-linecap="round"/><path d="M20 13v6M17 16h6" stroke="#eaf8ff" stroke-width="1.8" stroke-linecap="round"/></svg>`,

  transference: `<svg viewBox="0 0 40 40"><path d="M6 20s5.5-9 14-9 14 9 14 9-5.5 9-14 9-14-9-14-9z" fill="#592873" stroke="#e4bdfa" stroke-width="1.6"/><circle cx="20" cy="20" r="5" fill="#c77ef0" stroke="#fff" stroke-width="1.2"/><circle cx="20" cy="20" r="2" fill="#180821"/></svg>`,

  bell: `<svg viewBox="0 0 40 40"><path d="M10 28h20l-2.5-5v-6a7.5 7.5 0 1 0-15 0v6L10 28z" fill="#9c8154" stroke="#f5dfad" stroke-width="1.5"/><circle cx="20" cy="31" r="3" fill="#d9aa52"/><path d="M6 16c-1 3-1 6 0 9M34 16c1 3 1 6 0 9" fill="none" stroke="#c89be6" stroke-width="1.8" stroke-linecap="round"/></svg>`,

  // 通用战术实心徽章
  guard: `<svg viewBox="0 0 40 40"><path d="M20 5l12 5v9c0 8-5 13-12 16C13 32 8 27 8 19v-9l12-5z" fill="#594a36" stroke="#f0d79e" stroke-width="1.6"/><path d="M20 9v22M12 16h16" stroke="#d4b26f" stroke-width="1.8"/></svg>`,
  shove: `<svg viewBox="0 0 40 40"><path d="M8 20h19" stroke="#f0d79e" stroke-width="3.2" stroke-linecap="round"/><polygon points="24,11 35,20 24,29" fill="#d9aa52" stroke="#fff2cc" stroke-width="1.2"/><path d="M7 11v18" stroke="#997e50" stroke-width="2.5" stroke-linecap="round"/></svg>`,
  dash: `<svg viewBox="0 0 40 40"><path d="M9 27h16l7-10h-8l4-8-14 11h7l-12 7z" fill="#d9b56c" stroke="#fff0c9" stroke-width="1.2" stroke-linejoin="round"/><path d="M7 32h24" stroke="#997e50" stroke-width="2" stroke-linecap="round"/></svg>`,
  jump: `<svg viewBox="0 0 40 40"><path d="M7 29C12 11 26 11 32 25" fill="none" stroke="#e8c882" stroke-width="2.8" stroke-linecap="round"/><polygon points="27,23 34,27 33,18" fill="#f0d79e"/><ellipse cx="10" cy="31" rx="4" ry="1.8" fill="#997e50"/></svg>`,
  disengage: `<svg viewBox="0 0 40 40"><path d="M32 20H13" stroke="#a7dbbe" stroke-width="3" stroke-linecap="round"/><polygon points="16,12 6,20 16,28" fill="#68ba90" stroke="#e0fff0" stroke-width="1.1"/><path d="M32 10v20" stroke="#7d6847" stroke-width="2.4" stroke-linecap="round"/></svg>`,
  inspect: `<svg viewBox="0 0 40 40"><circle cx="18" cy="18" r="9" fill="#222a33" stroke="#e6c684" stroke-width="2.2"/><path d="M25 25l8 8" stroke="#d4b26f" stroke-width="3.6" stroke-linecap="round"/><circle cx="18" cy="18" r="3" fill="#9ad2ff"/></svg>`,

  // 装备与道具实心徽章
  lantern: `<svg viewBox="0 0 40 40"><path d="M15 8h10M13 12h14l2 16H11l2-16z" fill="#3a2914" stroke="#f0d79e" stroke-width="1.6"/><ellipse cx="20" cy="20" rx="4" ry="5.5" fill="#ffca5c"/><path d="M11 32h18" stroke="#d4b26f" stroke-width="2.2"/></svg>`,
  armor: `<svg viewBox="0 0 40 40"><path d="M11 9l9-3 9 3 4 8-5 3v12H12V20l-5-3 4-8z" fill="#594d3e" stroke="#e6d3b1" stroke-width="1.5"/><path d="M20 7v25" stroke="#997e50" stroke-width="1.4"/></svg>`,
  ring: `<svg viewBox="0 0 40 40"><circle cx="20" cy="23" r="9.5" fill="none" stroke="#e6c684" stroke-width="3.2"/><polygon points="20,6 25,13 15,13" fill="#9ad2ff" stroke="#fff" stroke-width="1"/></svg>`,
  pouch: `<svg viewBox="0 0 40 40"><path d="M15 8h10l-2 5h-6z" fill="#8f7247"/><path d="M10 22c0-5 4-9 10-9s10 4 10 9-3 11-10 11-10-6-10-11z" fill="#6b5436" stroke="#e6c684" stroke-width="1.5"/><path d="M15 14h10" stroke="#f0d79e" stroke-width="2"/></svg>`,
  vial: `<svg viewBox="0 0 40 40"><path d="M16 7h8M17 7v7l-7 11a5 5 0 0 0 4.2 7.5h11.6A5 5 0 0 0 30 25l-7-11V7" fill="#1d3829" stroke="#d6e8d5" stroke-width="1.6"/><path d="M12 24h16l1.5 2a3.5 3.5 0 0 1-3 5h-13a3.5 3.5 0 0 1-3-5l1.5-2z" fill="#59b87a"/></svg>`,
  ale: `<svg viewBox="0 0 40 40"><rect x="10" y="13" width="15" height="19" rx="2" fill="#8c5824" stroke="#f0d79e" stroke-width="1.6"/><path d="M25 16h5a3 3 0 0 1 0 7h-5" fill="none" stroke="#f0d79e" stroke-width="2.2"/><path d="M9 13c0-3 3-5 8.5-5s8.5 2 8.5 5H9z" fill="#f5ead4"/></svg>`,
  flint: `<svg viewBox="0 0 40 40"><polygon points="9,30 16,14 28,20 22,32" fill="#5e574f" stroke="#d9ccb8" stroke-width="1.5"/><path d="M24 7l2 6M33 13l-6 2M32 6l-4 4" stroke="#ffb84d" stroke-width="2.2" stroke-linecap="round"/></svg>`
};

const PORTRAITS = {
  "Gatekeeper": "../ClassSelect/Resources/ClassSelect/Portraits/Gatekeeper.png",
  "Class_Bailiff": "../ClassSelect/Resources/ClassSelect/Portraits/Class_Bailiff.png",
  "Class_Woodsman": "../ClassSelect/Resources/ClassSelect/Portraits/Class_Woodsman.png",
  "Class_AshPenitent": "../ClassSelect/Resources/ClassSelect/Portraits/Class_AshPenitent.png",
  "OathSpirit": "../BattleHUD/Editor/PortraitOathSpirit.png",
  "Reaper": "../BattleHUD/Editor/PortraitReaper.png",
  "Herbalist": "../BattleHUD/Editor/PortraitHerbalist.png"
};

const CLASSES = {
  "class.gatekeeper": {
    id: "class.gatekeeper", name: "守门人", en: "Gatekeeper", portrait: PORTRAITS.Gatekeeper,
    hp: 83, maxHp: 100, mp: 21, maxMp: 28, move: 6.0, maxMove: 8.0,
    stats: { STR: 10, MAG: 15, AGI: 10, INIT: 19, CRIT: "15%", DEF: "2/2/1/2" },
    passive: { name: "风灯定界", desc: "每回合首次主动触发元素地表反应（水面传电、火水相消、暗紫爆燃或冲刷稀释）时回复 2 点 MP；站在水洼或蒸汽云中时，暗紫污痕持续回合 -1。" },
    gear: [
      { icon: "lantern", name: "暖油风灯", slot: "副手遗物", desc: "照明并侦测暗紫水脉；触发地表反应时额外回复 2 MP。", relic: true },
      { icon: "strike", name: "巡境铁杖", slot: "主手武器", desc: "近身劈击伤害 10–14，借机挥砍命中 +10%。" },
      { icon: "armor", name: "北境厚毡袍", slot: "胸甲", desc: "水/火抗性 +2，受灼烧伤害降低 15%。" },
      { icon: "ring", name: "旧誓铜戒", slot: "饰品", desc: "先攻 +2，与守誓之灵共鸣距离 +4m。" },
      { icon: "pouch", name: "粗盐封袋", slot: "腰带挂件", desc: "暗紫污痕抗性提升，每场可免费净化 1 次。" }
    ],
    skills: [
      { id: "skill.strike", key: "1", icon: "strike", el: "slash", name: "挥击", en: "Strike", action: "primary", mp: 0, range: 2, traj: "近战", reactions: [], desc: "不耗魔力的近身铁杖/短刃挥击，同时作为借机挥砍的反应招式。", hit: 95, surf: null },
      { id: "skill.water_dragon", key: "2", icon: "waterDragon", el: "water", name: "水龙", en: "Water Dragon", action: "primary", mp: 4, range: 12, traj: "直线", reactions: ["铺设水道", "冲刷稀释", "挂湿透"], desc: "水流沿直线冲击，推开目标 2 米，使其湿透并在沿途铺设水道，可冲刷稀释暗紫污液。", hit: 92, surf: "surfWater" },
      { id: "skill.fireball", key: "3", icon: "fireball", el: "fire", name: "火球", en: "Fireball", action: "primary", mp: 5, range: 14, traj: "抛物线", reactions: ["引燃麦茬", "暗紫爆燃", "挂灼烧"], desc: "火球越过矮障，在落点引燃干枯麦茬并挂灼烧；碰到暗紫污液会直接引爆整片紫水。", hit: 86, surf: "surfOoze" },
      { id: "skill.chain_lightning", key: "4", icon: "lightning", el: "lightning", name: "连锁闪电", en: "Chain Lightning", action: "secondary", mp: 5, range: 12, traj: "弹射", reactions: ["水面传电", "挂麻痹"], desc: "消耗副行动施放，击中后向 5 米内另一目标弹射 1 次，并令相连水域瞬间传电。", hit: 91, surf: "surfWater" }
    ]
  },
  "class.bailiff": {
    id: "class.bailiff", name: "裁债审计", en: "Bailiff", portrait: PORTRAITS.Class_Bailiff,
    hp: 108, maxHp: 122, mp: 15, maxMp: 20, move: 5.5, maxMove: 7.0,
    stats: { STR: 15, MAG: 8, AGI: 8, INIT: 15, CRIT: "14%", DEF: "1/2/1/4" },
    passive: { name: "不赊旧账", desc: "每当成功触发「借机挥砍」或击倒带有「定罪」标记的目标时，回复 8 点生命，并使下一次移动距离 +2 米。" },
    gear: [
      { icon: "cleave", name: "断罪重铁杖", slot: "主手武器", desc: "高额斩击与强制击退，撞入危险地表追加重创。", relic: true },
      { icon: "guard", name: "铁皮账匣", slot: "副手武装", desc: "斩击防御 +2，施放「铁印定罪」射程 +2m。" },
      { icon: "armor", name: "封君锁子衫", slot: "重甲", desc: "最大生命 +18，斩击防御 +4。" },
      { icon: "ironSeal", name: "赤蜡印章", slot: "饰品", desc: "对「定罪」目标暴击率额外 +8%。" },
      { icon: "pitchFlask", name: "松脂备油壶", slot: "腰带挂件", desc: "火系投掷物范围 +0.5m。" }
    ],
    skills: [
      { id: "skill.ledger_cleave", key: "1", icon: "cleave", el: "slash", name: "重杖劈击", en: "Ledger Cleave", action: "primary", mp: 0, range: 2, traj: "近战", reactions: ["破甲追伤"], desc: "沉重的近战物理劈击；若目标处于「麻痹」或「灼烧」状态，无视一半斩击防御并追加额外伤害。", hit: 95, surf: null },
      { id: "skill.chalk_line", key: "2", icon: "chalkLine", el: "slash", name: "画地为牢", en: "Chalk Line", action: "primary", mp: 3, range: 2, traj: "撞退", reactions: ["撞入火海", "推入感电水"], desc: "以铁杖横扫重击并将目标强制撞退 2 米，同时使自身本回合反应行动次数 +1。", hit: 94, surf: "surfWater" },
      { id: "skill.iron_seal", key: "3", icon: "ironSeal", el: "shadow", name: "铁印定罪", en: "Iron Seal", action: "secondary", mp: 3, range: 8, traj: "单体", reactions: ["定罪印记"], desc: "消耗副行动，为一名敌人盖上 2 回合「定罪」印记：降低其造成伤害，并令所有友军攻击时暴击率提升。", hit: 96, surf: null },
      { id: "skill.pitch_flask", key: "4", icon: "pitchFlask", el: "fire", name: "封蜡油瓶", en: "Pitch Flask", action: "primary", mp: 4, range: 10, traj: "抛物线", reactions: ["引燃麦茬", "暗紫爆燃", "挂灼烧"], desc: "抛掷封蜡松脂油火瓶，在小范围点燃地面并挂「灼烧」，无需高魔力即可引燃干枯麦茬或引爆暗紫污液。", hit: 89, surf: "surfWheat" }
    ]
  },
  "class.woodsman": {
    id: "class.woodsman", name: "巡林猎户", en: "Woodsman", portrait: PORTRAITS.Class_Woodsman,
    hp: 76, maxHp: 88, mp: 19, maxMp: 24, move: 8.5, maxMove: 10.0,
    stats: { STR: 12, MAG: 9, AGI: 15, INIT: 25, CRIT: "24%", DEF: "2/1/2/1" },
    passive: { name: "头霜先觉", desc: "首回合额外获得先攻优势（稳入快速阶段），且每场战斗首次脱离敌人近战范围时不触发借机挥砍。" },
    gear: [
      { icon: "bowShot", name: "云杉反曲猎弓", slot: "主手武器", desc: "14m 远射，暴击率 +10%，蒸汽边缘追加穿刺。", relic: true },
      { icon: "quicklime", name: "干燥生石灰囊", slot: "副手腰囊", desc: "中和暗紫污液与湿透状态，专克污液喷吐者。" },
      { icon: "armor", name: "狼毛巡林披风", slot: "轻甲", desc: "移动力 +2m，先攻 +3。" },
      { icon: "pitchArrow", name: "松明引火箭筒", slot: "箭袋", desc: "火箭蓝耗 -1，精准 1.8m 小半径不易误伤。" },
      { icon: "bolas", name: "铁坠断筋猎索", slot: "腰带挂件", desc: "缠绕敌方双腿，削减移动力 2 回合。" }
    ],
    skills: [
      { id: "skill.hunting_shot", key: "1", icon: "bowShot", el: "slash", name: "猎弓点射", en: "Hunting Shot", action: "primary", mp: 0, range: 14, traj: "直线", reactions: ["蒸汽穿刺"], desc: "零消耗中远程精准射击，高暴击率；若目标位于蒸汽云外缘或处于异常状态，追加精准穿刺伤害。", hit: 96, surf: null },
      { id: "skill.pitch_arrow", key: "2", icon: "pitchArrow", el: "fire", name: "松明火箭", en: "Pitch Arrow", action: "primary", mp: 3, range: 14, traj: "抛物线", reactions: ["引燃麦茬", "暗紫爆燃", "挂灼烧"], desc: "射出裹着引火松明的箭矢，在 1.8m 精准小半径内引燃干枯麦茬或点爆暗紫污液，低蓝耗不易误伤友军。", hit: 93, surf: "surfOoze" },
      { id: "skill.quicklime_pouch", key: "3", icon: "quicklime", el: "water", name: "生石灰粉", en: "Quicklime Pouch", action: "secondary", mp: 3, range: 6, traj: "抛物线", reactions: ["污液中和", "清除污痕"], desc: "消耗副行动泼撒干燥生石灰，立即清除范围内友军的「污痕」与「湿透」，并使暗紫污液固化中和。", hit: 100, surf: "surfOoze" },
      { id: "skill.snare_bolas", key: "4", icon: "bolas", el: "slash", name: "断筋猎索", en: "Snare Bolas", action: "primary", mp: 4, range: 10, traj: "直线", reactions: ["束缚减速"], desc: "抛掷沉重猎索缠住敌方双腿，造成物理伤害并大幅削减其移动力 2 回合，完美风筝高先攻失心农夫。", hit: 92, surf: null }
    ]
  },
  "class.ash_penitent": {
    id: "class.ash_penitent", name: "解秽祝史", en: "Ash-Penitent", portrait: PORTRAITS.Class_AshPenitent,
    hp: 82, maxHp: 96, mp: 26, maxMp: 32, move: 6.5, maxMove: 8.0,
    stats: { STR: 8, MAG: 16, AGI: 9, INIT: 17, CRIT: "12%", DEF: "3/2/3/1" },
    passive: { name: "承负之器", desc: "自身每背负 1 种负面状态（污痕/灼烧/麻痹），法术强度（MAG）临时提升 15%，且免疫暗紫污液引发的失心狂乱。" },
    gear: [
      { icon: "bell", name: "灰铜丧钟", slot: "主手圣器", desc: "暗影震击核心法器，对湿透/污痕目标追加痛击。", relic: true },
      { icon: "saltStaff", name: "粗盐缠布木杖", slot: "副手短杖", desc: "近身敲击带污痕目标回复 3 MP。" },
      { icon: "armor", name: "灶灰祝史麻袍", slot: "法袍", desc: "水/雷抗性 +3，背负负面状态时减伤 10%。" },
      { icon: "lustralWash", name: "寒水净瓶", slot: "腰带挂件", desc: "净水洒扫回复量 +20%。" },
      { icon: "ring", name: "过阴铅珠", slot: "饰品", desc: "转移负面状态时额外获得 4 点护盾。" }
    ],
    skills: [
      { id: "skill.ashen_staff", key: "1", icon: "saltStaff", el: "slash", name: "盐杖敲击", en: "Ashen Staff", action: "primary", mp: 0, range: 2, traj: "近战", reactions: ["抽污回蓝"], desc: "以裹着粗盐布条的木杖近身敲击；若命中带「污痕」的目标，抽取一缕污气为自身回复 3 点 MP。", hit: 95, surf: null },
      { id: "skill.lustral_wash", key: "2", icon: "lustralWash", el: "water", name: "净水洒扫", en: "Lustral Wash", action: "primary", mp: 4, range: 10, traj: "抛物线", reactions: ["冲刷稀释", "熄灭火焰", "净化回血"], desc: "洒出祝祷寒水，回复小范围友军生命并洗去「灼烧」与「污痕」，同时铺设洁净水洼冲淡地表暗紫污液。", hit: 100, surf: "surfWater" },
      { id: "skill.sin_transference", key: "3", icon: "transference", el: "shadow", name: "代受其咎", en: "Sin Transference", action: "secondary", mp: 3, range: 10, traj: "承罪", reactions: ["吸取负态", "暗影增伤"], desc: "招牌副行动技能：将一名友军身上的「污痕/灼烧/麻痹」全部转移至自身，每承接 1 种状态便强化下一次暗影法术。", hit: 100, surf: null },
      { id: "skill.tolling_bell", key: "4", icon: "bell", el: "shadow", name: "灰铜丧钟", en: "Tolling Bell", action: "primary", mp: 5, range: 11, traj: "暗影", reactions: ["湿污痛击", "概率麻痹"], desc: "摇响灰铜丧钟造成中远程暗影震击；若目标处于「湿透」或带「污痕」，追加额外暗影痛击并有几率麻痹。", hit: 91, surf: null }
    ]
  }
};

const SPIRIT_ALLY = {
  id: "warden", name: "守誓之灵", en: "Oath Spirit", faction: "soul", portrait: PORTRAITS.OathSpirit,
  hp: 62, maxHp: 78, mp: 18, maxMp: 24, move: 7.5, maxMove: 9.0,
  stats: { STR: 9, MAG: 14, AGI: 13, INIT: 21, CRIT: "16%", DEF: "3/1/3/2" },
  passive: { name: "旧誓回响", desc: "可主动交换顺位切入快段，协助主角铺设水脉或护盾。" },
  gear: [
    { icon: "transference", name: "誓言灵核", slot: "灵体核心", desc: "与主角同源，护盾强度 +15%。", relic: true },
    { icon: "waterDragon", name: "寒雾袖带", slot: "灵饰", desc: "水系法术推距 +1m。" },
    { icon: "armor", name: "折光残甲", slot: "灵铠", desc: "受物理斩击减伤 2。" },
    { icon: "ironSeal", name: "旧约残页", slot: "圣物", desc: "每回合自然回复 1 MP。" },
    { icon: "lantern", name: "守夜微光", slot: "铭印", desc: "提升周围 4m 友军命中率 5%。" }
  ],
  skills: [
    { id: "spirit.water_lance", key: "1", icon: "waterDragon", el: "water", name: "水龙引流", en: "Water Lance", action: "primary", mp: 3, range: 12, traj: "直线", reactions: ["铺设水道", "冲刷稀释"], desc: "沿直线铺设洁净水道并湿透目标，为主角电系或暗影招式做铺垫。", hit: 93, surf: "surfWater" },
    { id: "spirit.aegis", key: "2", icon: "guard", el: "shadow", name: "誓约护幕", en: "Oath Aegis", action: "secondary", mp: 4, range: 10, traj: "护盾", reactions: ["付与护盾"], desc: "消耗副行动为一名友军套上 14 点临时护盾并移除 1 层灼烧。", hit: 100, surf: null },
    { id: "spirit.pulse", key: "3", icon: "lightning", el: "lightning", name: "灵弧震击", en: "Arc Pulse", action: "primary", mp: 4, range: 11, traj: "雷电", reactions: ["水面传电", "顺位-1"], desc: "对水洼中的敌人放电并压低其快段顺位。", hit: 90, surf: "surfWater" },
    { id: "spirit.shift", key: "4", icon: "transference", el: "shadow", name: "顺位换防", en: "Phase Shift", action: "secondary", mp: 2, range: 12, traj: "灵魂变位", reactions: ["顺位提升"], desc: "与主角或友军交换顺位，抢占快段先机。", hit: 100, surf: null }
  ]
};

const TACTICAL_SKILLS = [
  { id: "tac.guard", key: "5", icon: "guard", el: "slash", name: "守势架盾", en: "Brace Guard", action: "primary", mp: 0, range: 0, traj: "自身", reactions: ["自身护盾"], desc: "原地稳固重心获得临时护盾，并使下一次受击伤害降低 30%。", hit: 100, tactical: true },
  { id: "tac.shove", key: "6", icon: "shove", el: "slash", name: "战术推挤", en: "Shove", action: "secondary", mp: 0, range: 2, traj: "位移", reactions: ["推入危险地表"], desc: "消耗副行动将近身目标推开 2 米，可将其推入火海、水洼或暗紫污液。", hit: 82, tactical: true },
  { id: "tac.dash", key: "7", icon: "dash", el: "slash", name: "疾走抢位", en: "Dash", action: "primary", mp: 0, range: 0, traj: "自身", reactions: [], desc: "本回合移动力翻倍，用于快速占领教堂高坡或跨过麦田。", hit: 100, tactical: true },
  { id: "tac.jump", key: "8", icon: "jump", el: "slash", name: "跨障跳跃", en: "Jump", action: "secondary", mp: 0, range: 4, traj: "抛物线", reactions: ["绕过污液"], desc: "消耗副行动跃过矮石墙、干沟或暗紫污液，避免触发地表伤害。", hit: 100, tactical: true },
  { id: "tac.disengage", key: "9", icon: "disengage", el: "slash", name: "脱身撤步", en: "Disengage", action: "secondary", mp: 0, range: 0, traj: "自身", reactions: ["免借机"], desc: "本回合离开敌方近战范围时不触发借机挥砍。", hit: 100, tactical: true },
  { id: "tac.inspect", key: "0", icon: "inspect", el: "slash", name: "审视弱点", en: "Inspect", action: "secondary", mp: 0, range: 18, traj: "侦查", reactions: [], desc: "免费查看目标元素抗性、暗紫污染源及下回合意图。", hit: 100, tactical: true }
];

const QUICK_ITEMS = [
  { icon: "vial", name: "止血草膏", qty: 3, action: "secondary", desc: "北境采药人熬制的草膏，消耗副行动回复 24 点生命并止血。" },
  { icon: "pitchFlask", name: "松脂油瓶", qty: 2, action: "primary", desc: "投掷后在 3m 范围铺设易燃油面，遇火立刻剧烈燃烧。" },
  { icon: "pouch", name: "生石灰包", qty: 2, action: "secondary", desc: "泼撒干燥生石灰，清除暗紫污痕并中和脚下紫水。" },
  { icon: "ale", name: "温麦酒", qty: 2, action: "secondary", desc: "桦坡村自酿暖麦酒，回复 8 点 MP 并抵御寒意。" },
  { icon: "lustralWash", name: "净水圣瓶", qty: 1, action: "primary", desc: "砸碎后形成清澈水洼，熄灭灼烧并稀释污液。" },
  { icon: "flint", name: "引火燧石", qty: 4, action: "secondary", desc: "近距离快速点燃干枯麦茬、油面或暗紫污液。" }
];

const ENEMIES = [
  { id: "reaper", name: "失心农夫", role: "敌方 1", faction: "enemy", portrait: PORTRAITS.Reaper, hp: 25, maxHp: 36, mp: 4, maxMp: 8, orderFast: 3, intent: "意图：举镰近身猛劈", x: 1135, y: 405, mx: 162, my: 92 },
  { id: "spitter", name: "污液喷吐者", role: "敌方 2", faction: "enemy", portrait: PORTRAITS.Reaper, hp: 42, maxHp: 48, mp: 14, maxMp: 18, orderFast: null, orderSlow: 2, intent: "意图：蓄力抛投暗紫污液", x: 1320, y: 318, mx: 194, my: 58 },
  { id: "herbalist", name: "受惊采药人", role: "中立", faction: "neutral", portrait: PORTRAITS.Herbalist, hp: 30, maxHp: 30, mp: 10, maxMp: 10, orderFast: null, orderSlow: 1, intent: "意图：躲避紫水向村口撤离", x: 965, y: 295, mx: 122, my: 72 }
];
