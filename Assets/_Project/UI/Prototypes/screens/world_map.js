(() => {
  let ch = UI.chapter(),
    selected = tracked(ch).site_id,
    zoom = 1,
    dx = 0,
    dy = 0,
    drag = null;
  const layers = [true, true, false, false];
  function project([x, y]) {
    const [w, h] = Chapters[ch].size,
      viewH = ch ? 669.375 : 338,
      viewW = (viewH * 16) / 9;
    return [50 + (100 * (x - w / 2)) / viewW, 50 - (100 * (y - h / 2)) / viewH];
  }
  function format(xy) {
    const [x, y] = project(xy);
    return `left:${x}%;top:${y}%;`;
  }
  function poly(points) {
    return points
      .map((xy) =>
        project(xy)
          .map((n, i) => n * (i ? 9 : 16))
          .join(","),
      )
      .join(" ");
  }
  function transform() {
    const view = host.querySelector(".map-window"),
      plane = view.querySelector(".map-plane");
    dx = Math.min(0, Math.max(view.clientWidth * (1 - zoom), dx));
    dy = Math.min(0, Math.max(view.clientHeight * (1 - zoom), dy));
    plane.style.transform = `translate(${dx}px,${dy}px) scale(${zoom})`;
    host.querySelector("#zoomReadout").textContent = Math.round(zoom * 100) + "%";
  }
  function magnify(f, x, y) {
    const view = host.querySelector(".map-window");
    x ??= view.clientWidth / 2;
    y ??= view.clientHeight / 2;
    const scale = Math.min(3, Math.max(1, zoom * f));
    dx = x - ((x - dx) * scale) / zoom;
    dy = y - ((y - dy) * scale) / zoom;
    zoom = scale;
    transform();
  }
  function render() {
    background(ch ? 5 : 0);
    director(["桦坡村", "黑砧矿镇"], ch);
    const c = Chapters[ch],
      s = c.sites.find((v) => v.site_id === selected) || c.sites[0],
      player = c.sites.find((v) => v.site_id === journey["position" + ch]) || c.sites[0];
    const [w, h] = c.size,
      low = project([0, h]),
      high = project([w, 0]);
    const mask = UI.asset("shared/" + (ch ? "cinder_overlay.png" : "blight_overlay.png"));
    host.innerHTML = `<div class="layout">${kicker("Regional atlas · " + w + " × " + h + " m", c.name)}<div class="columns"><section class="cartography"><div class="map-window" aria-label="区域地图，滚轮缩放并拖拽平移"><div class="map-plane"><img src="${photo(ch ? 8 : 3)}" alt="北向正交地形">
    ${layers[1] ? `<img src="${mask}" alt="" style="position:absolute;left:${low[0]}%;top:${low[1]}%;width:${high[0] - low[0]}%;height:${high[1] - low[1]}%;opacity:.75;filter:none">` : ""}
    <svg viewBox="0 0 1600 900" aria-hidden="true">${layers[1] ? list(c.water, (path) => `<polyline points="${poly(path)}" fill="none" stroke="${ch ? "#97b6ba" : "#897090"}" stroke-width="4"/>`) : ""}${layers[2] ? list(c.monster_zones, (z) => `<polygon points="${poly(z.polygon)}" fill="#8e423c66" stroke="#c28569"/>`) : ""}</svg>
    ${layers[0] ? list(c.sites, (v) => `<button class="map-pin ${v.site_id === s.site_id ? "chosen" : ""}" data-action="pin:${v.site_id}" data-tip="${esc(v.name + " · " + v.field_note_summary)}" style="${format(v.blender_xy)}">${v.site_id}</button>`) : ""}
    ${["monster_zones", "resource_zones"].map((key, i) => (layers[i + 2] ? list(c[key], (z, j) => `<button class="map-pin" style="${format(z.xy)};border-radius:2px;color:${i ? "#a5cea1" : "#efb29c"}" data-action="zone:${key}:${j}" data-tip="${esc(z.name)}">${z.zone_id}</button>`) : "")).join("")}
    <span class="map-player" title="当前位置 · ${player.name}" style="${format(player.blender_xy)}">▴</span></div></div></section>
    <aside class="map-side plate scroll"><div class="compass-rose">N<br>✥</div><small>站点 ${s.site_id}　/　${c.sites.length}</small><h2>${s.name}</h2><p>${s.field_note_summary}</p><p>${s.sightline_rule}</p><small>当前追踪　${tracked(ch).name}</small><div class="rule"></div><h3>地图图层</h3>${tabs(["站点", ch ? "熔渣与水系" : "污染与水系", "刷怪区", "资源点"], -1, "layer:")}<div class="row">${btn("−", "out")}${btn("归位", "reset")}${btn("＋", "in")}<span id="zoomReadout"></span></div>${goBtn("返回探索", "exploration_hud")}</aside></div></div>`;
    host.querySelectorAll('[data-action^="layer:"]').forEach((b, i) => {
      b.classList.toggle("chosen", layers[i]);
      b.setAttribute("aria-pressed", layers[i]);
    });
    const view = host.querySelector(".map-window");
    view.onwheel = (e) => {
      e.preventDefault();
      const r = view.getBoundingClientRect();
      magnify(
        e.deltaY < 0 ? 1.22 : 1 / 1.22,
        ((e.clientX - r.left) * view.clientWidth) / r.width,
        ((e.clientY - r.top) * view.clientHeight) / r.height,
      );
    };
    view.onpointerdown = (e) => {
      if (e.target.closest("button")) return;
      drag = [e.clientX, e.clientY, dx, dy];
      view.setPointerCapture(e.pointerId);
    };
    view.onpointermove = (e) => {
      if (!drag) return;
      const scale = view.clientWidth / view.getBoundingClientRect().width;
      dx = drag[2] + (e.clientX - drag[0]) * scale;
      dy = drag[3] + (e.clientY - drag[1]) * scale;
      transform();
    };
    view.onpointerup = view.onpointercancel = () => (drag = null);
    transform();
  }
  function action(a) {
    const [k, v, j] = splitAction(a);
    if (k === "mode") {
      ch = +v;
      chapterMode(ch);
      selected = tracked(ch).site_id;
      zoom = 1;
      dx = dy = 0;
    }
    if (k === "layer") layers[+v] = !layers[+v];
    if (k === "pin") {
      selected = v;
      setTrack(ch, v);
      toast("已追踪　" + tracked(ch).name);
    }
    if (k === "zone") {
      const z = Chapters[ch][v][+j];
      modal(z.name, `<p>${esc(z.item || z.bypass_hint)}</p>`, "查看地图", () => {});
      return;
    }
    if (k === "in" || k === "out") {
      magnify(k === "in" ? 1.35 : 1 / 1.35);
      return;
    }
    if (k === "reset") {
      zoom = 1;
      dx = dy = 0;
    }
    redraw();
  }
  UI.mount(render, action, (k) => {
    if (k === "Escape" || k.toLowerCase() === "m") forward("exploration_hud");
    else if (k === "+" || k === "=") action("in");
    else if (k === "-") action("out");
    else return;
    return true;
  });
})();
