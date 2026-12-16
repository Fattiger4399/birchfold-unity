(() => {
  let filter = 0,
    pocket = 0,
    trinket = 3;
  const c = UI.cls(),
    id = c.class_id;
  const resources = Chapters[0].resource_zones;
  const items = [
    ...Kit.gear.map((g) => ({ ...g, category: 1 })),
    ...Kit.consumables.map((g) => ({ ...g, category: 2 })),
    { name: "污染样本", desc: resources[3].narrative_note, icon: "vial", category: 3 },
    ...Chapters[0].clues
      .filter((x) => ["02A", "02B", "05"].includes(x.clue_id))
      .map((g) => ({ name: g.title, desc: g.polished_text, icon: "inspect", category: 3 })),
    { name: "精炼铅块", desc: Chapters[1].resource_zones[9].item, icon: "flint", category: 4 },
  ];
  const labels = {
    WATER_DEFENSE: "水防御",
    FIRE_DEFENSE: "火防御",
    SLASH_DEFENSE: "斩击防御",
    LIGHTNING_DEFENSE: "雷防御",
    MAX_HP: "最大生命",
    INITIATIVE: "先攻",
    MOVE_METERS: "移动米数",
    CRIT_CHANCE: "暴击率",
  };
  const target = (g) => (Kit.slot(g) === 3 ? trinket : Kit.slot(g));
  function compare(g) {
    const worn = Kit.lookup(Kit.equipped(id)[target(g)]),
      left = Kit.stats[worn?.name] || {},
      right = Kit.stats[g.name] || {};
    const keys = [...new Set([...Object.keys(left), ...Object.keys(right)])];
    return `<div class="columns"><div class="flex"><small>已装备</small><h3>${worn?.name || "空槽"}</h3><p>${worn?.desc || "—"}</p></div><div class="flex"><small>待穿戴</small><h3>${g.name}</h3><p>${g.desc}</p></div></div><div class="rule"></div>${
      keys
        .map((k) => {
          const d = (right[k] || 0) - (left[k] || 0);
          return `<span class="${d > 0 ? "up" : d < 0 ? "down" : ""}">${labels[k]} ${d > 0 ? "+" : ""}${k === "CRIT_CHANCE" ? Math.round(d * 100) + "%" : d}　</span>`;
        })
        .join("") || "常驻面板差值 0 · 特效见物品说明"
    }`;
  }
  function render() {
    background(4);
    director(["全部", "装备", "消耗品", "线索", "材料"], filter);
    host.innerHTML = `<div class="layout">${kicker("Equipment · 行旅物资", "背包与装备")}<div class="columns"><aside class="plate stack scroll" style="width:600px"><div class="between"><h2>${c.name}</h2>${badge("装备人偶")}</div><div class="gear-doll" style="--effigy:url('${portrait(c.portrait_key)}')">${list(Kit.equipped(id), (n, i) => btn(icon(Kit.lookup(n)?.icon || "emptyDiamond") + `<span><small>${Kit.names[i]}</small>${n || "空槽"}</span>`, "equipped:" + i, { on: i === trinket, tip: Kit.lookup(n)?.desc || "可装配饰品" }))}</div><h3>战斗口袋</h3><div class="row">${list(Kit.pockets(), (n, i) => btn(icon(Kit.consumables.find((g) => g.name === n)?.icon || "pouch") + `<small>${i + 1}</small>`, "pocket:" + i, { cls: "slot", on: i === pocket, tip: n }))}</div><small>选择口袋，再点击消耗品装入。</small></aside><section class="plate flex stack"><div class="between"><h2>行囊</h2>${tabs(["全部", "装备", "消耗品", "线索", "材料"], filter, "mode:")}</div><div class="item-grid scroll">${list(items, (g, i) => (!filter || filter === g.category ? btn(icon(g.icon) + `<strong>${g.name}</strong><small>${g.slot || resources.find((r) => r.item.startsWith(g.name))?.zone_id || ["", "装备", "消耗品", "线索", "材料"][g.category]}</small>`, "item:" + i) : ""))}</div></section></div></div>`;
  }
  function action(a) {
    const [k, v] = splitAction(a),
      i = +v;
    if (k === "mode") filter = i;
    if (k === "pocket") {
      pocket = i;
      filter = 2;
    }
    if (k === "equipped") {
      if (i >= 3) trinket = i;
      filter = 1;
      toast("查看装备 · " + Kit.names[i]);
    }
    if (k === "item") {
      const g = items[i];
      if (g.category === 1) {
        const names = [...Kit.equipped(id)],
          slot = target(g),
          old = names.indexOf(g.name);
        if (old >= 0 && old !== slot) names[old] = names[slot];
        names[slot] = g.name;
        (journey.equipment ||= {})[id] = names;
        toast("已装备　" + g.name);
      } else if (g.category === 2) {
        const p = [...Kit.pockets()],
          old = p.indexOf(g.name);
        if (old >= 0 && old !== pocket) p[old] = p[pocket];
        p[pocket] = g.name;
        journey.pockets = p;
        toast("口袋 " + (pocket + 1) + "　" + g.name);
      } else {
        modal(g.name, `<p>${g.desc}</p>`, "收起", () => {});
        return;
      }
      Shell.save();
    }
    redraw();
  }
  function inspect(e) {
    const b = e.target.closest('[data-action^="item:"]');
    if (!b) return;
    const g = items[+b.dataset.action.split(":")[1]];
    UI.tooltip(g.category === 1 ? compare(g) : `<h3>${g.name}</h3><p>${g.desc}</p>`, b);
  }
  host.addEventListener("mouseover", inspect);
  host.addEventListener("focusin", inspect);
  host.addEventListener("mouseout", (e) => {
    if (
      e.target.closest('[data-action^="item:"]') &&
      !e.target.closest("button")?.contains(e.relatedTarget)
    )
      UI.tip.hidden = true;
  });
  UI.mount(render, action, (k) => {
    if (k === "Escape" || k.toLowerCase() === "i") forward("exploration_hud");
    else if (/^[1-5]$/.test(k)) action("mode:" + (+k - 1));
    else return;
    return true;
  });
})();
