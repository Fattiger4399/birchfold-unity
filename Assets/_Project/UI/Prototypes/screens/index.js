(() => {
  const groups = Catalog.groups,
    previews = [0, 0, 7, 1, 4, 2, 3, 1, 2, 6, 0, 4, 6, 1, 8, 5];
  const boards = ["style_calibration_board", "style1_vs_style1b_board", "style1_progression_board"];
  let group = -1,
    query = "",
    board = 0;
  function cards() {
    const screens = Catalog.screens.filter(
      (s) =>
        (group < 0 || s.group === groups[group].id) &&
        (s.name + s.english_name + s.id).toLowerCase().includes(query.toLowerCase()),
    );
    document.querySelector("#cards").innerHTML =
      list(screens, (s) => {
        const status = Catalog.statuses.find((v) => v.id === s.default_status);
        return `<a class="folio" href="${Shell.link(s.id.slice(3))}" style="--thumb:url('${photo(previews[s.order - 1])}')"><span class="folio-top">${esc(groups.find((g) => g.id === s.group).label.slice(4))}<i>${esc(status.label)}</i></span><strong>${esc(s.name.split("（")[0])}</strong><small>${esc(s.english_name)}</small></a>`;
      }) || "<p>没有匹配的页面。</p>";
  }
  function render() {
    background(0);
    director(["全部页面", "风格校准"], board);
    host.innerHTML = `<div class="layout archive"><div class="archive-hero"><div><small>BIRCHFOLD &nbsp; / &nbsp; INTERFACE ATLAS</small><h1>北境界面图录</h1><p>桦坡村与冬牧林　<span>◆</span>　黑砧矿镇与断桥冶坊</p><div class="row">${goBtn("从标题试玩　↗", "title_menu", { cls: "gold" })}${goBtn("进入战斗手稿", "battle_hud")}</div></div><aside><b>16 <em>/ 16</em></b><small>原型入口已就绪</small><div>${Catalog.statuses
      .map((t) => {
        const n = Catalog.screens.filter((s) => s.default_status === t.id).length;
        return n ? `<span>${t.label} ${n}</span>` : "";
      })
      .join("　")}</div></aside></div>
      ${
        board
          ? `<div class="row">${btn("返回页面图录", "mode:0")}</div><div class="calibration">${list(boards, (x, i) => btn(`<img src="${UI.asset("style_samples/" + x + ".png")}" alt="${["风格校准板", "克制油画对照", "油画演进"][i]}">`, "sample:" + i))}</div>`
          : `<div class="between catalog-filters">${tabs(["全部", ...groups.map((g) => g.label.slice(4))], group + 1, "group:")}<input class="search" aria-label="查找页面" placeholder="查找页面…" value="${esc(query)}"></div><div class="folio-grid scroll" id="cards"></div>`
      }</div>`;
    if (!board) {
      cards();
      host.querySelector(".search").oninput = (e) => {
        query = e.target.value;
        cards();
      };
    }
  }
  UI.mount(
    render,
    (a) => {
      const [k, v] = splitAction(a);
      if (k === "sample") {
        modal(
          "风格校准",
          `<img style="width:100%" src="${UI.asset("style_samples/" + boards[+v] + ".png")}">`,
          "返回图录",
          () => {},
        );
        return;
      }
      if (k === "group") group = +v - 1;
      else board = +v;
      redraw();
    },
    (k) => {
      if (k === "Enter") {
        forward("title_menu");
        return true;
      }
    },
  );
})();
