using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sin.BattleHud
{
    /// <summary>Mount in a sized host. The caller owns the encounter and the callback lifetime.</summary>
    public sealed class ClassSelectView : IDisposable
    {
        const string Portraits = "ClassSelect/Portraits/";
        static readonly string[] StatNames = { "生命", "法力", "先攻", "移动" };
        static readonly string[] Units = { "HP", "MP", "INIT", "MOVE" };
        static readonly int[] ChartLimits = { 125, 32, 25, 10 };

        readonly VisualElement tree;
        readonly HudArt art;
        readonly Dictionary<Origin, Button> cards = new();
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
            art = Resources.Load<HudArt>("VellumArt");
            if (!art || art.icons == null) throw new InvalidOperationException("Missing VellumArt icon bindings.");
            tree = layout.Instantiate();
            tree.StretchToParentSize();
            tree.style.overflow = Overflow.Hidden;
            tree.style.backgroundColor = (Color)new Color32(13, 11, 9, 255);
            var stage = tree.Q("classSelect");
            tree.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                var rect = evt.newRect;
                float scale = Mathf.Min(rect.width / 1920f, rect.height / 1080f);
                if (scale <= 0) return;
                stage.style.scale = new Scale(new Vector3(scale, scale, 1));
                stage.style.left = (rect.width - 1920 * scale) / 2;
                stage.style.top = (rect.height - 1080 * scale) / 2;
            });

            foreach (var origin in OriginCatalog.All) AddOrigin(origin);
            for (int i = 0; i < abilities.Length; i++) AddSkill(i);
            tree.Q<Button>("confirmClass").clicked += () => BattleRequested?.Invoke(selected.Id);
            SelectClass(OriginCatalog.All[0].Id);
            host.Add(tree);
        }

        void AddOrigin(Origin origin)
        {
            var card = new Button(() => SelectClass(origin.Id)) { name = origin.PortraitKey };
            card.AddToClassList("origin-card");
            if (cards.Count > 0) card.Add(Element("connector"));
            card.Add(Element("glow"));
            card.Add(Element("plate"));
            var medal = Element("medal");
            var icon = new Image
            {
                image = Resources.Load<Texture2D>(Portraits + origin.PortraitKey),
                scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore
            };
            icon.AddToClassList("origin-icon");
            medal.Add(icon);
            card.Add(medal);
            card.Add(Label(origin.Name, "origin-label", "serif"));
            card.Add(Label(origin.Role, "role"));
            card.Add(Element("pointer"));
            tree.Q("classCards").Add(card);
            cards.Add(origin, card);
        }

        void AddSkill(int slot)
        {
            var button = new Button(() => { pinned = slot; ShowSkill(); }) { name = "skill" + (slot + 1) };
            button.AddToClassList("ability");
            button.Add(Element("diamond"));
            button.RegisterCallback<PointerEnterEvent>(_ => { hovered = slot; ShowSkill(); });
            button.RegisterCallback<PointerLeaveEvent>(_ => { if (hovered == slot) hovered = -1; ShowSkill(); });
            button.RegisterCallback<FocusInEvent>(_ => { hovered = -1; focused = slot; ShowSkill(); });
            button.RegisterCallback<FocusOutEvent>(_ => { if (focused == slot) focused = -1; ShowSkill(); });
            abilities[slot] = button;
            tree.Q("skillCards").Add(button);
        }

        public void SelectClass(string classId)
        {
            foreach (var origin in OriginCatalog.All)
            {
                if (origin.Id != classId) continue;
                selected = origin;
                // The active roster image retains the legacy portrait query and texture key.
                foreach (var entry in cards)
                {
                    bool current = entry.Key == origin;
                    entry.Value.EnableInClassList("current", current);
                    entry.Value.Q<Image>(className: "origin-icon").name = current ? "portrait" : string.Empty;
                }
                tree.Q<Image>("heroPortrait").image = Resources.Load<Texture2D>(Portraits + origin.HeroKey);
                Text("className", origin.Name);
                Text("englishName", origin.EnglishName.ToUpperInvariant());
                Text("summary", origin.Epigraph);
                Text("background", origin.ShortBackground);
                Text("passiveName", origin.PassiveName);
                Text("passive", origin.Passive);
                ShowStats(origin);
                for (int i = 0; i < abilities.Length; i++)
                {
                    var skill = origin.Skills[i];
                    var icon = art.Find(skill.Name);
                    if (icon == null || !icon.texture || icon.class_id != origin.Id)
                        throw new InvalidOperationException("Missing VellumArt skill: " + skill.Name);
                    abilities[i].style.backgroundImage = new StyleBackground(icon.texture);
                }
                pinned = origin.FeaturedSkill;
                hovered = -1;
                focused = Array.FindIndex(abilities, button => button == tree.focusController?.focusedElement);
                ShowSkill();
                tree.Q<ScrollView>("dossierScroll").scrollOffset = Vector2.zero;
                return;
            }
            throw new ArgumentOutOfRangeException(nameof(classId), classId, "Unknown starting class.");
        }

        void ShowStats(Origin origin)
        {
            var stats = tree.Q("stats");
            stats.Clear();
            for (int i = 0; i < StatNames.Length; i++)
            {
                int value = i == 3 ? origin.MoveMeters : origin.Stats[i];
                var stat = Element("stat", "row");
                stat.Add(Label(StatNames[i], "stat-label", "serif"));
                stat.Add(Label(Units[i], "unit", "roman"));
                stat.Add(Digits(value));
                var track = Element("track");
                var fill = Element("fill", "bar" + i);
                fill.style.width = Length.Percent(Mathf.Min(100, 100f * value / ChartLimits[i]));
                track.Add(fill);
                stat.Add(track);
                stats.Add(stat);
            }
            var attributes = tree.Q("attributes");
            attributes.Clear();
            void AddAttribute(string title, int index)
            {
                var pair = Element("attribute", "row");
                if (attributes.childCount != 0) pair.AddToClassList("split");
                pair.Add(Label(title, "serif"));
                pair.Add(Digits(origin.Stats[index]));
                attributes.Add(pair);
            }
            AddAttribute("力量", 4);
            AddAttribute("敏捷", 3);
            AddAttribute("法强", 5);
        }

        // TextCore uses Inter's proportional figures. Reserve the same advance for every digit.
        static VisualElement Digits(int value)
        {
            var digits = Element("digits", "row");
            foreach (char digit in value.ToString(System.Globalization.CultureInfo.InvariantCulture))
                digits.Add(Label(digit.ToString(), "number"));
            return digits;
        }

        void ShowSkill()
        {
            if (selected == null) return;
            int index = hovered >= 0 ? hovered : focused >= 0 ? focused : pinned;
            var skill = selected.Skills[index];
            for (int i = 0; i < abilities.Length; i++) abilities[i].EnableInClassList("current", index == i);
            Text("skillName", skill.Name);
            Text("skillDescription", skill.Description);
            tree.Q("actionGem").EnableInClassList("secondary", skill.ActionKind == HudActionKind.Secondary);
            Text("actionKind", SkillFacts.ActionName(skill.ActionKind));
            Text("cost", $"{skill.MpCost} MP");
            Text("range", $"射程 {skill.RangeMeters:0.##} m");
            var tags = tree.Q("surfaces");
            tags.Clear();
            void AddTag(string text)
            {
                tags.Add(Element("ink-star"));
                tags.Add(Label(text, "surface"));
            }
            foreach (string tag in skill.SurfaceTags) AddTag(tag);
            if (skill.SurfaceTags.Count == 0) AddTag("无地表反应");
        }

        static VisualElement Element(string style, string extra = null)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(style);
            if (extra != null) element.AddToClassList(extra);
            return element;
        }

        static Label Label(string text, string style, string extra = null)
        {
            var element = new Label(text) { pickingMode = PickingMode.Ignore };
            element.AddToClassList(style);
            if (extra != null) element.AddToClassList(extra);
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
