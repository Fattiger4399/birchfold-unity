using UnityEngine.UIElements;

namespace Sin.BattleHud
{
    internal static class SkillFacts
    {
        internal static string ActionName(HudActionKind kind) => kind switch
        {
            HudActionKind.Primary => "主行动",
            HudActionKind.Secondary => "副行动",
            _ => "行动未标注"
        };

        internal static void Render(VisualElement row, SkillSlotViewData skill, VisualElement tags = null)
        {
            row.Clear();
            void Badge(string text, string style)
            {
                var label = new Label(text) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("skill-fact");
                label.AddToClassList(style);
                row.Add(label);
            }

            if (tags != null)
            {
                tags.Clear();
                VisualElement Ornament(VisualElement parent, string css)
                {
                    var e = new VisualElement { pickingMode = PickingMode.Ignore };
                    e.AddToClassList(css);
                    parent.Add(e);
                    return e;
                }
                Ornament(row, "gem").AddToClassList(skill.ActionKind == HudActionKind.Secondary ? "gem1" : "gem0");
                Badge(ActionName(skill.ActionKind), "action");
                Ornament(row, "star");
                Badge($"{skill.MpCost} MP", "cost");
                Ornament(row, "star");
                Badge($"{skill.RangeMeters:0.##} m", "range");
                foreach (string tag in skill.SurfaceTags)
                {
                    var pair = Ornament(tags, "row");
                    Ornament(pair, "star");
                    pair.Add(new Label(tag) { pickingMode = PickingMode.Ignore, enableRichText = false });
                }
                return;
            }
            Badge(ActionName(skill.ActionKind), skill.ActionKind == HudActionKind.Secondary ? "fact-secondary" : "fact-action");
            Badge($"{skill.MpCost} MP", "fact-cost");
            Badge($"射程 {skill.RangeMeters:0.##} m", "fact-range");
            foreach (string tag in skill.SurfaceTags) Badge(tag, "fact-surface");
            if (skill.SurfaceTags.Count == 0 && skill.ActionKind != HudActionKind.Unspecified)
                Badge("无地表反应", "fact-neutral");
        }
    }
}