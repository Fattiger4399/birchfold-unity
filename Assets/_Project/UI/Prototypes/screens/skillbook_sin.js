(() => {
  let mode = 0,
    ix = 0,
    sl = 1,
    sin = 2,
    reference = -1,
    origin = Rules.classes.indexOf(UI.cls());
  const sins = ["傲慢", "嫉妒", "暴怒", "怠惰", "贪婪", "暴食", "色欲"];
  const names = ["主动技能", "常驻被动", "七罪权柄接枝"];
  function assign(slot, id) {
    const c = Rules.classes[origin];
    if (!c.starting_skills.some((s) => s.skill_id === id)) return;
    const loadout = [...Kit.slots(c.class_id)],
      old = loadout.indexOf(id);
    if (old !== -1 && old !== slot) loadout[old] = loadout[slot];
    loadout[slot] = id;
    (journey.loadouts ||= {})[c.class_id] = loadout;
    chooseOrigin(origin);
    toast("已装配至快捷槽 " + (slot + 1));
    redraw();
  }
  function growth(skill) {
    const ref = Rules.growth[reference],
      details = ref
        ? [ref["技能被动效果"] || "", ref["主动效果"] || ""].join("\n").trim().split("\n")
        : [skill.description];
    return `<h3>技能等级 · SL ${sl}</h3>${tabs(["SL 1", "SL 10", "SL 20"], [1, 10, 20].indexOf(sl), "level:")}
    <div class="rank-notes">${list(details, (t) => {
      const level = Number(t.match(/^(\d+)级/)?.[1] || 1);
      return `<p class="${sl >= level ? "unlocked" : "locked"}">${badge("SL " + level)} ${esc(t)}</p>`;
    })}</div>
    ${!ref && sl > 1 ? "<small>此开局技能沿用基础条款，发布表未配置独立等级阈值。</small>" : ""}
    ${select("查阅成长条款", ["当前开局技能", "图鉴 · 盾牌专精", "图鉴 · 魔能抵挡"], reference + 1, "reference")}`;
  }
  function render() {
    const c = Rules.classes[origin],
      s = c.starting_skills[ix];
    background(mode === 2 ? 6 : 2);
    director(names, mode);
    host.innerHTML = `<div class="layout">${kicker("Grimoire · 凡人出身 × 七罪权柄", "技能书")}<div class="between" style="margin-bottom:18px">${tabs(names, mode, "mode:")}${select(
      "凡人出身",
      Rules.classes.map((c) => c.name),
      origin,
      "origin",
    )}</div><div class="columns"><aside class="plate stack scroll" style="width:610px"><h2>${c.name}</h2><p>${c.archetype_summary}</p>
      ${mode === 0 ? list(c.starting_skills, (v, i) => skillCard(v, "skill:" + i, ix === i)) : mode === 1 ? `<h3>${c.passive.name}</h3><p>${c.passive.design_intent}</p>${list(c.dialogue_tags, badge)}` : `<img style="width:230px;margin:auto" alt="${c.name}" src="${portrait(c.portrait_key)}"><p>${Rules.tracks.track_1_origin_class}</p>`}</aside>
      <section class="plate scroll flex">${mode === 0 ? `<small>${s.english_name}</small><h2>${icon(battleSkill(s.skill_id).icon)} ${s.name}</h2>${facts(s)} ${list(battleSkill(s.skill_id).reactions, badge)}<div class="rule"></div>${growth(s)}` : mode === 1 ? `<small>常驻被动</small><h2>${c.passive.name}</h2><p class="letter">${c.lore_background}</p><div class="rule"></div>${list(c.dialogue_tags, badge)}` : `<small>第二轨 · 罪子权柄</small><h2>以身承罪</h2><p>${Rules.tracks.track_2_sin_scions}</p><div class="sin-nodes">${list(sins, (n, i) => btn(n, "sin:" + i, { on: sin === i, tip: i === 2 ? "查阅以身承怒结局" : "封缄权柄" }))}</div><h3>${sins[sin]} · ${sin === 2 ? "以身承怒" : "封缄"}</h3><p>${sin === 2 ? Chapters[1].dialogue.scenes.at(-1).nodes.end_ch2_bear_wrath.scene_end.summary : "凡人承接罪子之力可解锁咒术与特殊交互，未回收的权柄保持封缄。"}</p>${badge(sin === 2 ? "收益 · 黑砧怒锤" : "收益 · 罪主咒术")}${badge(sin === 2 ? "代价 · 怒纹与紫契相噬" : "代价 · 性格偏移与业障反噬")}`}</section></div>
      <footer class="loadout forged-frame"><div><small>战斗快捷栏</small><span>${mode === 0 ? "点击槽位或拖入技能" : "已装配"}　</span></div>${list(Kit.slots(c.class_id), (id, i) => btn(icon(id ? battleSkill(id).icon : "emptyDiamond") + `<small>${i + 1}　${id ? battleSkill(id).name : "空槽"}</small>`, "slot:" + i, { cls: "slot", tip: id ? battleSkill(id).desc : "空快捷槽" }))}${btn("进入战斗", "battle")}</footer></div>`;
    if (mode === 0)
      host.querySelectorAll('[data-action^="skill:"]').forEach((b) => {
        b.draggable = true;
        b.ondragstart = (e) =>
          e.dataTransfer.setData(
            "text/plain",
            c.starting_skills[+b.dataset.action.split(":")[1]].skill_id,
          );
      });
    host.querySelectorAll('[data-action^="slot:"]').forEach((b, i) => {
      b.ondragover = (e) => e.preventDefault();
      b.ondrop = (e) => {
        e.preventDefault();
        assign(i, e.dataTransfer.getData("text/plain"));
      };
    });
  }
  function action(a) {
    const [k, v] = splitAction(a);
    if (k === "mode") mode = +v;
    if (k === "skill") {
      ix = +v;
      reference = -1;
    }
    if (k === "level") sl = [1, 10, 20][+v];
    if (k === "sin") sin = +v;
    if (k === "slot") {
      if (mode === 0) assign(+v, Rules.classes[origin].starting_skills[ix].skill_id);
      else toast("请先选择主动技能");
      return;
    }
    if (k === "battle") {
      chooseOrigin(origin);
      forward("battle_hud");
      return;
    }
    redraw();
  }
  UI.mount(
    render,
    action,
    (k) => {
      if (k === "Escape" || k.toLowerCase() === "k") forward("exploration_hud");
      else if (/^[1-6]$/.test(k)) action("slot:" + (+k - 1));
      else return;
      return true;
    },
    (k, i) => {
      if (k === "origin") {
        origin = i;
        ix = 0;
        reference = -1;
      } else reference = i - 1;
      redraw();
    },
  );
})();
