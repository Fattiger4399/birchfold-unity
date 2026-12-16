(() => {
  let battle = journey.pauseFrom === "battle_hud";
  const labels = ["继续游戏", "快速存档", "存档与读档", "系统设置", "返回主菜单", "退出桌面"],
    keys = ["ESC", "F5", "3", "4", "5", "6"];
  function render() {
    background(battle ? 2 : UI.chapter() ? 5 : 0);
    UI.stage.classList.add("pause-view");
    director(["探索暂停", "战斗暂停"], +battle);
    host.innerHTML = `<section class="center-plaque forged-frame" style="width:650px"><small>${battle ? "HARVEST CREEK · 战斗" : "BIRCHFOLD · 探索"}</small><div class="rule"></div><h1>暂停</h1><div class="menu-stack" style="margin:24px auto">${list(labels, (x, i) => btn(`${x}<kbd>${keys[i]}</kbd>`, "menu:" + i, { tip: x }))}</div></section>`;
  }
  function action(a) {
    const [key, v] = splitAction(a);
    if (key === "mode") {
      battle = !!+v;
      journey.pauseFrom = battle ? "battle_hud" : "exploration_hud";
      Shell.save();
      redraw();
      return;
    }
    if (+v === 0) {
      journey.returnBattle = battle;
      forward(battle ? "battle_hud" : "exploration_hud");
    }
    if (+v === 1) {
      saves();
      journey.auto = snapshotNow();
      if (battle && journey.pausedBattle) journey.auto.combat = structuredClone(journey.pausedBattle);
      Shell.save();
      toast("快速存档成功　" + new Date(journey.auto.time).toLocaleTimeString("zh-CN"));
    }
    if (+v === 2 || +v === 3) {
      journey.returnPage = "pause_menu";
      forward(+v === 2 ? "save_load" : "settings");
    }
    if (+v === 4)
      modal("返回主菜单？", "<p>可先快速存档，记录当前调查进度。</p>", "返回标题", () =>
        forward("title_menu"),
      );
    if (+v === 5) UI.exitDesktop();
  }
  UI.mount(render, action, (k) => {
    const i = k === "Escape" ? 0 : k === "F5" ? 1 : /^[1-6]$/.test(k) ? +k - 1 : -1;
    if (i >= 0) {
      action("menu:" + i);
      return true;
    }
  });
})();
