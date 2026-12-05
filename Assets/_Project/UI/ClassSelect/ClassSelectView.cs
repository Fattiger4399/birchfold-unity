using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sin.BattleHud
{
    /// <summary>Mount in a sized host. The caller owns the encounter and the callback lifetime.</summary>
    public sealed class ClassSelectView : IDisposable
    {
        static readonly string[] StatLabels = { "生命", "法力", "先攻", "敏捷", "力量", "魔力" };
        static readonly int[] StatMax = { 125, 32, 25, 16, 16, 16 };
        readonly VisualElement tree;
        readonly Dictionary<Origin, Button> cards = new();
        readonly Dictionary<Origin, Texture2D> portraits = new();
        readonly Button[] abilities = new Button[4];
        Origin selected;
        int pinned, hovered = -1, focused = -1;

        public event Action<string> BattleRequested;
        public string SelectedId => selected.Id;

        public ClassSelectView(VisualElement host)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            var layout = Resources.Load<VisualTreeAsset>("ClassSelect/ClassSelect");
            if (!layout) throw new InvalidOperationException("Missing ClassSelect/ClassSelect.uxml.");
            tree = layout.Instantiate();
            tree.StretchToParentSize();
            host.Add(tree);
            tree.RegisterCallback<GeometryChangedEvent>(evt => tree.EnableInClassList("small", evt.newRect.width < 900));

            foreach (var origin in OriginCatalog.All)
            {
                var portrait = Resources.Load<Texture2D>("ClassSelect/Portraits/" + origin.PortraitKey);
                portraits.Add(origin, portrait);
                var card = new Button(() => SelectClass(origin.Id)) { name = origin.PortraitKey };
                card.AddToClassList("origin-card");
                var icon = new Image { image = portrait, scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore };
                icon.AddToClassList("origin-icon");
                card.Add(icon);
                card.Add(Label(origin.Name, "origin-label"));
                tree.Q("classCards").Add(card);
                cards.Add(origin, card);
            }

            for (int i = 0; i < abilities.Length; i++)
            {
                int slot = i;
                var card = new Button(() => { pinned = slot; ShowSkill(); }) { name = "skill" + (slot + 1) };
                card.AddToClassList("ability");
                card.Add(Label("", "ability-name"));
                card.Add(Label("", "ability-action"));
                card.RegisterCallback<PointerEnterEvent>(_ => { hovered = slot; ShowSkill(); });
                card.RegisterCallback<PointerLeaveEvent>(_ => { if (hovered == slot) hovered = -1; ShowSkill(); });
                card.RegisterCallback<FocusInEvent>(_ => { focused = slot; ShowSkill(); });
                card.RegisterCallback<FocusOutEvent>(_ => { if (focused == slot) focused = -1; ShowSkill(); });
                abilities[i] = card;
                tree.Q("skillCards").Add(card);
            }
            tree.Q<Button>("confirmClass").clicked += () => BattleRequested?.Invoke(selected.Id);
            SelectClass(OriginCatalog.All[0].Id);
        }

        public void SelectClass(string classId)
        {
            foreach (var origin in OriginCatalog.All)
            {
                if (origin.Id != classId) continue;
                selected = origin;
                foreach (var entry in cards) entry.Value.EnableInClassList("current", entry.Key == origin);
                tree.Q<Image>("portrait").image = portraits[origin];
                Text("className", origin.Name);
                Text("englishName", origin.EnglishName.ToUpperInvariant());
                Text("summary", origin.Summary);
                Text("background", origin.Background);
                Text("passiveName", origin.PassiveName);
                Text("passive", origin.Passive);
                var stats = tree.Q("stats");
                stats.Clear();
                for (int i = 0; i < StatLabels.Length; i++)
                {
                    var stat = Element("stat");
                    stat.Add(Label($"{StatLabels[i]}  {origin.Stats[i]}", "stat-label"));
                    var track = Element("stat-track");
                    var fill = Element("stat-fill");
                    fill.style.width = Length.Percent(Mathf.Min(100, 100f * origin.Stats[i] / StatMax[i]));
                    track.Add(fill);
                    stat.Add(track);
                    stats.Add(stat);
                }
                for (int i = 0; i < abilities.Length; i++)
                {
                    var skill = origin.Skills[i];
                    abilities[i].Q<Label>(className: "ability-name").text = skill.Name;
                    abilities[i].Q<Label>(className: "ability-action").text = SkillFacts.ActionName(skill.ActionKind);
                }
                pinned = 0;
                hovered = -1;
                focused = Array.FindIndex(abilities, button => button == tree.focusController?.focusedElement);
                ShowSkill();
                tree.Q<ScrollView>("dossierScroll").scrollOffset = Vector2.zero;
                return;
            }
            throw new ArgumentOutOfRangeException(nameof(classId), classId, "Unknown starting class.");
        }

        void ShowSkill()
        {
            if (selected == null) return;
            int index = hovered >= 0 ? hovered : focused >= 0 ? focused : pinned;
            var skill = selected.Skills[index];
            for (int i = 0; i < abilities.Length; i++) abilities[i].EnableInClassList("current", index == i);
            Text("skillName", skill.Name);
            Text("skillDescription", skill.Description);
            SkillFacts.Render(tree.Q("skillFacts"), skill);
        }

        static VisualElement Element(string style)
        {
            var element = new VisualElement();
            element.AddToClassList(style);
            return element;
        }

        static Label Label(string text, string style)
        {
            var element = new Label(text) { pickingMode = PickingMode.Ignore };
            element.AddToClassList(style);
            return element;
        }

        void Text(string name, string value) => tree.Q<Label>(name).text = value;

        public void Dispose()
        {
            BattleRequested = null;
            tree.RemoveFromHierarchy();
        }
    }
}
