// Offline projection of 00_studio/contracts/ui_screens_registry.json.
const Catalog = {
  "groups": [
    {
      "id": "flow",
      "label": "A · 启动与章节流转",
      "icon": "🚪"
    },
    {
      "id": "explore",
      "label": "B · 探索与叙事调查",
      "icon": "🧭"
    },
    {
      "id": "combat",
      "label": "C · 战斗核心交互",
      "icon": "⚔️"
    },
    {
      "id": "character",
      "label": "D · 角色、背包与成长",
      "icon": "📜"
    },
    {
      "id": "system",
      "label": "E · 系统与存读档",
      "icon": "⚙️"
    }
  ],
  "statuses": [
    {
      "id": "planned",
      "label": "待设计",
      "color": "#8b949e"
    },
    {
      "id": "proto_wip",
      "label": "原型制作中",
      "color": "#4e9ce0"
    },
    {
      "id": "proto_review",
      "label": "待审原型",
      "color": "#e0a94c"
    },
    {
      "id": "unity_wip",
      "label": "Unity 实现中",
      "color": "#9c7ae0"
    },
    {
      "id": "final_review",
      "label": "待导演终审",
      "color": "#d46ba8"
    },
    {
      "id": "approved",
      "label": "已定稿",
      "color": "#3fb950"
    }
  ],
  "screens": [
    {
      "id": "ui.title_menu",
      "group": "flow",
      "name": "主标题菜单",
      "english_name": "Title Menu",
      "default_status": "proto_review",
      "order": 1,
      "path": "screens/title_menu.html"
    },
    {
      "id": "ui.origin_select",
      "group": "flow",
      "name": "四初始出身选择面板",
      "english_name": "Origin / Class Select",
      "default_status": "final_review",
      "order": 2,
      "path": "screens/origin_select.html"
    },
    {
      "id": "ui.chapter_transition",
      "group": "flow",
      "name": "章节标题与过章转场",
      "english_name": "Chapter Transition & Loading",
      "default_status": "proto_review",
      "order": 3,
      "path": "screens/chapter_transition.html"
    },
    {
      "id": "ui.exploration_hud",
      "group": "explore",
      "name": "探索常驻 HUD",
      "english_name": "Exploration HUD",
      "default_status": "proto_review",
      "order": 4,
      "path": "screens/exploration_hud.html"
    },
    {
      "id": "ui.dialogue_box",
      "group": "explore",
      "name": "分支对话与检定面板",
      "english_name": "Dialogue & Skill Check",
      "default_status": "proto_review",
      "order": 5,
      "path": "screens/dialogue_box.html"
    },
    {
      "id": "ui.investigation_journal",
      "group": "explore",
      "name": "调查手记与线索推理本",
      "english_name": "Investigation Journal",
      "default_status": "unity_wip",
      "order": 6,
      "path": "screens/investigation_journal.html"
    },
    {
      "id": "ui.world_map",
      "group": "explore",
      "name": "区域手绘地图面板",
      "english_name": "Region Map",
      "default_status": "proto_review",
      "order": 7,
      "path": "screens/world_map.html"
    },
    {
      "id": "ui.battle_hud",
      "group": "combat",
      "name": "战斗主 HUD（时间轴/技能栏/行动资源）",
      "english_name": "Battle HUD",
      "default_status": "final_review",
      "order": 8,
      "path": "BattleHUD_Prototype.html"
    },
    {
      "id": "ui.battle_tooltip",
      "group": "combat",
      "name": "瞄准预测与技能/地表悬浮卡",
      "english_name": "Combat Preview & Skill Tooltip",
      "default_status": "final_review",
      "order": 9,
      "path": "screens/battle_tooltip.html"
    },
    {
      "id": "ui.battle_result",
      "group": "combat",
      "name": "战后结算 / 战败重开弹窗",
      "english_name": "Battle Result Overlay",
      "default_status": "proto_review",
      "order": 10,
      "path": "screens/battle_result.html"
    },
    {
      "id": "ui.character_sheet",
      "group": "character",
      "name": "角色面板与详细属性抽屉",
      "english_name": "Character Sheet",
      "default_status": "proto_review",
      "order": 11,
      "path": "screens/character_sheet.html"
    },
    {
      "id": "ui.inventory_equip",
      "group": "character",
      "name": "背包、装备与快捷消耗品",
      "english_name": "Inventory & Equipment",
      "default_status": "proto_review",
      "order": 12,
      "path": "screens/inventory_equip.html"
    },
    {
      "id": "ui.skillbook_sin",
      "group": "character",
      "name": "技能书与七罪权柄接枝面板",
      "english_name": "Skillbook & Sin Grafting",
      "default_status": "proto_review",
      "order": 13,
      "path": "screens/skillbook_sin.html"
    },
    {
      "id": "ui.pause_menu",
      "group": "system",
      "name": "ESC 暂停菜单",
      "english_name": "Pause Menu",
      "default_status": "proto_review",
      "order": 14,
      "path": "screens/pause_menu.html"
    },
    {
      "id": "ui.save_load",
      "group": "system",
      "name": "存档与读档管理页",
      "english_name": "Save & Load Slots",
      "default_status": "proto_review",
      "order": 15,
      "path": "screens/save_load.html"
    },
    {
      "id": "ui.settings",
      "group": "system",
      "name": "画质、音频与操控设置页",
      "english_name": "Settings Panel",
      "default_status": "proto_review",
      "order": 16,
      "path": "screens/settings.html"
    }
  ]
};
