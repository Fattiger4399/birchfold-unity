// Starting classes, chapter1_release, VFX registries, V04Roster skill sheets. BattleCore seed 1 outcomes and 96-seed target damage samples (see WO_020_report).
const Rules = {
  "classes": [
    {
      "class_id": "class.gatekeeper",
      "name": "守门人",
      "english_name": "Gatekeeper",
      "is_default_mvp": true,
      "implementation_status": "implemented_in_chapter1_mvp",
      "portrait_key": "Gatekeeper",
      "archetype_summary": "元素控场与封口行者，借水/火/雷与暗紫污液的连锁地表反应掌控全局。",
      "lore_background": "背负北境旧誓、提暖油风灯巡境的行者。负责在封雪前替边陲村庄核查异象、断水脉并封堵渗漏。",
      "dialogue_tags": [
        "tag.gatekeeper",
        "tag.old_oath"
      ],
      "dialogue_stat_bonuses": {
        "observation": 3,
        "persuasion": 2,
        "oath_sense": 3,
        "medicine_lore": 1
      },
      "base_stats": {
        "MAX_HP": 100,
        "MAX_MP": 28,
        "INITIATIVE": 19,
        "AGI": 10,
        "MAIN_ACTION_COUNT": 1,
        "SUB_ACTION_COUNT": 1,
        "REACTION_COUNT": 1,
        "MOVE_METERS": 8,
        "STR": 10,
        "MAG": 15,
        "HIT_CHANCE": 0.95,
        "CRIT_CHANCE": 0.15,
        "WATER_DEFENSE": 2,
        "FIRE_DEFENSE": 2,
        "LIGHTNING_DEFENSE": 1,
        "SLASH_DEFENSE": 2
      },
      "passive": {
        "passive_id": "passive.lantern_boundary",
        "name": "风灯定界",
        "english_name": "Lantern Boundary",
        "status": "proposed_cr",
        "design_intent": "每回合首次主动触发元素地表反应（水面传电、火水相消、暗紫爆燃或冲刷稀释）时，回复 2 点 MP；且自身站在水洼或蒸汽云中时，暗紫污痕持续回合 -1。"
      },
      "starting_skills": [
        {
          "skill_id": "skill.strike",
          "name": "挥击",
          "english_name": "Strike",
          "status": "existing_in_battlecore",
          "actionKind": "primary",
          "mpCost": 0,
          "range": 2,
          "shape": "Melee",
          "damageType": "slash",
          "surface_hooks": [],
          "status_hooks": [],
          "description": "不耗魔力的近身铁杖/短刃挥击，同时作为借机挥砍的反应招式。"
        },
        {
          "skill_id": "skill.water_dragon",
          "name": "水龙",
          "english_name": "Water Dragon",
          "status": "existing_in_battlecore",
          "actionKind": "primary",
          "mpCost": 4,
          "range": 12,
          "shape": "Capsule",
          "damageType": "water",
          "surface_hooks": [
            "Water",
            "dilute"
          ],
          "status_hooks": [
            "Wet"
          ],
          "description": "水流沿直线冲击，推开目标 2 米，使其湿透并在沿途铺设水道，可冲刷稀释暗紫污液。"
        },
        {
          "skill_id": "skill.fireball",
          "name": "火球",
          "english_name": "Fireball",
          "status": "existing_in_battlecore",
          "actionKind": "primary",
          "mpCost": 5,
          "range": 14,
          "shape": "Circle",
          "damageType": "fire",
          "surface_hooks": [
            "Fire",
            "ignite",
            "explode"
          ],
          "status_hooks": [
            "Burning"
          ],
          "description": "火球越过矮障，在落点引燃干枯麦茬并挂灼烧；碰到暗紫污液会直接引爆整片紫水。"
        },
        {
          "skill_id": "skill.chain_lightning",
          "name": "连锁闪电",
          "english_name": "Chain Lightning",
          "status": "existing_in_battlecore",
          "actionKind": "secondary",
          "mpCost": 5,
          "range": 12,
          "shape": "Chain",
          "damageType": "lightning",
          "surface_hooks": [
            "Lightning",
            "ElectrifiedWater",
            "electrify"
          ],
          "status_hooks": [
            "Shocked"
          ],
          "description": "消耗副行动施放，击中后向 5 米内另一目标弹射 1 次，并令相连水域瞬间传电。"
        }
      ]
    },
    {
      "class_id": "class.bailiff",
      "name": "裁债审计",
      "english_name": "Sin-Auditor / Bailiff",
      "is_default_mvp": false,
      "implementation_status": "proposed_cr",
      "portrait_key": "Class_Bailiff",
      "archetype_summary": "重装近战与强制位移专家，擅长卡位、将敌人撞进危险地表并吃满借机挥砍。",
      "lore_background": "原属领地教会或封君账房的行脚审计，背铁皮账匣、持断罪铁杖收冬税与查扣违禁物；习惯用实物账本说话。",
      "dialogue_tags": [
        "tag.bailiff",
        "tag.ledger_audit"
      ],
      "dialogue_stat_bonuses": {
        "observation": 2,
        "persuasion": 4,
        "oath_sense": 1,
        "medicine_lore": 1
      },
      "base_stats": {
        "MAX_HP": 122,
        "MAX_MP": 20,
        "INITIATIVE": 15,
        "AGI": 8,
        "MAIN_ACTION_COUNT": 1,
        "SUB_ACTION_COUNT": 1,
        "REACTION_COUNT": 1,
        "MOVE_METERS": 7,
        "STR": 15,
        "MAG": 8,
        "HIT_CHANCE": 0.95,
        "CRIT_CHANCE": 0.14,
        "WATER_DEFENSE": 1,
        "FIRE_DEFENSE": 2,
        "LIGHTNING_DEFENSE": 1,
        "SLASH_DEFENSE": 4
      },
      "passive": {
        "passive_id": "passive.unforgiven_debt",
        "name": "不赊旧账",
        "english_name": "No Unpaid Debt",
        "status": "proposed_cr",
        "design_intent": "每当成功触发「借机挥砍」或击倒带有「定罪」标记的目标时，回复 8 点生命，并使下一次移动距离 +2 米。"
      },
      "starting_skills": [
        {
          "skill_id": "skill.ledger_cleave",
          "name": "重杖劈击",
          "english_name": "Ledger Cleave",
          "status": "proposed_cr",
          "actionKind": "primary",
          "mpCost": 0,
          "range": 2,
          "shape": "Melee",
          "damageType": "slash",
          "surface_hooks": [],
          "status_hooks": [
            "Shocked",
            "Burning"
          ],
          "description": "沉重的近战物理劈击；若目标处于「麻痹」或「灼烧」状态，无视一半斩击防御并追加额外伤害。"
        },
        {
          "skill_id": "skill.chalk_line",
          "name": "画地为牢",
          "english_name": "Chalk Line",
          "status": "proposed_cr",
          "actionKind": "primary",
          "mpCost": 3,
          "range": 2,
          "shape": "Melee",
          "damageType": "slash",
          "surface_hooks": [
            "Fire",
            "ElectrifiedWater"
          ],
          "status_hooks": [],
          "description": "以铁杖横扫重击并将目标强制撞退 2 米（可精准推入火海、感电水泊或阻断包抄），同时使自身本回合反应行动次数 +1。"
        },
        {
          "skill_id": "skill.iron_seal",
          "name": "铁印定罪",
          "english_name": "Iron Seal",
          "status": "proposed_cr",
          "actionKind": "secondary",
          "mpCost": 3,
          "range": 8,
          "shape": "Single",
          "damageType": "shadow",
          "surface_hooks": [],
          "status_hooks": [
            "MarkedDebt"
          ],
          "description": "消耗副行动，为一名敌人盖上 2 回合「定罪」印记：降低其造成伤害，并令所有友军攻击该目标时暴击率提升。"
        },
        {
          "skill_id": "skill.pitch_flask",
          "name": "封蜡油瓶",
          "english_name": "Pitch Flask",
          "status": "proposed_cr",
          "actionKind": "primary",
          "mpCost": 4,
          "range": 10,
          "shape": "Circle",
          "damageType": "fire",
          "surface_hooks": [
            "Fire",
            "ignite",
            "explode"
          ],
          "status_hooks": [
            "Burning"
          ],
          "description": "抛掷封蜡松脂油火瓶，在小范围点燃地面并挂「灼烧」，无需高魔力即可引燃干枯麦茬或引爆暗紫污液。"
        }
      ]
    },
    {
      "class_id": "class.woodsman",
      "name": "巡林猎户",
      "english_name": "Apothecary-Hunter / Woodsman",
      "is_default_mvp": false,
      "implementation_status": "proposed_cr",
      "portrait_key": "Class_Woodsman",
      "archetype_summary": "高先攻远程游击与乡土解秽专家，抢占快速阶段先手、精准点爆地表并清污解毒。",
      "lore_background": "常年钻东北云杉林采止血草、下猎夹防狼的北境巡林人；凭蹄印、卷边草叶与风向即可断定林地祸源。",
      "dialogue_tags": [
        "tag.woodsman",
        "tag.herbal_ecology"
      ],
      "dialogue_stat_bonuses": {
        "observation": 4,
        "persuasion": 1,
        "oath_sense": 1,
        "medicine_lore": 4
      },
      "base_stats": {
        "MAX_HP": 88,
        "MAX_MP": 24,
        "INITIATIVE": 25,
        "AGI": 15,
        "MAIN_ACTION_COUNT": 1,
        "SUB_ACTION_COUNT": 1,
        "REACTION_COUNT": 1,
        "MOVE_METERS": 10,
        "STR": 12,
        "MAG": 9,
        "HIT_CHANCE": 0.96,
        "CRIT_CHANCE": 0.24,
        "WATER_DEFENSE": 2,
        "FIRE_DEFENSE": 1,
        "LIGHTNING_DEFENSE": 2,
        "SLASH_DEFENSE": 1
      },
      "passive": {
        "passive_id": "passive.first_frost_instinct",
        "name": "头霜先觉",
        "english_name": "First-Frost Instinct",
        "status": "proposed_cr",
        "design_intent": "首回合额外获得先攻优势（稳入快速阶段），且每场战斗首次脱离敌人近战范围时不触发借机挥砍。"
      },
      "starting_skills": [
        {
          "skill_id": "skill.hunting_shot",
          "name": "猎弓点射",
          "english_name": "Hunting Shot",
          "status": "proposed_cr",
          "actionKind": "primary",
          "mpCost": 0,
          "range": 14,
          "shape": "Single",
          "damageType": "slash",
          "surface_hooks": [
            "SteamCloud"
          ],
          "status_hooks": [],
          "description": "零消耗中远程精准射击，高暴击率；若目标位于蒸汽云外缘或处于异常状态，追加精准穿刺伤害。"
        },
        {
          "skill_id": "skill.pitch_arrow",
          "name": "松明火箭",
          "english_name": "Pitch Arrow",
          "status": "proposed_cr",
          "actionKind": "primary",
          "mpCost": 3,
          "range": 14,
          "shape": "Circle",
          "damageType": "fire",
          "surface_hooks": [
            "Fire",
            "ignite",
            "explode"
          ],
          "status_hooks": [
            "Burning"
          ],
          "description": "射出裹着引火松明的箭矢，在小半径（1.8m）内精准引燃干枯麦茬或点爆暗紫污液，低蓝耗且不易误伤友军。"
        },
        {
          "skill_id": "skill.quicklime_pouch",
          "name": "生石灰粉",
          "english_name": "Quicklime Pouch",
          "status": "proposed_cr",
          "actionKind": "secondary",
          "mpCost": 3,
          "range": 6,
          "shape": "Circle",
          "damageType": "water",
          "surface_hooks": [
            "PurpleOoze",
            "dilute"
          ],
          "status_hooks": [
            "OozeCoated",
            "Wet"
          ],
          "description": "消耗副行动泼撒干燥生石灰，立即清除范围内友军的「污痕」与「湿透」，并使落点小片暗紫污液固化中和（专克污液喷吐者）。"
        },
        {
          "skill_id": "skill.snare_bolas",
          "name": "断筋猎索",
          "english_name": "Snare Bolas",
          "status": "proposed_cr",
          "actionKind": "primary",
          "mpCost": 4,
          "range": 10,
          "shape": "Single",
          "damageType": "slash",
          "surface_hooks": [],
          "status_hooks": [
            "Snared"
          ],
          "description": "抛掷沉重猎索缠住敌方双腿，造成物理伤害并大幅削减其移动力 2 回合，完美风筝高先攻失心农夫。"
        }
      ]
    },
    {
      "class_id": "class.ash_penitent",
      "name": "解秽祝史",
      "english_name": "Ash-Penitent / Exorcist-Clerk",
      "is_default_mvp": false,
      "implementation_status": "proposed_cr",
      "portrait_key": "Class_AshPenitent",
      "archetype_summary": "净水续航与「以身承罪」转伤专家，吸走队友负面状态反哺自身暗影法术。",
      "lore_background": "被正统教区边缘化的乡土记丧司铎与祝史，不懂高阶圣光奇迹，只凭灶灰、冷水与灰铜丧钟替活人过阴债、替村庄压余煞。",
      "dialogue_tags": [
        "tag.ash_penitent",
        "tag.funeral_rite"
      ],
      "dialogue_stat_bonuses": {
        "observation": 2,
        "persuasion": 2,
        "oath_sense": 4,
        "medicine_lore": 2
      },
      "base_stats": {
        "MAX_HP": 96,
        "MAX_MP": 32,
        "INITIATIVE": 17,
        "AGI": 9,
        "MAIN_ACTION_COUNT": 1,
        "SUB_ACTION_COUNT": 1,
        "REACTION_COUNT": 1,
        "MOVE_METERS": 8,
        "STR": 8,
        "MAG": 16,
        "HIT_CHANCE": 0.95,
        "CRIT_CHANCE": 0.12,
        "WATER_DEFENSE": 3,
        "FIRE_DEFENSE": 2,
        "LIGHTNING_DEFENSE": 3,
        "SLASH_DEFENSE": 1
      },
      "passive": {
        "passive_id": "passive.vessel_of_burden",
        "name": "承负之器",
        "english_name": "Vessel of Burden",
        "status": "proposed_cr",
        "design_intent": "自身每背负 1 种负面状态（污痕/灼烧/麻痹），法术强度（MAG）临时提升 15%，且免疫暗紫污液引发的失心狂乱。"
      },
      "starting_skills": [
        {
          "skill_id": "skill.ashen_staff",
          "name": "盐杖敲击",
          "english_name": "Ashen Staff",
          "status": "proposed_cr",
          "actionKind": "primary",
          "mpCost": 0,
          "range": 2,
          "shape": "Melee",
          "damageType": "slash",
          "surface_hooks": [],
          "status_hooks": [
            "OozeCoated"
          ],
          "description": "以裹着粗盐布条的木杖近身敲击；若命中带「污痕」的目标，抽取一缕污气为自身回复 3 点 MP。"
        },
        {
          "skill_id": "skill.lustral_wash",
          "name": "净水洒扫",
          "english_name": "Lustral Wash",
          "status": "proposed_cr",
          "actionKind": "primary",
          "mpCost": 4,
          "range": 10,
          "shape": "Circle",
          "damageType": "water",
          "surface_hooks": [
            "Water",
            "dilute",
            "extinguish"
          ],
          "status_hooks": [
            "Burning",
            "OozeCoated",
            "Wet"
          ],
          "description": "洒出祝祷寒水，回复小范围友军生命并洗去「灼烧」与「污痕」，同时铺设洁净水洼冲淡地表暗紫污液。"
        },
        {
          "skill_id": "skill.sin_transference",
          "name": "代受其咎",
          "english_name": "Sin Transference",
          "status": "proposed_cr",
          "actionKind": "secondary",
          "mpCost": 3,
          "range": 10,
          "shape": "Single",
          "damageType": "shadow",
          "surface_hooks": [],
          "status_hooks": [
            "OozeCoated",
            "Burning",
            "Shocked"
          ],
          "description": "招牌副行动技能：将一名友军身上的「污痕/灼烧/麻痹」全部转移至自身，每承接 1 种状态便使自己下一次法术附加高额暗影原始伤害。"
        },
        {
          "skill_id": "skill.tolling_bell",
          "name": "灰铜丧钟",
          "english_name": "Tolling Bell",
          "status": "proposed_cr",
          "actionKind": "primary",
          "mpCost": 5,
          "range": 11,
          "shape": "Single",
          "damageType": "shadow",
          "surface_hooks": [],
          "status_hooks": [
            "Wet",
            "OozeCoated",
            "Shocked"
          ],
          "description": "摇响灰铜丧钟造成中远程暗影震击；若目标处于「湿透」或带「污痕」，追加额外暗影痛击并有几率令其陷入「麻痹」。"
        }
      ]
    }
  ],
  "tracks": {
    "model": "dual_track",
    "track_1_origin_class": "开局四选一初始职业：决定主角的凡人出身、基础属性分布、4 个初始战术技能、1 个职业被动，以及调查与对话树中的专属身份标签（Class Tags）。",
    "track_2_sin_scions": "主线成长轨：无论初始选择何种职业，玩家在后续章节追寻并回收七位罪子（Sin Scions）力量时，均可自由接枝对应权柄技能，并承担相应的性格倾向与业障异化代价。",
    "party_structure_default": "单主角自选 1 个初始职业；第一章固定同行盟友为守誓之灵（ally.spirit_warden），后续章节可招募不同背景同伴补足战术职能。"
  },
  "soul": {
    "MAX_HP": 78,
    "MAX_MP": 24,
    "INITIATIVE": 18,
    "AGI": 11,
    "MAIN_ACTION_COUNT": 1,
    "SUB_ACTION_COUNT": 1,
    "REACTION_COUNT": 1,
    "MOVE_METERS": 8,
    "STR": 8,
    "MAG": 13,
    "HIT_CHANCE": 0.95,
    "CRIT_CHANCE": 0.12,
    "WATER_DEFENSE": 3,
    "FIRE_DEFENSE": 1,
    "LIGHTNING_DEFENSE": 2,
    "SLASH_DEFENSE": 1
  },
  "threshold": 10,
  "surfaces": [
    {
      "id": "DryWheat",
      "name": "干枯麦茬",
      "note": "遇火引燃麦茬，形成火焰地表。"
    },
    {
      "id": "Fire",
      "name": "火海",
      "note": "火海遇水熄灭并腾起蒸汽。"
    },
    {
      "id": "Water",
      "name": "水洼",
      "note": "水遇雷连片导电，遇火生成蒸汽。"
    },
    {
      "id": "ElectrifiedWater",
      "name": "感电水泊",
      "note": "相连水域传电，对踏入者施加麻痹。"
    },
    {
      "id": "SteamCloud",
      "name": "蒸汽云",
      "note": "火水相冲升雾，遮挡视线并提高闪避。"
    },
    {
      "id": "PurpleOoze",
      "name": "暗紫污液",
      "note": "遇火连片爆燃，遇活水冲刷稀释。"
    },
    {
      "id": "ThinIce",
      "name": "薄冰冻面",
      "reactions": [
        {
          "trigger": "fire_or_impact",
          "result": "Water",
          "effect": "shatter_to_water + Wet + Prone"
        }
      ],
      "note": "火焰或冲击令薄冰碎裂，落水者湿透并倒地。"
    },
    {
      "id": "LampOil",
      "name": "精炼灯油",
      "reactions": [
        {
          "trigger": "fire_or_ember",
          "result": "Fire",
          "effect": "oil_ignite (high DoT + chain barrel detonation)"
        }
      ],
      "note": "火焰或余烬引燃灯油，连锁引爆油桶。"
    },
    {
      "id": "MoltenSlag",
      "name": "炽热熔渣",
      "reactions": [
        {
          "trigger": "water",
          "result": "SteamCloud",
          "effect": "quench_steam (extinguishes slag + heavy obscurement)"
        }
      ],
      "note": "活水淬熄熔渣，蒸汽遮蔽视线。"
    },
    {
      "id": "CinderAsh",
      "name": "灼热煤灰云",
      "reactions": [
        {
          "trigger": "lightning",
          "result": "ShockBurst",
          "effect": "ash_flash (armor-piercing shockwave)"
        }
      ],
      "note": "雷电引爆煤灰云，释放穿甲冲击波。"
    }
  ],
  "damage": {
    "skill.water_dragon": [
      21,
      31
    ],
    "skill.fireball": [
      26,
      40
    ],
    "skill.chain_lightning": [
      18,
      27
    ],
    "skill.strike": [
      13,
      20
    ],
    "skill.ledger_cleave": [
      21,
      32
    ],
    "skill.chalk_line": [
      17,
      26
    ],
    "skill.iron_seal": [
      0,
      0
    ],
    "skill.pitch_flask": [
      26,
      40
    ],
    "skill.hunting_shot": [
      16,
      25
    ],
    "skill.pitch_arrow": [
      17,
      26
    ],
    "skill.quicklime_pouch": [
      0,
      0
    ],
    "skill.snare_bolas": [
      13,
      20
    ],
    "skill.ashen_staff": [
      11,
      17
    ],
    "skill.lustral_wash": [
      0,
      0
    ],
    "skill.sin_transference": [
      0,
      0
    ],
    "skill.tolling_bell": [
      22,
      33
    ]
  },
  "result": [
    {
      "round": 2,
      "hp": [
        84,
        78
      ],
      "damage": 136,
      "chains": 3
    },
    {
      "round": 11,
      "hp": [
        0,
        0
      ],
      "damage": 0,
      "chains": 0
    }
  ],
  "growth": [
    {
      "sheet": "战士技能表",
      "row": 15,
      "技能名称": "盾牌专精",
      "技能被动效果": "装备盾牌时，盾牌提供的防御力+SL点。\n10级：使用盾牌进行盾牌猛击动作造成的伤害+25%。",
      "技能主动效果名称": "盾牌猛击",
      "主动效果": "使用盾牌对目标进行近战攻击，造成2SL点钝击伤害，同时迫使目标进行身体负面抵抗，失败则击退1位。",
      "主动效果消耗": "次要动作",
      "主动效果射程": "6",
      "最大可选位置数": "1",
      "最大可选目标数": "1",
      "目标类型": "敌人",
      "调用物品": "副手，盾牌",
      "是否必须": "是",
      "精准主属性": "力量",
      "精准副属性": "敏捷",
      "伤害主属性": "力量",
      "伤害副属性": "敏捷"
    },
    {
      "sheet": "魔能骑士",
      "row": 8,
      "技能名称": "魔能抵挡",
      "技能主动效果名称": "魔能抵挡",
      "主动效果": "触发：你被攻击命中。\n命中的攻击造成的伤害降低4SL点。如果该攻击的伤害类型是奥法伤害，则你你获得强度为1的魔剑蓄能状态，或是将魔剑蓄能状态的强度值提高1、时间延长1轮。\n20级：动作的MP消耗和伤害降低都提高2SL。"
    }
  ],
  "wetBell": {
    "damage": [
      29,
      43
    ],
    "savePercent": 65
  }
};
