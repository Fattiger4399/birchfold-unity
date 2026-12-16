(() => {
  const groups = ["画面与显示", "音频混音", "镜头与操控", "快捷键速查"];
  const fields = [
    [
      ["resolution", "分辨率", ["1920 × 1080", "2560 × 1440"]],
      ["windowMode", "窗口模式", ["无边框", "窗口", "全屏"]],
      ["quality", "画质档位", ["低", "中", "高"]],
      ["aa", "抗锯齿", ["关闭", "FXAA", "SMAA"]],
      ["vsync", "垂直同步", "check"],
    ],
    [
      ["volume", "主音量", "range"],
      ["music", "背景音乐", "range"],
      ["battle", "战斗音效", "range"],
      ["ambient", "环境音", "range"],
    ],
    [
      ["zoom", "45° 镜头缩放速度", "range"],
      ["rotation", "旋转灵敏度", "range"],
      ["edge", "边缘滚屏", "check"],
    ],
  ];
  const defaults = {
    resolution: 0,
    windowMode: 0,
    quality: 2,
    aa: 1,
    vsync: true,
    volume: 80,
    music: 65,
    battle: 80,
    ambient: 75,
    zoom: 50,
    rotation: 50,
    edge: true,
  };
  let saved;
  try {
    saved = JSON.parse(localStorage.getItem("birchfold.preferences"));
  } catch {}
  saved = { ...defaults, ...saved };
  let draft = { ...saved },
    tab = 0;
  const dirty = () => Object.keys(defaults).some((k) => saved[k] !== draft[k]);
  function feedback() {
    host.querySelector("#unsaved").textContent = dirty() ? "有未保存更改" : "已应用";
    host.querySelector('[data-action="apply"]').disabled = !dirty();
  }
  function render() {
    background(5);
    director(groups, tab);
    host.innerHTML = `<div class="layout">${kicker("Preferences · 系统", "设置")}<div class="columns"><aside class="rail stack">${list(groups, (n, i) => btn(n, "mode:" + i, { on: tab === i }))}</aside><section class="plate flex scroll"><h2>${groups[tab]}</h2>${
      tab === 3
        ? `<div class="fact-grid">${list(
            [
              ["J", "调查手记"],
              ["C", "角色面板"],
              ["I", "背包"],
              ["K", "技能书"],
              ["M", "地图"],
              ["ESC", "暂停 / 返回"],
              ["1–6", "战斗技能"],
              ["空格", "结束顺位"],
              ["F5", "快速存档"],
              ["Enter", "确认"],
            ],
            (v) => `<div><kbd>${v[0]}</kbd><p>${v[1]}</p></div>`,
          )}</div>`
        : list(
            fields[tab],
            ([key, name, type]) =>
              `<label class="setting"><span>${name}</span>${Array.isArray(type) ? `<select data-field="${key}">${list(type, (s, i) => `<option value="${i}" ${draft[key] === i ? "selected" : ""}>${s}</option>`)}</select>` : type === "check" ? `<input type="checkbox" data-field="${key}" ${draft[key] ? "checked" : ""}>` : `<span class="row"><input data-field="${key}" type="range" min="0" max="100" value="${draft[key]}"><output>${draft[key]}%</output></span>`}</label>`,
          )
    }</section></div><footer class="between" style="margin-top:25px">${btn("返回", "back")}<div class="row"><span id="unsaved"></span>${btn("恢复默认", "defaults")}${btn("应用保存", "apply", { cls: "gold" })}</div></footer></div>`;
    feedback();
  }
  function action(a) {
    const [k, v] = splitAction(a);
    if (k === "mode") {
      tab = +v;
      redraw();
    }
    if (k === "defaults") {
      draft = { ...defaults };
      redraw();
    }
    if (k === "apply") {
      try {
        localStorage.setItem("birchfold.preferences", JSON.stringify(draft));
        saved = { ...draft };
        feedback();
        toast("设置已保存");
      } catch {
        toast("浏览器禁止本地存储");
      }
    }
    if (k === "back") {
      const leave = () => forward(journey.returnPage || "title_menu");
      if (dirty())
        modal("放弃未保存更改？", "<p>已应用的设置仍可在下次打开时使用。</p>", "放弃并返回", leave);
      else leave();
    }
  }
  host.addEventListener("input", (e) => {
    const el = e.target,
      key = el.dataset.field;
    if (!key) return;
    draft[key] = el.type === "checkbox" ? el.checked : +el.value;
    if (el.type === "range") el.nextElementSibling.value = el.value + "%";
    if (key === "resolution")
      document.querySelector(`[data-res="${draft[key] ? "1440p" : "1080p"}"]`).click();
    feedback();
  });
  UI.mount(render, action, (k) => {
    if (k === "Escape") action("back");
    else if (k === "Enter") action("apply");
    else if (/^[1-4]$/.test(k)) action("mode:" + (+k - 1));
    else return;
    return true;
  });
})();
