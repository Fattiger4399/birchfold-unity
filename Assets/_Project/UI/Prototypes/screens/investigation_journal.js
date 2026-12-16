(() => {
  let ch = UI.chapter(),
    filter = 0,
    ix = 0,
    phase = 1;
  const labels = ["未查明", "已验证", "推理闭环"];
  function status(c) {
    const steps = Chapters[ch].chain,
      step = steps.find((s) => s.clue_ids.includes(c.clue_id));
    if (step && (phase === 2 || step.clue_ids.every((id) => journey.known?.[id]))) return 2;
    if (journey.known?.[c.clue_id] || (phase > 0 && steps[0].clue_ids.includes(c.clue_id))) return 1;
    return 0;
  }
  function render() {
    background(ch ? 4 : 0);
    directorHost.innerHTML =
      tabs(["第一章", "第二章"], ch, "chapter:") + tabs(["初访", "调查中", "结案"], phase, "mode:");
    const c = Chapters[ch],
      item = c.clues[ix],
      site = c.sites.find((s) => s.site_id === item.site_id) || c.sites[0];
    const step = c.chain.find((x) => x.clue_ids.includes(item.clue_id)),
      details =
        item.polished_text ||
        item.inspect_text ||
        item.text ||
        step?.evidence ||
        site.environment_narrative;
    const main = c.chain.find((s) => s.clue_ids.some((id) => !journey.known?.[id])) || c.chain.at(-1);
    host.innerHTML = `<div class="layout">${kicker("Field journal · " + c.name, "调查手记")}<div class="columns book"><section class="paper leaf-left"><small>调查目录</small><h2>${c.name}</h2><strong>主线　${phase === 2 ? c.chain.at(-1).deduction : main.question}</strong><p>支线　${c.resource_zones.at(-1).name}</p>${tabs(["全部", ...labels], filter, "filter:")}<div class="scroll">${list(c.clues, (x, i) => (!filter || status(x) === filter - 1 ? btn(`<span>${esc(x.title)}</span>${badge(labels[status(x)])}`, "clue:" + i, { cls: "line-item", on: ix === i }) : ""))}</div></section>
      <section class="leaf-right paper scroll"><small>田野笔记　/　${esc(item.clue_id)}</small><h2>${esc(item.title)}</h2>${badge("站点 " + site.site_id + " · " + site.name)}<p class="letter">${esc(details)}</p><div class="row">${btn("追踪此站点", "track")}${btn("记录实证", "verify", { disabled: !!journey.known?.[item.clue_id] })}</div><div class="rule"></div><h3>${ch ? "矿难推理链" : "污染推理链"}</h3><div class="chain">${list(c.chain, (s, i) => btn(s.site_id + " · " + c.sites.find((v) => v.site_id === s.site_id).name, "step:" + i, { on: step === s, tip: s.question }))}</div>${
        step
          ? `<strong>${esc(step.question)}</strong><p>${esc(step.deduction)}</p><div class="row">${list(
              step.clue_ids,
              (id) => {
                const j = c.clues.findIndex((x) => x.clue_id === id);
                return j < 0 ? "" : btn(esc(c.clues[j].title), "clue:" + j, { on: j === ix });
              },
            )}</div>`
          : ""
      }</section></div></div>`;
  }
  function action(a) {
    const [k, v] = splitAction(a),
      c = Chapters[ch];
    if (k === "chapter") {
      ch = +v;
      chapterMode(ch);
      ix = filter = 0;
    }
    if (k === "mode") phase = +v;
    if (k === "filter") {
      filter = +v;
      const next = c.clues.findIndex((x) => !filter || status(x) === filter - 1);
      if (next >= 0) ix = next;
    }
    if (k === "clue") ix = +v;
    if (k === "step") {
      const n = c.clues.findIndex((x) => c.chain[+v].clue_ids.includes(x.clue_id));
      if (n >= 0) {
        ix = n;
        filter = 0;
      }
    }
    if (k === "track") {
      setTrack(ch, c.clues[ix].site_id);
      forward("world_map");
      return;
    }
    if (k === "verify") {
      (journey.known ||= {})[c.clues[ix].clue_id] = true;
      Shell.save();
    }
    redraw();
  }
  UI.mount(render, action, (k) => {
    if (k === "Escape" || k.toLowerCase() === "j") {
      forward("exploration_hud");
      return true;
    }
    if (k === "Enter") {
      action("track");
      return true;
    }
  });
})();
