(() => {
  let defeat = 0;
  chapterMode(0);
  delete journey.returnBattle;
  function render() {
    background(defeat ? 2 : 0);
    director(["战斗胜利", "全员战败"], defeat);
    const r = Rules.result[defeat],
      reward = Chapters[0].resource_zones[0];
    host.innerHTML = `<article class="forged-frame center-plaque result ${defeat ? "defeat" : ""}"><div class="result-crest"><span>❧</span><div class="seal">${defeat ? "裂" : "誓"}</div><span>❧</span></div><small>HARVEST CREEK　/　东溪试验田</small><h1>${defeat ? "全员战败" : "战斗胜利"}</h1><div class="rule"></div><div class="fact-grid" style="grid-template-columns:repeat(3,1fr)">${list(
      [
        ["总回合", r.round],
        ["队伍总伤害", r.damage],
        ["地表连锁", r.chains],
      ],
      (x) => `<div><small>${x[0]}</small><b>${x[1]}</b></div>`,
    )}</div>
      ${list(["守门人", "守誓之灵"], (n, i) => `<div class="between"><strong>${n} · ${r.hp[i] ? "存活" : "阵亡"}</strong><span>${r.hp[i]} / ${i ? 78 : 100}</span></div>${meter(r.hp[i], i ? 78 : 100)}`)}
      <div class="rule"></div>${
        defeat
          ? `<h3>最后一击 · 污液喷吐者</h3><p>东溪守势回放中，队伍持续结束顺位，第 ${r.round} 回合全员倒下。</p><div class="row" style="justify-content:center">${goBtn("1　重打本场遭遇", "battle_hud", { cls: "gold" })}${goBtn("2　读取存档", "save_load")}${goBtn("3　返回标题", "title_menu")}</div>`
          : `<div class="between">${btn("战利品　·　无掉落记录", "rewards", { tip: "东溪遭遇的胜利事件仅记录获胜方。当前奖励表未配置。" })}${btn(icon("pouch") + "随身补给 · 洁净绷带", "loot", { tip: reward.narrative_note })}</div><div class="between"><small>经验结算</small><small>本场快照未提供经验奖励</small></div><div class="loading-track" role="progressbar" aria-label="经验进度" aria-valuetext="上游未提供"></div>${goBtn("返回探索　[Enter]", "exploration_hud", { cls: "gold" })}`
      }</article>`;
  }
  UI.mount(
    render,
    (a) => {
      if (a === "rewards") {
        modal("东溪战利品", "<p>当前遭遇未配置物品掉落与经验奖励。</p>", "收起", () => {});
        return;
      }
      if (a === "loot") {
        const r = Chapters[0].resource_zones[0];
        modal(r.item, `<h3>${r.name}</h3><p>${r.narrative_note}</p>`, "收起", () => {});
        return;
      }
      defeat = +a.split(":")[1];
      redraw();
    },
    (k) => {
      if (k === "Enter") forward(defeat ? "battle_hud" : "exploration_hud");
      else if (defeat && /^[1-3]$/.test(k)) forward(["battle_hud", "save_load", "title_menu"][+k - 1]);
      else return;
      return true;
    },
  );
})();
