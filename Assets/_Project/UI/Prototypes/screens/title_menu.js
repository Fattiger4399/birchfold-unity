(() => {
  let chapter = UI.chapter(),
    empty = false;
  const actions = ["continue", "go:origin_select", "read", "settings", "exit"];
  function render() {
    saves();
    const recent = [journey.auto, ...journey.slots].filter(Boolean).sort((a, b) => b.time - a.time)[0];
    background(chapter ? 4 : 0);
    directorHost.innerHTML =
      tabs(["桦坡村黄昏", "黑砧矿镇"], chapter, "chapter:") +
      tabs(["有存档", "无存档"], +empty, "empty:");
    const loc = Chapters[recent.ch].sites.find((s) => s.site_id === recent.site);
    host.innerHTML = `<div class="embers">${Array.from({ length: 18 }, (_, i) => `<i style="--x:${(i * 37) % 100}%;--delay:-${i * 0.83}s"></i>`).join("")}</div><section class="title-block"><small>BIRCHFOLD</small><h1>桦坡村<span>与冬牧林</span></h1><div class="rule"></div><div class="menu-stack">${list(["继续旅程", "开始新旅程", "读取存档", "系统设置", "退出桌面"], (x, i) => btn(`${x}<kbd>${i + 1}</kbd>`, actions[i], { disabled: !i && empty, tip: i === 0 ? (empty ? "尚无旅程记录" : loc.name) : x }))}</div><p class="muted" style="margin-top:22px">${empty ? "尚无旅程记录" : `最近存档　${Chapters[recent.ch].name} · ${loc.name}`}</p></section><div class="meta-footer"><kbd>1–5</kbd> 选择　<kbd>Enter</kbd> 继续　　v1.0</div>`;
  }
  function action(a) {
    if (a === "continue") {
      if (!empty)
        restoreSlot([journey.auto, ...saves()].filter(Boolean).sort((a, b) => b.time - a.time)[0]);
    } else if (a === "read" || a === "settings") {
      journey.returnPage = "title_menu";
      forward(a === "read" ? "save_load" : "settings");
    } else if (a === "exit") UI.exitDesktop();
    else {
      const [k, v] = splitAction(a);
      if (k === "chapter") chapter = +v;
      else if (k === "empty") empty = !!+v;
      redraw();
    }
  }
  UI.mount(render, action, (k) => {
    const i = k === "Enter" ? 0 : Number(k) - 1;
    if (i >= 0 && i < 5) {
      host.querySelectorAll(".menu-stack button")[i]?.click();
      return true;
    }
  });
})();
