const state = {
  classId: "class.gatekeeper",
  controlled: "hero",
  preset: "fast",
  filter: "all",
  aimingSkillId: "skill.fireball",
  targetEnemyId: "reaper",
  ap: { primary: 1, secondary: 1, reaction: 1 },
  round: 1
};

const viewport = document.getElementById("gameViewport");
const tooltipEl = document.getElementById("floatingTooltip");
const toastEl = document.getElementById("combatToast");
let toastTimer = null;

function currentHero() { return state.controlled === "warden" ? SPIRIT_ALLY : CLASSES[state.classId]; }
function currentSkills(unit) {
  const stressSuffix = state.preset === "stress" ? "·初秋封雪旧誓超长中文检视" : "";
  const core = unit.skills.map((s, idx) => ({ ...s, name: idx === 2 && state.preset === "stress" ? s.name + stressSuffix : s.name }));
  return [...core, ...TACTICAL_SKILLS];
}
function currentStatuses() {
  if (state.preset === "stress") {
    return [
      { glyph: "盾", name: "旧誓临时护幕", stacks: 2, turns: 2, kind: "buff", desc: "吸收 14 点伤害，并在护盾破碎时净化 1 层污痕。" },
      { glyph: "火", name: "干枯麦茬剧烈灼烧", stacks: 3, turns: 2, kind: "debuff", desc: "回合开始受到火焰持续伤害，可被水龙或净水熄灭。" },
      { glyph: "污", name: "暗紫污液浸透污痕", stacks: 2, turns: 3, kind: "blight", desc: "被火焰命中时引发暗紫爆燃，需尽快冲刷或生石灰中和。" },
      { glyph: "电", name: "水面传导感电麻痹", stacks: 1, turns: 1, kind: "debuff", desc: "先攻顺位下降，移动力暂时 -2m。" },
      { glyph: "水", name: "湿透", stacks: 1, turns: 2, kind: "buff", desc: "火焰伤害减半，但更容易传导雷电。" },
      { glyph: "灯", name: "风灯定界余晖", stacks: 1, turns: 2, kind: "buff", desc: "本回合触发元素地表反应额外回复 2 点 MP。" }
    ];
  }
  if (state.preset === "slow") {
    return [
      { glyph: "乏", name: "法力枯竭", stacks: 1, turns: 1, kind: "debuff", desc: "当前蓝量不足以施放高耗法术。" },
      { glyph: "水", name: "湿透", stacks: 1, turns: 2, kind: "buff", desc: "站在东溪浅水中，火焰伤害减半。" }
    ];
  }
  return [
    { glyph: "盾", name: "誓约护盾", stacks: 1, turns: 2, kind: "buff", desc: "提供 12 点临时护盾。" },
    { glyph: "灯", name: "风灯定界", stacks: 1, turns: 3, kind: "buff", desc: "触发地表反应回复 2 MP。" },
    { glyph: "水", name: "湿透", stacks: 1, turns: 2, kind: "buff", desc: "火抗提升，遇雷传电。" }
  ];
}

function showToast(msg) {
  toastEl.textContent = msg;
  toastEl.classList.add("show");
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => toastEl.classList.remove("show"), 1900);
}

function showTooltip(html, anchorEl) {
  tooltipEl.innerHTML = html;
  tooltipEl.classList.add("visible");
  const vpRect = viewport.getBoundingClientRect();
  const elRect = anchorEl.getBoundingClientRect();
  const scale = vpRect.width / 1920;
  const relLeft = (elRect.left - vpRect.left) / scale;
  const relTop = (elRect.top - vpRect.top) / scale;
  const relW = elRect.width / scale;
  const ttW = 376;
  const ttH = tooltipEl.offsetHeight || 190;
  let left = relLeft + relW / 2 - ttW / 2;
  let top = relTop - ttH - 12;
  if (top < 118) top = relTop + elRect.height / scale + 12;
  left = Math.max(18, Math.min(1920 - ttW - 18, left));
  top = Math.max(18, Math.min(1080 - ttH - 18, top));
  tooltipEl.style.left = left + "px";
  tooltipEl.style.top = top + "px";
}
function hideTooltip() { tooltipEl.classList.remove("visible"); }

function buildSkillTile(sk, mpNow, primaryLeft, secondaryLeft) {
  const lacksMp = sk.mp > mpNow;
  const lacksAp = (sk.action === "primary" && primaryLeft === 0) || (sk.action === "secondary" && secondaryLeft === 0);
  const disabled = lacksMp || lacksAp;
  const isAiming = !disabled && state.aimingSkillId === sk.id;

  const btn = document.createElement("button");
  btn.className = `icon-slot el-${sk.el || "slash"}` + (isAiming ? " aiming" : "") + (disabled ? " unavailable" : "");
  btn.setAttribute("aria-label", sk.name);
  btn.innerHTML = `
    <span class="corner-key">${sk.key}</span>
    <span class="corner-gem">${sk.action === "primary" ? SVG_ICONS.gemPrimary : SVG_ICONS.gemSecondary}</span>
    <span class="icon-art">${SVG_ICONS[sk.icon] || SVG_ICONS.strike}</span>
    ${sk.mp > 0 ? `<span class="corner-cost ${lacksMp ? "oom" : ""}">${sk.mp}</span>` : ""}
  `;
  btn.onmouseenter = () => {
    const reason = lacksMp ? " · 法力不足" : lacksAp ? " · 行动点耗尽" : "";
    const reactionsHtml = sk.reactions && sk.reactions.length
      ? `<div class="tt-reactions"><span class="tt-reactions-label">地表与联动：</span>${sk.reactions.map(r => `<span class="rb-tag ${r.includes("燃") || r.includes("火") ? "fire" : r.includes("水") || r.includes("电") ? "water" : ""}">${r}</span>`).join("")}</div>`
      : "";
    showTooltip(`
      <div class="tt-header-with-icon">
        <div class="tt-mini-tile el-${sk.el || "slash"}">${SVG_ICONS[sk.icon] || SVG_ICONS.strike}</div>
        <div>
          <div class="tt-title">${sk.name}${reason}</div>
          <div class="tt-en">${sk.en} · 快捷键 [${sk.key}]</div>
        </div>
      </div>
      <div class="tt-meta-row">
        <span class="tt-chip ${sk.action}">${sk.action === "primary" ? "● 主行动" : "▲ 副行动"}</span>
        <span class="tt-chip mp">${sk.mp} MP</span>
        <span class="tt-chip">射程 ${sk.range > 0 ? sk.range + "m" : "自身"} · ${sk.traj}</span>
      </div>
      <div class="tt-desc">${sk.desc}</div>
      ${reactionsHtml}
    `, btn);
  };
  btn.onmouseleave = hideTooltip;
  btn.onclick = () => {
    if (disabled) { showToast(lacksMp ? `${sk.name}：法力不足（需 ${sk.mp} MP）` : `${sk.name}：行动点已耗尽`); return; }
    state.aimingSkillId = state.aimingSkillId === sk.id ? null : sk.id;
    showToast(state.aimingSkillId ? `瞄准：${sk.name}` : "已取消瞄准");
    renderAll();
  };
  return btn;
}

function buildEmptySlot(isScion = false) {
  const div = document.createElement("div");
  div.className = "icon-slot empty-slot" + (isScion ? " scion-socket" : "");
  div.innerHTML = `<span class="empty-sigil">${isScion ? SVG_ICONS.emptyScion : SVG_ICONS.emptyDiamond}</span>`;
  if (isScion) {
    div.onmouseenter = () => showTooltip(`
      <div class="tt-title">罪子权柄槽（未接枝）</div>
      <div class="tt-en">Sin Scion Graft Socket</div>
      <div class="tt-desc">主线回收七位罪子遗物后，可在此接枝对应的异化权柄技能。</div>
    `, div);
    div.onmouseleave = hideTooltip;
  }
  return div;
}

function renderAll() {
  const unit = currentHero();
  const heroBase = CLASSES[state.classId];
  const slow = state.preset === "slow";
  const stress = state.preset === "stress";
  const mpNow = slow ? 2 : unit.mp;
  const shieldNow = stress ? 14 : (state.preset === "fast" ? 12 : 0);

  document.getElementById("roundLabel").textContent = `第 ${String(state.round).padStart(2, "0")} 回合`;
  const phasePill = document.getElementById("phasePill");
  phasePill.textContent = slow ? "慢速阶段" : "快速阶段";
  phasePill.classList.toggle("is-slow", slow);

  const allUnits = [
    { id: "hero", name: heroBase.name, faction: "player", portrait: heroBase.portrait, hp: heroBase.hp, maxHp: heroBase.maxHp, mp: slow ? 2 : heroBase.mp, maxMp: heroBase.maxMp, bucket: slow ? "slow" : "fast", order: slow ? 1 : 5, x: 755, y: 455, mx: 108, my: 112 },
    { id: "warden", name: SPIRIT_ALLY.name, faction: "soul", portrait: SPIRIT_ALLY.portrait, hp: SPIRIT_ALLY.hp, maxHp: SPIRIT_ALLY.maxHp, mp: SPIRIT_ALLY.mp, maxMp: SPIRIT_ALLY.maxMp, bucket: "fast", order: 4, x: 640, y: 382, mx: 86, my: 98 },
    ...ENEMIES.map(e => ({ ...e, bucket: e.orderFast != null && !slow ? "fast" : "slow", order: e.orderFast != null && !slow ? e.orderFast : (e.orderSlow || 1) }))
  ];

  const renderBucket = (id, list) => {
    const el = document.getElementById(id);
    el.innerHTML = "";
    if (!list.length) { el.innerHTML = `<div class="empty-bucket-hint">已行毕</div>`; return; }
    list.forEach(u => {
      const card = document.createElement("div");
      card.className = `turn-card faction-${u.faction}` + (u.id === state.controlled ? " acting" : "");
      card.innerHTML = `<img src="${u.portrait}" alt="${u.name}" /><span class="order-num">${u.order}</span><div class="tc-name">${u.name}</div><div class="tc-hp"><div class="tc-hp-fill" style="width:${Math.round(100 * u.hp / u.maxHp)}%"></div></div>`;
      card.onclick = () => {
        if (u.id === "hero" || u.id === "warden") { state.controlled = u.id; state.aimingSkillId = currentHero().skills[1]?.id || null; }
        else { state.targetEnemyId = u.id; }
        renderAll();
      };
      el.appendChild(card);
    });
  };
  renderBucket("fastTurnCards", allUnits.filter(u => u.bucket === "fast").sort((a, b) => b.order - a.order));
  renderBucket("slowTurnCards", allUnits.filter(u => u.bucket === "slow").sort((a, b) => b.order - a.order));

  const allyList = document.getElementById("allyList");
  allyList.innerHTML = "";
  [{ key: "hero", tag: "我方 1", data: heroBase, faction: "player" }, { key: "warden", tag: "我方 2", data: SPIRIT_ALLY, faction: "soul" }].forEach(item => {
    const u = item.data;
    const uMp = item.key === "hero" && slow ? 2 : u.mp;
    const card = document.createElement("div");
    card.className = "side-card" + (state.controlled === item.key ? " selected" : "");
    card.innerHTML = `
      <div class="side-avatar ${item.faction === "soul" ? "soul" : ""}"><img src="${u.portrait}" alt="${u.name}" /></div>
      <div class="side-info">
        <div class="side-name-row"><span class="side-name">${u.name}</span><span class="side-role">${item.tag}</span></div>
        <div class="mini-trough"><div class="fill-hp" style="width:${Math.round(100 * u.hp / u.maxHp)}%"></div></div>
        <div class="mini-trough"><div class="fill-mp" style="width:${Math.round(100 * uMp / u.maxMp)}%"></div></div>
        <div class="mini-nums"><span>${u.hp}/${u.maxHp}</span><span>MP ${uMp}</span></div>
      </div>
    `;
    card.onclick = () => { state.controlled = item.key; state.aimingSkillId = currentHero().skills[0].id; showToast(`切换控制：${u.name}`); renderAll(); };
    allyList.appendChild(card);
  });

  const enemyList = document.getElementById("enemyList");
  enemyList.innerHTML = "";
  ENEMIES.forEach(e => {
    const card = document.createElement("div");
    card.className = "side-card " + (e.faction === "neutral" ? "neutral-item" : "enemy-item") + (state.targetEnemyId === e.id ? " targeted" : "");
    card.innerHTML = `
      <div class="side-avatar ${e.faction}"><img src="${e.portrait}" alt="${e.name}" /></div>
      <div class="side-info">
        <div class="side-name-row"><span class="side-name">${e.name}</span><span class="side-role" style="color:${e.faction === "neutral" ? "var(--neutral-ochre)" : "#d6887e"}">${e.role}</span></div>
        <div class="mini-trough"><div class="${e.faction === "neutral" ? "fill-neutral" : "fill-enemy"}" style="width:${Math.round(100 * e.hp / e.maxHp)}%"></div></div>
        <div class="enemy-intent">${e.intent}</div>
      </div>
    `;
    card.onclick = () => { state.targetEnemyId = e.id; showToast(`锁定目标：${e.name}`); renderAll(); };
    enemyList.appendChild(card);
  });

  const worldHost = document.getElementById("worldUnitsHost");
  const minimapUnits = document.getElementById("minimapUnits");
  worldHost.innerHTML = "";
  minimapUnits.innerHTML = "";
  allUnits.forEach(u => {
    const isActing = u.id === state.controlled;
    const isTargeted = u.id === state.targetEnemyId;
    const el = document.createElement("div");
    el.className = "world-unit" + (isActing ? " is-acting" : "") + (isTargeted ? " is-targeted" : "");
    el.style.left = u.x + "px"; el.style.top = u.y + "px";
    el.innerHTML = `
      <div class="overhead-plate">
        <div class="overhead-name">${u.name}</div>
        <div class="overhead-bars-slim">
          <div class="oh-hp-track"><div class="oh-hp ${u.faction}" style="width:${Math.round(100 * u.hp / u.maxHp)}%"></div></div>
          <div class="oh-mp-track"><div class="oh-mp" style="width:${Math.round(100 * u.mp / u.maxMp)}%"></div></div>
        </div>
      </div>
      <div class="unit-token faction-${u.faction}"><img src="${u.portrait}" alt="${u.name}" /></div>
      <div class="unit-base-ring"></div>
    `;
    el.onclick = () => { if (u.id === "hero" || u.id === "warden") state.controlled = u.id; else state.targetEnemyId = u.id; renderAll(); };
    worldHost.appendChild(el);

    const color = u.faction === "player" ? "#f0d79e" : u.faction === "soul" ? "#9d99e0" : u.faction === "enemy" ? "#d66258" : "#c79a4e";
    const dot = document.createElementNS("http://www.w3.org/2000/svg", "circle");
    dot.setAttribute("cx", u.mx); dot.setAttribute("cy", u.my); dot.setAttribute("r", isActing ? "5" : "4");
    dot.setAttribute("fill", color); dot.setAttribute("stroke", "#14100c"); dot.setAttribute("stroke-width", "1.4");
    minimapUnits.appendChild(dot);
    if (isActing || isTargeted) {
      const halo = document.createElementNS("http://www.w3.org/2000/svg", "circle");
      halo.setAttribute("cx", u.mx); halo.setAttribute("cy", u.my); halo.setAttribute("r", "9");
      halo.setAttribute("fill", "none"); halo.setAttribute("stroke", isActing ? "#f0d79e" : "#d66258"); halo.setAttribute("stroke-width", "1.2");
      minimapUnits.appendChild(halo);
    }
  });

  document.getElementById("heroName").textContent = unit.name;
  document.getElementById("heroSub").textContent = unit.en;
  document.getElementById("heroPortraitRing").classList.toggle("faction-soul", state.controlled === "warden");
  document.getElementById("heroPortraitImg").src = unit.portrait;

  const cap = Math.max(unit.maxHp, unit.hp + shieldNow);
  document.getElementById("heroHpBar").style.width = `${(100 * unit.hp / cap).toFixed(1)}%`;
  document.getElementById("heroShieldBar").style.width = `${(100 * shieldNow / cap).toFixed(1)}%`;
  document.getElementById("heroHpVal").textContent = shieldNow > 0 ? `${unit.hp}/${unit.maxHp} (+${shieldNow}盾)` : `${unit.hp} / ${unit.maxHp}`;
  document.getElementById("heroMpBar").style.width = `${(100 * mpNow / unit.maxMp).toFixed(1)}%`;
  document.getElementById("heroMpVal").textContent = `${mpNow} / ${unit.maxMp}`;

  document.getElementById("statsGrid").innerHTML = `
    <div class="stat-cell"><span class="stat-k">力量</span><span class="stat-v">${unit.stats.STR}</span></div>
    <div class="stat-cell"><span class="stat-k">魔力</span><span class="stat-v">${unit.stats.MAG}</span></div>
    <div class="stat-cell"><span class="stat-k">敏捷</span><span class="stat-v">${unit.stats.AGI}</span></div>
    <div class="stat-cell"><span class="stat-k">先攻</span><span class="stat-v">${unit.stats.INIT}</span></div>
    <div class="stat-cell"><span class="stat-k">暴击</span><span class="stat-v">${unit.stats.CRIT}</span></div>
    <div class="stat-cell"><span class="stat-k">物抗</span><span class="stat-v">${unit.stats.DEF.split("/")[3]}</span></div>
  `;
  document.getElementById("passiveHint").textContent = `被动：${unit.passive.name}`;
  const statsBox = document.getElementById("statsBox");
  statsBox.onmouseenter = () => showTooltip(`
    <div class="tt-title">${unit.name} · 核心属性</div>
    <div class="tt-en">${unit.en} · 水/火/雷/斩抗性 ${unit.stats.DEF}</div>
    <div class="tt-desc"><strong style="color:var(--gold)">【职业被动 · ${unit.passive.name}】</strong><br/>${unit.passive.desc}</div>
  `, statsBox);
  statsBox.onmouseleave = hideTooltip;

  const primaryLeft = state.ap.primary;
  const secondaryLeft = slow ? 0 : state.ap.secondary;
  const reactionLeft = state.ap.reaction;
  document.getElementById("apTokens").innerHTML = `
    <div class="ap-gem-cell primary ${primaryLeft === 0 ? "spent" : ""}">${SVG_ICONS.gemPrimary}<span>主 ${primaryLeft}</span></div>
    <div class="ap-gem-cell secondary ${secondaryLeft === 0 ? "spent" : ""}">${SVG_ICONS.gemSecondary}<span>副 ${secondaryLeft}</span></div>
    <div class="ap-gem-cell reaction ${reactionLeft === 0 ? "spent" : ""}">${SVG_ICONS.gemReaction}<span>反 ${reactionLeft}</span></div>
  `;
  const moveNow = slow ? 1.5 : unit.move;
  document.getElementById("moveValue").textContent = `${moveNow.toFixed(1)} / ${unit.maxMove.toFixed(1)} m`;
  document.getElementById("moveFill").style.width = `${Math.round(100 * moveNow / unit.maxMove)}%`;

  const orbitArc = document.getElementById("gearOrbitArc");
  orbitArc.innerHTML = "";
  const anglesDeg = [-52, -28, -4, 20, 44];
  const cx = 64, cy = 64, r = 90;
  unit.gear.forEach((g, idx) => {
    const rad = (anglesDeg[idx] * Math.PI) / 180;
    const slot = document.createElement("div");
    slot.className = "gear-slot" + (g.relic ? " active-relic" : "");
    slot.style.left = (cx + r * Math.cos(rad) - 18).toFixed(1) + "px";
    slot.style.top = (cy + r * Math.sin(rad) - 18).toFixed(1) + "px";
    slot.innerHTML = SVG_ICONS[g.icon] || SVG_ICONS.ring;
    slot.onmouseenter = () => showTooltip(`<div class="tt-title">${g.name}</div><div class="tt-en">核心装备 · ${g.slot}</div><div class="tt-desc">${g.desc}</div>`, slot);
    slot.onmouseleave = hideTooltip;
    slot.onclick = () => showToast(`装备：${g.name}（${g.slot}）`);
    orbitArc.appendChild(slot);
  });

  const statusList = document.getElementById("statusList");
  statusList.innerHTML = "";
  currentStatuses().forEach(st => {
    const tile = document.createElement("div");
    tile.className = `status-tile ${st.kind}`;
    tile.innerHTML = `<span class="status-emblem">${st.glyph}</span><span>${st.name}${st.stacks > 1 ? ` ×${st.stacks}` : ""}</span><span class="status-turns">${st.turns}T</span>`;
    tile.onmouseenter = () => showTooltip(`
      <div class="tt-title">${st.name}</div>
      <div class="tt-meta-row"><span class="tt-chip">层数 ×${st.stacks}</span><span class="tt-chip">剩余 ${st.turns} 回合</span></div>
      <div class="tt-desc">${st.desc}</div>
    `, tile);
    tile.onmouseleave = hideTooltip;
    statusList.appendChild(tile);
  });

  // ================= BG3 / LOL 单图标技能网格 =================
  const allSkills = currentSkills(unit);
  const host = document.getElementById("skillGridHost");
  host.innerHTML = "";

  if (state.filter === "all") {
    // BG3 三组立柱隔断模式：职业核心 (4×3) | 通用战术 (4×3) | 罪子权柄 (4×3)
    const banks = document.createElement("div");
    banks.className = "hotbar-banks";

    const wrapBank = (grid, caption, cls = "") => {
      const col = document.createElement("div");
      col.className = "bank-col";
      const lbl = document.createElement("div");
      lbl.className = "bank-label " + cls;
      lbl.textContent = caption;
      col.append(grid, lbl);
      return col;
    };

    const gCore = document.createElement("div");
    gCore.className = "hotbar-group g-core";
    const authoredSlots = state.controlled === "hero" && Shell.shared.loadouts?.[state.classId];
    const coreList = authoredSlots
      ? authoredSlots.map((id, index) => {
        const skill = allSkills.find(s => s.id === id);
        return skill && { ...skill, key: String(index + 1) };
      })
      : allSkills.filter(s => !s.tactical);
    for (let i = 0; i < 12; i++) {
      gCore.appendChild(coreList[i] ? buildSkillTile(coreList[i], mpNow, primaryLeft, secondaryLeft) : buildEmptySlot(false));
    }

    const gTac = document.createElement("div");
    gTac.className = "hotbar-group g-tactical";
    const tacList = allSkills.filter(s => s.tactical);
    for (let i = 0; i < 12; i++) {
      gTac.appendChild(tacList[i] ? buildSkillTile(tacList[i], mpNow, primaryLeft, secondaryLeft) : buildEmptySlot(false));
    }

    const gScion = document.createElement("div");
    gScion.className = "hotbar-group g-scion";
    for (let i = 0; i < 12; i++) {
      gScion.appendChild(buildEmptySlot(true));
    }

    const d1 = document.createElement("div"); d1.className = "bank-divider";
    const d2 = document.createElement("div"); d2.className = "bank-divider";
    banks.append(
      wrapBank(gCore, "职业核心技能"),
      d1,
      wrapBank(gTac, "通用战术动作"),
      d2,
      wrapBank(gScion, "罪子权柄接枝", "scion")
    );
    host.appendChild(banks);
  } else {
    // 筛选模式：单连贯 12×3 方格流
    const filtered = allSkills.filter(s => {
      if (state.filter === "primary") return s.action === "primary";
      if (state.filter === "secondary") return s.action === "secondary";
      if (state.filter === "surface") return s.reactions && s.reactions.length > 0 && !s.tactical;
      if (state.filter === "tactical") return !!s.tactical;
      return true;
    });
    const flat = document.createElement("div");
    flat.className = "hotbar-flat";
    for (let i = 0; i < 36; i++) {
      flat.appendChild(filtered[i] ? buildSkillTile(filtered[i], mpNow, primaryLeft, secondaryLeft) : buildEmptySlot(false));
    }
    host.appendChild(flat);
  }

  // ================= 右侧 3×3 纯正方单图标道具网格 =================
  const itemGrid = document.getElementById("itemGrid");
  itemGrid.innerHTML = "";
  for (let i = 0; i < 9; i++) {
    const it = Kit.itemAt(i);
    if (!it) {
      itemGrid.appendChild(buildEmptySlot(false));
      continue;
    }
    const tile = document.createElement("button");
    tile.className = "icon-slot el-item";
    tile.setAttribute("aria-label", it.name);
    tile.innerHTML = `
      <span class="corner-gem">${it.action ? (it.action === "primary" ? SVG_ICONS.gemPrimary : SVG_ICONS.gemSecondary) : ""}</span>
      <span class="icon-art">${SVG_ICONS[it.icon]}</span>
      <span class="corner-qty">${it.qty}</span>
    `;
    tile.onmouseenter = () => showTooltip(`
      <div class="tt-header-with-icon">
        <div class="tt-mini-tile el-item">${SVG_ICONS[it.icon]}</div>
        <div>
          <div class="tt-title">${it.name}</div>
          <div class="tt-en">随身消耗品 · 存量 ×${it.qty}</div>
        </div>
      </div>
      <div class="tt-meta-row">
        <span class="tt-chip ${it.action}">${it.action === "primary" ? "● 主行动" : it.action === "secondary" ? "▲ 副行动" : "野外补给"}</span>
        <span class="tt-chip">不消耗 MP</span>
      </div>
      <div class="tt-desc">${it.desc}</div>
    `, tile);
    tile.onmouseleave = hideTooltip;
    tile.onclick = () => showToast(`准备使用：${it.name}`);
    itemGrid.appendChild(tile);
  }

  const endBtn = document.getElementById("endTurnBtn");
  endBtn.classList.toggle("slow-mode", slow);
  document.getElementById("endTurnText").textContent = slow ? "结束回合" : "结束本次顺位";

  // 瞄准轨迹与命中横匾
  const activeSkill = allSkills.find(s => s.id === state.aimingSkillId && s.mp <= mpNow);
  const banner = document.getElementById("reactionBanner");
  const aimSvg = document.getElementById("aimSvg");
  aimSvg.innerHTML = "";
  ["surfWheat", "surfWater", "surfOoze"].forEach(id => document.getElementById(id).classList.remove("highlighted"));
  if (activeSkill && activeSkill.range > 0) {
    const caster = allUnits.find(u => u.id === state.controlled);
    const target = allUnits.find(u => u.id === state.targetEnemyId) || allUnits[2];
    banner.classList.remove("hidden");
    document.getElementById("rbHit").textContent = `命中 ${activeSkill.hit}%`;
    document.getElementById("rbTarget").textContent = `${activeSkill.name} → ${target.name}`;
    document.getElementById("rbTags").innerHTML = (activeSkill.reactions || []).map(r =>
      `<span class="rb-tag ${r.includes("燃") || r.includes("火") ? "fire" : r.includes("水") || r.includes("电") ? "water" : ""}">${r}</span>`
    ).join("");
    if (activeSkill.surf) document.getElementById(activeSkill.surf).classList.add("highlighted");

    const mx = (caster.x + target.x) / 2;
    const my = Math.min(caster.y, target.y) - (activeSkill.traj.includes("抛物") ? 105 : 10);
    const path = document.createElementNS("http://www.w3.org/2000/svg", "path");
    path.setAttribute("d", `M ${caster.x} ${caster.y - 8} Q ${mx} ${my} ${target.x} ${target.y - 8}`);
    path.setAttribute("fill", "none"); path.setAttribute("stroke", "#e8c882");
    path.setAttribute("stroke-width", "2.2"); path.setAttribute("stroke-dasharray", "8 6"); path.setAttribute("opacity", "0.85");
    aimSvg.appendChild(path);

    const ringTarget = document.createElementNS("http://www.w3.org/2000/svg", "ellipse");
    ringTarget.setAttribute("cx", target.x); ringTarget.setAttribute("cy", target.y + 15);
    ringTarget.setAttribute("rx", "52"); ringTarget.setAttribute("ry", "19");
    ringTarget.setAttribute("fill", "rgba(212,178,111,0.1)"); ringTarget.setAttribute("stroke", "#d4b26f"); ringTarget.setAttribute("stroke-width", "1.5");
    aimSvg.appendChild(ringTarget);
  } else {
    banner.classList.add("hidden");
  }
}



document.querySelectorAll("[data-class]").forEach(btn => btn.addEventListener("click", () => {
  document.querySelectorAll("[data-class]").forEach(b => b.classList.remove("active"));
  btn.classList.add("active");
  state.classId = btn.dataset.class;
  Shell.shared.origin = state.classId; Shell.save();
  state.controlled = "hero";
  state.aimingSkillId = CLASSES[state.classId].skills[2].id;
  showToast(`主角职业：${CLASSES[state.classId].name}`);
  renderAll();
}));
document.querySelectorAll("[data-preset]").forEach(btn => btn.addEventListener("click", () => {
  document.querySelectorAll("[data-preset]").forEach(b => b.classList.remove("active"));
  btn.classList.add("active");
  state.preset = btn.dataset.preset;
  state.round = state.preset === "fast" ? 1 : 2;
  renderAll();
}));
document.querySelectorAll("[data-bg]").forEach(btn => btn.addEventListener("click", () => {
  document.querySelectorAll("[data-bg]").forEach(b => b.classList.remove("active"));
  btn.classList.add("active");
  document.getElementById("battlefieldBg").className = "battlefield-bg " + btn.dataset.bg;
}));

document.getElementById("toggleWireframe").addEventListener("click", e => {
  e.currentTarget.classList.toggle("active");
  document.getElementById("wireframeOverlay").classList.toggle("show");
});
document.querySelectorAll(".filter-tab").forEach(tab => tab.addEventListener("click", () => {
  document.querySelectorAll(".filter-tab").forEach(t => t.classList.remove("active"));
  tab.classList.add("active");
  state.filter = tab.dataset.filter;
  renderAll();
}));
document.getElementById("endTurnBtn").addEventListener("click", () => {
  state.preset = state.preset === "fast" ? "slow" : "fast";
  if (state.preset === "fast") state.round++;
  document.querySelectorAll("[data-preset]").forEach(b => b.classList.toggle("active", b.dataset.preset === state.preset));
  showToast(state.preset === "slow" ? "进入慢速阶段" : `进入第 ${state.round} 回合 · 快速阶段`);
  renderAll();
});
document.getElementById("minimapCanvas").addEventListener("click", () => showToast("视野已移动至舆图所指区域"));

window.addEventListener("keydown", e => {
  if (e.target.closest?.(".director-nav")) return;
  if (e.key === "Escape") {
    Shell.shared.pauseFrom = "battle_hud";
    Shell.shared.pausedBattle = { ...state };
    Shell.go("pause_menu"); return;
  }
  if (e.code === "Space") { e.preventDefault(); document.getElementById("endTurnBtn").click(); }
  else if (e.key >= "1" && e.key <= "6") {
    const custom = state.filter === "all" && state.controlled === "hero" && Shell.shared.loadouts?.[state.classId];
    const slots = document.querySelectorAll(custom ? "#skillGridHost .g-core > *" : "#skillGridHost .icon-slot:not(.empty-slot)");
    const idx = parseInt(e.key, 10) - 1;
    if (slots[idx]) slots[idx].click();
  }
});
// Explicit review-page handoffs preserve the sketch's standalone initial state.
if (Shell.shared.returnBattle && Shell.shared.pausedBattle) {
  Object.assign(state, Shell.shared.pausedBattle);
  delete Shell.shared.returnBattle;
} else if (CLASSES[Shell.shared.origin]) {
  state.classId = Shell.shared.origin;
  state.aimingSkillId = CLASSES[state.classId].skills[2].id;
}
document.querySelectorAll("[data-class]").forEach(b => b.classList.toggle("active", b.dataset.class === state.classId));
document.querySelectorAll("[data-preset]").forEach(b => b.classList.toggle("active", b.dataset.preset === state.preset));
document.querySelectorAll(".filter-tab").forEach(b => b.classList.toggle("active", b.dataset.filter === state.filter));
renderAll();
