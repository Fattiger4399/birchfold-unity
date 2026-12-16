(() => {
  let ix = Rules.classes.indexOf(UI.cls()),
    opened = false,
    bucket = 0;
  const resist = [
    ["SLASH", "挥砍"],
    ["PIERCE", "穿刺"],
    ["BLUNT", "钝击"],
    ["WATER", "水"],
    ["FIRE", "火"],
    ["ICE", "寒冰"],
    ["LIGHTNING", "雷电"],
    ["ARCANE", "奥法"],
    ["SHADOW", "暗影"],
    ["HOLY", "神圣"],
  ];
  const saveNames = [
    ["BODY", "身体"],
    ["MENTAL", "精神"],
    ["MAGIC", "魔法"],
    ["ENVIRONMENT", "环境"],
  ];
  const bucketRows = [
    ...resist.map(([key, label]) => [key + "_DEFENSE", label + "防御"]),
    ...resist.map(([key, label]) => [key + "_RESIST_PCT", label + "抗性"]),
    ...saveNames.map(([key, label]) => ["SAVE_" + key, label + "豁免"]),
    ["MAX_HP", "最大生命"],
    ["MAX_MP", "最大魔力"],
    ["INITIATIVE", "先攻"],
    ["MOVE_METERS", "移动"],
  ];
  function render() {
    const soul = ix === 4,
      c = Rules.classes[ix],
      unit = soul ? SPIRIT_ALLY : CLASSES[c.class_id],
      base = soul ? Rules.soul : c.base_stats,
      delta = soul ? {} : Kit.delta(c.class_id);
    const stat = (k) => (base[k] || 0) + (delta[k] || 0);
    background(0);
    director(["核心面板", "详细抗性"], +opened);
    host.innerHTML = `<div class="layout">${kicker("Character sheet · 同行者", "角色面板")}<div class="columns"><nav class="stack rail">${list([...Rules.classes.map((c) => ({ name: c.name, img: portrait(c.portrait_key) })), { name: SPIRIT_ALLY.name, img: UI.asset(SPIRIT_ALLY.portrait) }], (v, i) => btn(`<img src="${v.img}" alt="">${v.name}`, "char:" + i, { on: i === ix }))}</nav><div class="effigy forged-frame"><small>${unit.en}</small><img alt="${unit.name}" src="${UI.asset(unit.portrait)}"><h2>${unit.name}</h2><p>${unit.passive.name}</p></div>
    <section class="plate flex scroll"><div class="between"><h2>${unit.name}</h2>${badge("先攻 " + stat("INITIATIVE") + " · " + Math.floor(stat("INITIATIVE") / Rules.threshold) + " 档")}</div>
    <div class="between"><span>生命　${unit.hp} / ${stat("MAX_HP")}</span>${badge("临时护盾 +12")}</div>${meter(unit.hp, stat("MAX_HP"))}<p>魔力　${unit.mp} / ${stat("MAX_MP")}</p>${meter(unit.mp, stat("MAX_MP"), "mp")}
    <div class="fact-grid">${list(
      [
        ["力量", stat("STR")],
        ["魔力", stat("MAG")],
        ["敏捷", stat("AGI")],
        ["移动", stat("MOVE_METERS") + " m"],
      ],
      (x) => `<div><small>${x[0]}</small><b>${x[1]}</b></div>`,
    )}</div>
    <div>${list(
      ["主行动", "副行动", "反应"].map(
        (x, i) => x + " × " + stat(["MAIN_ACTION_COUNT", "SUB_ACTION_COUNT", "REACTION_COUNT"][i]),
      ),
      badge,
    )}</div><p>命中 ${Math.round(stat("HIT_CHANCE") * 100)}%　暴击 ${Math.round(stat("CRIT_CHANCE") * 100)}%　斩击防御 ${stat("SLASH_DEFENSE")}</p>
    ${btn(opened ? "收起详细面板　−" : "展开详细抗性与豁免抽屉　＋", "mode:" + Number(!opened), { cls: "gold" })}
    ${
      opened
        ? `<div class="details-body"><div class="rule"></div><h3>物理与元素防御 / 抗性</h3><div class="resist-grid">${list(resist, ([k, n]) => `<div>${n}<br><strong>${stat(k + "_DEFENSE")}</strong><small>抗性 ${stat(k + "_RESIST_PCT")}%</small></div>`)}</div><h3>负面豁免</h3><div class="resist-grid">${list(saveNames, ([k, n]) => `<div>${n}<br><strong>${stat("SAVE_" + k)}</strong></div>`)}</div><h3>三桶加成明细</h3>${select(
            "查阅属性",
            bucketRows.map((row) => row[1]),
            bucket,
            "bucket",
          )}<p>基础 ${base[bucketRows[bucket][0]] || 0}　／　加算 ${delta[bucketRows[bucket][0]] || 0}　／　乘算 ×1</p><small>当前装备与出身初装比较。未配置的属性按战斗面板默认值 0 展示。</small></div>`
        : `<div class="rule"></div><h3>${unit.passive.name}</h3><p>${unit.passive.desc}</p>`
    }</section></div></div>`;
  }
  UI.mount(
    render,
    (a) => {
      const [k, v] = splitAction(a);
      if (k === "mode") opened = !!+v;
      else ix = +v;
      redraw();
    },
    (k) => {
      if (/^[1-5]$/.test(k)) ix = +k - 1;
      else if (k === "Enter") opened = !opened;
      else if (k === "Escape") {
        if (opened) opened = false;
        else forward("exploration_hud");
      } else return;
      redraw();
      return true;
    },
    (key, value) => {
      if (key !== "bucket") return;
      const scroll = host.querySelector("section.scroll").scrollTop;
      bucket = value;
      redraw();
      host.querySelector("section.scroll").scrollTop = scroll;
    },
  );
})();
