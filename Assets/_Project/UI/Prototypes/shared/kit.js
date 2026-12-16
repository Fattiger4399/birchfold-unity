"use strict";
// Equipment bonuses transcribed from the sketch's item descriptions; only comparable panel stats are included.
const Kit = (() => {
  const stats = {
    北境厚毡袍: { WATER_DEFENSE: 2, FIRE_DEFENSE: 2 },
    旧誓铜戒: { INITIATIVE: 2 },
    封君锁子衫: { MAX_HP: 18, SLASH_DEFENSE: 4 },
    铁皮账匣: { SLASH_DEFENSE: 2 },
    狼毛巡林披风: { MOVE_METERS: 2, INITIATIVE: 3 },
    灶灰祝史麻袍: { WATER_DEFENSE: 3, LIGHTNING_DEFENSE: 3 },
    云杉反曲猎弓: { CRIT_CHANCE: 0.1 },
  };
  const names = ["主手", "副手", "护甲", "饰品一", "饰品二"];
  const slot = (g) =>
    g.slot.includes("主手")
      ? 0
      : g.slot.includes("副手")
        ? 1
        : /(甲|袍)/.test(g.slot)
          ? 2
          : g.slot === "饰品"
            ? 3
            : 4;
  const gear = Object.values(CLASSES).flatMap((c) => c.gear);
  const lookup = (n) => gear.find((g) => g.name === n);
  const defaults = (id) => {
    const arr = Array(5).fill(null);
    CLASSES[id].gear.forEach((g) => {
      const s = slot(g);
      if (!arr[s]) arr[s] = g.name;
      else if (!arr[4]) arr[4] = g.name;
    });
    return arr;
  };
  const equipped = (id) => Shell.shared.equipment?.[id] || defaults(id);
  function delta(id) {
    const total = {};
    function add(list, sign) {
      list.forEach((n) =>
        Object.entries(stats[n] || {}).forEach(
          ([key, v]) => (total[key] = (total[key] || 0) + v * sign),
        ),
      );
    }
    add(equipped(id), 1);
    add(defaults(id), -1);
    return total;
  }
  const supplies = [
    { name: "洁净绷带", icon: "pouch", qty: 1, desc: "共用农院 · 守门人补给篮。一次领取。" },
    { name: "止血草", icon: "quicklime", qty: 2, desc: "牧门西侧药草带，两丛各一份；农院休整后可补。" },
    { name: "旅行口粮", icon: "pouch", qty: 1, desc: "冬草棚内木梁悬着的油布口粮袋。一次领取。" },
  ];
  const consumables = [...QUICK_ITEMS, ...supplies];
  const pockets = () => Shell.shared.pockets || QUICK_ITEMS.slice(0, 4).map((x) => x.name);
  const itemAt = (i) => {
    if (!Shell.shared.pockets) return QUICK_ITEMS[i];
    const configured = pockets();
    return i < 4
      ? consumables.find((v) => v.name === configured[i])
      : QUICK_ITEMS.filter((v) => !configured.includes(v.name))[i - 4];
  };
  const slots = (id) =>
    Shell.shared.loadouts?.[id] || [...CLASSES[id].skills.map((s) => s.id), null, null];
  return {
    stats,
    names,
    slot,
    gear,
    lookup,
    equipped,
    delta,
    supplies,
    consumables,
    pockets,
    itemAt,
    slots,
  };
})();
