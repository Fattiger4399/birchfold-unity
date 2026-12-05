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

        internal static void Render(VisualElement row, SkillSlotViewData skill)
        {
            row.Clear();
            void Badge(string text, string style)
            {
                var label = new Label(text) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("skill-fact");
                label.AddToClassList(style);
                row.Add(label);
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
