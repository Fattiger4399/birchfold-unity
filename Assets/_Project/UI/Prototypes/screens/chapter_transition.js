(() => {
  let mode = journey.showEnding ? 1 : 0,
    pick = 0,
    progress = 0,
    clock;
  const endings = Object.values(Chapters[0].dialogue.scenes.at(-1).nodes).filter(
    (n) => n.scene_end?.ending_id,
  );
  delete journey.showEnding;
  pick = Math.max(
    0,
    endings.findIndex((n) => n.scene_end.ending_id === journey.ending),
  );
  function loading() {
    clearInterval(clock);
    progress = 0;
    clock = setInterval(() => {
      progress = Math.min(100, progress + 2);
      update();
      if (progress === 100) clearInterval(clock);
    }, 120);
  }
  function update() {
    if (mode !== 2) return;
    const tip = Chapters[1].sites[[0, 4, 14, 17][Math.min(3, Math.floor(progress / 26))]];
    host.querySelector("#progress").style.width = progress + "%";
    host.querySelector("#loadPercent").textContent = progress + "%";
    host.querySelector("#travelTip").textContent = tip.field_note_summary;
    host.querySelector('[data-action="enter"]').disabled = progress < 100;
  }
  function render() {
    background([0, 2, 5][mode]);
    director(["开场卷轴", "结局回显", "加载第二章"], mode);
    const end = endings[pick];
    host.innerHTML = `<div class="layout"><section class="transition">${
      mode === 0
        ? `<small>CHAPTER I　◆　第一章</small><div class="rule"></div><h1>被污染的村庄</h1><h2>桦坡村与冬牧林</h2><p class="letter">${Chapters[0].dialogue.scenes[0].nodes.intro_01.text}</p>${btn("进入共用农院　↗", "enter", { cls: "gold" })}`
        : mode === 1
          ? `<small>CHAPTER I　◆　终章抉择</small><h1>${end.scene_end.ending_title}</h1>${tabs(
              endings.map((n) => n.scene_end.ending_title),
              pick,
              "end:",
            )}<p class="letter" style="margin-top:25px">${end.text}</p><p>${end.scene_end.summary}</p><div class="rule"></div><p>${Chapters[0].chain[3].deduction}</p>${btn("循线北上", "mode:2", { cls: "gold" })}`
          : `<small>CHAPTER II　◆　第二章</small><h1>${Chapters[1].name}</h1><div class="loading-track"><i id="progress"></i></div><small id="loadPercent"></small><p class="letter" id="travelTip"></p><div class="row">${btn("重播转场", "replay")}${btn("进入冻辙驿口", "enter", { cls: "gold" })}</div>`
    }</section></div>`;
    update();
  }
  function action(a) {
    const [k, v] = splitAction(a);
    if (k === "mode") {
      clearInterval(clock);
      mode = +v;
      if (mode === 2) loading();
    }
    if (k === "end") {
      pick = +v;
      journey.ending = endings[pick].scene_end.ending_id;
    }
    if (k === "replay") loading();
    if (k === "enter") {
      if (mode === 2 && progress < 100) return;
      chapterMode(mode === 2 ? 1 : 0);
      forward("exploration_hud");
      return;
    }
    redraw();
  }
  UI.mount(render, action, (k) => {
    if (k === "Enter") {
      action(mode === 1 ? "mode:2" : "enter");
      return true;
    }
    if (k === "Escape") {
      forward("title_menu");
      return true;
    }
  });
})();
