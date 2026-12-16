"use strict";
const Shell = (() => {
  const page = document.body.dataset.screen;
  const root = new URL("../", document.currentScript.src);
  const link = (key) =>
    new URL(
      key === "index" ? "index.html" : Catalog.screens.find((s) => s.id === "ui." + key).path,
      root,
    ).href;
  const key = "birchfold.review.v1";
  const load = (storage, fallback) => {
    try {
      return JSON.parse(storage()) ?? fallback;
    } catch {
      return fallback;
    }
  };
  const shared = Object.assign(
    {},
    load(() => localStorage.getItem(key), {}),
    load(() => (window.name.startsWith(key) ? window.name.slice(key.length) : ""), {}),
  );
  function save() {
    const serialized = JSON.stringify(shared);
    window.name = key + serialized;
    try {
      localStorage.setItem(key, serialized);
    } catch {}
  }
  function go(id) {
    save();
    location.assign(link(id));
  }
  const bar = document.querySelector(".director-bar");
  const battle = page === "battle_hud";
  if (!battle) {
    bar.innerHTML = `<span class="director-title">桦坡村 · 导演评审</span>
      <div class="d-group"><span class="d-label">视口</span><button class="d-btn active" data-res="1080p">1920 × 1080</button><button class="d-btn" data-res="1440p">2560 × 1440</button></div>
      <div class="d-group"><button class="d-btn active" data-fit="fit">适应窗口</button><button class="d-btn" data-fit="fill">铺满</button></div>
      <div id="reviewStates" class="d-group"></div><span class="viewport-meta" id="viewportMeta"></span>`;
  }
  if (battle) {
    const fill = document.createElement("button");
    fill.className = "d-btn";
    fill.dataset.fit = "fill";
    fill.textContent = "铺满";
    document.querySelector("[data-res='1440p']").after(fill);
  }
  const nav = document.createElement("div");
  nav.className = "d-group director-nav";
  const select = document.createElement("select");
  select.setAttribute("aria-label", "速切原型页面");
  select.title = "16 页速切";
  Catalog.screens.forEach((s) =>
    select.add(new Option(`${String(s.order).padStart(2, "0")} · ${s.name}`, s.id.slice(3))),
  );
  select.value = page === "index" ? "" : page;
  select.onchange = () => go(select.value || "index");
  if (page === "index") nav.append("页面速切 ");
  nav.append(select);
  const home = document.createElement("a");
  home.className = "d-btn";
  home.textContent = "总览";
  home.href = link("index");
  home.onclick = save;
  nav.append(home);
  bar.insertBefore(nav, document.querySelector("#viewportMeta"));
  const viewport = document.querySelector("#gameViewport");
  const stage = document.querySelector("#stageWrapper");
  const canvas = document.querySelector("#canvas");
  // Preserve the original rasterization and 1920-unit hit-test space at both review resolutions.
  const film = battle ? document.createElement("div") : viewport;
  if (battle) {
    film.className = "review-film";
    viewport.before(film);
    film.append(viewport);
  }
  let res = battle ? "fit" : "1080p",
    fit = "fit";
  function scale() {
    const bounds = stage.getBoundingClientRect();
    const width = res === "1440p" ? 2560 : 1920,
      height = (width * 9) / 16;
    const pad = (battle ? res === "fit" : fit === "fill") ? 0 : 12;
    const ratio = (fit === "fill" ? Math.max : Math.min)(
      (bounds.width - pad) / width,
      (bounds.height - pad) / height,
    );
    film.style.width = width + "px";
    film.style.height = height + "px";
    if (canvas) canvas.style.zoom = width / 1920;
    const displayScale = battle ? (ratio * width) / 1920 : ratio;
    viewport.style.transform = `scale(${displayScale.toFixed(4)})`;
    document.querySelector("#viewportMeta").textContent =
      `${res === "fit" ? "16:9" : width + "×" + height} · ${Math.round(ratio * 100)}%${battle ? " · 单图标60px" : ""}`;
  }
  bar.addEventListener("click", (e) => {
    const b = e.target.closest("[data-res],[data-fit]");
    if (!b) return;
    const attr = b.dataset.res ? "res" : "fit";
    bar.querySelectorAll("[data-" + attr + "]").forEach((x) => x.classList.toggle("active", x === b));
    if (attr === "res") {
      res = b.dataset.res;
      if (battle) {
        fit = "fit";
        bar.querySelector("[data-fit]").classList.remove("active");
      }
    } else if (battle) {
      fit = fit === "fill" ? "fit" : "fill";
      b.classList.toggle("active", fit === "fill");
    } else fit = b.dataset.fit;
    stage.classList.toggle("fill-mode", battle ? res === "fit" : fit === "fill");
    scale();
  });
  window.addEventListener("resize", scale);
  scale();
  return { page, root, link, go, shared, save, scale };
})();
