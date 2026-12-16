(() => {
  let ix = Rules.classes.indexOf(UI.cls()),
    skill = 0;
  function render() {
    const c = Rules.classes[ix],
      b = c.base_stats,
      s = c.starting_skills[skill];
    background(0);
    director(
      Rules.classes.map((c) => c.name),
      ix,
    );
    host.innerHTML = `<div class="layout">${kicker("Origins · 第一章", "选择你的出身")}<div class="columns"><nav class="stack rail">${list(Rules.classes, (v, i) => btn(`<img src="${portrait(v.portrait_key)}" alt=""><span>${v.name}<small>${v.english_name.split("/")[0]}</small></span>`, "mode:" + i, { on: i === ix }))}</nav><div class="effigy forged-frame"><small>${esc(c.english_name)}</small><img src="${portrait(c.portrait_key)}" alt="${c.name}立绘"><h2>${c.name}</h2><p>${esc(c.archetype_summary)}</p></div><section class="plate scroll flex"><h2>${c.name}</h2><p class="letter">${c.lore_background}</p><div class="fact-grid">${list(
      [
        ["生命", b.MAX_HP],
        ["魔力", b.MAX_MP],
        ["先攻", b.INITIATIVE],
        ["移动", b.MOVE_METERS + " m"],
      ],
      (x) => `<div><small>${x[0]}</small><b>${x[1]}</b></div>`,
    )}</div><h3>${c.passive.name} · 职业被动</h3><p>${c.passive.design_intent}</p><div class="skills-grid">${list(c.starting_skills, (s, i) => skillCard(s, "skill:" + i, i === skill, true))}</div><div class="rule"></div><strong>${s.name}</strong> ${facts(s)}<p>${s.description}</p><div>${list(c.dialogue_tags, badge)}</div></section></div><div class="between" style="padding-top:20px">${goBtn("返回标题", "title_menu")}${btn("以此出身启程　↗", "start", { cls: "gold" })}</div></div>`;
  }
  function action(a) {
    const [k, v] = splitAction(a);
    if (k === "mode") {
      ix = +v;
      skill = 0;
    }
    if (k === "skill") skill = +v;
    if (k === "start") {
      const c = Rules.classes[ix];
      modal("以" + c.name + "启程", `<p>${c.lore_background}</p>`, "启程", () => {
        chooseOrigin(ix);
        chapterMode(0);
        journey.started = Date.now();
        journey.known = {};
        delete journey.track0;
        delete journey.track1;
        delete journey.position0;
        delete journey.position1;
        delete journey.showEnding;
        delete journey.ending;
        journey.loadouts = {};
        journey.equipment = {};
        journey.pockets = null;
        forward("chapter_transition");
      });
      return;
    }
    redraw();
  }
  UI.mount(render, action, (k) => {
    if (/^[1-4]$/.test(k)) action("mode:" + (+k - 1));
    else if (k === "Enter") action("start");
    else if (k === "Escape") forward("title_menu");
    else return;
    return true;
  });
})();
