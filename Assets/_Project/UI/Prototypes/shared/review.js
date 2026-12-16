"use strict";
const UI = (() => {
  const stage = document.querySelector("#canvas"),
    host = document.querySelector("#content");
  const top = document.querySelector("#reviewStates"),
    pop = document.querySelector("#popup");
  const tip = document.querySelector("#tip"),
    notice = document.querySelector("#notice");
  const state = Shell.shared;
  const escapes = { "<": "&lt;", ">": "&gt;", "&": "&amp;", '"': "&quot;", "'": "&#39;" };
  const esc = (value) => String(value ?? "").replace(/[&<>"']/g, (c) => escapes[c]);
  const art = [
    "01_plate02_church_ridge_vista.png",
    "02_bg3_tactical_village.png",
    "04_hero_rift_hollow_05.png",
    "00_north_up_ortho.png",
    ...[
      "03_ch2_west_town_dusk",
      "02_ch2_canyon_185m_hero",
      "05_ch2_foundry_and_furnace",
      "06_ch2_poi18_final_vista",
      "01_ch2_ortho_overview",
    ].map((x) => "Chapter2_Blackanvil/" + x + ".png"),
  ];
  const asset = (relative) => new URL(relative, Shell.root).href;
  const photo = (i) => asset("../../../../VerificationRenders/" + art[i]);
  const portrait = (key) => asset(PORTRAITS[key] || "../BattleHUD/Editor/PortraitGatekeeper.png");
  const background = (i) => {
    stage.style.setProperty("--land", `url("${photo(i)}")`);
  };
  const icon = (key) =>
    `<span class="art-icon" aria-hidden="true">${SVG_ICONS[key] || SVG_ICONS.inspect}</span>`;
  const btn = (label, action, opts = {}) =>
    `<button type="button" data-action="${esc(action)}" class="control ${esc(opts.cls || "")}${opts.on ? " chosen" : ""}" ${opts.disabled ? "disabled" : ""} ${opts.tip ? `data-tip="${esc(opts.tip)}"` : ""}>${label}</button>`;
  const badge = (t) => `<span class="badge">${esc(t)}</span>`;
  const kicker = (en, title) =>
    `<header class="section-head"><small>${esc(en)}</small><h1>${esc(title)}</h1></header>`;
  const meter = (now, max, type = "hp") =>
    `<span class="meter ${type}" role="meter" aria-valuenow="${now}" aria-valuemin="0" aria-valuemax="${max}"><i style="width:${(100 * now) / max}%"></i></span>`;
  const list = (v, fn) => v.map(fn).join("");
  const select = (label, values, chosen, id) =>
    `<label class="select-label">${esc(label)} <select aria-label="${esc(label)}" data-select="${id}">${list(values, (v, i) => `<option value="${i}" ${i === chosen ? "selected" : ""}>${esc(v)}</option>`)}</select></label>`;
  let paint, act, keys, changes, confirmFn, timer, opener;
  function tooltip(html, anchor, corner) {
    const rect = stage.getBoundingClientRect(),
      r = anchor.getBoundingClientRect(),
      scale = rect.width / 1920;
    tip.innerHTML = html;
    tip.hidden = false;
    let x = (r.left - rect.left) / scale,
      y = (r.top - rect.top) / scale;
    if (corner) {
      x = corner.includes("右") ? 1912 : 8;
      y = corner.includes("下") ? 1072 : 8;
    }
    const width = tip.offsetWidth,
      height = tip.offsetHeight,
      gap = 14;
    let left = x + gap,
      topY = y + (corner ? gap : r.height / scale + gap);
    if (left + width > 1912) left = x - width - gap;
    if (topY + height > 1072) topY = y - height - gap;
    tip.style.left = Math.max(8, Math.min(1912 - width, left)) + "px";
    tip.style.top = Math.max(8, Math.min(1072 - height, topY)) + "px";
  }
  function toast(msg) {
    notice.textContent = msg;
    notice.hidden = false;
    clearTimeout(timer);
    timer = setTimeout(() => (notice.hidden = true), 2300);
  }
  function close() {
    pop.hidden = true;
    confirmFn = null;
    opener?.focus?.();
  }
  function modal(title, body, yes, fn, allowCancel = true) {
    opener = document.activeElement;
    confirmFn = fn;
    tip.hidden = true;
    pop.innerHTML = `<section class="forged-frame modal-box" role="dialog" aria-modal="true" aria-label="${esc(title)}"><h2>${esc(title)}</h2><div class="modal-body">${body}</div><footer>${allowCancel ? btn("取消", "@close") : ""} ${btn(esc(yes), "@yes", { cls: "gold" })}</footer></section>`;
    pop.hidden = false;
    pop.querySelector("button").focus();
  }
  function redraw() {
    tip.hidden = true;
    paint();
  }
  function mount(render, action, keyHandler, changeHandler) {
    paint = render;
    act = action;
    keys = keyHandler;
    changes = changeHandler;
    redraw();
  }
  document.addEventListener("click", (e) => {
    const b = e.target.closest("[data-action]");
    if (!b || b.disabled) return;
    const a = b.dataset.action;
    if (a === "@close") return close();
    if (a === "@yes") {
      const f = confirmFn;
      close();
      return f?.();
    }
    if (!pop.hidden) return;
    if (a.startsWith("go:")) return Shell.go(a.slice(3));
    act?.(a, b);
  });
  document.addEventListener("change", (e) => {
    if (e.target.dataset.select) changes?.(e.target.dataset.select, +e.target.value);
  });
  document.addEventListener("keydown", (e) => {
    if (e.defaultPrevented || e.ctrlKey || e.metaKey || e.altKey) return;
    if (!pop.hidden) {
      if (e.key === "Escape") {
        e.preventDefault();
        if (pop.querySelector('[data-action="@close"]')) close();
        else pop.querySelector('[data-action="@yes"]').click();
      }
      if (e.key === "Tab") {
        e.preventDefault();
        const bs = [...pop.querySelectorAll("button")];
        bs[(bs.indexOf(document.activeElement) + 1) % bs.length].focus();
      }
      return;
    }
    if (
      e.target.matches("input,select,textarea") ||
      (e.target.closest(".director-bar") && e.key === "Enter")
    )
      return;
    if (e.key === "Enter" && e.target.matches("button,a")) return;
    if (keys?.(e.key, e) === true) e.preventDefault();
  });
  for (const [enter, leave] of [
    ["mouseover", "mouseout"],
    ["focusin", "focusout"],
  ]) {
    document.addEventListener(enter, (e) => {
      const el = e.target.closest("[data-tip]");
      if (el && !el.contains(e.relatedTarget)) tooltip(esc(el.dataset.tip), el);
    });
    document.addEventListener(leave, (e) => {
      const el = e.target.closest("[data-tip]");
      if (el && !el.contains(e.relatedTarget)) tip.hidden = true;
    });
  }
  const cls = () => Rules.classes.find((c) => c.class_id === state.origin) || Rules.classes[0];
  const chapter = () => (state.chapter === 1 ? 1 : 0);
  const tabs = (labels, current, prefix) =>
    `<div class="tabs">${list(labels, (x, i) => btn(esc(x), prefix + i, { on: i === current }))}</div>`;
  function director(labels, current) {
    top.innerHTML = tabs(labels, current, "mode:");
  }
  function exitDesktop() {
    modal("退出桌面", "<p>结束本次原型试玩。</p>", "退出试玩", () => {
      host.innerHTML = `<article class="center-plaque forged-frame"><h1>旅程已暂停</h1>${btn("返回标题", "go:title_menu", { cls: "gold" })}</article>`;
      host.querySelector("button").focus();
    });
  }
  return {
    stage,
    host,
    top,
    pop,
    tip,
    esc,
    photo,
    asset,
    portrait,
    background,
    icon,
    btn,
    badge,
    kicker,
    meter,
    list,
    select,
    tooltip,
    toast,
    modal,
    close,
    redraw,
    mount,
    cls,
    chapter,
    tabs,
    director,
    exitDesktop,
    state,
  };
})();
const {
  host,
  top: directorHost,
  esc,
  photo,
  portrait,
  background,
  icon,
  btn,
  badge,
  kicker,
  meter,
  list,
  select,
  tabs,
  director,
  modal,
  toast,
  redraw,
} = UI;
const journey = UI.state;
const forward = (id) => Shell.go(id);
const goBtn = (label, page, opts) => btn(label, "go:" + page, opts);
const facts = (s) =>
  [s.actionKind === "primary" ? "主行动" : "副行动", s.mpCost + " MP", s.range + " m"]
    .map(badge)
    .join("");
const battleSkill = (id) =>
  Object.values(CLASSES)
    .flatMap((c) => c.skills)
    .find((s) => s.id === id);
const skillCard = (s, action, selected = false, showHooks = false) =>
  btn(
    `${icon(battleSkill(s.skill_id).icon)}<span><strong>${esc(s.name)}</strong><small>${s.actionKind === "primary" ? "主行动" : "副行动"} · ${s.mpCost} MP · ${s.range} m</small>${showHooks ? `<small class="hook-label">${esc(battleSkill(s.skill_id).reactions.join(" · ") || "无地表反应")}</small>` : ""}</span>`,
    action,
    { on: selected, cls: "skill-card", tip: s.description },
  );
const splitAction = (a) => a.split(":");
function chapterMode(i) {
  journey.chapter = i;
  Shell.save();
}
function chooseOrigin(i) {
  journey.origin = Rules.classes[i].class_id;
  Shell.save();
}
function tracked(i) {
  return Chapters[i].sites.find((x) => x.site_id === journey["track" + i]) || Chapters[i].sites[0];
}
function setTrack(i, id) {
  journey["track" + i] = id;
  Shell.save();
}
function checkpoint(ch, site, origin) {
  return {
    ch,
    site,
    origin,
    time: Date.now(),
    seconds: Math.max(0, Math.floor((Date.now() - journey.started) / 1000)),
    track: journey["track" + ch],
    clues: structuredClone(journey.known || {}),
    loadouts: structuredClone(journey.loadouts || {}),
    pockets: structuredClone(journey.pockets || null),
    equipment: structuredClone(journey.equipment || {}),
  };
}
journey.started ||= Date.now();
function saves() {
  if (!journey.slots) {
    journey.slots = [
      [0, 0, 0],
      [0, 4, 1],
      [1, 1, 2],
      [1, 14, 3],
    ]
      .map(([ch, site, cl]) =>
        checkpoint(ch, Chapters[ch].sites[site].site_id, Rules.classes[cl].class_id),
      )
      .concat(null, null);
    journey.auto = checkpoint(UI.chapter(), tracked(UI.chapter()).site_id, UI.cls().class_id);
    Shell.save();
  }
  return journey.slots;
}
function snapshotNow() {
  const i = UI.chapter();
  return checkpoint(i, journey["position" + i] || Chapters[i].sites[0].site_id, UI.cls().class_id);
}
function restoreSlot(s) {
  Object.assign(journey, {
    chapter: s.ch,
    origin: s.origin,
    known: structuredClone(s.clues || {}),
    loadouts: structuredClone(s.loadouts || {}),
    pockets: structuredClone(s.pockets || null),
    equipment: structuredClone(s.equipment || {}),
    started: Date.now() - s.seconds * 1000,
  });
  journey["position" + s.ch] = s.site;
  setTrack(s.ch, s.track || s.site);
  if (s.combat) {
    journey.returnBattle = true;
    journey.pausedBattle = structuredClone(s.combat);
    forward("battle_hud");
  } else forward("exploration_hud");
}
