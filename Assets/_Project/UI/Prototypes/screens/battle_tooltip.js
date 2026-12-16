(() => {
  let mode = 0,
    origin = 0,
    ix = 0,
    corner = 0,
    all = true;
  const corners = ["左上", "右上", "右下", "左下"];
  const skills = () =>
    all ? Rules.classes.flatMap((c) => c.starting_skills) : Rules.classes[origin].starting_skills;
  function desc(i) {
    const s = mode === 1 ? Rules.surfaces[i] : skills()[i];
    return mode === 1
      ? `<h3>${s.name}</h3><small>${s.id}</small><p>${s.note}</p>`
      : `<h3>${s.name}</h3>${facts(s)}<p>${s.description}</p>${list(battleSkill(s.skill_id).reactions, badge)}`;
  }
  function aimPanel(s) {
    const skill = battleSkill(s.skill_id),
      owner = Rules.classes.find((c) => c.starting_skills.some((v) => v.skill_id === s.skill_id));
    const ally = ["skill.quicklime_pouch", "skill.lustral_wash", "skill.sin_transference"].includes(
      s.skill_id,
    );
    const bell = s.skill_id === "skill.tolling_bell",
      range = bell ? Rules.wetBell.damage : Rules.damage[s.skill_id];
    const name = ally ? "守誓之灵" : "失心农夫",
      crit = range[1] ? Math.round(owner.base_stats.CRIT_CHANCE * 100) + "%" : "—";
    return `<div class="aim-scene flex" style="background-image:linear-gradient(#0c0a0520,#0c0a0577),url('${photo(1)}')"><div class="target-name"><small>${name}</small><h2>命中 ${skill.hit}%</h2>暴击 ${crit}　·　豁免 ${bell ? Rules.wetBell.savePercent + "%" : "—"}</div><div class="target-reticle"><img alt="${name}" src="${portrait(ally ? "OathSpirit" : "Reaper")}"></div></div>
      <h3>命中后的伤害区间</h3><p>${range.join(" – ")} HP　${s.name} → ${name}</p><div>${list(skill.reactions, badge) || badge("无地表反应")}</div><small>东溪实测 · ${bell ? "湿透目标抵抗麻痹" : "此技能无独立豁免步骤"}</small>`;
  }
  function render() {
    background(2);
    director(["技能瞄准", "地表图鉴", "四角压力"], mode);
    const c = Rules.classes[origin],
      items = mode === 1 ? Rules.surfaces : skills(),
      s = items[ix] || items[0];
    host.innerHTML = `<div class="layout">${kicker("Combat inspection · 东溪试验田", "瞄准与地表预测")}<div class="columns"><section class="plate scroll" style="width:815px">${mode === 1 ? `<h3>两章地表　/　10</h3>` : tabs(["全部职业", ...Rules.classes.map((c) => c.name)], all ? 0 : origin + 1, "origin:")}<div class="skills-grid" style="margin-top:22px">${list(items, (s, i) => (mode === 1 ? btn(`<span>${s.name}<small>${s.id}</small></span>`, "entry:" + i, { on: i === ix, tip: s.note }) : skillCard(s, "entry:" + i, i === ix)))}</div><div class="rule"></div>${desc(ix)}</section><aside class="plate flex stack"><div id="aimPanel" class="flex stack">${mode === 1 ? `<div class="aim-scene flex" style="background-image:linear-gradient(#100e0a22,#100e0a77),url('${photo(ix >= 6 ? 6 : 1)}')"><div class="target-name"><small>${s.id}</small><h2>${s.name}</h2></div></div><h3>地表反应</h3><p>${s.note}</p>` : aimPanel(s)}</div>
    <div class="row">${btn("四角贴边测试", "stress", { cls: "gold" })}${mode === 2 ? btn("下一角　" + corners[(corner + 1) % 4], "corner") : ""}</div></aside></div></div>`;
    host.querySelectorAll('[data-action^="entry:"]').forEach((b) => b.removeAttribute("data-tip"));
    if (mode === 2) UI.tooltip(desc(ix), host.querySelector(".aim-scene"), corners[corner]);
  }
  function action(a) {
    const [k, v] = splitAction(a);
    if (k === "mode") {
      mode = +v;
      ix = 0;
    }
    if (k === "origin") {
      all = +v === 0;
      origin = Math.max(0, +v - 1);
      ix = 0;
    }
    if (k === "entry") ix = +v;
    if (k === "corner") corner = (corner + 1) % 4;
    if (k === "stress") {
      mode = 2;
      ix = 0;
      const anchor = host.querySelector(".aim-scene"),
        bounds = UI.stage.getBoundingClientRect();
      const ok = corners.every((c) => {
        UI.tooltip(desc(ix), anchor, c);
        const r = UI.tip.getBoundingClientRect();
        return (
          r.left >= bounds.left &&
          r.right <= bounds.right + 1 &&
          r.top >= bounds.top &&
          r.bottom <= bounds.bottom + 1
        );
      });
      toast(ok ? "四角通过 · 浮卡完整可见" : "浮卡超出舞台");
      corner = 0;
    }
    redraw();
  }
  function inspect(e) {
    const button = e.target.closest('[data-action^="entry:"]');
    if (!button) return;
    const i = Number(button.dataset.action.split(":")[1]);
    if (mode === 0) host.querySelector("#aimPanel").innerHTML = aimPanel(skills()[i]);
    UI.tooltip(desc(i), button);
  }
  host.addEventListener("mouseover", inspect);
  host.addEventListener("focusin", inspect);
  function leave(e) {
    const b = e.target.closest('[data-action^="entry:"]');
    if (b && !b.contains(e.relatedTarget)) {
      UI.tip.hidden = true;
      if (mode === 0) host.querySelector("#aimPanel").innerHTML = aimPanel(skills()[ix]);
    }
  }
  host.addEventListener("mouseout", leave);
  host.addEventListener("focusout", leave);
  UI.mount(render, action, (k) => {
    if (k === "Escape") forward("battle_hud");
    else if (k === "Enter") action(mode === 2 ? "corner" : "stress");
    else if (/^[1-4]$/.test(k) && mode !== 1) action("origin:" + k);
    else return;
    return true;
  });
})();
