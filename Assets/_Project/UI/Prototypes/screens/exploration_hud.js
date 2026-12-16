(() => {
  let ch = UI.chapter(),
    focus = 0;
  const dock = [
    ["J", "调查手记", "inspect", "investigation_journal"],
    ["C", "角色", "armor", "character_sheet"],
    ["I", "背包", "pouch", "inventory_equip"],
    ["K", "技能书", "bell", "skillbook_sin"],
    ["M", "地图", "lantern", "world_map"],
    ["Esc", "菜单", "guard", "pause_menu"],
  ];
  function hotspots() {
    const c = Chapters[ch];
    return [
      [c.interiors[0].name, c.interiors[0].atmosphere, 39, 63, "world_map"],
      [
        c.clues[0].title,
        c.clues[0].polished_text || c.chain[0].evidence,
        57,
        54,
        "investigation_journal",
      ],
      [
        c.dialogue.speakers[ch ? "npc.innkeeper_brenna" : "npc.herbalist"].name,
        c.dialogue.scenes[ch ? 0 : 1].location_name,
        67,
        44,
        "dialogue_box",
      ],
      ch
        ? [c.sites[4].name, c.sites[4].environment_narrative, 48, 35, "world_map"]
        : [c.sites[2].name, c.sites[2].sightline_rule, 49, 35, "world_map"],
    ];
  }
  function render() {
    const c = Chapters[ch],
      site = c.sites.find((s) => s.site_id === journey["position" + ch]) || c.sites[0],
      goal = tracked(ch),
      hero = CLASSES[UI.cls().class_id];
    background(ch ? 5 : 1);
    UI.stage.classList.add("hud-view");
    director(["桦坡村", "黑砧矿镇"], ch);
    host.innerHTML = `<aside class="hud-block compass-hud"><small>W　─　◇ N ◇　─　E</small><strong>${site.name} · ${site.elevation} m</strong><div>追踪　${goal.name} · ${goal.sightline_rule}</div></aside>
    ${list(hotspots(), (h, i) => `<button class="control hotspot" data-action="spot:${i}" data-tip="${esc(h[0] + "　[E] 交互")}" aria-label="${esc(h[0])}" style="left:${h[2]}%;top:${h[3]}%">${["⌂", "◇", "♙", "⚙"][i]}</button>`)}
    <div class="hud-block party">${list([hero, SPIRIT_ALLY], (v, i) => `<div class="arc" data-tip="${v.name}　生命 ${v.hp}/${v.maxHp}　魔力 ${v.mp}/${v.maxMp}" style="--life:${(50 * v.hp) / v.maxHp}%;--mana:${50 + (50 * v.mp) / v.maxMp}%"><img alt="${v.name}" src="${UI.asset(v.portrait)}"></div>`)}</div>
    <nav class="hud-block dock">${list(dock, ([key, name, glyph, page]) => btn(icon(glyph) + `<kbd>${key}</kbd>`, "dock:" + page, { tip: name }))}</nav>`;
  }
  function action(a) {
    const [k, v] = splitAction(a);
    if (k === "dock") {
      if (v === "pause_menu") journey.pauseFrom = "exploration_hud";
      forward(v);
      return;
    }
    if (k === "mode") {
      ch = +v;
      chapterMode(ch);
      redraw();
    } else if (k === "spot") {
      focus = +v;
      const h = hotspots()[focus];
      modal(
        h[0],
        `<p>${esc(h[1])}</p>`,
        { world_map: "查看地图", dialogue_box: "交谈", investigation_journal: "检查线索" }[h[4]],
        () => {
          if (focus === 0) setTrack(ch, ch ? "02" : "01");
          if (focus === 2) journey.dialogueScene = ch ? 0 : 1;
          if (focus === 1) {
            (journey.known ||= {})[Chapters[ch].clues[0].clue_id] = true;
          }
          if (focus === 3) setTrack(ch, ch ? "05" : "03");
          forward(h[4]);
        },
      );
    }
  }
  host.addEventListener("mouseover", (e) => {
    const h = e.target.closest(".hotspot");
    if (h) focus = +h.dataset.action.split(":")[1];
  });
  UI.mount(render, action, (k) => {
    if (k.toLowerCase() === "e") {
      action("spot:" + focus);
      return true;
    }
    const d = dock.find((x) => x[0].toLowerCase() === (k === "Escape" ? "esc" : k.toLowerCase()));
    if (d) {
      if (k === "Escape") journey.pauseFrom = "exploration_hud";
      forward(d[3]);
      return true;
    }
  });
})();
