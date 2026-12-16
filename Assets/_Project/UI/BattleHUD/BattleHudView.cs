using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sin.BattleHud
{
    /// <summary>Mount in a dedicated, sized host. Render snapshots on change, not from Update.</summary>
    public sealed partial class BattleHudView : IDisposable
    {
        const string Hidden = "is-hidden";
        readonly VisualElement host, tree, root, turnBar, tooltip, banner;
        readonly HudArt art;
        Origin origin;
        readonly PickingMode originalPicking;
        readonly Button endAction;
        readonly HashSet<KeyCode> heldKeys = new HashSet<KeyCode>();
        BattleHudSnapshot state;
        Cell hovered, focused;
        bool disposed;

        public event Action<int> SkillRequested;
        public event Action EndRequested;

        public BattleHudView(VisualElement host, VisualTreeAsset layout, bool useGlobalHotkeys = false)
        {
            this.host = host ?? throw new ArgumentNullException(nameof(host));
            if (!layout) throw new ArgumentNullException(nameof(layout));
            originalPicking = host.pickingMode;
            tree = layout.Instantiate();
            tree.pickingMode = PickingMode.Ignore;
            tree.StretchToParentSize();
            root = tree.Q("battleHudRoot") ?? throw new ArgumentException("Missing #battleHudRoot.", nameof(layout));
            turnBar = Get<VisualElement>("turnOrderBar");
            art = Resources.Load<HudArt>("VellumArt");
            if (!art) throw new InvalidOperationException("Missing VellumArt. Run Sin/UI/Build Vellum Assets.");
            tooltip = Get<VisualElement>("skillTooltip");
            banner = Get<VisualElement>("reactionBanner");
            endAction = Get<Button>("endAction");
            endAction.clicked += () => EndRequested?.Invoke();
            BuildGrid();
            for (int i = 1; i < 8; i++)
            {
                var mark = Element("segment");
                mark.style.left = Length.Percent(12.5f * i);
                root.Q(className: "stride").Add(mark);
            }
            foreach (string id in new[] { "hero", "actions", "map", "endAction", "skillTooltip" })
            {
                var frame = root.Q(id);
                var shadow = Element("shadow");
                frame.parent.Insert(frame.parent.IndexOf(frame), shadow);
                frame.RegisterCallback<GeometryChangedEvent>(e =>
                {
                    shadow.style.left = e.newRect.x - 23;
                    shadow.style.top = e.newRect.y - 17;
                    shadow.style.width = e.newRect.width + 46;
                    shadow.style.height = e.newRect.height + 46;
                    shadow.style.display = e.newRect.width > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                });
                shadow.style.display = DisplayStyle.None;
            }
            tooltip.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            root.Query<Label>().ForEach(e => e.enableRichText = false);
            root.focusable = true;
            if (!useGlobalHotkeys) root.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            else
            {
                root.RegisterCallback<KeyDownEvent>(evt => { if (evt.keyCode == KeyCode.Space) evt.StopImmediatePropagation(); }, TrickleDown.TrickleDown);
                // The legacy Submit axis includes Space; do not also activate the focused button.
                root.RegisterCallback<NavigationSubmitEvent>(evt => { if (Input.GetKey(KeyCode.Space)) evt.StopImmediatePropagation(); }, TrickleDown.TrickleDown);
            }
            root.RegisterCallback<KeyUpEvent>(e => heldKeys.Remove(e.keyCode), TrickleDown.TrickleDown);
            root.RegisterCallback<FocusOutEvent>(e =>
            {
                if (!(e.relatedTarget is VisualElement next) || (next != root && !root.Contains(next))) heldKeys.Clear();
            });
            tree.RegisterCallback<GeometryChangedEvent>(e =>
            {
                float scale = Mathf.Min(e.newRect.width / 1920, e.newRect.height / 1080);
                if (scale <= 0) return;
                root.style.scale = new Scale(new Vector3(scale, scale, 1));
                root.style.left = (e.newRect.width - 1920 * scale) / 2;
                root.style.height = e.newRect.height / scale;
            });
            root.AddToClassList(Hidden);
            host.pickingMode = PickingMode.Ignore;
            host.Add(tree);
        }

        public void Focus() => root.Focus();

        public void AimReadout(string message, Vector2 panelPoint)
        {
            var label = Get<Label>("aimReadout");
            label.EnableInClassList(Hidden, string.IsNullOrEmpty(message));
            if (string.IsNullOrEmpty(message)) return;
            label.text = message;
            var p = root.WorldToLocal(panelPoint);
            label.style.left = Mathf.Clamp(p.x + 12, 0, Mathf.Max(0, root.contentRect.width - 165));
            label.style.top = Mathf.Clamp(p.y + 15, 0, Mathf.Max(0, root.contentRect.height - 28));
        }

        // Takes panel coordinates (top-left origin), not Input.mousePosition or root-local coordinates.
        public bool IsPointerOverHud(Vector2 panelPos)
        {
            var hit = root.panel?.Pick(panelPos);
            return hit != null && hit != root && root.Contains(hit);
        }

        public void Render(BattleHudSnapshot snapshot)
        {
            if (disposed) throw new ObjectDisposedException(nameof(BattleHudView));
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            state = snapshot;
            root.RemoveFromClassList(Hidden);
            bool fast = state.Phase == HudPhase.Fast;
            Text("roundNumber", state.Round.ToString("00"));
            turnBar.EnableInClassList("slow", !fast);
            Text("endText", fast ? "结束本次顺位" : "结束回合");
            origin = Identify(state.ControlledUnit);
            RenderTurns();
            RenderUnit();
            RenderActions();
            RenderPreview(state.Preview);
        }

        public void RenderPreview(PreviewTooltipData preview)
        {
            var tags = Get<VisualElement>("reactionTags");
            tags.Clear();
            bool showPreview = state != null && state.AimingSlot != 0 && CanRequest(state.AimingSlot) && preview != null;
            banner.EnableInClassList(Hidden, !showPreview);
            if (showPreview)
            {
                Text("hitChance", $"{preview.HitPercent}%");
                foreach (var tag in preview.ReactionTags)
                {
                    tags.Add(Element("star"));
                    tags.Add(Caption(tag, "reaction-tag"));
                }
            }
        }

        Origin Identify(TurnUnitViewData unit)
        {
            foreach (var item in OriginCatalog.All)
                if (item.Id == unit.Id || item.Name == unit.Name || item.EnglishName == unit.Name) return item;
            if (unit.Faction == HudFaction.Player && unit.Id == state.ControlledUnit.Id)
                foreach (var skill in state.Skills)
                    foreach (var item in OriginCatalog.All)
                        if (art.Find(skill.Name)?.class_id == item.Id) return item;
            return null;
        }

        void RenderTurns()
        {
            var fast = root.Q("fastUnits");
            var slow = root.Q("slowUnits");
            var allies = root.Q("party");
            var others = root.Q("enemies");
            fast.Clear(); slow.Clear(); allies.Clear(); others.Clear();
            int fastCount = 0;
            foreach (var unit in state.TurnOrder)
                if (state.Phase == HudPhase.Fast && unit.Order > 0) fastCount++;
            foreach (var unit in state.TurnOrder)
            {
                bool quick = state.Phase == HudPhase.Fast && unit.Order > 0;
                bool acting = unit.Id == state.ActingUnitId;
                var wing = quick ? fast : slow;
                int count = quick ? fastCount : state.TurnOrder.Count - fastCount;
                float step = Mathf.Min(74, 228f / count);
                var holder = Element("turn-card");
                holder.style.width = step;
                holder.style.alignItems = Align.Center;
                var medal = Medal(unit, acting);
                medal.style.height = medal.style.width = Mathf.Min(acting ? 72 : 52, step - 2);
                holder.Add(medal);
                if (acting) holder.Add(Element("diamond"));
                wing.Add(holder);

                var flank = unit.Faction == HudFaction.Player || unit.Faction == HudFaction.Soul ? allies : others;
                var row = Element("unit");
                row.pickingMode = PickingMode.Position;
                row.AddToClassList("row");
                row.Add(Medal(unit, acting));
                var info = Element("readout");
                var name = Element("row");
                var title = Caption(unit.Name, "title");
                title.AddToClassList("unit-name");
                name.Add(title);
                name.Add(Caption($"{unit.Hp}/{unit.MaxHp}", "number"));
                info.Add(name);
                info.Add(ThinBar("life", unit.Hp, unit.MaxHp));
                var mana = ThinBar("mana", state.Mp, state.MaxMp);
                mana.AddToClassList("blue");
                mana.EnableInClassList(Hidden, unit.Id != state.ControlledUnit.Id);
                info.Add(mana);
                row.Add(info);
                if (acting) row.Add(Element("diamond"));
                row.userData = unit.Id;
                flank.Add(row);
            }
            foreach (var flank in new[] { allies, others })
            {
                if (flank.childCount <= 4) continue;
                float size = 440f / flank.childCount;
                foreach (var row in flank.Children())
                {
                    row.style.height = size - 4;
                    row.style.marginBottom = 4;
                    row.Q(className: "medal").style.height = row.Q(className: "medal").style.width = Mathf.Min(70, size - 4);
                }
            }
        }

        static VisualElement ThinBar(string css, int value, int max)
        {
            var track = Element("thin");
            var fill = Element(css);
            Fill(fill, value, max);
            track.Add(fill);
            return track;
        }

        VisualElement Medal(TurnUnitViewData unit, bool acting)
        {
            var medal = Element("medal");
            medal.EnableInClassList("acting", acting);
            var face = new Image { pickingMode = PickingMode.Ignore };
            face.AddToClassList("face");
            var initial = Caption("", "initial");
            medal.Add(face);
            medal.Add(initial);
            SetPortrait(unit, face, initial);
            return medal;
        }

        void RenderUnit()
        {
            var unit = state.ControlledUnit;
            Text("unitName", unit.Name);
            Text("factionName", origin?.EnglishName.Split('/')[^1].Trim().ToUpperInvariant() ?? unit.Faction.ToString().ToUpperInvariant());
            Text("passiveName", origin?.PassiveName ?? "—");
            var stats = root.Q("attributes");
            stats.Clear();
            void Attribute(string name, int index)
            {
                var field = Element("attribute");
                field.AddToClassList("row");
                field.Add(Caption(name, "title"));
                field.Add(Caption(origin?.Stats[index].ToString() ?? "—", "roman"));
                stats.Add(field);
            }
            Attribute("力量", 4); Attribute("法强", 5); Attribute("敏捷", 3); Attribute("先攻", 2);
            SetPortrait(unit, Get<Image>("unitPortrait"), Get<Label>("portraitFallback"));
            string shield = state.TempHp > 0 ? $"    +{state.TempHp}" : "";
            Text("hpValue", $"{unit.Hp} / {unit.MaxHp}{shield}");
            Text("mpValue", $"{state.Mp} / {state.MaxMp}");
            float capacity = Mathf.Max(unit.MaxHp, (float)unit.Hp + state.TempHp);
            Fill(root.Q("hpFill"), unit.Hp, capacity);
            Fill(root.Q("shieldFill"), state.TempHp, capacity);
            Fill(root.Q("mpFill"), state.Mp, state.MaxMp);
            var statuses = root.Q("statuses");
            statuses.Clear();
            statuses.EnableInClassList(Hidden, state.Statuses.Count == 0);
            int visible = Mathf.Min(state.Statuses.Count, 5);
            for (int i = 0; i < visible; i++)
            {
                var status = state.Statuses[i];
                if (i > 0) statuses.Add(Element("star"));
                var chip = Element("status-chip");
                chip.AddToClassList("row");
                bool image = status.Icon == "lantern" || status.Icon == "guard" || status.Icon == "dash";
                var icon = Caption(image ? "" : status.Icon, "status-icon");
                if (image) icon.AddToClassList(status.Icon);
                chip.Add(icon);
                string stacks = status.Stacks > 1 ? $" ×{status.Stacks}" : "";
                string turns = status.RemainingTurns > 0 ? $" · {status.RemainingTurns}回合" : "";
                var label = Caption(status.Name + stacks + turns, "status-detail");
                label.AddToClassList("title");
                chip.Add(label);
                statuses.Add(chip);
            }
            if (state.Statuses.Count > visible) statuses.Add(Caption("+" + (state.Statuses.Count - visible), "number"));
            Points("primaryValue", "主", state.Primary);
            Points("secondaryValue", "副", state.Secondary);
            Points("reactionValue", "反", state.Reaction);
            Text("moveValue", $"移动力    {state.MoveMeters:0.##}  /  {state.MaxMoveMeters:0.##}  m");
            Fill(root.Q("moveFill"), state.MoveMeters, state.MaxMoveMeters);
        }

        void Points(string id, string label, int value)
        {
            var field = Get<Label>(id);
            field.text = value == 1 ? label : label + value;
            field.parent.EnableInClassList("spent", value == 0);
        }

        void OnKey(KeyDownEvent evt)
        {
            if (state == null || evt.altKey || evt.ctrlKey || evt.commandKey || evt.shiftKey) return;
            int slot = (int)evt.keyCode - (int)KeyCode.Alpha0;
            if (slot < 1 || slot > BattleHudSnapshot.SlotCount) slot = (int)evt.keyCode - (int)KeyCode.Keypad0;
            bool end = evt.keyCode == KeyCode.Space;
            if (!end && (slot < 1 || slot > BattleHudSnapshot.SlotCount)) return;
            evt.StopImmediatePropagation();
            if (!heldKeys.Add(evt.keyCode)) return;
            if (end) EndRequested?.Invoke(); else Request(slot);
        }

        SkillSlotViewData Skill(int slot) => state != null && slot > 0 && slot <= state.Skills.Count ? state.Skills[slot - 1] : null;
        bool CanRequest(int slot) => Skill(slot) is SkillSlotViewData skill && skill.Available && skill.MpCost <= state.Mp;
        void Request(int slot) { if (CanRequest(slot)) SkillRequested?.Invoke(slot); }

        T Get<T>(string id) where T : VisualElement => root.Q<T>(id) ?? throw new InvalidOperationException($"Missing HUD {typeof(T).Name}: #{id}");
        void Text(string id, string value) => Get<Label>(id).text = value;
        static void Fill(VisualElement bar, float value, float max) => bar.style.width = Length.Percent(max > 0 ? 100f * (value / max) : 0f);
        void SetPortrait(TurnUnitViewData unit, Image image, Label fallback)
        {
            var known = unit.Id == state.ControlledUnit.Id ? origin : Identify(unit);
            image.image = unit.Portrait ? unit.Portrait : known != null ? Resources.Load<Texture2D>("ClassSelect/Portraits/" + known.PortraitKey) : null;
            image.scaleMode = ScaleMode.ScaleAndCrop;
            // ClassSelect portraits are already cropped to the medal.
            image.EnableInClassList("hero-face", known != null && image.image && image.image.name != known.PortraitKey);
            fallback.text = image.image || unit.Name.Length == 0 ? "" : StringInfo.GetNextTextElement(unit.Name);
            fallback.EnableInClassList(Hidden, image.image != null);
        }

        static VisualElement Element(string css)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(css);
            return element;
        }
        static Label Caption(string text, string css)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore, enableRichText = false };
            label.AddToClassList(css);
            return label;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            tree.RemoveFromHierarchy();
            host.pickingMode = originalPicking;
            SkillRequested = null;
            EndRequested = null;
        }
    }
}