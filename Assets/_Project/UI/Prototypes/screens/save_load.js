(() => {
  let mode = 0;
  const labels = ["读取存档", "保存进度"];
  saves();
  function details(s) {
    const c = Chapters[s.ch],
      site = c.sites.find((p) => p.site_id === s.site),
      origin = Rules.classes.find((x) => x.class_id === s.origin);
    return `<strong>${site.name}</strong>　${badge(origin.name)}<small>${c.name} · ${Math.floor(s.seconds / 60)} 分 ${s.seconds % 60} 秒 · ${new Date(s.time).toLocaleString("zh-CN", { hour12: false })}</small>`;
  }
  function render() {
    background(UI.chapter() ? 4 : 0);
    director(labels, mode);
    host.innerHTML = `<div class="layout">${kicker("Chronicle · 旅程记录", "存档与读档")}<div class="between">${tabs(labels, mode, "mode:")}${btn("返回", "back")}</div><div class="plate between" style="padding:14px 24px;margin:16px 0"><div><small>自动存档</small>${details(journey.auto)}</div>${btn("读取自动存档", "load:auto")}</div><div class="save-grid">${list(saves(), (s, i) => `<article class="save-card plate"><small>手动槽位　${String(i + 1).padStart(2, "0")}</small>${s ? `<img src="${photo(s.ch ? (Number(s.site) >= 13 ? 6 : 4) : s.site === "05" ? 2 : 1)}" alt="${Chapters[s.ch].name}"><div>${details(s)}</div><div class="row">${btn(mode ? "覆盖" : "读取", (mode ? "save:" : "load:") + i, { cls: "gold" })}${btn("删除", "del:" + i, { cls: "danger" })}</div>` : `<h3>空槽位</h3>${btn("写入当前进度", "save:" + i, { disabled: !mode })}`}</article>`)}</div></div>`;
  }
  function action(a) {
    const [k, v] = splitAction(a),
      i = +v;
    if (k === "mode") {
      mode = i;
      redraw();
      return;
    }
    if (k === "back") {
      forward(journey.returnPage || "title_menu");
      return;
    }
    if (k === "load") {
      const s = v === "auto" ? journey.auto : saves()[i];
      if (s) modal("读取这段旅程？", details(s), "读取", () => restoreSlot(s));
      return;
    }
    const write = () => {
      journey.slots[i] = k === "del" ? null : snapshotNow();
      Shell.save();
      redraw();
      toast(k === "del" ? "已删除存档" : "已保存当前进度");
    };
    if (k === "del" || saves()[i])
      modal(
        k === "del" ? "删除存档？" : "覆盖存档？",
        `<p>手动槽位 ${i + 1}</p>${details(saves()[i])}`,
        k === "del" ? "确认删除" : "确认覆盖",
        write,
      );
    else write();
  }
  UI.mount(render, action, (k) => {
    if (k === "Escape") {
      action("back");
      return true;
    }
    if (/^[1-6]$/.test(k)) {
      action((mode ? "save:" : "load:") + (+k - 1));
      return true;
    }
  });
})();
