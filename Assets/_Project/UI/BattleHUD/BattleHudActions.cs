using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sin.BattleHud
{
    public sealed partial class BattleHudView
    {
        sealed class Cell
        {
            public readonly Button Button = new Button();
            public int Slot;
            public HudArt.Entry Art;
            public SkillSlotViewData Skill;
            public string Ornament;
        }

        readonly List<Cell>[] groups = new List<Cell>[4];
        readonly VisualElement[] grids = new VisualElement[4];
        readonly Button[] tabs = new Button[4];

        void BuildGrid()
        {
            var row = root.Q("skillSlots");
            for (int g = 0; g < groups.Length; g++)
            {
                int index = g;
                tabs[g] = Get<Button>("tab" + g);
                tabs[g].clicked += () => Filter(index);
                if (g > 0)
                {
                    var divider = Element("divider");
                    divider.Add(Element("star"));
                    row.Add(divider);
                }
                var grid = grids[g] = Element("group");
                if (g == 0) grid.AddToClassList("first");
                row.Add(grid);
                groups[g] = new List<Cell>();
                for (int i = 0; i < (g == 0 ? 12 : 9); i++)
                {
                    var shell = new VisualElement();
                    shell.AddToClassList("skill-shell");
                    var cell = new Cell();
                    var b = cell.Button;
                    b.AddToClassList("cell");
                    b.clicked += () => { if (cell.Slot != 0) Request(cell.Slot); };
                    shell.RegisterCallback<PointerEnterEvent>(_ => { hovered = cell; RenderTooltip(); });
                    shell.RegisterCallback<PointerLeaveEvent>(_ => { if (hovered == cell) hovered = null; RenderTooltip(); });
                    shell.RegisterCallback<FocusInEvent>(_ => { focused = cell; RenderTooltip(); });
                    shell.RegisterCallback<FocusOutEvent>(_ => { if (focused == cell) focused = null; RenderTooltip(); });
                    shell.Add(b);
                    shell.Add(Element("diamond"));
                    grid.Add(shell);
                    groups[g].Add(cell);
                }
            }
            Filter(0);
        }

        void Filter(int index)
        {
            for (int i = 0; i < groups.Length; i++)
            {
                tabs[i].EnableInClassList("current", index == i);
                bool muted = index != 0 && i != index - 1 && i != 3;
                grids[i].EnableInClassList("muted", muted);
                grids[i].SetEnabled(!muted);
            }
            RenderTooltip();
        }

        void Bind(Cell cell, HudArt.Entry entry, SkillSlotViewData skill = null, int slot = 0, string ornament = null)
        {
            cell.Art = entry;
            cell.Skill = skill;
            cell.Slot = slot;
            var b = cell.Button;
            b.Clear();
            if (cell.Ornament != null) b.RemoveFromClassList(cell.Ornament);
            cell.Ornament = ornament;
            if (ornament != null) b.AddToClassList(ornament);
            b.name = slot > 0 ? "skill" + slot : entry?.id ?? ornament ?? "empty";
            b.userData = entry?.id;
            b.EnableInClassList("skill-slot", slot > 0);
            bool selected = slot > 0 && slot == state.AimingSlot;
            b.EnableInClassList("aiming", selected);
            b.parent[1].EnableInClassList(Hidden, !selected);
            b.EnableInClassList("unavailable", slot > 0 && !CanRequest(slot));
            b.SetEnabled(slot == 0 || CanRequest(slot));
            b.parent.focusable = slot > 0 && !CanRequest(slot);
            b.focusable = entry != null || skill != null || ornament != null;
            b.style.backgroundImage = entry != null ? new StyleBackground(entry.texture) : StyleKeyword.Null;
            if (entry == null && ornament == null)
                b.Add(skill != null ? Caption(skill.Name, "unknown") : Element("star"));
        }

        void RenderActions()
        {
            // Only producer slots dispatch battle commands. Other cells inspect the catalogue.
            var used = new HashSet<string>();
            int first = 0, tactical = 0, arcane = 0, item = 0;
            foreach (var skill in state.Skills)
            {
                var entry = art.Find(skill.Name);
                if (entry != null) used.Add(entry.id);
                Bind(groups[0][first], entry, skill, first + 1);
                first++;
            }
            int catalogueLimit = Mathf.Min(12, 10 + first - used.Count);
            foreach (var job in OriginCatalog.All)
                foreach (var skill in job.Skills)
                {
                    var entry = art.Find(skill.Name);
                    if (entry == null || !used.Add(entry.id)) continue;
                    if (first < catalogueLimit) Bind(groups[0][first++], entry, skill);
                    else if (arcane < 9) Bind(groups[2][arcane++], entry, skill);
                }
            foreach (var key in new[] { "Act_Guard", "shove", "Act_Dash", "jump", "disengage", "inspect", "Act_Interact", "Act_Hide" })
            {
                var entry = art.Find(key);
                Bind(groups[1][tactical++], entry, ornament: entry == null ? key : null);
            }
            foreach (var entry in art.icons)
            {
                if (entry.category == "item") Bind(groups[3][item++], entry);
            }
            foreach (var icon in new[] { "bloom", "scroll" })
                if (arcane < 9) Bind(groups[2][arcane++], null, ornament: icon);
            int[] counts = { first, tactical, arcane, item };
            for (int g = 0; g < groups.Length; g++)
                for (int i = counts[g]; i < groups[g].Count; i++) Bind(groups[g][i], null);
            RenderTooltip();
        }

        void RenderTooltip()
        {
            var cell = hovered ?? focused;
            bool visible = cell != null && (cell.Art != null || cell.Skill != null || cell.Ornament != null)
                && cell.Button.parent.parent.enabledInHierarchy;
            tooltip.EnableInClassList(Hidden, !visible);
            if (!visible) return;
            var skill = cell.Skill;
            var entry = cell.Art;
            if (entry?.id == "skill.fireball") entry = art.Find("Skill_Fireball");
            var image = root.Q("tooltipIcon");
            if (image.userData is string last) image.RemoveFromClassList(last);
            if (cell.Ornament != null) image.AddToClassList(cell.Ornament);
            image.userData = cell.Ornament;
            var extra = cell.Ornament switch {
                "shove" => ("战术推挤", "Shove"), "jump" => ("跨障跳跃", "Jump"),
                "disengage" => ("脱身撤步", "Disengage"), "inspect" => ("审视弱点", "Inspect"),
                "bloom" => ("静夜花", "Night Bloom"), "scroll" => ("旧约残卷", "Old Covenant"),
                _ => ("", skill?.Trajectory == HudTrajectory.Arc ? "Arc" : "Line")
            };
            image.style.backgroundImage = entry == null ? StyleKeyword.Null : new StyleBackground(entry.texture);
            image.EnableInClassList(Hidden, entry == null && cell.Ornament == null);
            string reason = cell.Slot == 0 ? "" : !skill.Available ? " · 不可用" : skill.MpCost > state.Mp ? " · 蓝量不足" : "";
            string name = (skill?.Name ?? entry?.name_zh ?? extra.Item1) + reason;
            Text("tooltipName", name);
            root.Q("tooltipName").EnableInClassList("long", name.Length > 6);
            Text("tooltipEnglish", (entry?.name_en ?? extra.Item2).ToUpperInvariant());
            var facts = root.Q("tooltipFacts");
            var tags = root.Q("tooltipTags");
            if (skill != null) SkillFacts.Render(facts, skill, tags);
            else
            {
                facts.Clear();
                tags.Clear();
                facts.Add(Caption(entry?.category == "item" ? "随身行囊" : cell.Ornament is "scroll" or "bloom" ? "秘法" : "战术", "title"));
            }
            Text("tooltipDescription", skill?.Description ?? "仅供查阅");
        }
    }
}