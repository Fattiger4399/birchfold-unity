(() => {
  let ch = UI.chapter(),
    sceneIndex = journey.dialogueScene ?? 1,
    nodeId,
    history = [],
    flags = new Set(),
    clues = new Set(),
    drawer = false,
    long = false;
  delete journey.dialogueScene;
  const book = () => Chapters[ch].dialogue,
    scene = () => book().scenes[sceneIndex],
    node = () => scene().nodes[nodeId];
  function enter(id) {
    nodeId = id;
    const n = node();
    (n.set_flags || []).forEach((x) => flags.add(x));
    (n.grant_clues || []).forEach((x) => {
      clues.add(x);
      (journey.known ||= {})[x] = true;
    });
    history.push([book().speakers[n.speaker].name, n.text]);
  }
  function reset() {
    flags = new Set();
    clues = new Set([...Object.keys(journey.known || {}), ...(scene().recommended_clues || [])]);
    history = [];
    drawer = false;
    enter(
      long
        ? Object.keys(scene().nodes).sort(
            (a, b) => scene().nodes[b].text.length - scene().nodes[a].text.length,
          )[0]
        : scene().start_node,
    );
  }
  function options() {
    const choices = (node().choices || []).slice();
    const origin = UI.cls().class_id;
    if (ch === 0 && nodeId === "intro_01" && origin === "class.gatekeeper")
      choices.push({ label: "[守门人] 辨认灰铜铃，与守誓之灵共鸣", next_node: "intro_02" });
    if (ch === 0 && nodeId === "ep_02" && origin === "class.bailiff")
      choices.push({
        label: "[裁债审计] 核对祭坛免税契的涂改与教区印章",
        next_node: "ep_03_altar_covenant_found",
      });
    return choices;
  }
  function available(c) {
    return (
      (c.requires_clues || []).every((x) => clues.has(x)) &&
      (c.requires_flags || []).every((x) => flags.has(x))
    );
  }
  const bonus = (c) => UI.cls().dialogue_stat_bonuses[c.stat] ?? book().stats_schema[c.stat].base_bonus;
  function render() {
    UI.stage.classList.add("dialog-view");
    background(ch ? 4 : 0);
    director(["第一章", "第二章", "长文本压力"], long ? 2 : ch);
    const b = book(),
      s = scene(),
      n = node(),
      who = b.speakers[n.speaker],
      key =
        n.speaker === "hero.protagonist"
          ? UI.cls().portrait_key
          : who.portrait_key || { "ally.spirit_warden": "OathSpirit" }[n.speaker];
    const image = PORTRAITS[key] ? portrait(key) : photo(ch ? 4 : 0);
    host.innerHTML = `<div class="dialog-tools between"><div>${select(
      "场景",
      b.scenes.map((x) => x.title),
      sceneIndex,
      "scene",
    )} ${select(
      "出身",
      Rules.classes.map((c) => c.name),
      Rules.classes.indexOf(UI.cls()),
      "origin",
    )}</div>${btn("对话记录　" + history.length, "history", { on: drawer })}</div>
      <section class="dialog-card paper"><aside class="dialog-portrait"><img src="${image}" alt="${PORTRAITS[key] ? who.name : s.location_name}"><small>${PORTRAITS[key] ? "" : "地点图 · "}${esc(s.location_name)}</small></aside><div class="dialog-copy"><h2>${esc(who.name)}</h2><p class="letter">${esc(n.text)}</p>
      ${long ? `<small>田野手记</small><p class="letter">${esc(Chapters[ch].sites.find((x) => x.site_id === s.location_id)?.environment_narrative || Chapters[ch].sites[0].environment_narrative)}</p>` : ""}
      <div class="choices">${list(options(), (c, i) => btn(`<kbd>${i + 1}</kbd><span>${esc(c.label)}${c.check ? `　<strong>${Math.max(0, Math.min(20, 21 + bonus(c.check) - c.check.dc)) * 5}%</strong>` : ""}</span>`, "choice:" + i, { disabled: !available(c), tip: c.check ? `d20 + ${bonus(c.check)} ≥ ${c.check.dc}` : (c.requires_clues || []).join(" · ") }))}</div>
      ${n.scene_end ? `<p>${esc(n.scene_end.summary)}</p>${btn(n.scene_end.next_scene ? "继续旅程" : "返回探索", "next", { cls: "gold" })}` : ""}</div></section>
      ${drawer ? `<aside class="drawer plate"><div class="between"><h2>对话记录</h2>${btn("合上", "history")}</div>${list(history, ([w, t]) => `<h3>${esc(w)}</h3><p>${esc(t)}</p>`)}</aside>` : ""}`;
  }
  function action(a) {
    const [k, v] = splitAction(a);
    if (k === "mode") {
      long = +v === 2;
      if (!long) {
        ch = +v;
        chapterMode(ch);
      }
      sceneIndex = 1;
      reset();
    }
    if (k === "history") drawer = !drawer;
    if (k === "next") {
      const idx = book().scenes.findIndex((x) => x.scene_id === node().scene_end.next_scene);
      if (idx < 0) {
        if (ch === 0 && node().scene_end.ending_id) {
          journey.ending = node().scene_end.ending_id;
          journey.showEnding = true;
          forward("chapter_transition");
        } else forward("exploration_hud");
        return;
      }
      sceneIndex = idx;
      enter(scene().start_node);
    }
    if (k === "choice") {
      const c = options()[+v];
      if (!c || !available(c)) return;
      const finish = (id) => {
        history.push([UI.cls().name, c.label]);
        (c.set_flags || []).forEach((x) => flags.add(x));
        enter(id);
        redraw();
      };
      if (c.check) {
        const ck = c.check,
          roll = 1 + Math.floor(Math.random() * 20),
          b = bonus(ck),
          ok = roll + b >= ck.dc;
        modal(
          book().stats_schema[ck.stat].label + "检定",
          `<div class="die">${roll}</div><p>d20 ${roll} + ${b} = ${roll + b}　/　DC ${ck.dc}</p><h3>${ok ? "成功" : "失败"}</h3>`,
          "继续",
          () => {
            history.push(["检定", `d20 ${roll} + ${b} / DC ${ck.dc} · ${ok ? "成功" : "失败"}`]);
            finish(ok ? ck.success_node : ck.fail_node);
          },
          false,
        );
        return;
      }
      finish(c.next_node);
      return;
    }
    redraw();
  }
  reset();
  UI.mount(
    render,
    action,
    (k) => {
      if (drawer && k === "Escape") action("history");
      else if (/^[1-5]$/.test(k)) action("choice:" + (+k - 1));
      else if (k === "Enter") action(node().scene_end ? "next" : "choice:0");
      else if (k === "Escape") forward("exploration_hud");
      else return;
      return true;
    },
    (k, i) => {
      if (k === "scene") {
        sceneIndex = i;
        reset();
      } else chooseOrigin(i);
      redraw();
    },
  );
})();
